# Database test of script 616 (ParishAcutis.usp_Parish_Manage version 6: a parish has any number of pastors, only one Parish Priest; owner decision 2026-11-30).
# ActionId 6 answers five result sets of different shapes and ActionId 4 a wide row, which INSERT ... EXEC cannot capture well, so this test reads them through SqlClient.
# Covers: ActionId 6 lists the free pastors of the diocese (the list of the Parish Priest and the Pastors pickers); ActionId 1 with @PastorIds saves one dbo.ParishClergy
# row RoleId 6 per pastor (like an associate: no dbo.UserDetails.ParishId change, no dbo.PriestHistory row); ActionId 4 returns PastorNames and a ClergyCount of the
# associates and assistants only; a saved pastor is no longer listed as free; an add without @PastorIds (an older caller) still works; and every refusal answers -7:
# a person in two lists, the parish priest also in the pastors, a pastor who is the parish priest of another parish, a pastor in the clergy of another parish, an
# account whose role is not Pastor.
# Nothing stays in the database:
#   - the successful calls run in ONE transaction that is rolled back at the end; after every call the test checks that this transaction is still open and stops at
#     once when it is not, so no later statement can run outside it;
#   - each refusal case runs in its own short transaction (its fictional accounts included) that is rolled back after the call (a refusal that ended it is reported);
#   - the row count and CHECKSUM_AGG(BINARY_CHECKSUM(*)) of dbo.Parish, dbo.ParishClergy, dbo.UserDetails, dbo.UserRole and dbo.PriestHistory are read before and after,
#     and the fictional rows (e-mails @zzp.local, parish codes ZZP6x) are looked for after the rollback. Another session writing these tables at the same time changes a
#     checksum without a leak: the marker check then tells the two apart.
# Uses the first live diocese that passes the country and state checks and has a live parish with a parish priest; the pastors are fictional accounts (ZZ Pastor*) made
# inside the transactions. Identity values used inside a rolled-back transaction are not given back (a gap in dbo.Parish.Id and dbo.UserDetails.Id), as with any rollback.
# Run: $env:ConnectionStrings__ConnString = '<connection string of the database>'; powershell -File db-test-616-parish-pastors.ps1      (prints each case and the summary; exit 1 on a failure)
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

function Invoke-Parish([hashtable]$values) {
    $command = $connection.CreateCommand(); $command.Transaction = $script:transaction
    $command.CommandText = 'ParishAcutis.usp_Parish_Manage'; $command.CommandType = [System.Data.CommandType]::StoredProcedure
    foreach ($key in $values.Keys) { [void]$command.Parameters.AddWithValue("@$key", $values[$key]) }
    $set = New-Object System.Data.DataSet
    [void](New-Object System.Data.SqlClient.SqlDataAdapter $command).Fill($set)
    return $set
}

function Assert-TransactionOpen([string]$after) {
    $open = Invoke-Sql 'SELECT @@TRANCOUNT'
    if ($open -ne 1) { throw "The test transaction was ended by '$after': stopped so that nothing runs outside it." }
}

function Add-Case([string]$name, $expected, $actual) {
    $results.Add([pscustomobject]@{ Case = $name; Expected = "$expected"; Actual = "$actual"; Pass = ("$expected" -eq "$actual") })
}

function Get-Snapshot() {
    $sql = "SELECT CONCAT((SELECT CONCAT(COUNT_BIG(1), ':', CHECKSUM_AGG(BINARY_CHECKSUM(*))) FROM dbo.Parish), '|',
                          (SELECT CONCAT(COUNT_BIG(1), ':', CHECKSUM_AGG(BINARY_CHECKSUM(*))) FROM dbo.ParishClergy), '|',
                          (SELECT CONCAT(COUNT_BIG(1), ':', CHECKSUM_AGG(BINARY_CHECKSUM(*))) FROM dbo.UserDetails), '|',
                          (SELECT CONCAT(COUNT_BIG(1), ':', CHECKSUM_AGG(BINARY_CHECKSUM(*))) FROM dbo.UserRole), '|',
                          (SELECT CONCAT(COUNT_BIG(1), ':', CHECKSUM_AGG(BINARY_CHECKSUM(*))) FROM dbo.PriestHistory))"
    return Invoke-Sql $sql
}

