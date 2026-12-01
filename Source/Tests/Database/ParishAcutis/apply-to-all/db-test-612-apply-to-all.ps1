# Database test of script 612 (ParishAcutis.usp_UserRight_Manage version 5, @ApplyToAll): the rights of a role for ALL dioceses or ALL parishes.
# ActionId 2 answers two result sets of different shapes, which INSERT ... EXEC cannot capture, so this test reads them through SqlClient.
# Nothing stays in the database:
#   - the reads and the successful saves run in ONE transaction that is rolled back at the end; after every call the test checks that this transaction is still open
#     and stops at once when it is not, so no later statement can run outside it;
#   - a refused save (ROLLBACK inside the procedure) and the THROW of an Acutis ApplyToAll roll back the caller's transaction too (SET XACT_ABORT ON), so each refusal
#     case runs in its own short transaction (its temporary role included), which the procedure itself rolls back; the test checks that it did.
# Uses: the global role 7 (Staff, RoleType 0), the routed Diocese feature 5 (Announcements) and Parish feature 18 (Connect Cards), the Admin role 1 and Parish feature 16
# (User Rights), the first live diocese and main parish; a diocese-only and a parish-only role are created inside the transactions.
# Run: $env:ConnectionStrings__ConnString = '<connection string of the database>'; powershell -File db-test-612-apply-to-all.ps1      (prints each case and the summary; exit 1 on a failure)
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

function Invoke-UserRight([hashtable]$values, [hashtable]$rights) {
    $command = $connection.CreateCommand(); $command.Transaction = $script:transaction
    $command.CommandText = 'ParishAcutis.usp_UserRight_Manage'; $command.CommandType = [System.Data.CommandType]::StoredProcedure
    foreach ($key in $values.Keys) { [void]$command.Parameters.AddWithValue("@$key", $values[$key]) }
    $table = New-Object System.Data.DataTable
    [void]$table.Columns.Add('FeatureId', [int]); [void]$table.Columns.Add('AccessRight', [byte])
    if ($rights) { foreach ($feature in $rights.Keys) { [void]$table.Rows.Add([int]$feature, [byte]$rights[$feature]) } }
    $tvp = $command.Parameters.AddWithValue('@Rights', $table); $tvp.SqlDbType = [System.Data.SqlDbType]::Structured; $tvp.TypeName = 'ParishAcutis.UserRightType'
    $set = New-Object System.Data.DataSet
    [void](New-Object System.Data.SqlClient.SqlDataAdapter $command).Fill($set)
    return $set
}

function Assert-TransactionOpen([string]$after) {
    $open = Invoke-Sql 'SELECT @@TRANCOUNT'
    if ($open -ne 1) { throw "The test transaction was ended by '$after': stopped so that nothing runs outside it." }
}

function Invoke-MainCall([string]$name, [hashtable]$values, [hashtable]$rights) {
    $set = Invoke-UserRight $values $rights
    Assert-TransactionOpen $name
    return $set
}

function Add-Case([string]$name, $expected, $actual) {
    $results.Add([pscustomobject]@{ Case = $name; Expected = "$expected"; Actual = "$actual"; Pass = ("$expected" -eq "$actual") })
}

function Get-Access($set, [int]$featureId) {
    $row = $set.Tables[1].Select("FeatureId = $featureId")[0]
    if ($row.AccessRight -is [System.DBNull]) { return 'NULL' } else { return $row.AccessRight }
}

