# Database test of script 615 (more than one pastor per parish, one parish priest): Parish.usp_ParishProfile_Manage (ActionIds 1, 2, 3, 5 and the new @PastorIds),
# Parish.usp_Parish360_Get (result set 4) and Parish.usp_Report_Directory (ActionId 1, directory type 5 clergy).
# ActionId 1, ActionId 3, the 360 View and the directory answer several result sets of different shapes, which INSERT ... EXEC cannot capture, so this test reads
# them through SqlClient. Nothing stays in the database:
#   - every case runs inside a transaction that is rolled back; after every call the test checks that this transaction is still open and stops at once when it is
#     not, so no later statement can run outside it (the procedure answers a refusal before its own transaction and only commits a nested one on success);
#   - the refusal cases run each in their own short transaction;
#   - a checksum of every table the test can write (dbo.Parish, dbo.ParishClergy, dbo.UserDetails, dbo.PriestHistory) is taken before and compared after.
#   The test pastors are dbo.UserDetails rows inserted inside the transactions (the development data has no free pastor); their identity values are used up
#   (an identity is not rolled back), nothing else remains.
# Uses: the first live diocese with two live main parishes; a parish role that may read feature 101 Our Pastors (for the 360 View).
# Run: $env:ConnectionStrings__ConnString = '<connection string of the database>'; powershell -File db-test-615-parish-pastors.ps1      (prints each case and the summary; exit 1 on a failure)
$ErrorActionPreference = 'Stop'
$connectionString = $env:ConnectionStrings__ConnString
if (-not $connectionString) { throw 'Set $env:ConnectionStrings__ConnString first.' }

$connection = New-Object System.Data.SqlClient.SqlConnection $connectionString
$connection.Open()
$script:transaction = $null
$results = New-Object System.Collections.Generic.List[object]

function Invoke-Sql([string]$sql) {
    $command = $connection.CreateCommand(); $command.Transaction = $script:transaction; $command.CommandText = $sql
    return $command.ExecuteScalar()
}

function Invoke-Set([string]$sql) {
    $command = $connection.CreateCommand(); $command.Transaction = $script:transaction; $command.CommandText = $sql
    $set = New-Object System.Data.DataSet
    [void](New-Object System.Data.SqlClient.SqlDataAdapter $command).Fill($set)
    return $set
}

function Assert-TransactionOpen([string]$after) {
    $open = Invoke-Sql 'SELECT @@TRANCOUNT'
    if ($open -ne 1) { throw "The test transaction was ended by '$after': stopped so that nothing runs outside it." }
}

function Invoke-Call([string]$name, [string]$sql) {
    $set = Invoke-Set $sql
    Assert-TransactionOpen $name
    return $set
}

function Add-Case([string]$name, $expected, $actual) {
    $results.Add([pscustomobject]@{ Case = $name; Expected = "$expected"; Actual = "$actual"; Pass = ("$expected" -eq "$actual") })
}

# The update of the parish with its own stored values and the given clergy. $pastorIds $null leaves @PastorIds out (a caller written before script 615).
function Get-UpdateSql([int]$priest, $pastorIds, [string]$associates, [string]$assistants) {
    $priestValue = if ($priest -gt 0) { "$priest" } else { 'NULL' }
    $pastorsArgument = if ($null -ne $pastorIds) { ", @PastorIds = N'$pastorIds'" } else { '' }
    return @"
DECLARE @Name nvarchar(250), @Patron nvarchar(250), @VicariateId int, @StartedOn date, @EstablishedOn date, @AddressLine1 nvarchar(255), @AddressLine2 nvarchar(255),
        @City nvarchar(100), @StateId int, @ZipCode nvarchar(10), @CountryId int, @Mobile nvarchar(20), @Landline nvarchar(20), @Email nvarchar(255), @Website nvarchar(255),
        @Landmark nvarchar(255), @History nvarchar(max), @Notes nvarchar(max);
SELECT @Name = Name, @Patron = Patron, @VicariateId = VicariateId, @StartedOn = StartedOn, @EstablishedOn = EstablishedOn, @AddressLine1 = AddressLine1,
       @AddressLine2 = AddressLine2, @City = City, @StateId = StateId, @ZipCode = ZipCode, @CountryId = CountryId, @Mobile = Mobile, @Landline = Landline,
       @Email = Email, @Website = Website, @Landmark = Landmark, @History = History, @Notes = Notes
FROM dbo.Parish WHERE Id = $script:parish;
EXEC Parish.usp_ParishProfile_Manage @ActionId = 2, @ParishId = $script:parish, @Name = @Name, @Patron = @Patron, @VicariateId = @VicariateId, @PastorId = $priestValue,
     @AssociatePastorIds = N'$associates', @AssistantPastorIds = N'$assistants', @StartedOn = @StartedOn, @EstablishedOn = @EstablishedOn, @AddressLine1 = @AddressLine1,
     @AddressLine2 = @AddressLine2, @City = @City, @StateId = @StateId, @ZipCode = @ZipCode, @CountryId = @CountryId, @Mobile = @Mobile, @Landline = @Landline,
     @Email = @Email, @Website = @Website, @Landmark = @Landmark, @History = @History, @Notes = @Notes, @UpdatedBy = $script:a$pastorsArgument;
"@
}