# A fictional account of the diocese, made inside the open transaction; returns its id.
function New-Person([int]$dioceseId, [string]$lastName, [int]$roleId) {
    $email = 'zz-' + $lastName.ToLowerInvariant() + '@zzp.local'
    return Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, Gender, PrimaryRoleId, IsActive, HasDiocesePortalAccess, CreatedBy)
                       OUTPUT inserted.Id VALUES ($dioceseId, N'$email', 0x00, N'ZZ', N'$lastName', 0, $roleId, 1, 0, $script:me)"
}

function Get-AddValues([string]$suffix) {
    return @{ ActionId = 1; DioceseId = $script:diocese; Code = "ZZP6$suffix"; Name = "ZZ Pastors Parish $suffix"; Patron = 'ZZ Patron'; StartedOn = [datetime]'2020-01-01'
              EstablishedOn = [datetime]'2020-01-02'; AddressLine1 = '1 Test Street'; City = 'Test City'; StateId = $script:state; ZipCode = $script:zip; CountryId = $script:country
              Mobile = '5555555555'; Email = "parish-$suffix@zzp.local"; AdminEmail = "admin-$suffix@zzp.local"; AdminFirstName = 'ZZ'; AdminLastName = 'Admin'
              AdminGender = [byte]0; Password = 'Zz1!AdminPassword'; CreatedBy = $script:me; AssociatePastorIds = '[]'; AssistantPastorIds = '[]' }
}

function Test-Refusal([string]$name, [scriptblock]$arrange) {
    # One short transaction per refusal: the fictional accounts and the call are rolled back with it.
    $script:transaction = $connection.BeginTransaction()
    try {
        $values = & $arrange
        $set = Invoke-Parish $values
        $open = Invoke-Sql 'SELECT @@TRANCOUNT'
        $actual = $set.Tables[0].Rows[0].Result
        Add-Case $name '-7|open' "$actual|$(if ($open -eq 1) { 'open' } else { 'ended' })"
    }
    finally {
        if ($script:transaction.Connection) { $script:transaction.Rollback() }
        $script:transaction = $null
    }
}

$before = Get-Snapshot
$script:me = Invoke-Sql 'SELECT TOP (1) Id FROM dbo.UserDetails WHERE IsDeleted = 0 ORDER BY Id'
# A live diocese that passes the country and state checks of an add and has a live parish with a parish priest (the "busy pastor" cases).
$script:diocese = Invoke-Sql "SELECT TOP (1) d.Id FROM dbo.Diocese AS d INNER JOIN dbo.Country AS c ON c.Id = d.CountryId AND c.IsActive = 1
    WHERE d.IsDeleted = 0 AND ((d.StateId IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = d.CountryId AND s.IsActive = 1))
                               OR EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.Id = d.StateId AND s.CountryId = d.CountryId AND s.IsActive = 1))
      AND EXISTS (SELECT 1 FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS u ON u.Id = p.PastorId AND u.DioceseId = d.Id AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.PrimaryRoleId = 6
                  WHERE p.DioceseId = d.Id AND p.IsDeleted = 0)
    ORDER BY d.Id"
$script:country = Invoke-Sql "SELECT CountryId FROM dbo.Diocese WHERE Id = $script:diocese"
$stateValue = Invoke-Sql "SELECT StateId FROM dbo.Diocese WHERE Id = $script:diocese"
$script:state = if ($stateValue -is [System.DBNull]) { [System.DBNull]::Value } else { $stateValue }
$script:zip = if ($script:country -eq 1) { '12345' } else { 'ZZ1' }
$busyPriest = Invoke-Sql "SELECT TOP (1) u.Id FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS u ON u.Id = p.PastorId AND u.DioceseId = p.DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.PrimaryRoleId = 6
                          WHERE p.DioceseId = $script:diocese AND p.IsDeleted = 0 ORDER BY u.Id"