function Test-Refusal([string]$name, $expected, [string]$roleSql, [hashtable]$values, [hashtable]$rights) {
    # One short transaction per refusal: the procedure rolls it back (the temporary role with it); a refusal that left it open is rolled back here.
    $script:transaction = $connection.BeginTransaction()
    try {
        if ($roleSql) { $values.RoleId = Invoke-Sql $roleSql }
        # The refusal row is read first: SQL Server then reports error 266 (the procedure's ROLLBACK ended the caller's transaction), which is expected here.
        $command = $connection.CreateCommand(); $command.Transaction = $script:transaction
        $command.CommandText = 'ParishAcutis.usp_UserRight_Manage'; $command.CommandType = [System.Data.CommandType]::StoredProcedure
        foreach ($key in $values.Keys) { [void]$command.Parameters.AddWithValue("@$key", $values[$key]) }
        $table = New-Object System.Data.DataTable
        [void]$table.Columns.Add('FeatureId', [int]); [void]$table.Columns.Add('AccessRight', [byte])
        if ($rights) { foreach ($feature in $rights.Keys) { [void]$table.Rows.Add([int]$feature, [byte]$rights[$feature]) } }
        $tvp = $command.Parameters.AddWithValue('@Rights', $table); $tvp.SqlDbType = [System.Data.SqlDbType]::Structured; $tvp.TypeName = 'ParishAcutis.UserRightType'
        $actual = 'no answer'
        try {
            $reader = $command.ExecuteReader()
            try { if ($reader.Read()) { $actual = $reader['Result'] }; while ($reader.NextResult()) { } } finally { $reader.Close() }
        }
        catch {
            $number = if ($_.Exception.InnerException) { $_.Exception.InnerException.Number } else { $_.Exception.Number }
            if ($number -ne 266 -or $actual -eq 'no answer') { $actual = $number }
        }
        Add-Case $name $expected $actual
        Add-Case "$name - the procedure rolled its transaction back" 0 (Invoke-Sql 'SELECT @@TRANCOUNT')
    }
    finally {
        if ((Invoke-Sql 'SELECT @@TRANCOUNT') -gt 0) { Invoke-Sql 'ROLLBACK' | Out-Null }
        $script:transaction = $null
    }
}

$diocese = Invoke-Sql 'SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id'
$parish = Invoke-Sql 'SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 AND MainParishId IS NULL ORDER BY Id'
$user = Invoke-Sql 'SELECT TOP (1) Id FROM ParishAcutis.UserDetails WHERE IsDeleted = 0 ORDER BY Id'
$liveDioceses = Invoke-Sql 'SELECT COUNT(1) FROM dbo.Diocese WHERE IsDeleted = 0'
$dioceseFeatures = Invoke-Sql 'SELECT COUNT(1) FROM Diocese.ModuleFeature WHERE IsActive = 1'
$parishFeatures = Invoke-Sql 'SELECT COUNT(1) FROM Parish.ModuleFeature WHERE IsActive = 1'
$dioceseRoleSql = "INSERT dbo.Role (Name, RoleType, DioceseId) OUTPUT inserted.Id VALUES (N'ZZ Diocese Only', 1, $diocese)"
$parishRoleSql = "INSERT dbo.Role (Name, RoleType, ParishId) OUTPUT inserted.Id VALUES (N'ZZ Parish Only', 2, $parish)"
$write = @{ UpdatedBy = $user; CreatedBy = $user }
# Every row the test writes (role 7: Diocese feature 5 in every diocese and in the template, Parish feature 18 default and parish rows), values and audit columns.
$snapshotSql = "SELECT CONCAT((SELECT COUNT(1) FROM Diocese.ModuleRight WHERE RoleId = 7 AND FeatureId = 5), '|', (SELECT CHECKSUM_AGG(CHECKSUM(Id, DioceseId, AccessRight, UpdatedBy, UpdatedAt)) FROM Diocese.ModuleRight WHERE RoleId = 7 AND FeatureId = 5), '|', (SELECT CHECKSUM_AGG(CHECKSUM(RoleId, FeatureId, AccessRight)) FROM ParishAcutis.DioceseDefaultRight WHERE RoleId = 7 AND FeatureId = 5), '|', (SELECT COUNT(1) FROM Parish.ModuleRight WHERE RoleId = 7 AND FeatureId = 18), '|', (SELECT CHECKSUM_AGG(CHECKSUM(Id, ParishId, AccessRight, UpdatedBy, UpdatedAt)) FROM Parish.ModuleRight WHERE RoleId = 7 AND FeatureId = 18))"
$snapshot = Invoke-Sql $snapshotSql

