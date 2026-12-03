# End-to-end checks of Parish phase 5 step E (the four register imports: baptism, holy eucharist, confirmation, matrimony) against a running Parish API and the
# development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase5-imports.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script downloads the real templates, fills them by writing inline-string rows into the sheet XML (as a user's Excel would hold them), uploads them as
# multipart files and checks every outcome. It creates a fictional diocese with two parishes, a reader role with Read Only on the four registers, two
# administrators and a reader (e-mails ending @e2e.catholicconnect.local, random passwords generated here), one family with three members in parish one (Zack
# not baptised before the import, Xena baptised on the member profile, Nate not baptised) and one member in parish two, and removes everything it created, the
# imported entries included, in the finally block. No existing row is changed.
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

function Upload-Register([string]$register, [byte[]]$template, [string]$sheet, [object[]]$rows, [string]$token, [string]$fileName)
{
    $file = Set-Rows $template $sheet $rows
    return Invoke-Upload "${register}Import" "Upload${register}File" $fileName $file $token
}

function Get-Rows([string]$register, [string]$token, [string]$query = '?pageSize=50') { return Invoke-Api 'GET' "${register}Import" "Get${register}ImportRows" $null $token $query }

$tag = "e5i$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain"; pastor = "$tag.pastor$domain" }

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
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin',  1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1);
-- The reader role: Read Only on Baptism (9), Holy Eucharist (10), Confirmation (11) and Matrimony (12).
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 9, 2), (@ParishId, @ReaderRoleId, 10, 2), (@ParishId, @ReaderRoleId, 11, 2), (@ParishId, @ReaderRoleId, 12, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (@ParishId,  N'$tag-F1', N'Zed$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', N'12345', 1),
 (@Parish2Id, N'$tag-F2', N'Yod$tag', N'5552220000', N'$tag.f2$domain', N'2 Family Road', N'Otherville', N'12346', 1);
DECLARE @Family1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @Family2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2');
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, HasPortalAccess) VALUES
 (@ParishId,  @Family1, NULL, N'$tag-M3', N'Zack', N'Zed$tag', '1994-07-09', 0, 1, 1, N'5551110003', 1, 0),
 (@ParishId,  @Family1, NULL, N'$tag-M4', N'Xena', N'Zed$tag', '1996-02-03', 1, 1, 1, N'5551110004', 1, 0),
 (@ParishId,  @Family1, NULL, N'$tag-M5', N'Nate', N'Zed$tag', '1995-03-01', 0, 1, 1, N'5551110005', 1, 0),
 (@Parish2Id, @Family2, NULL, N'$tag-M2', N'Yuri', N'Yod$tag', '1991-01-01', 0, 1, 1, N'5552220001', 1, 0);