$otherParish = Invoke-Sql "SELECT TOP (1) Id FROM dbo.Parish WHERE DioceseId = $script:diocese AND IsDeleted = 0 ORDER BY Id"

try {
    # ===== Refusals, each in its own transaction =====
    Test-Refusal '616 add: the same person in Pastors and Associate Pastors answers -7' {
        $p = New-Person $script:diocese 'PastorTwice' 6
        $v = Get-AddValues 'a'; $v.PastorIds = "[$p]"; $v.AssociatePastorIds = "[$p]"; $v
    }
    Test-Refusal '616 add: the parish priest also in Pastors answers -7' {
        $p = New-Person $script:diocese 'PriestTwice' 6
        $v = Get-AddValues 'b'; $v.PastorId = $p; $v.PastorIds = "[$p]"; $v
    }
    Test-Refusal '616 add: a pastor who is the parish priest of another parish answers -7' {
        $v = Get-AddValues 'c'; $v.PastorIds = "[$busyPriest]"; $v
    }
    Test-Refusal '616 add: a pastor in the clergy of another parish answers -7' {
        $p = New-Person $script:diocese 'PastorBusy' 6
        [void](Invoke-Sql "INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId, CreatedBy) VALUES ($otherParish, $p, 6, $script:me)")
        $v = Get-AddValues 'd'; $v.PastorIds = "[$p]"; $v
    }
    Test-Refusal '616 add: an account whose role is not Pastor (associate pastor, role 11) in Pastors answers -7' {
        $p = New-Person $script:diocese 'NotPastor' 11
        $v = Get-AddValues 'e'; $v.PastorIds = "[$p]"; $v
    }

    # ===== Successful calls, in one transaction =====
    $script:transaction = $connection.BeginTransaction()
    $priest = New-Person $script:diocese 'PriestOne' 6
    $pastorB = New-Person $script:diocese 'PastorB' 6
    $pastorA = New-Person $script:diocese 'PastorA' 6
    $associate = New-Person $script:diocese 'AssociateOne' 11
    $spare = New-Person $script:diocese 'PastorSpare' 6
    $history = Invoke-Sql 'SELECT COUNT_BIG(1) FROM dbo.PriestHistory'

    $set = Invoke-Parish @{ ActionId = 6; DioceseId = $script:diocese }
    Assert-TransactionOpen 'ActionId 6'
    Add-Case '616 options: five result sets' 5 $set.Tables.Count
    $free = @($set.Tables[3].Rows | ForEach-Object { [int]$_.PersonId })
    Add-Case '616 options: the free pastors list (Parish Priest and Pastors pickers) holds the new pastors, not the associate' 'True|True|True|True|False' "$($free -contains $priest)|$($free -contains $pastorA)|$($free -contains $pastorB)|$($free -contains $spare)|$($free -contains $associate)"
    Add-Case '616 options: a parish priest of another parish is not listed' 'False' ($free -contains [int]$busyPriest)

    $v = Get-AddValues 'f'; $v.PastorId = $priest; $v.PastorIds = "[$pastorB,$pastorA]"; $v.AssociatePastorIds = "[$associate]"
    $set = Invoke-Parish $v
    Assert-TransactionOpen 'ActionId 1 with pastors'
    $newId = [int]$set.Tables[0].Rows[0].Result
    Add-Case '616 add with a parish priest, two pastors and an associate answers the new id' 'True' ($newId -gt 0)
    $rows = Invoke-Sql "SELECT STRING_AGG(CONCAT(RoleId, ':', CASE UserId WHEN $priest THEN 'priest' WHEN $pastorA THEN 'A' WHEN $pastorB THEN 'B' WHEN $associate THEN 'assoc' ELSE 'other' END), ',') WITHIN GROUP (ORDER BY RoleId, UserId) FROM dbo.ParishClergy WHERE ParishId = $newId"
    $expectedRows = if ($pastorB -lt $pastorA) { '6:B,6:A,11:assoc' } else { '6:A,6:B,11:assoc' }
    Add-Case '616 add: dbo.ParishClergy holds the two pastors (RoleId 6) and the associate (11), not the parish priest' $expectedRows $rows
    $parishPriest = Invoke-Sql "SELECT PastorId FROM dbo.Parish WHERE Id = $newId"
    Add-Case '616 add: dbo.Parish.PastorId is the parish priest' $priest $parishPriest
    $parishIds = Invoke-Sql "SELECT CONCAT(ISNULL(CAST((SELECT ParishId FROM dbo.UserDetails WHERE Id = $priest) AS nvarchar(20)), 'NULL'), '|', ISNULL(CAST((SELECT ParishId FROM dbo.UserDetails WHERE Id = $pastorA) AS nvarchar(20)), 'NULL'), '|', ISNULL(CAST((SELECT ParishId FROM dbo.UserDetails WHERE Id = $associate) AS nvarchar(20)), 'NULL'))"
    Add-Case '616 add: the parish priest gets UserDetails.ParishId; a pastor, like an associate, does not' "$newId|NULL|NULL" $parishIds
    Add-Case '616 add: no dbo.PriestHistory row is written' $history (Invoke-Sql 'SELECT COUNT_BIG(1) FROM dbo.PriestHistory')

    $set = Invoke-Parish @{ ActionId = 4; Id = $newId }
    Assert-TransactionOpen 'ActionId 4'
    $row = $set.Tables[0].Rows[0]
    Add-Case '616 get by id: PastorName, PastorNames (by name), ClergyCount (associates and assistants only)' 'ZZ PriestOne|ZZ PastorA, ZZ PastorB|1' "$($row.PastorName)|$($row.PastorNames)|$($row.ClergyCount)"

    $set = Invoke-Parish @{ ActionId = 6; DioceseId = $script:diocese }
    Assert-TransactionOpen 'ActionId 6 after the add'
    $free = @($set.Tables[3].Rows | ForEach-Object { [int]$_.PersonId })
    Add-Case '616 options after the add: the parish priest and the pastors are no longer free; the spare pastor still is' 'False|False|False|True' "$($free -contains $priest)|$($free -contains $pastorA)|$($free -contains $pastorB)|$($free -contains $spare)"

    # An older caller: no @PastorIds parameter at all.
    $v = Get-AddValues 'g'; $v.Remove('AssociatePastorIds'); $v.Remove('AssistantPastorIds')
    $set = Invoke-Parish $v
    Assert-TransactionOpen 'ActionId 1 without pastors'
    $oldId = [int]$set.Tables[0].Rows[0].Result
    Add-Case '616 add without @PastorIds (an older caller) answers the new id and saves no clergy' 'True|0' "$($oldId -gt 0)|$(Invoke-Sql "SELECT COUNT(1) FROM dbo.ParishClergy WHERE ParishId = $oldId")"
    $set = Invoke-Parish @{ ActionId = 4; Id = $oldId }
    Assert-TransactionOpen 'ActionId 4 without pastors'
    $row = $set.Tables[0].Rows[0]
    Add-Case '616 get by id of a parish without pastors: PastorNames NULL, ClergyCount 0' 'True|0' "$($row.PastorNames -is [System.DBNull])|$($row.ClergyCount)"

    $script:transaction.Rollback()
    $script:transaction = $null
}
finally {
    if ($script:transaction -and $script:transaction.Connection) { $script:transaction.Rollback() }
    $script:transaction = $null
}

$after = Get-Snapshot
$markers = Invoke-Sql "SELECT CONCAT((SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%@zzp.local'), '|', (SELECT COUNT(1) FROM dbo.Parish WHERE Code LIKE N'ZZP6%' OR Email LIKE N'%@zzp.local'))"
Add-Case 'After the rollback: no fictional account or parish is left' '0|0' $markers
Add-Case 'After the rollback: row counts and checksums of Parish, ParishClergy, UserDetails, UserRole, PriestHistory are unchanged' $before $after
$connection.Close()

$results | Format-Table -AutoSize -Wrap | Out-String -Width 400 | Write-Output
$failed = @($results | Where-Object { -not $_.Pass }).Count
Write-Output "Cases: $($results.Count)  Passed: $($results.Count - $failed)  Failed: $failed"
if ($failed -gt 0) { exit 1 }