# ===== Main transaction: the reads and the successful saves =====
$script:transaction = $connection.BeginTransaction()
try {
    $dioceseRole = Invoke-Sql $dioceseRoleSql
    $parishRole = Invoke-Sql $parishRoleSql

    # ActionId 1: roles
    $roles = Invoke-MainCall 'A1' @{ ActionId = 1; PortalId = 2; DioceseId = $diocese }
    Add-Case 'A1 Diocese portal, one diocese: the diocese-only role is listed' 1 @($roles.Tables[0].Select("Id = $dioceseRole")).Count
    $roles = Invoke-MainCall 'A2' @{ ActionId = 1; PortalId = 2; ApplyToAll = $true }
    Add-Case 'A2 Diocese portal, all dioceses: the diocese-only role is not listed' 0 @($roles.Tables[0].Select("Id = $dioceseRole")).Count
    Add-Case 'A3 Diocese portal, all dioceses: the global role 7 is listed' 1 @($roles.Tables[0].Select('Id = 7')).Count
    $roles = Invoke-MainCall 'A4' @{ ActionId = 1; PortalId = 3; ParishId = $parish }
    Add-Case 'A4 Parish portal, one parish: the parish-only role is listed' 1 @($roles.Tables[0].Select("Id = $parishRole")).Count
    $roles = Invoke-MainCall 'A5' @{ ActionId = 1; PortalId = 3; ApplyToAll = $true }
    Add-Case 'A5 Parish portal, all parishes: the parish-only role is not listed' 0 @($roles.Tables[0].Select("Id = $parishRole")).Count
    Add-Case 'A6 Parish portal, all parishes: the global role 7 is listed' 1 @($roles.Tables[0].Select('Id = 7')).Count

    # ActionId 2: read
    $tree = Invoke-MainCall 'G1' @{ ActionId = 2; PortalId = 2; RoleId = 7; ApplyToAll = $true }
    Add-Case 'G1 Diocese all: result 1' 1 $tree.Tables[0].Rows[0].Result
    Add-Case 'G2 Diocese all: no diocese name' 'True' ($tree.Tables[0].Rows[0].DioceseName -is [System.DBNull])
    Add-Case 'G3 Diocese all: every active feature is listed' $dioceseFeatures $tree.Tables[1].Rows.Count
    $tree = Invoke-MainCall 'G4' @{ ActionId = 2; PortalId = 2; RoleId = $dioceseRole; ApplyToAll = $true }
    Add-Case 'G4 Diocese all with a diocese-only role: -1' -1 $tree.Tables[0].Rows[0].Result
    $tree = Invoke-MainCall 'G5' @{ ActionId = 2; PortalId = 3; RoleId = $parishRole; ApplyToAll = $true }
    Add-Case 'G5 Parish all with a parish-only role: -1' -1 $tree.Tables[0].Rows[0].Result
    $tree = Invoke-MainCall 'G6' @{ ActionId = 2; PortalId = 3; RoleId = 7; ApplyToAll = $true }
    Add-Case 'G6 Parish all: result 1 and every active feature listed' "1|$parishFeatures" "$($tree.Tables[0].Rows[0].Result)|$($tree.Tables[1].Rows.Count)"
    $tree = Invoke-MainCall 'G7' @{ ActionId = 2; PortalId = 2; RoleId = 7; DioceseId = $diocese }
    Add-Case 'G7 Diocese one diocese (version 4 behaviour): result 1 with the diocese name' 'True' ($tree.Tables[0].Rows[0].Result -eq 1 -and -not ($tree.Tables[0].Rows[0].DioceseName -is [System.DBNull]))

    # ActionId 3: Diocese, all dioceses
    $save = Invoke-MainCall 'S1' (@{ ActionId = 3; PortalId = 2; RoleId = 7; ApplyToAll = $true } + $write) @{ 5 = 2 }
    Add-Case 'S1 Diocese all save Read Only: result 1' 1 $save.Tables[0].Rows[0].Result
    Add-Case 'S2 every live diocese has Read Only' 0 (Invoke-Sql 'SELECT COUNT(1) FROM dbo.Diocese AS d LEFT JOIN Diocese.ModuleRight AS mr ON mr.DioceseId = d.Id AND mr.RoleId = 7 AND mr.FeatureId = 5 WHERE d.IsDeleted = 0 AND ISNULL(mr.AccessRight, 0) <> 2')
    Add-Case 'S3 the new-diocese template has Read Only' 2 (Invoke-Sql 'SELECT AccessRight FROM ParishAcutis.DioceseDefaultRight WHERE RoleId = 7 AND FeatureId = 5')
    $tree = Invoke-MainCall 'S4' @{ ActionId = 2; PortalId = 2; RoleId = 7; ApplyToAll = $true }
    Add-Case 'S4 Diocese all read shows the shared Read Only' 2 (Get-Access $tree 5)
    $save = Invoke-MainCall 'S5' (@{ ActionId = 3; PortalId = 2; RoleId = 7; ApplyToAll = $true } + $write) @{ 5 = 2 }
    Add-Case 'S5 the same save again changes nothing' 0 $save.Tables[0].Rows[0].Changed
    [void](Invoke-Sql "UPDATE Diocese.ModuleRight SET AccessRight = 1 WHERE DioceseId = $diocese AND RoleId = 7 AND FeatureId = 5")
    $tree = Invoke-MainCall 'S6' @{ ActionId = 2; PortalId = 2; RoleId = 7; ApplyToAll = $true }
    Add-Case 'S6 one diocese differs: the all read shows NULL' 'NULL' (Get-Access $tree 5)
    $save = Invoke-MainCall 'S7' (@{ ActionId = 3; PortalId = 2; RoleId = 7; ApplyToAll = $true } + $write) @{ 5 = 0 }
    Add-Case 'S7 Diocese all save Deny: every live diocese is Deny' 0 (Invoke-Sql 'SELECT COUNT(1) FROM Diocese.ModuleRight AS mr INNER JOIN dbo.Diocese AS d ON d.Id = mr.DioceseId WHERE d.IsDeleted = 0 AND mr.RoleId = 7 AND mr.FeatureId = 5 AND mr.AccessRight <> 0')
    Add-Case 'S8 Deny removes the template row' 0 (Invoke-Sql 'SELECT COUNT(1) FROM ParishAcutis.DioceseDefaultRight WHERE RoleId = 7 AND FeatureId = 5')

    # ActionId 3: Parish, all parishes
    [void](Invoke-Sql "DELETE Parish.ModuleRight WHERE ParishId = $parish AND RoleId = 7 AND FeatureId = 18; INSERT Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES ($parish, 7, 18, CASE WHEN ISNULL((SELECT AccessRight FROM Parish.ModuleRight WHERE ParishId IS NULL AND RoleId = 7 AND FeatureId = 18), 0) = 2 THEN 1 ELSE 2 END)")
    $tree = Invoke-MainCall 'P1' @{ ActionId = 2; PortalId = 3; RoleId = 7; ApplyToAll = $true }
    Add-Case 'P1 a parish keeps its own other value: the all read shows NULL' 'NULL' (Get-Access $tree 18)
    $save = Invoke-MainCall 'P2' (@{ ActionId = 3; PortalId = 3; RoleId = 7; ApplyToAll = $true } + $write) @{ 18 = 1 }
    Add-Case 'P2 Parish all save Read/Write: result 1' 1 $save.Tables[0].Rows[0].Result
    Add-Case 'P3 the default row is Read/Write' 1 (Invoke-Sql 'SELECT AccessRight FROM Parish.ModuleRight WHERE ParishId IS NULL AND RoleId = 7 AND FeatureId = 18')
    Add-Case 'P4 no parish keeps an own row on the feature' 0 (Invoke-Sql 'SELECT COUNT(1) FROM Parish.ModuleRight WHERE ParishId IS NOT NULL AND RoleId = 7 AND FeatureId = 18')
    $tree = Invoke-MainCall 'P5' @{ ActionId = 2; PortalId = 3; RoleId = 7; ParishId = $parish }
    Add-Case 'P5 the parish that had its own value now reads Read/Write' 1 (Get-Access $tree 18)
    $tree = Invoke-MainCall 'P6' @{ ActionId = 2; PortalId = 3; RoleId = 7; ApplyToAll = $true }
    Add-Case 'P6 the all read shows the shared Read/Write' 1 (Get-Access $tree 18)
    $save = Invoke-MainCall 'P7' (@{ ActionId = 3; PortalId = 3; RoleId = 7; ApplyToAll = $true } + $write) @{ 18 = 1 }
    Add-Case 'P7 the same save again changes nothing' 0 $save.Tables[0].Rows[0].Changed
    $save = Invoke-MainCall 'P8' (@{ ActionId = 3; PortalId = 3; RoleId = 7; ApplyToAll = $true } + $write) @{ 18 = 0 }
    Add-Case 'P8 Parish all save Deny: the effective default is Deny' 0 (Invoke-Sql 'SELECT ISNULL((SELECT AccessRight FROM Parish.ModuleRight WHERE ParishId IS NULL AND RoleId = 7 AND FeatureId = 18), 0)')
}
finally {
    if ((Invoke-Sql 'SELECT @@TRANCOUNT') -gt 0) { Invoke-Sql 'ROLLBACK' | Out-Null }
    $script:transaction = $null
}

