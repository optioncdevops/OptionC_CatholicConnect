# End-to-end checks of Parish phase 4 step D (the staff import and the families and members import) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase4-imports.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script downloads the real templates, fills them by writing inline-string rows into the sheet XML (as a user's Excel would hold them), uploads them as
# multipart files and checks every outcome. It creates a fictional diocese with two parishes and a mission parish, a reader role with Read Only on Staff and
# Families, two administrators and a reader (e-mails ending @e2e.catholicconnect.local, random passwords generated here), and removes everything it created,
# the imported staff, families and members included, in the finally block. No existing row is changed.
param([string]$BaseUrl = 'http://localhost:5084')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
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

function Invoke-Api([string]$method, [string]$controller, [string]$action, $body, [string]$token, [string]$query = '')
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$BaseUrl/api/v1/$controller/$action$query"; Method = $method; Headers = $headers; UseBasicParsing = $true }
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

function Invoke-Upload([string]$controller, [string]$action, [string]$fileName, [byte[]]$content, [string]$token)
{
    # Windows PowerShell 5.1 has no -Form: the multipart body is built by hand (one file part named File).
    $boundary = "----e2e$([guid]::NewGuid().ToString('N'))"
    $head = [Text.Encoding]::ASCII.GetBytes("--$boundary`r`nContent-Disposition: form-data; name=`"File`"; filename=`"$fileName`"`r`nContent-Type: application/octet-stream`r`n`r`n")
    $tail = [Text.Encoding]::ASCII.GetBytes("`r`n--$boundary--`r`n")
    $body = New-Object byte[] ($head.Length + $content.Length + $tail.Length)
    [Array]::Copy($head, 0, $body, 0, $head.Length); [Array]::Copy($content, 0, $body, $head.Length, $content.Length); [Array]::Copy($tail, 0, $body, $head.Length + $content.Length, $tail.Length)
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    try
    {
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/$controller/$action" -Method Post -Headers $headers -Body $body -ContentType "multipart/form-data; boundary=$boundary" -UseBasicParsing
        return ConvertTo-Answer ([int]$response.StatusCode) $response.Content
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return ConvertTo-Answer ([int]$failure.StatusCode) ((New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd())
    }
}

function Invoke-Download([string]$controller, [string]$action, [string]$token)
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    try
    {
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/$controller/$action" -Method Get -Headers $headers -UseBasicParsing
        return [pscustomobject]@{ Status = [int]$response.StatusCode; ContentType = [string]$response.Headers['Content-Type']; Bytes = [byte[]]$response.Content }
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return [pscustomobject]@{ Status = [int]$failure.StatusCode; ContentType = ''; Bytes = [byte[]]@() }
    }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Read-Entry([System.IO.Compression.ZipArchive]$zip, [string]$path)
{
    $reader = New-Object IO.StreamReader($zip.GetEntry($path).Open())
    try { return $reader.ReadToEnd() } finally { $reader.Close() }
}

function Get-SheetPath([System.IO.Compression.ZipArchive]$zip, [string]$sheetName)
{
    # The sheet part of a sheet name: workbook.xml names its relationship id, workbook.xml.rels its target.
    [xml]$workbook = Read-Entry $zip 'xl/workbook.xml'
    $sheet = @($workbook.GetElementsByTagName('sheet', 'http://schemas.openxmlformats.org/spreadsheetml/2006/main') | Where-Object { $_.GetAttribute('name') -eq $sheetName })[0]
    if (-not $sheet) { return $null }
    $id = $sheet.GetAttribute('id', 'http://schemas.openxmlformats.org/officeDocument/2006/relationships')
    [xml]$rels = Read-Entry $zip 'xl/_rels/workbook.xml.rels'
    $target = @($rels.GetElementsByTagName('Relationship') | Where-Object { $_.GetAttribute('Id') -eq $id })[0].GetAttribute('Target')
    if ($target.StartsWith('/')) { return $target.TrimStart('/') }
    return "xl/$target"
}

function Get-Sheet([byte[]]$file, [string]$sheetName)
{
    $zip = New-Object IO.Compression.ZipArchive((New-Object IO.MemoryStream(, $file)), [IO.Compression.ZipArchiveMode]::Read)
    try
    {
        $path = Get-SheetPath $zip $sheetName
        if (-not $path) { return $null }
        return Read-Entry $zip $path
    }
    finally { $zip.Dispose() }
}

function Get-Headers([byte[]]$file, [string]$sheetName)
{
    # The header texts of row 1 and their column letters, read from the template the API served.
    [xml]$sheet = Get-Sheet $file $sheetName
    $columns = [ordered]@{}
    foreach ($cell in $sheet.GetElementsByTagName('c', 'http://schemas.openxmlformats.org/spreadsheetml/2006/main'))
    {
        $reference = $cell.GetAttribute('r')
        if ($reference -match '^([A-Z]+)1$') { $columns[$cell.InnerText] = $Matches[1] }
    }
    return $columns
}

function Set-Rows([byte[]]$file, [string]$sheetName, [object[]]$rows)
{
    # Writes each row (a hashtable of header text and value) as inline strings from row 2 on; an unknown header stops the script.
    $columns = Get-Headers $file $sheetName
    $buffer = New-Object IO.MemoryStream
    $buffer.Write($file, 0, $file.Length)
    $zip = New-Object IO.Compression.ZipArchive($buffer, [IO.Compression.ZipArchiveMode]::Update, $true)
    try
    {
        $path = Get-SheetPath $zip $sheetName
        $xml = Read-Entry $zip $path
        $prefix = if ($xml -match '<(\w+:)?sheetData') { $Matches[1] } else { '' }
        $text = New-Object Text.StringBuilder
        $number = 1
        foreach ($row in $rows)
        {
            $number++
            [void]$text.Append("<${prefix}row r=`"$number`">")
            foreach ($header in $columns.Keys)
            {
                if ($row.ContainsKey($header) -and $null -ne $row[$header])
                {
                    $value = [Security.SecurityElement]::Escape([string]$row[$header])
                    [void]$text.Append("<${prefix}c r=`"$($columns[$header])$number`" t=`"inlineStr`"><${prefix}is><${prefix}t xml:space=`"preserve`">$value</${prefix}t></${prefix}is></${prefix}c>")
                }
            }
            [void]$text.Append("</${prefix}row>")
            foreach ($header in $row.Keys) { if (-not $columns.Contains($header)) { throw "No column '$header' in sheet $sheetName." } }
        }
        if ($xml.Contains("</${prefix}sheetData>")) { $xml = $xml.Replace("</${prefix}sheetData>", "$($text.ToString())</${prefix}sheetData>") }
        else { $xml = $xml.Replace("<${prefix}sheetData />", "<${prefix}sheetData>$($text.ToString())</${prefix}sheetData>").Replace("<${prefix}sheetData/>", "<${prefix}sheetData>$($text.ToString())</${prefix}sheetData>") }
        $zip.GetEntry($path).Delete()
        $writer = New-Object IO.StreamWriter($zip.CreateEntry($path).Open(), (New-Object Text.UTF8Encoding $false))
        $writer.Write($xml)
        $writer.Close()
    }
    finally { $zip.Dispose() }
    return $buffer.ToArray()
}

function Get-Errors($rows, [int]$rowNo) { return @(@($rows) | Where-Object { $_.rowNo -eq $rowNo } | ForEach-Object { $_.errors }) }
#endregion

$tag = "e4m$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password; $passStaff = New-Password; $passMember = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain"; s1 = "$tag.s1$domain"; s2 = "$tag.s2$domain"; s9 = "$tag.s9$domain"; m1 = "$tag.m1$domain"; f1 = "$tag.f1$domain"; f2 = "$tag.f2$domain"; f3 = "$tag.f3$domain"; f9 = "$tag.f9$domain" }

try
{
    #region Setup
    $setup = @"
DECLARE @pa varbinary(512), @pr varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passReader', @PasswordEncrypted = @pr OUTPUT;
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, @ParishId, N'$tag-M', N'E2E Mission $tag', N'Saint Mission', '2000-01-01', '2000-01-01', N'3 Mission Road', N'Testville', @StateId, N'12345', 1, N'5551239999', N'$tag.mission$domain');
DECLARE @MissionId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Reader $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin',  1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1);
-- The reader role: Read Only on Staff (7) and Families (5).
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 7, 2), (@ParishId, @ReaderRoleId, 5, 2);
SELECT CAST(@DioceseId AS varchar(12)) + '|' + CAST(@ParishId AS varchar(12)) + '|' + CAST(@Parish2Id AS varchar(12)) + '|' + CAST(@MissionId AS varchar(12))
     + '|' + (SELECT Name FROM dbo.Country WHERE Id = 1) + '|' + (SELECT Name FROM dbo.State WHERE Id = @StateId)
     + '|' + (SELECT TOP (1) Name FROM dbo.Ethnicity WHERE IsActive = 1 ORDER BY Id) + '|' + (SELECT TOP (1) Name FROM Parish.RelationshipType WHERE IsActive = 1 ORDER BY Id);
"@
    $ids = (Get-Scalar $setup).Split('|')
    $dioceseId = [int]$ids[0]; $parishId = [int]$ids[1]; $parish2Id = [int]$ids[2]; $missionId = [int]$ids[3]
    $country = $ids[4]; $state = $ids[5]; $ethnicity = $ids[6]; $relationship = $ids[7]; $mission = "E2E Mission $tag"

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader'))
    {
        $s = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $(if ($who -eq 'reader') { $passReader } else { $passAdmin }) } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E4-70' 'Setup: the two administrators and the reader sign in' '200 x3' "$($signIns -join ', ')" (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region Templates
    $anonymous = Invoke-Download 'StaffImport' 'GetStaffTemplate' ''
    $staffTemplate = Invoke-Download 'StaffImport' 'GetStaffTemplate' $tokens.reader
    $familyTemplate = Invoke-Download 'FamilyImport' 'GetFamilyTemplate' $tokens.admin
    $staffHeaders = @((Get-Headers $staffTemplate.Bytes 'Staff').Keys)
    $familyHeaders = @((Get-Headers $familyTemplate.Bytes 'Families').Keys)
    $memberHeaders = @((Get-Headers $familyTemplate.Bytes 'Members').Keys)
    $source = Get-Sheet $familyTemplate.Bytes 'Datasource'
    $zipStart = ($staffTemplate.Bytes.Length -gt 4 -and $staffTemplate.Bytes[0] -eq 0x50 -and $staffTemplate.Bytes[1] -eq 0x4B)
    Add-Case 'E4-71' 'Templates: no token; the reader downloads the staff template (Read Only may read); the families template of the admin with the parish lists on the Datasource sheet' '401; 200 xlsx, 19 staff columns First Name * .. Password *; 12 family and 19 member columns; the mission parish, country and ethnicity in the lists' "$($anonymous.Status); $($staffTemplate.Status) zip $zipStart, $($staffHeaders.Count) columns $($staffHeaders[2]) .. $($staffHeaders[-1]); $($familyHeaders.Count) / $($memberHeaders.Count); lists $($source.Contains($mission)) $($source.Contains($country)) $($source.Contains($ethnicity))" ($anonymous.Status -eq 401 -and $staffTemplate.Status -eq 200 -and $staffTemplate.ContentType -like 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet*' -and $zipStart -and $staffHeaders.Count -eq 19 -and $staffHeaders[2] -eq 'First Name *' -and $staffHeaders[-1] -eq 'Password *' -and $familyTemplate.Status -eq 200 -and $familyHeaders.Count -eq 12 -and $memberHeaders.Count -eq 19 -and $memberHeaders[0] -eq 'Family Ref *' -and $source.Contains($mission) -and $source.Contains($country) -and $source.Contains($ethnicity))
    #endregion

    #region Staff upload refusals
    $nothing = Invoke-Api 'GET' 'StaffImport' 'GetStaffImport' $null $tokens.admin
    $text = Invoke-Upload 'StaffImport' 'UploadStaffFile' 'staff.xlsx' ([Text.Encoding]::UTF8.GetBytes('First Name,Last Name')) $tokens.admin
    $csv = Invoke-Upload 'StaffImport' 'UploadStaffFile' 'staff.csv' $staffTemplate.Bytes $tokens.admin
    $other = Invoke-Upload 'StaffImport' 'UploadStaffFile' 'families.xlsx' $familyTemplate.Bytes $tokens.admin
    $empty = Invoke-Upload 'StaffImport' 'UploadStaffFile' 'staff.xlsx' $staffTemplate.Bytes $tokens.admin
    $readerUpload = Invoke-Upload 'StaffImport' 'UploadStaffFile' 'staff.xlsx' $staffTemplate.Bytes $tokens.reader
    Add-Case 'E4-72' 'Nothing pending; refused uploads: text named .xlsx, a .csv, the families template, the empty staff template, the reader' '200 null; 400 The File Must Be An Excel Workbook (.xlsx).; 400; 422 The File Does Not Match The Template. ...; 422 The File Has No Rows To Import.; 403' "$($nothing.Status) $($null -eq $nothing.Data); $($text.Status) $($text.Raw.Contains('The File Must Be An Excel Workbook (.xlsx).')); $($csv.Status); $($other.Status) $($other.Message); $($empty.Status) $($empty.Message); $($readerUpload.Status)" ($nothing.Status -eq 200 -and $null -eq $nothing.Data -and $text.Status -eq 400 -and $text.Raw.Contains('The File Must Be An Excel Workbook (.xlsx).') -and $csv.Status -eq 400 -and $other.Status -eq 422 -and $other.Message -eq 'The File Does Not Match The Template. Download The Template And Fill It In.' -and $empty.Status -eq 422 -and $empty.Message -eq 'The File Has No Rows To Import.' -and $readerUpload.Status -eq 403)
    #endregion

    #region Staff upload and review
    $staffRows = @(
        @{ 'Prefix' = 'Mr.'; 'First Name *' = 'Ann'; 'Last Name *' = "Valid$tag"; 'Gender *' = 'Female'; 'Date Of Birth *' = '1990-05-17'; 'Blood Group *' = 'A Positive'; 'Mission Parish' = $mission;
           'Mobile Number *' = '555 123 4567'; 'Email' = "$tag.contact$domain"; 'Address Line 1 *' = '1 Staff Street'; 'City *' = 'Testville'; 'State' = $state; 'Zip Code *' = '12345'; 'Country *' = $country;
           'Sign-In Email *' = $mail.s1; 'Password *' = $passStaff },
        @{ 'First Name *' = 'Ben'; 'Last Name *' = "Second$tag"; 'Gender *' = 'Male'; 'Date Of Birth *' = '1985-01-02'; 'Blood Group *' = 'O+'; 'Mobile Number *' = '(555) 123-4568';
           'Address Line 1 *' = '2 Staff Street'; 'City *' = 'Testville'; 'State' = $state; 'Zip Code *' = '12345-6789'; 'Country *' = $country; 'Sign-In Email *' = $mail.s2; 'Password *' = $passStaff },
        @{ 'First Name *' = 'Bad'; 'Gender *' = 'X'; 'Date Of Birth *' = '17/05/1990'; 'Blood Group *' = 'A Positive'; 'Mobile Number *' = '5551234569'; 'Address Line 1 *' = '3 Staff Street'; 'City *' = 'Testville';
           'State' = $state; 'Zip Code *' = 'ABCDE'; 'Country *' = $country; 'Sign-In Email *' = $mail.s9; 'Password *' = 'short' },
        @{ 'First Name *' = 'Dup'; 'Last Name *' = "Login$tag"; 'Gender *' = 'Male'; 'Date Of Birth *' = '1980-01-01'; 'Blood Group *' = 'A Positive'; 'Mobile Number *' = '5551234570'; 'Address Line 1 *' = '4 Staff Street';
           'City *' = 'Testville'; 'State' = $state; 'Zip Code *' = '12345'; 'Country *' = $country; 'Sign-In Email *' = $mail.admin; 'Password *' = $passStaff }
    )
    $staffFile = Set-Rows $staffTemplate.Bytes 'Staff' $staffRows
    $u = Invoke-Upload 'StaffImport' 'UploadStaffFile' 'staff-e2e.xlsx' $staffFile $tokens.admin
    $staffBatch = [int]$u.Data.batchId
    $summary = Invoke-Api 'GET' 'StaffImport' 'GetStaffImport' $null $tokens.reader
    Add-Case 'E4-73' 'UploadStaffFile with 4 rows (2 valid); GetStaffImport by the reader' '200 Uploaded Successfully., 4 rows, 2 with an error, the file name and uploader, automatic codes' "$($u.Status) $($u.Message), $($u.Data.totalRows) rows, $($u.Data.errorRows) errors, $($summary.Data.fileName), $($summary.Data.uploadedBy), auto $($summary.Data.isAutoCode)" ($u.Status -eq 200 -and $u.Message -eq 'Uploaded Successfully.' -and $u.Data.totalRows -eq 4 -and $u.Data.errorRows -eq 2 -and $summary.Status -eq 200 -and $summary.Data.batchId -eq $staffBatch -and $summary.Data.fileName -eq 'staff-e2e.xlsx' -and $summary.Data.uploadedBy -eq 'E2E Admin' -and $summary.Data.isAutoCode -eq $true)

    $bad = Invoke-Api 'GET' 'StaffImport' 'GetStaffImportRows' $null $tokens.admin '?hasErrors=true'
    $good = Invoke-Api 'GET' 'StaffImport' 'GetStaffImportRows' $null $tokens.admin '?hasErrors=false'
    $found = Invoke-Api 'GET' 'StaffImport' 'GetStaffImportRows' $null $tokens.admin "?search=Valid$tag"
    $errors4 = Get-Errors $bad.Data.items 4
    $errors5 = Get-Errors $bad.Data.items 5
    $expected4 = @('Last Name Is Required.', 'Gender Must Be Male Or Female.', 'Date Of Birth Must Be A Date In The Format YYYY-MM-DD.', 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.', 'Password Must Be 8 To 40 Characters With An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.')
    $noPassword = -not ($bad.Raw + $good.Raw).ToLower().Contains('password"') -and -not ($bad.Raw + $good.Raw).Contains($passStaff)
    Add-Case 'E4-74' 'GetStaffImportRows: the rows with an error carry the catalog message of each rule; the valid rows; a search; no password in any answer' 'rows 4 and 5: 5 messages and An Account With This Sign-In Email Already Exists.; rows 2 and 3; 1 found; no password' "$(@($bad.Data.items).Count) with errors: [$($errors4 -join ' | ')] [$($errors5 -join ' | ')]; $(@($good.Data.items).Count) valid; $($found.Data.totalCount) found; no password $noPassword" ($bad.Status -eq 200 -and $bad.Data.totalCount -eq 2 -and (($errors4 -join '|') -eq ($expected4 -join '|')) -and ($errors5 -join '|') -eq 'An Account With This Sign-In Email Already Exists.' -and $good.Data.totalCount -eq 2 -and @($good.Data.items)[0].rowNo -eq 2 -and $found.Data.totalCount -eq 1 -and $noPassword)

    $other = Invoke-Api 'GET' 'StaffImport' 'GetStaffImport' $null $tokens.admin2
    $otherConfirm = Invoke-Api 'POST' 'StaffImport' 'ConfirmStaffImport' @{ batchId = $staffBatch } $tokens.admin2
    $otherDiscard = Invoke-Api 'DELETE' 'StaffImport' 'DiscardStaffImport' $null $tokens.admin2
    $readerConfirm = Invoke-Api 'POST' 'StaffImport' 'ConfirmStaffImport' @{ batchId = $staffBatch } $tokens.reader
    $zero = Invoke-Api 'POST' 'StaffImport' 'ConfirmStaffImport' @{ batchId = 0 } $tokens.admin
    Add-Case 'E4-75' 'Scope and rights: parish two sees nothing pending, cannot confirm or discard the upload of parish one; the reader confirms; batch 0' '200 null; 409 This Upload Was Replaced Or Removed. Review The Latest Upload.; 404; 403; 400' "$($other.Status) $($null -eq $other.Data); $($otherConfirm.Status) $($otherConfirm.Message); $($otherDiscard.Status); $($readerConfirm.Status); $($zero.Status)" ($other.Status -eq 200 -and $null -eq $other.Data -and $otherConfirm.Status -eq 409 -and $otherConfirm.Message -eq 'This Upload Was Replaced Or Removed. Review The Latest Upload.' -and $otherDiscard.Status -eq 404 -and $readerConfirm.Status -eq 403 -and $zero.Status -eq 400)
    #endregion

    #region Staff confirm
    $c = Invoke-Api 'POST' 'StaffImport' 'ConfirmStaffImport' @{ batchId = $staffBatch } $tokens.admin
    $after = Invoke-Api 'GET' 'StaffImport' 'GetStaffImport' $null $tokens.admin
    $rows = Invoke-Sql @"
SELECT s.Code + '|' + u.Email + '|' + CAST(u.PrimaryRoleId AS varchar(5)) + '|' + CAST((SELECT COUNT(*) FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = 7) AS varchar(5))
     + '|' + ISNULL(up.MailingCity, '') + '|' + ISNULL(CAST(s.MissionParishId AS varchar(12)), '') + '|' + CONVERT(varchar(10), s.DateOfBirth, 23) + '|' + CAST(s.BloodGroupId AS varchar(5)) + '|' + ISNULL(CAST(s.PrefixId AS varchar(5)), '')
FROM Parish.Staff AS s INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId LEFT JOIN Parish.UserProfile AS up ON up.UserId = s.UserId WHERE s.ParishId = $parishId ORDER BY s.Code;
"@ | Where-Object { $_ -and $_.Trim() }
    $first = ([string]$rows[0]).Split('|')
    $signIn = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.s1; password = $passStaff } ''
    Add-Case 'E4-76' 'ConfirmStaffImport: the 2 valid rows become staff (codes from the counter, the Staff role, the contact row, the mission parish, the profile); nothing pending after; the imported staff member signs in with the typed password' '200 Imported Successfully., 2 imported, 2 skipped; null; 2 staff, codes 1 and 2, role 7 and its role row, Testville, the mission parish, 1990-05-17; 200' "$($c.Status) $($c.Message), $($c.Data.imported) / $($c.Data.skipped); $($null -eq $after.Data); $(@($rows).Count) staff: $($rows -join ' ; '); sign-in $($signIn.Status)" ($c.Status -eq 200 -and $c.Message -eq 'Imported Successfully.' -and $c.Data.imported -eq 2 -and $c.Data.skipped -eq 2 -and $null -eq $after.Data -and @($rows).Count -eq 2 -and $first[0] -eq '1' -and $first[1] -eq $mail.s1 -and $first[2] -eq '7' -and $first[3] -eq '1' -and $first[4] -eq 'Testville' -and $first[5] -eq [string]$missionId -and $first[6] -eq '1990-05-17' -and $first[8] -ne '' -and ([string]$rows[1]).StartsWith("2|$($mail.s2)") -and $signIn.Status -eq 200)

    $one = Set-Rows $staffTemplate.Bytes 'Staff' @(@{ 'First Name *' = 'Late'; 'Last Name *' = "Upload$tag" })
    $a = Invoke-Upload 'StaffImport' 'UploadStaffFile' 'first.xlsx' $one $tokens.admin
    $b = Invoke-Upload 'StaffImport' 'UploadStaffFile' 'second.xlsx' $one $tokens.admin
    $stale = Invoke-Api 'POST' 'StaffImport' 'ConfirmStaffImport' @{ batchId = [int]$a.Data.batchId } $tokens.admin
    $nothingValid = Invoke-Api 'POST' 'StaffImport' 'ConfirmStaffImport' @{ batchId = [int]$b.Data.batchId } $tokens.admin
    $discard = Invoke-Api 'DELETE' 'StaffImport' 'DiscardStaffImport' $null $tokens.admin
    $again = Invoke-Api 'DELETE' 'StaffImport' 'DiscardStaffImport' $null $tokens.admin
    Add-Case 'E4-77' 'A second upload replaces the first: the first cannot be confirmed; an upload where every row has an error; discard twice' '409; 422 Every Row Has An Error. Correct The File And Upload It Again.; 200 Deleted Successfully.; 404' "$($a.Status)/$($b.Status) batches $($a.Data.batchId) then $($b.Data.batchId); $($stale.Status); $($nothingValid.Status) $($nothingValid.Message); $($discard.Status) $($discard.Message); $($again.Status)" ($a.Status -eq 200 -and $b.Status -eq 200 -and [int]$b.Data.batchId -ne [int]$a.Data.batchId -and $stale.Status -eq 409 -and $nothingValid.Status -eq 422 -and $nothingValid.Message -eq 'Every Row Has An Error. Correct The File And Upload It Again.' -and $discard.Status -eq 200 -and $discard.Message -eq 'Deleted Successfully.' -and $again.Status -eq 404)
    #endregion

    #region Families and members
    $familyRows = @(
        @{ 'Family Ref *' = 'F1'; 'Family Name *' = "Good$tag"; 'Home Phone *' = '5552223333'; 'Email *' = $mail.f1; 'Mission Parish' = $mission; 'Address Line 1 *' = '1 Family Road'; 'City *' = 'Testville';
           'State' = $state; 'Zip Code *' = '12345'; 'Country *' = $country },
        @{ 'Family Ref *' = 'F2'; 'Family Name *' = "Mixed$tag"; 'Home Phone *' = '5552223334'; 'Email *' = $mail.f2; 'Address Line 1 *' = '2 Family Road'; 'City *' = 'Testville'; 'State' = $state;
           'Zip Code *' = '12345'; 'Country *' = $country },
        @{ 'Family Ref *' = 'F3'; 'Family Name *' = "Empty$tag"; 'Home Phone *' = '5552223335'; 'Email *' = $mail.f3; 'Address Line 1 *' = '3 Family Road'; 'City *' = 'Testville'; 'State' = $state;
           'Zip Code *' = '12345'; 'Country *' = $country }
    )
    $memberRows = @(
        @{ 'Family Ref *' = 'F1'; 'Head Of The Family' = 'No'; 'First Name *' = 'Gus'; 'Last Name *' = "Good$tag"; 'Date Of Birth *' = '2001-03-04'; 'Gender *' = 'Male'; 'Ethnicity *' = $ethnicity;
           'Relationship *' = $relationship; 'Mobile Number *' = '5553334445'; 'Blood Group *' = 'B+' },
        @{ 'Family Ref *' = 'F1'; 'Head Of The Family' = 'Yes'; 'Prefix' = 'Mrs.'; 'First Name *' = 'Gina'; 'Last Name *' = "Good$tag"; 'Date Of Birth *' = '1970-03-04'; 'Gender *' = 'Female'; 'Hispanic' = 'No';
           'Ethnicity *' = $ethnicity; 'Relationship *' = $relationship; 'Mobile Number *' = '5553334444'; 'Blood Group *' = 'B Positive'; 'Marital Status' = 'Married'; 'Sign-In Access' = 'Yes';
           'Sign-In Email' = $mail.m1; 'Password' = $passMember },
        @{ 'Family Ref *' = 'F2'; 'Head Of The Family' = 'Yes'; 'First Name *' = 'Val'; 'Last Name *' = "Mixed$tag"; 'Date Of Birth *' = '1970-03-04'; 'Gender *' = 'Female'; 'Ethnicity *' = $ethnicity;
           'Relationship *' = $relationship; 'Mobile Number *' = '5553334446'; 'Blood Group *' = 'B+' },
        @{ 'Family Ref *' = 'F2'; 'First Name *' = 'Wrong'; 'Last Name *' = "Mixed$tag"; 'Date Of Birth *' = '1971-03-04'; 'Gender *' = 'Male'; 'Hispanic' = 'Maybe'; 'Ethnicity *' = 'Martian';
           'Relationship *' = $relationship; 'Mobile Number *' = '5553334447'; 'Blood Group *' = 'B+' },
        @{ 'Family Ref *' = 'ZZ'; 'First Name *' = 'Lost'; 'Last Name *' = "Ref$tag"; 'Date Of Birth *' = '1971-03-04'; 'Gender *' = 'Male'; 'Ethnicity *' = $ethnicity; 'Relationship *' = $relationship;
           'Mobile Number *' = '5553334448'; 'Blood Group *' = 'B+' }
    )
    $familyFile = Set-Rows (Set-Rows $familyTemplate.Bytes 'Families' $familyRows) 'Members' $memberRows
    $readerFamily = Invoke-Upload 'FamilyImport' 'UploadFamilyFile' 'families.xlsx' $familyFile $tokens.reader
    $u = Invoke-Upload 'FamilyImport' 'UploadFamilyFile' 'families-e2e.xlsx' $familyFile $tokens.admin
    $familyBatch = [int]$u.Data.batchId
    Add-Case 'E4-78' 'UploadFamilyFile: the reader; the admin with 3 families and 5 members (one family whole, one with a member in error, one without a member, one member of no family)' '403; 200 Uploaded Successfully., 3 families 2 with an error, 5 members 3 with an error' "$($readerFamily.Status); $($u.Status) $($u.Message), $($u.Data.totalFamilies) families $($u.Data.familyErrorRows) errors, $($u.Data.totalMembers) members $($u.Data.memberErrorRows) errors" ($readerFamily.Status -eq 403 -and $u.Status -eq 200 -and $u.Message -eq 'Uploaded Successfully.' -and $u.Data.totalFamilies -eq 3 -and $u.Data.familyErrorRows -eq 2 -and $u.Data.totalMembers -eq 5 -and $u.Data.memberErrorRows -eq 3)

    $badFamilies = Invoke-Api 'GET' 'FamilyImport' 'GetFamilyImportRows' $null $tokens.reader '?hasErrors=true'
    $badMembers = Invoke-Api 'GET' 'FamilyImport' 'GetMemberImportRows' $null $tokens.admin '?hasErrors=true'
    $goodMembers = Invoke-Api 'GET' 'FamilyImport' 'GetMemberImportRows' $null $tokens.admin '?hasErrors=false'
    $f2 = Get-Errors $badFamilies.Data.items 3; $f3 = Get-Errors $badFamilies.Data.items 4
    $m4 = Get-Errors $badMembers.Data.items 4; $m5 = Get-Errors $badMembers.Data.items 5; $m6 = Get-Errors $badMembers.Data.items 6
    $noPassword = -not ($badMembers.Raw + $goodMembers.Raw).Contains($passMember) -and -not ($badMembers.Raw + $goodMembers.Raw).ToLower().Contains('password"')
    Add-Case 'E4-79' 'Review: the family errors; the member errors (the valid member of the family in error, the member in error, the member of no family); the valid members; no password' 'F2: A Member Of This Family Has An Error.; F3: Add At Least One Member To The Family.; row 4: The Family Or Another Member Of It Has An Error.; row 5: yes/no and ethnicity; row 6: No Family Row Has This Family Ref.; 2 valid' "F2 [$($f2 -join ' | ')]; F3 [$($f3 -join ' | ')]; m4 [$($m4 -join ' | ')]; m5 [$($m5 -join ' | ')]; m6 [$($m6 -join ' | ')]; $($goodMembers.Data.totalCount) valid; no password $noPassword" ($badFamilies.Status -eq 200 -and ($f2 -join '|') -eq 'A Member Of This Family Has An Error.' -and ($f3 -join '|') -eq 'Add At Least One Member To The Family.' -and ($m4 -join '|') -eq 'The Family Or Another Member Of It Has An Error.' -and ($m5 -join '|') -eq 'Head Of The Family, Hispanic And Sign-In Access Must Be Yes Or No.|Ethnicity Is Not In The List.' -and ($m6 -join '|') -eq 'No Family Row Has This Family Ref.' -and $goodMembers.Data.totalCount -eq 2 -and $noPassword)

    $c = Invoke-Api 'POST' 'FamilyImport' 'ConfirmFamilyImport' @{ batchId = $familyBatch } $tokens.admin
    $family = Invoke-Sql @"
SELECT f.Code + '|' + f.Name + '|' + ISNULL(CAST(f.MissionParishId AS varchar(12)), '') + '|' + h.FirstName + '|' + CAST((SELECT COUNT(*) FROM Parish.Member AS m WHERE m.FamilyId = f.Id) AS varchar(5))
     + '|' + CAST((SELECT COUNT(*) FROM Parish.MemberSacrament AS s INNER JOIN Parish.Member AS m ON m.Id = s.MemberId WHERE m.FamilyId = f.Id) AS varchar(5))
     + '|' + ISNULL((SELECT CAST(u.PrimaryRoleId AS varchar(5)) + ':' + CAST(dbo.fn_PasswordMatches(u.PasswordEncrypted, N'$passMember') AS varchar(1)) FROM dbo.UserDetails AS u WHERE u.Email = N'$($mail.m1)'), '-')
     + '|' + CAST(h.MaritalStatus AS varchar(3)) + '|' + CAST(h.HasPortalAccess AS varchar(1))
FROM Parish.Family AS f INNER JOIN Parish.Member AS h ON h.Id = f.HeadMemberId WHERE f.ParishId = $parishId;
"@ | Where-Object { $_ -and $_.Trim() }
    $values = ([string]@($family)[0]).Split('|')
    $left = Invoke-Api 'GET' 'FamilyImport' 'GetFamilyImport' $null $tokens.admin
    Add-Case 'E4-80' 'ConfirmFamilyImport: the whole family is saved (code from the counter, the mission parish, the member marked head, the sacrament rows, the sign-in row of the member with sign-in access); nothing pending after' '200 Imported Successfully., 1 family 2 members, 2 and 3 skipped; 1 family code 1, head Gina, 2 members, 2 sacrament rows, role 10 with the password, married, portal access; null' "$($c.Status) $($c.Message), $($c.Data.importedFamilies) / $($c.Data.importedMembers), $($c.Data.skippedFamilies) / $($c.Data.skippedMembers); $(@($family).Count) family: $($family -join ' ; '); $($null -eq $left.Data)" ($c.Status -eq 200 -and $c.Message -eq 'Imported Successfully.' -and $c.Data.importedFamilies -eq 1 -and $c.Data.importedMembers -eq 2 -and $c.Data.skippedFamilies -eq 2 -and $c.Data.skippedMembers -eq 3 -and @($family).Count -eq 1 -and $values[0] -eq '1' -and $values[1] -eq "Good$tag" -and $values[2] -eq [string]$missionId -and $values[3] -eq 'Gina' -and $values[4] -eq '2' -and $values[5] -eq '2' -and $values[6] -eq '10:1' -and $values[7] -eq '2' -and $values[8] -eq '1' -and $null -eq $left.Data)

    $again = Set-Rows (Set-Rows $familyTemplate.Bytes 'Families' @(@{ 'Family Ref *' = 'F9'; 'Family Name *' = "Again$tag"; 'Home Phone *' = '5552223339'; 'Email *' = $mail.f1; 'Address Line 1 *' = '9 Family Road';
        'City *' = 'Testville'; 'State' = $state; 'Zip Code *' = '12345'; 'Country *' = $country })) 'Members' @(@{ 'Family Ref *' = 'F9'; 'First Name *' = 'Ida'; 'Last Name *' = "Again$tag"; 'Date Of Birth *' = '1990-01-01';
        'Gender *' = 'Female'; 'Ethnicity *' = $ethnicity; 'Relationship *' = $relationship; 'Mobile Number *' = '5553334449'; 'Blood Group *' = 'B+'; 'Sign-In Access' = 'Yes'; 'Sign-In Email' = $mail.m1; 'Password' = $passMember })
    $u2 = Invoke-Upload 'FamilyImport' 'UploadFamilyFile' 'again.xlsx' $again $tokens.admin
    $rowsAgain = Invoke-Api 'GET' 'FamilyImport' 'GetFamilyImportRows' $null $tokens.admin
    $membersAgain = Invoke-Api 'GET' 'FamilyImport' 'GetMemberImportRows' $null $tokens.admin
    $none = Invoke-Api 'POST' 'FamilyImport' 'ConfirmFamilyImport' @{ batchId = [int]$u2.Data.batchId } $tokens.admin
    $d = Invoke-Api 'DELETE' 'FamilyImport' 'DiscardFamilyImport' $null $tokens.admin
    Add-Case 'E4-81' 'The same family e-mail and sign-in e-mail again: refused per row against the saved rows; confirm with nothing valid; discard' 'family: A Family With This Email Already Exists.; member: An Account With This Sign-In Email Already Exists.; 422; 200' "[$((Get-Errors $rowsAgain.Data.items 2) -join ' | ')]; [$((Get-Errors $membersAgain.Data.items 2) -join ' | ')]; $($none.Status); $($d.Status)" ($u2.Status -eq 200 -and ((Get-Errors $rowsAgain.Data.items 2) -join '|') -eq 'A Family With This Email Already Exists.' -and ((Get-Errors $membersAgain.Data.items 2) -join '|') -eq 'An Account With This Sign-In Email Already Exists.' -and $none.Status -eq 422 -and $d.Status -eq 200)
    #endregion

    #region Typed codes
    Invoke-Sql "INSERT INTO Parish.ParishSetting (ParishId, IsAutomaticCode) VALUES ($parishId, 0);" | Out-Null
    $typed = Set-Rows $staffTemplate.Bytes 'Staff' @(@{ 'First Name *' = 'No'; 'Last Name *' = "Code$tag" }, @{ 'Staff Id' = '1'; 'First Name *' = 'Taken'; 'Last Name *' = "Code$tag" })
    $u3 = Invoke-Upload 'StaffImport' 'UploadStaffFile' 'typed.xlsx' $typed $tokens.admin
    $codes = Invoke-Api 'GET' 'StaffImport' 'GetStaffImportRows' $null $tokens.admin
    $r2 = @(Get-Errors $codes.Data.items 2); $r3 = @(Get-Errors $codes.Data.items 3)
    $d = Invoke-Api 'DELETE' 'StaffImport' 'DiscardStaffImport' $null $tokens.admin
    Add-Case 'E4-82' 'A parish that types its codes: a row without a staff id; a row with an id already used (the imported staff member 1)' 'typed codes; Staff Id Is Required.; A Staff Member With This Id Already Exists.' "auto $($u3.Data.isAutoCode); [$($r2[0])]; [$($r3[0])]; discard $($d.Status)" ($u3.Status -eq 200 -and $u3.Data.isAutoCode -eq $false -and $r2[0] -eq 'Staff Id Is Required.' -and $r3[0] -eq 'A Staff Member With This Id Already Exists.' -and $d.Status -eq 200)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Parishes TABLE (Id int PRIMARY KEY);
INSERT INTO @Parishes (Id) SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM Parish.ImportBatch WHERE ParishId IN (SELECT Id FROM @Parishes);
UPDATE Parish.Family SET HeadMemberId = NULL WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE s FROM Parish.MemberSacrament AS s INNER JOIN Parish.Member AS m ON m.Id = s.MemberId WHERE m.ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.Member WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.Family WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.Staff WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE up FROM Parish.UserProfile AS up INNER JOIN dbo.UserDetails AS u ON u.Id = up.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM Parish.CodeCounter WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.ParishSetting WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.ModuleRight WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId AND MainParishId IS NOT NULL;
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Family WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM Parish.Member WHERE LastName LIKE N'%$tag')
     + (SELECT COUNT(*) FROM Parish.ImportBatch AS b WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = b.ParishId)) AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E4-99' 'Cleanup: the test diocese, parishes, mission parish, role, rights, imported staff, families, members, uploads, counters and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