# The test people of one transaction: A, B, C pastors (role 6), E an associate pastor (role 11), X a pastor serving the other parish as a role-6 clergy row.
function New-People {
    $insert = "INSERT dbo.UserDetails (FirstName, LastName, PrimaryRoleId, DioceseId, PasswordEncrypted, IsActive) OUTPUT inserted.Id VALUES (N'ZZTest615', N'{0}', {1}, $script:diocese, 0x00, 1)"
    $script:a = Invoke-Sql ($insert -f 'Alpha', 6)
    $script:b = Invoke-Sql ($insert -f 'Bravo', 6)
    $script:c = Invoke-Sql ($insert -f 'Charlie', 6)
    $script:e = Invoke-Sql ($insert -f 'Echo', 11)
    $script:x = Invoke-Sql ($insert -f 'Xray', 6)
    [void](Invoke-Sql "INSERT dbo.ParishClergy (ParishId, UserId, RoleId, CreatedBy) VALUES ($script:otherParish, $script:x, 6, $script:a)")
}

function Test-Refusal([string]$name, $expected, [scriptblock]$buildSql) {
    $script:transaction = $connection.BeginTransaction()
    try {
        New-People
        $set = Invoke-Call $name (& $buildSql)
        Add-Case $name $expected $set.Tables[0].Rows[0].Result
        Add-Case "$name - nothing was written" 0 (Invoke-Sql "SELECT COUNT(1) FROM dbo.ParishClergy WHERE ParishId = $script:parish AND UserId IN ($script:a, $script:b, $script:c, $script:e, $script:x)")
    }
    finally {
        if ((Invoke-Sql 'SELECT @@TRANCOUNT') -gt 0) { Invoke-Sql 'ROLLBACK' | Out-Null }
        $script:transaction = $null
    }
}

$script:diocese = Invoke-Sql 'SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND (SELECT COUNT(1) FROM dbo.Parish AS p WHERE p.DioceseId = d.Id AND p.IsDeleted = 0 AND p.MainParishId IS NULL) >= 2 ORDER BY d.Id'
$script:parish = Invoke-Sql "SELECT TOP (1) Id FROM dbo.Parish WHERE DioceseId = $script:diocese AND IsDeleted = 0 AND MainParishId IS NULL ORDER BY Id"
$script:otherParish = Invoke-Sql "SELECT TOP (1) Id FROM dbo.Parish WHERE DioceseId = $script:diocese AND IsDeleted = 0 AND MainParishId IS NULL AND Id <> $script:parish ORDER BY Id"
$clergyRole = Invoke-Sql "SELECT TOP (1) RoleId FROM Parish.ModuleRight WHERE FeatureId = 101 AND AccessRight IN (1, 2) AND RoleId <> 10 AND (ParishId = $script:parish OR ParishId IS NULL) ORDER BY CASE WHEN ParishId IS NULL THEN 1 ELSE 0 END, RoleId"
$snapshotSql = @"
SELECT CONCAT((SELECT CHECKSUM_AGG(CHECKSUM(Id, Name, PastorId, VicariateId, UpdatedBy, UpdatedAt, LogoFileName, Email)) FROM dbo.Parish), '|',
              (SELECT COUNT(1) FROM dbo.ParishClergy), '|', (SELECT CHECKSUM_AGG(CHECKSUM(ParishId, UserId, RoleId, CreatedBy, CreatedAt)) FROM dbo.ParishClergy), '|',
              (SELECT COUNT(1) FROM dbo.UserDetails), '|', (SELECT CHECKSUM_AGG(CHECKSUM(Id, ParishId, PrimaryRoleId, UpdatedBy, UpdatedAt)) FROM dbo.UserDetails), '|',
              (SELECT COUNT(1) FROM dbo.PriestHistory), '|', (SELECT CHECKSUM_AGG(CHECKSUM(Id, UserId, ParishId, RoleId, DateFrom, DateTo, IsParishPriest)) FROM dbo.PriestHistory))
"@
$snapshot = Invoke-Sql $snapshotSql