# ===== Refusals: each in its own transaction, rolled back by the procedure =====
Test-Refusal 'R1 Acutis portal with ApplyToAll is refused (THROW 50003)' 50003 $null @{ ActionId = 1; PortalId = 1; ApplyToAll = $true } $null
Test-Refusal 'R2 Diocese all save with a diocese-only role: -1' -1 $dioceseRoleSql (@{ ActionId = 3; PortalId = 2; ApplyToAll = $true } + $write) @{ 5 = 1 }
Test-Refusal 'R3 Diocese all save of a header feature: -3' -3 $null (@{ ActionId = 3; PortalId = 2; RoleId = 7; ApplyToAll = $true } + $write) @{ 2 = 1 }
Test-Refusal 'R4 Parish all save lowering the Admin role on User Rights: -8' -8 $null (@{ ActionId = 3; PortalId = 3; RoleId = 1; ApplyToAll = $true } + $write) @{ 16 = 2 }
Test-Refusal 'R5 Parish all save with a parish-only role: -1' -1 $parishRoleSql (@{ ActionId = 3; PortalId = 3; ApplyToAll = $true } + $write) @{ 18 = 1 }

Add-Case 'Z1 no temporary role is left' 0 (Invoke-Sql "SELECT COUNT(1) FROM dbo.Role WHERE Name IN (N'ZZ Diocese Only', N'ZZ Parish Only')")
Add-Case 'Z2 the rights the test touched are exactly as before the test' $snapshot (Invoke-Sql $snapshotSql)
$connection.Close()

$results | Format-Table -AutoSize -Wrap
$results | Where-Object { -not $_.Pass } | Format-List Case, Expected, Actual
$failed = @($results | Where-Object { -not $_.Pass }).Count
"{0} cases, {1} passed, {2} failed (live dioceses: {3}; everything rolled back)" -f $results.Count, ($results.Count - $failed), $failed, $liveDioceses
if ($failed -gt 0) { exit 1 }