-- Xena was baptised elsewhere: only the member profile summary holds the date.
INSERT INTO Parish.MemberSacrament (MemberId, BaptismDate) VALUES ((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M4'), '1996-03-10');
SELECT CAST(@ParishId AS varchar(12));
"@
    $parishId = [int](Get-Scalar $setup)

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader'))
    {
        $password = if ($who -eq 'reader') { $passReader } else { $passAdmin }
        $s = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E5E-01' 'Setup: the two administrators and the reader sign in' '200 x3' "$($signIns -join ', ')" (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region Templates and refused uploads
    $anonymous = Invoke-Download 'BaptismImport' 'GetBaptismTemplate' ''
    $bt = Invoke-Download 'BaptismImport' 'GetBaptismTemplate' $tokens.reader
    $et = Invoke-Download 'EucharistImport' 'GetEucharistTemplate' $tokens.admin
    $ct = Invoke-Download 'ConfirmationImport' 'GetConfirmationTemplate' $tokens.admin
    $mt = Invoke-Download 'MatrimonyImport' 'GetMatrimonyTemplate' $tokens.admin
    $bh = @((Get-Headers $bt.Bytes 'Baptism').Keys); $eh = @((Get-Headers $et.Bytes 'Holy Eucharist').Keys); $ch = @((Get-Headers $ct.Bytes 'Confirmation').Keys); $mh = @((Get-Headers $mt.Bytes 'Matrimony').Keys)
    Add-Case 'E5E-02' 'Templates: no token; the reader downloads the baptism template (Read Only may read); the eucharist, confirmation and matrimony templates' '401; 200 xlsx, 21 columns Baptism Id .. Remarks with Baptism Name *; 16 / 17 / 25 columns' "$($anonymous.Status); $($bt.Status) $($bh.Count) columns $($bh[0]) .. $($bh[-1]) $($bh[10]); $($eh.Count) / $($ch.Count) / $($mh.Count)" ($anonymous.Status -eq 401 -and $bt.Status -eq 200 -and $bt.ContentType -like 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet*' -and $bh.Count -eq 21 -and $bh[0] -eq 'Baptism Id' -and $bh[-1] -eq 'Remarks' -and $bh[10] -eq 'Baptism Name *' -and $eh.Count -eq 16 -and $ch.Count -eq 17 -and $mh.Count -eq 25 -and $mh[8] -eq 'Bride Member Id')

    $nothing = Invoke-Api 'GET' 'BaptismImport' 'GetBaptismImport' $null $tokens.admin
    $other = Invoke-Upload 'BaptismImport' 'UploadBaptismFile' 'eucharist.xlsx' $et.Bytes $tokens.admin
    $empty = Invoke-Upload 'BaptismImport' 'UploadBaptismFile' 'baptism.xlsx' $bt.Bytes $tokens.admin
    $readerUpload = Invoke-Upload 'BaptismImport' 'UploadBaptismFile' 'baptism.xlsx' $bt.Bytes $tokens.reader
    Add-Case 'E5E-03' 'Nothing pending; refused uploads: the eucharist template on the baptism import, the empty baptism template, the reader' '200 null; 422 The File Does Not Match The Template. ...; 422 The File Has No Rows To Import.; 403' "$($nothing.Status) $($null -eq $nothing.Data); $($other.Status) $($other.Message); $($empty.Status) $($empty.Message); $($readerUpload.Status)" ($nothing.Status -eq 200 -and $null -eq $nothing.Data -and $other.Status -eq 422 -and $other.Message -eq 'The File Does Not Match The Template. Download The Template And Fill It In.' -and $empty.Status -eq 422 -and $empty.Message -eq 'The File Has No Rows To Import.' -and $readerUpload.Status -eq 403)
    #endregion

    #region Baptism import
    $baptismRows = @(
        @{ 'Member Id' = "$tag-M3"; 'First Name *' = 'Zack'; 'Last Name *' = "Zed$tag"; 'Gender *' = 'Male'; 'Date Of Birth' = '1994-07-09'; 'Father Name *' = 'Adam Zed'; 'Mother Name *' = 'Eve Zed';
           'Baptism Name *' = 'Zachary'; 'Date Of Baptism *' = '1994-08-17'; 'Place Of Baptism *' = "E2E Parish $tag"; 'Minister *' = 'Fr. Test'; 'God Father Name' = 'Tom Sponsor'; 'Book Number' = '1' },
        @{ 'First Name *' = 'Visitor'; 'Last Name *' = "Guest$tag"; 'Gender *' = 'Female'; 'Father Name *' = 'Far Father'; 'Mother Name *' = 'Far Mother'; 'Baptism Name *' = 'Vera';
           'Date Of Baptism *' = '2001-01-01'; 'Place Of Baptism *' = 'Far Chapel'; 'Minister *' = 'Fr. Far'; 'God Mother Name' = 'Ann' },
        @{ 'First Name *' = 'Bad'; 'Last Name *' = "Row$tag"; 'Father Name *' = 'F'; 'Mother Name *' = 'M'; 'Date Of Baptism *' = '01/02/2001'; 'Place Of Baptism *' = 'P'; 'Minister *' = 'F' },
        @{ 'Member Id' = "$tag-M2"; 'First Name *' = 'Yuri'; 'Last Name *' = "Yod$tag"; 'Gender *' = 'Male'; 'Father Name *' = 'F'; 'Mother Name *' = 'M'; 'Baptism Name *' = 'Y';
           'Date Of Baptism *' = '1991-02-01'; 'Place Of Baptism *' = 'P'; 'Minister *' = 'F'; 'God Father Name' = 'G' }
    )
    $u = Upload-Register 'Baptism' $bt.Bytes 'Baptism' $baptismRows $tokens.admin 'baptism-e2e.xlsx'
    $baptismBatch = [int]$u.Data.batchId
    $summary = Invoke-Api 'GET' 'BaptismImport' 'GetBaptismImport' $null $tokens.reader
    $errorsOnly = Get-Rows 'Baptism' $tokens.reader '?hasErrors=true&pageSize=50'
    $row4 = Get-Errors $errorsOnly.Data.items 4
    $row5 = Get-Errors $errorsOnly.Data.items 5
    Add-Case 'E5E-04' 'UploadBaptismFile with 4 rows (2 valid); the reader reads the summary and the rows with an error' '200 Uploaded Successfully., 4 rows, 2 errors, baptism-e2e.xlsx; row 4: gender, baptism name, godparent, date format; row 5: the member of parish two' "$($u.Status) $($u.Message), $($u.Data.totalRows) rows, $($u.Data.errorRows) errors, $($summary.Data.fileName); row 4: $($row4 -join ' | '); row 5: $($row5 -join ' | ')" ($u.Status -eq 200 -and $u.Message -eq 'Uploaded Successfully.' -and $u.Data.totalRows -eq 4 -and $u.Data.errorRows -eq 2 -and $summary.Data.fileName -eq 'baptism-e2e.xlsx' -and $errorsOnly.Data.totalCount -eq 2 -and ($row4 -contains 'Gender Must Be Male Or Female.') -and ($row4 -contains 'Baptism Name Is Required.') -and ($row4 -contains 'God Father Name Or God Mother Name Is Required.') -and ($row4 -contains 'The Date Of The Sacrament Must Be A Date In The Format YYYY-MM-DD.') -and ($row5 -contains 'No Live Member Of The Parish Has This Member Id.'))

    $readerConfirm = Invoke-Api 'POST' 'BaptismImport' 'ConfirmBaptismImport' @{ batchId = $baptismBatch } $tokens.reader
    $confirm = Invoke-Api 'POST' 'BaptismImport' 'ConfirmBaptismImport' @{ batchId = $baptismBatch } $tokens.admin
    $again = Invoke-Api 'POST' 'BaptismImport' 'ConfirmBaptismImport' @{ batchId = $baptismBatch } $tokens.admin
    $saved = Get-Scalar "SELECT CAST(COUNT(1) AS varchar(5)) + '|' + ISNULL(MAX(CASE WHEN m.Code = N'$tag-M3' THEN b.Code + ',' + b.BaptismName + ',' + b.BookNumber END), '-') FROM Parish.Baptism AS b LEFT JOIN Parish.Member AS m ON m.Id = b.MemberId WHERE b.ParishId = $parishId;"
    $pendingAfter = Invoke-Api 'GET' 'BaptismImport' 'GetBaptismImport' $null $tokens.admin
    Add-Case 'E5E-05' 'ConfirmBaptismImport: the reader; the administrator; the same batch again; the saved entries; nothing pending afterwards' '403; 200 Imported Successfully. 2 imported, 2 skipped; 409 This Upload Was Replaced Or Removed. ...; 2|1,Zachary,1; null' "$($readerConfirm.Status); $($confirm.Status) $($confirm.Message) $($confirm.Data.imported) imported, $($confirm.Data.skipped) skipped; $($again.Status) $($again.Message); $saved; $($null -eq $pendingAfter.Data)" ($readerConfirm.Status -eq 403 -and $confirm.Status -eq 200 -and $confirm.Message -eq 'Imported Successfully.' -and $confirm.Data.imported -eq 2 -and $confirm.Data.skipped -eq 2 -and $again.Status -eq 409 -and $again.Message -eq 'This Upload Was Replaced Or Removed. Review The Latest Upload.' -and $saved -eq '2|1,Zachary,1' -and $null -eq $pendingAfter.Data)
    #endregion

    #region Eucharist and confirmation imports
    $eucharistRows = @(
        @{ 'Member Id' = "$tag-M3"; 'First Name *' = 'Zack'; 'Last Name *' = "Zed$tag"; 'Date Of Holy Eucharist *' = '2003-05-04'; 'Date Of Reconciliation' = '2003-04-12'; 'Place Of Holy Eucharist *' = 'P'; 'Minister *' = 'F' },
        @{ 'Member Id' = "$tag-M5"; 'First Name *' = 'Nate'; 'Last Name *' = "Zed$tag"; 'Date Of Holy Eucharist *' = '2004-05-04'; 'Place Of Holy Eucharist *' = 'P'; 'Minister *' = 'F' },
        @{ 'Member Id' = "$tag-M4"; 'First Name *' = 'Xena'; 'Last Name *' = "Zed$tag"; 'Date Of Holy Eucharist *' = '2005-05-04'; 'Date Of Reconciliation' = '2005-06-01'; 'Place Of Holy Eucharist *' = 'P'; 'Minister *' = 'F' }
    )
    $ue = Upload-Register 'Eucharist' $et.Bytes 'Holy Eucharist' $eucharistRows $tokens.admin 'eucharist.xlsx'
    $er = Get-Rows 'Eucharist' $tokens.admin
    $nate = Get-Errors $er.Data.items 3
    $xena = Get-Errors $er.Data.items 4
    $ce = Invoke-Api 'POST' 'EucharistImport' 'ConfirmEucharistImport' @{ batchId = [int]$ue.Data.batchId } $tokens.admin
    $es = Get-Scalar "SELECT CAST(COUNT(1) AS varchar(5)) + '|' + ISNULL(CONVERT(varchar(10), MAX(ReconciliationDate), 23), '-') FROM Parish.Eucharist WHERE ParishId = $parishId;"
    Add-Case 'E5E-06' 'Eucharist import: Zack (baptised by the import), Nate (no baptism), Xena (the reconciliation after the eucharist); confirm' '3 rows 2 errors; This Member Has No Baptism Entry Or Baptism Date.; Date Of Reconciliation Must Be ...; 200 1 imported; 1|2003-04-12' "$($ue.Data.totalRows) rows $($ue.Data.errorRows) errors; $($nate -join ' | '); $($xena -join ' | '); $($ce.Status) $($ce.Data.imported) imported; $es" ($ue.Status -eq 200 -and $ue.Data.totalRows -eq 3 -and $ue.Data.errorRows -eq 2 -and ($nate -contains 'This Member Has No Baptism Entry Or Baptism Date.') -and ($xena -contains 'Date Of Reconciliation Must Be A Date In The Format YYYY-MM-DD, Not After The Date Of Holy Eucharist.') -and $ce.Status -eq 200 -and $ce.Data.imported -eq 1 -and $es -eq '1|2003-04-12')

    Invoke-Sql "INSERT INTO Parish.ParishSetting (ParishId, IsAutomaticCode) VALUES ($parishId, 0);" | Out-Null
    $confirmationRows = @(
        @{ 'Member Id' = "$tag-M3"; 'First Name *' = 'Zack'; 'Last Name *' = "Zed$tag"; 'Date Of Confirmation *' = '2010-05-10'; 'Place Of Confirmation *' = 'P'; 'Minister *' = 'Bishop' },
        @{ 'Confirmation Id' = "IMP-$tag".Substring(0, 12); 'Member Id' = "$tag-M4"; 'First Name *' = 'Xena'; 'Last Name *' = "Zed$tag"; 'Confirmation Name' = 'Teresa'; 'Date Of Confirmation *' = '2011-05-10';
           'Sponsor Name' = 'Ann'; 'Place Of Confirmation *' = 'P'; 'Minister *' = 'Bishop' }
    )
    $uc = Upload-Register 'Confirmation' $ct.Bytes 'Confirmation' $confirmationRows $tokens.admin 'confirmation.xlsx'
    $cr = Get-Rows 'Confirmation' $tokens.admin
    $noCode = Get-Errors $cr.Data.items 2
    $cc = Invoke-Api 'POST' 'ConfirmationImport' 'ConfirmConfirmationImport' @{ batchId = [int]$uc.Data.batchId } $tokens.admin
    Invoke-Sql "UPDATE Parish.ParishSetting SET IsAutomaticCode = 1 WHERE ParishId = $parishId;" | Out-Null
    $cs = Get-Scalar "SELECT ISNULL(MAX(Code + ',' + ConfirmationName + ',' + SponsorName), '-') FROM Parish.Confirmation WHERE ParishId = $parishId;"
    Add-Case 'E5E-07' 'Confirmation import with typed codes: Zack without a code; Xena with a typed code; confirm' '1 error: Confirmation Id Is Required.; 200 1 imported; the typed code, Teresa, Ann' "$($uc.Data.errorRows) error: $($noCode -join ' | '); $($cc.Status) $($cc.Data.imported) imported; $cs" ($uc.Status -eq 200 -and $uc.Data.errorRows -eq 1 -and ($noCode -contains 'Confirmation Id Is Required.') -and $cc.Status -eq 200 -and $cc.Data.imported -eq 1 -and $cs -eq ("IMP-$tag".Substring(0, 12) + ',Teresa,Ann'))
    #endregion

    #region Matrimony import and discard
    $matrimonyRows = @(
        @{ 'Groom Member Id' = "$tag-M3"; 'Groom First Name *' = 'Zack'; 'Groom Last Name *' = "Zed$tag"; 'Bride Member Id' = "$tag-M4"; 'Bride First Name *' = 'Xena'; 'Bride Last Name *' = "Zed$tag";
           'Date Of Marriage *' = '2020-06-14'; 'Witness 1 *' = 'W One'; 'Witness 2 *' = 'W Two'; 'Place Of Marriage *' = 'P'; 'Minister *' = 'F' },
        @{ 'Groom Member Id' = "$tag-M3"; 'Groom First Name *' = 'Zack'; 'Groom Last Name *' = "Zed$tag"; 'Bride Member Id' = "$tag-M3"; 'Bride First Name *' = 'Zack'; 'Bride Last Name *' = "Zed$tag";
           'Date Of Marriage *' = '2021-06-14'; 'Witness 1 *' = 'W'; 'Witness 2 *' = 'W'; 'Place Of Marriage *' = 'P'; 'Minister *' = 'F' },
        @{ 'Groom First Name *' = 'Visitor'; 'Groom Last Name *' = "Groom$tag"; 'Bride First Name *' = 'Visitor'; 'Bride Last Name *' = "Bride$tag"; 'Date Of Marriage *' = '2022-06-14';
           'Witness 1 *' = 'W'; 'Place Of Marriage *' = 'P'; 'Minister *' = 'F' }
    )
    $um = Upload-Register 'Matrimony' $mt.Bytes 'Matrimony' $matrimonyRows $tokens.admin 'matrimony.xlsx'
    $mr = Get-Rows 'Matrimony' $tokens.admin
    $same = Get-Errors $mr.Data.items 3
    $witness = Get-Errors $mr.Data.items 4
    $d1 = Invoke-Api 'DELETE' 'MatrimonyImport' 'DiscardMatrimonyImport' $null $tokens.admin
    $d2 = Invoke-Api 'DELETE' 'MatrimonyImport' 'DiscardMatrimonyImport' $null $tokens.admin
    $um2 = Upload-Register 'Matrimony' $mt.Bytes 'Matrimony' $matrimonyRows $tokens.admin 'matrimony.xlsx'
    $cm = Invoke-Api 'POST' 'MatrimonyImport' 'ConfirmMatrimonyImport' @{ batchId = [int]$um2.Data.batchId } $tokens.admin
    $ms = Get-Scalar "SELECT ISNULL(MAX(g.Code + ',' + b.Code + ',' + x.Code), '-') FROM Parish.Matrimony AS x INNER JOIN Parish.Member AS g ON g.Id = x.GroomMemberId INNER JOIN Parish.Member AS b ON b.Id = x.BrideMemberId WHERE x.ParishId = $parishId;"
    Add-Case 'E5E-08' 'Matrimony import: Zack and Xena; Zack twice; a missing witness; discard, discard again; upload again and confirm' "2 errors: The Groom And The Bride Cannot Be The Same Member.; Witness 1 And Witness 2 Are Required.; 200 Deleted successfully.; 404; 200 1 imported; $tag-M3,$tag-M4,1" "$($um.Data.errorRows) errors: $($same -join ' | '); $($witness -join ' | '); $($d1.Status) $($d1.Message); $($d2.Status); $($cm.Status) $($cm.Data.imported) imported; $ms" ($um.Status -eq 200 -and $um.Data.errorRows -eq 2 -and ($same -contains 'The Groom And The Bride Cannot Be The Same Member.') -and ($witness -contains 'Witness 1 And Witness 2 Are Required.') -and $d1.Status -eq 200 -and $d1.Message -eq 'Deleted successfully.' -and $d2.Status -eq 404 -and $cm.Status -eq 200 -and $cm.Data.imported -eq 1 -and $ms -eq "$tag-M3,$tag-M4,1")
    #endregion

    #region Scope
    $up = Upload-Register 'Baptism' $bt.Bytes 'Baptism' @($baptismRows[1]) $tokens.admin 'pending.xlsx'
    $s1 = Invoke-Api 'GET' 'BaptismImport' 'GetBaptismImport' $null $tokens.admin2
    $s2 = Invoke-Api 'GET' 'BaptismImport' 'GetBaptismImportRows' $null $tokens.admin2 '?pageSize=50'
    $s3 = Invoke-Api 'POST' 'BaptismImport' 'ConfirmBaptismImport' @{ batchId = [int]$up.Data.batchId } $tokens.admin2
    $s4 = Invoke-Api 'DELETE' 'BaptismImport' 'DiscardBaptismImport' $null $tokens.admin2
    $still = Invoke-Api 'GET' 'BaptismImport' 'GetBaptismImport' $null $tokens.admin
    $s5 = Invoke-Api 'DELETE' 'BaptismImport' 'DiscardBaptismImport' $null $tokens.admin
    Add-Case 'E5E-09' 'Scope: parish two neither sees, confirms nor discards the pending baptism upload of parish one; parish one discards it' 'null, 0 rows, 409, 404; still pending; 200' "$($null -eq $s1.Data), $($s2.Data.totalCount) rows, $($s3.Status), $($s4.Status); $($still.Data.batchId -eq $up.Data.batchId); $($s5.Status)" ($null -eq $s1.Data -and $s2.Data.totalCount -eq 0 -and $s3.Status -eq 409 -and $s4.Status -eq 404 -and $still.Data.batchId -eq $up.Data.batchId -and $s5.Status -eq 200)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE ib FROM Parish.ImportBatch AS ib INNER JOIN dbo.Parish AS p ON p.Id = ib.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Matrimony AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Confirmation AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Eucharist AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Baptism AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE c FROM Parish.CodeCounter AS c INNER JOIN dbo.Parish AS p ON p.Id = c.ParishId WHERE p.DioceseId = @DioceseId;
DELETE s FROM Parish.ParishSetting AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ms FROM Parish.MemberSacrament AS ms INNER JOIN Parish.Member AS m ON m.Id = ms.MemberId INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Baptism WHERE LastName LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Eucharist WHERE LastName LIKE N'%$tag')
     + (SELECT COUNT(*) FROM Parish.Confirmation WHERE LastName LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Matrimony WHERE GroomLastName LIKE N'%$tag')
     + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E5E-99' 'Cleanup: the test diocese, parishes, setting, counters, role, rights, families, members, uploads, registers and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