# ===== Main transaction: the saves and the readers =====
$script:transaction = $connection.BeginTransaction()
try {
    New-People
    $a = $script:a; $b = $script:b; $c = $script:c; $e = $script:e; $x = $script:x

    $save = Invoke-Call 'M1' (Get-UpdateSql $a "[$b,$c]" "[$e]" '[]')
    Add-Case 'M1 save with parish priest A, pastors B and C, associate E: result 1' 1 $save.Tables[0].Rows[0].Result
    Add-Case 'M2 the parish priest is A' $a (Invoke-Sql "SELECT PastorId FROM dbo.Parish WHERE Id = $script:parish")
    Add-Case 'M3 the clergy rows are B 6, C 6, E 11' "$b-6,$c-6,$e-11" (Invoke-Sql "SELECT STRING_AGG(CONCAT(UserId, '-', RoleId), ',') WITHIN GROUP (ORDER BY UserId) FROM dbo.ParishClergy WHERE ParishId = $script:parish")

    $pastors = Invoke-Call 'M4' "EXEC Parish.usp_ParishProfile_Manage @ActionId = 5, @ParishId = $script:parish"
    $rows = $pastors.Tables[0].Rows
    Add-Case 'M4 Our Pastors (5): the parish priest first, labelled Parish Priest' "$a|Parish Priest|True" ('{0}|{1}|{2}' -f $rows[0].UserId, $rows[0].RoleName, $rows[0].IsParishPriest)
    Add-Case 'M5 Our Pastors (5): B and C are Pastor, not the parish priest' 'Pastor|False|Pastor|False' ('{0}|{1}|{2}|{3}' -f $pastors.Tables[0].Select("UserId = $b")[0].RoleName, $pastors.Tables[0].Select("UserId = $b")[0].IsParishPriest, $pastors.Tables[0].Select("UserId = $c")[0].RoleName, $pastors.Tables[0].Select("UserId = $c")[0].IsParishPriest)
    Add-Case 'M6 Our Pastors (5): E is Associate Pastor' 'Associate Pastor' $pastors.Tables[0].Select("UserId = $e")[0].RoleName

    $detail = Invoke-Call 'M7' "EXEC Parish.usp_ParishProfile_Manage @ActionId = 1, @ParishId = $script:parish"
    Add-Case 'M7 get (1): three result sets' 3 $detail.Tables.Count
    Add-Case 'M8 get (1): the clergy set has the parish priest and the two pastors' "Parish Priest|Pastor|Pastor" ('{0}|{1}|{2}' -f $detail.Tables[1].Select("UserId = $a")[0].RoleName, $detail.Tables[1].Select("UserId = $b")[0].RoleName, $detail.Tables[1].Select("UserId = $c")[0].RoleName)

    $options = Invoke-Call 'M9' "EXEC Parish.usp_ParishProfile_Manage @ActionId = 3, @ParishId = $script:parish"
    Add-Case 'M9 options (3): the pastor candidates hold A, B and C (this parish)' 3 @($options.Tables[1].Select("Id IN ($a, $b, $c)")).Count
    Add-Case 'M10 options (3): X (a pastor of another parish) and E (no Pastor role) are not pastor candidates' 0 @($options.Tables[1].Select("Id IN ($x, $e)")).Count

    if ($clergyRole) {
        $view = Invoke-Call 'M11' "EXEC Parish.usp_Parish360_Get @ParishId = $script:parish, @UserId = $a, @RoleId = $clergyRole"
        Add-Case 'M11 360 View: the clergy set shows A as Parish Priest and B as Pastor' 'Parish Priest|True|Pastor|False' ('{0}|{1}|{2}|{3}' -f $view.Tables[3].Select("UserId = $a")[0].RoleName, $view.Tables[3].Select("UserId = $a")[0].IsParishPriest, $view.Tables[3].Select("UserId = $b")[0].RoleName, $view.Tables[3].Select("UserId = $b")[0].IsParishPriest)
        Add-Case 'M12 360 View: the parish priest is the first clergy row' $a $view.Tables[3].Rows[0].UserId
    }
    else { Add-Case 'M11 360 View: a role that may read feature 101 exists' 'a role' 'none' }

    $directory = Invoke-Call 'M13' "EXEC Parish.usp_Report_Directory @ActionId = 1, @ParishId = $script:parish, @DirectoryType = 5, @PageNumber = 1, @PageSize = 100, @SortBy = N'position'"
    Add-Case 'M13 clergy directory: A is Parish Priest and first, B is Pastor' "$a|Parish Priest|Pastor" ('{0}|{1}|{2}' -f $directory.Tables[0].Rows[0].Id, $directory.Tables[0].Select("Id = $a")[0].Position, $directory.Tables[0].Select("Id = $b")[0].Position)
    $directory = Invoke-Call 'M14' "EXEC Parish.usp_Report_Directory @ActionId = 1, @ParishId = $script:parish, @DirectoryType = 5, @PageNumber = 1, @PageSize = 100, @Search = N'Parish Priest'"
    Add-Case 'M14 clergy directory: the search Parish Priest finds the one parish priest' "1|$a" ('{0}|{1}' -f $directory.Tables[1].Rows[0].TotalCount, $directory.Tables[0].Rows[0].Id)

    # A caller written before script 615 (no @PastorIds): the role-6 rows stay, the associate and assistant rows are replaced.
    $save = Invoke-Call 'M15' (Get-UpdateSql $a $null '[]' '[]')
    Add-Case 'M15 old caller, same parish priest, no associate: result 1' 1 $save.Tables[0].Rows[0].Result
    Add-Case 'M16 old caller: the pastors B and C are kept, E is removed' "$b-6,$c-6" (Invoke-Sql "SELECT STRING_AGG(CONCAT(UserId, '-', RoleId), ',') WITHIN GROUP (ORDER BY UserId) FROM dbo.ParishClergy WHERE ParishId = $script:parish")
    $save = Invoke-Call 'M17' (Get-UpdateSql $b $null '[]' '[]')
    Add-Case 'M17 old caller makes pastor B the parish priest: result 1' 1 $save.Tables[0].Rows[0].Result
    Add-Case 'M18 B is the parish priest, his pastor row is gone, C stays' "$b|$c-6" ('{0}|{1}' -f (Invoke-Sql "SELECT PastorId FROM dbo.Parish WHERE Id = $script:parish"), (Invoke-Sql "SELECT STRING_AGG(CONCAT(UserId, '-', RoleId), ',') FROM dbo.ParishClergy WHERE ParishId = $script:parish"))

    # The parish priest moved out: the parish is left without one, nobody is promoted.
    $save = Invoke-Call 'M19' (Get-UpdateSql 0 "[$c]" '[]' '[]')
    Add-Case 'M19 no parish priest, pastor C: result 1, PastorId empty, C still a pastor' "1||$c-6" ('{0}|{1}|{2}' -f $save.Tables[0].Rows[0].Result, (Invoke-Sql "SELECT PastorId FROM dbo.Parish WHERE Id = $script:parish"), (Invoke-Sql "SELECT STRING_AGG(CONCAT(UserId, '-', RoleId), ',') FROM dbo.ParishClergy WHERE ParishId = $script:parish"))
    $save = Invoke-Call 'M20' (Get-UpdateSql $a '[]' '[]' '[]')
    Add-Case 'M20 an empty Pastors list removes every pastor row' "1|0" ('{0}|{1}' -f $save.Tables[0].Rows[0].Result, (Invoke-Sql "SELECT COUNT(1) FROM dbo.ParishClergy WHERE ParishId = $script:parish"))
    Add-Case 'M21 the profile save writes no priest history' 0 (Invoke-Sql "SELECT COUNT(1) FROM dbo.PriestHistory WHERE UserId IN ($a, $b, $c, $e, $x)")
}
finally {
    if ((Invoke-Sql 'SELECT @@TRANCOUNT') -gt 0) { Invoke-Sql 'ROLLBACK' | Out-Null }
    $script:transaction = $null
}

# ===== Refusals: each in its own transaction =====
Test-Refusal 'R1 a person in two lists (Pastors and Associate Pastors): -3' -3 { Get-UpdateSql $script:a "[$script:b]" "[$script:b]" '[]' }
Test-Refusal 'R2 the parish priest also in the Pastors list: -4' -4 { Get-UpdateSql $script:a "[$script:a]" '[]' '[]' }
Test-Refusal 'R3 the parish priest also in the Associate Pastors list: -4' -4 { Get-UpdateSql $script:a '[]' "[$script:a]" '[]' }
Test-Refusal 'R4 a pastor serving another parish in the Pastors list: -2' -2 { Get-UpdateSql $script:a "[$script:x]" '[]' '[]' }
Test-Refusal 'R5 a person without the Pastor role in the Pastors list: -2' -2 { Get-UpdateSql $script:a "[$script:e]" '[]' '[]' }
Test-Refusal 'R6 a pastor serving another parish as parish priest: -2' -2 { Get-UpdateSql $script:x '[]' '[]' '[]' }

Add-Case 'Z1 no test person is left' 0 (Invoke-Sql "SELECT COUNT(1) FROM dbo.UserDetails WHERE FirstName = N'ZZTest615'")
Add-Case 'Z2 the tables the test touched are exactly as before the test' $snapshot (Invoke-Sql $snapshotSql)
$connection.Close()

$results | Format-Table -AutoSize -Wrap
$results | Where-Object { -not $_.Pass } | Format-List Case, Expected, Actual
$failed = @($results | Where-Object { -not $_.Pass }).Count
"{0} cases, {1} passed, {2} failed (parish {3}, other parish {4}, diocese {5}; everything rolled back)" -f $results.Count, ($results.Count - $failed), $failed, $script:parish, $script:otherParish, $script:diocese
if ($failed -gt 0) { exit 1 }
