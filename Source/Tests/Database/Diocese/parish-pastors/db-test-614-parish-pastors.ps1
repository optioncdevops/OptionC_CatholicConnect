# Database test of script 614 (Diocese.usp_Parish_Manage v8, usp_Person_Manage v4, usp_PastorTransfer_Manage v3, usp_Report_Manage v3): any number of pastors in a parish, one parish priest.
# The procedures answer several result sets of different shapes, which INSERT ... EXEC cannot capture, so this test reads them through SqlClient.
# Nothing stays in the database:
#   - every case runs on fictional data (a temporary diocese, its parishes and people, e-mails ending in @zz614.local) created inside a transaction that is rolled back;
#   - the main cases run in ONE transaction; after every call the test checks that this transaction is still open and stops at once when it is not;
#   - each refusal runs in its own short transaction with its own fixture (a refusal that rolled back inside the procedure would end the caller's transaction too);
#   - before and after, outside any transaction, the test takes a checksum and a row count of every table it touches and a count of the rows of its own marker, and compares them.
# Run: $env:ConnectionStrings__ConnString = '<connection string of the database>'; powershell -File db-test-614-parish-pastors.ps1      (one line per case and the summary; exit 1 on a failure)
$ErrorActionPreference = 'Stop'
$connectionString = $env:ConnectionStrings__ConnString
if (-not $connectionString) { throw 'Set $env:ConnectionStrings__ConnString first.' }

$connection = New-Object System.Data.SqlClient.SqlConnection $connectionString
$connection.Open()
$script:transaction = $null
$results = New-Object System.Collections.Generic.List[object]

$tables = 'dbo.Diocese', 'dbo.Parish', 'dbo.ParishClergy', 'dbo.PriestHistory', 'dbo.UserDetails', 'dbo.UserRole', 'Diocese.Person', 'Diocese.PersonSacrament',
          'Diocese.PersonEducation', 'Diocese.PersonFormation', 'Diocese.CodeCounter'

function Invoke-Sql([string]$sql) {
    $command = $connection.CreateCommand(); $command.Transaction = $script:transaction; $command.CommandText = $sql; $command.CommandTimeout = 120
    return $command.ExecuteScalar()
}

function Get-Snapshot {
    $parts = foreach ($table in $tables) { "SELECT N'$table' AS T, COUNT_BIG(*) AS C, CHECKSUM_AGG(BINARY_CHECKSUM(*)) AS S FROM $table" }
    $sql = ($parts -join ' UNION ALL ') + " UNION ALL SELECT N'marker', (SELECT COUNT_BIG(*) FROM dbo.UserDetails WHERE Email LIKE N'%@zz614.local') + (SELECT COUNT_BIG(*) FROM dbo.Diocese WHERE Name LIKE N'ZZ 614 %') + (SELECT COUNT_BIG(*) FROM dbo.Parish WHERE Email LIKE N'%@zz614.local'), 0"
    $command = $connection.CreateCommand(); $command.CommandText = $sql; $command.CommandTimeout = 120
    $set = New-Object System.Data.DataSet
    [void](New-Object System.Data.SqlClient.SqlDataAdapter $command).Fill($set)
    $snapshot = @{}
    foreach ($row in $set.Tables[0].Rows) { $snapshot[$row.T] = "$($row.C)/$($row.S)" }
    return $snapshot
}

function Invoke-Proc([string]$name, [hashtable]$values) {
    $command = $connection.CreateCommand(); $command.Transaction = $script:transaction; $command.CommandTimeout = 120
    $command.CommandText = $name; $command.CommandType = [System.Data.CommandType]::StoredProcedure
    foreach ($key in $values.Keys) { [void]$command.Parameters.AddWithValue("@$key", $values[$key]) }
    $set = New-Object System.Data.DataSet
    [void](New-Object System.Data.SqlClient.SqlDataAdapter $command).Fill($set)
    $open = Invoke-Sql 'SELECT @@TRANCOUNT'
    if ($open -ne 1) { throw "The test transaction was ended by '$name': stopped so that nothing runs outside it." }
    return $set
}

function Add-Case([string]$name, $expected, $actual) {
    $results.Add([pscustomobject]@{ Case = $name; Expected = "$expected"; Actual = "$actual"; Pass = ("$expected" -eq "$actual") })
}

function First([System.Data.DataSet]$set, [string]$column) { return $set.Tables[0].Rows[0][$column] }

# The fixture: a diocese, three main parishes and the people, created inside the open transaction. Returns the ids.
function New-Fixture {
    $f = @{}
    $f.Dio = [int](Invoke-Sql "INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ 614 Pastors Diocese'); SELECT CAST(SCOPE_IDENTITY() AS int);")
    foreach ($n in 1..3) {
        $f["P$n"] = [int](Invoke-Sql ("INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled) " +
            "VALUES ($($f.Dio), N'Z$n', N'ZZ 614 Parish $n', N'St $n', '2000-01-01', '2000-01-01', N'$n Road', N'Town', N'11111', 1, N'(111) 111-111$n', N'p$n@zz614.local', 0); SELECT CAST(SCOPE_IDENTITY() AS int);"))
    }
    $f.StateId = [int](Invoke-Sql 'SELECT TOP (1) Id FROM dbo.State WHERE IsActive = 1 ORDER BY Id')
    $f.CountryId = [int](Invoke-Sql "SELECT CountryId FROM dbo.State WHERE Id = $($f.StateId)")
    # A: Pastor, parish priest of P1 (no flag: the default keeps the behaviour before 614). B: Pastor of P1, not the parish priest. G: parish priest of P2 (flag 1).
    # C, H, F, J: free Pastors. E: a free Associate Pastor.
    $people = @(
        @{ K = 'A'; RoleId = 6;  ParishId = $f.P1 },
        @{ K = 'B'; RoleId = 6;  ParishId = $f.P1; IsParishPriest = $false },
        @{ K = 'G'; RoleId = 6;  ParishId = $f.P2; IsParishPriest = $true },
        @{ K = 'C'; RoleId = 6 }, @{ K = 'H'; RoleId = 6 }, @{ K = 'F'; RoleId = 6 }, @{ K = 'J'; RoleId = 6 },
        @{ K = 'E'; RoleId = 11 })
    foreach ($p in $people) {
        $values = @{ ActionId = 1; DioceseId = $f.Dio; RoleId = $p.RoleId; FirstName = "Zz$($p.K)"; LastName = 'Pastor614'; ContactEmail = "$($p.K.ToLower())@zz614.local" }
        if ($p.ContainsKey('ParishId')) { $values.ParishId = $p.ParishId }
        if ($p.ContainsKey('IsParishPriest')) { $values.IsParishPriest = $p.IsParishPriest }
        $f[$p.K] = [int](First (Invoke-Proc 'Diocese.usp_Person_Manage' $values) 'Result')
    }
    return $f
}

function New-ParishValues($f, [string]$suffix) {
    return @{ ActionId = 1; DioceseId = $f.Dio; Code = "ZN$suffix"; Name = "ZZ 614 New Parish $suffix"; Patron = 'St New'; StartedOn = [datetime]'2001-01-01'; EstablishedOn = [datetime]'2001-01-01'
              AddressLine1 = '9 Road'; City = 'Town'; StateId = $f.StateId; ZipCode = '11111'; CountryId = $f.CountryId; Mobile = '(111) 111-1119'; Email = "new$suffix@zz614.local"
              AdminFirstName = 'Zz'; AdminLastName = 'Admin'; AdminGender = 0; AdminEmail = "admin$suffix@zz614.local"; AdminPassword = 'Zz614!Password' }
}

function Test-Refusal([string]$name, $expected, [scriptblock]$call) {
    $script:transaction = $connection.BeginTransaction()
    try {
        $f = New-Fixture
        $actual = & $call $f
        Add-Case $name $expected $actual
        $open = Invoke-Sql 'SELECT @@TRANCOUNT'
        Add-Case "$name (the short transaction is still open, so the rollback below removes the fixture)" 1 $open
    }
    finally {
        if ($script:transaction.Connection) { $script:transaction.Rollback() }
        $script:transaction = $null
    }
}

$before = Get-Snapshot

# ===== Main cases: one transaction, rolled back at the end =====
$script:transaction = $connection.BeginTransaction()
try {
    $f = New-Fixture
    $q = "SELECT CONCAT(ISNULL(PastorId, 0), N'') FROM dbo.Parish WHERE Id = "

    # --- Add Priest (Diocese.usp_Person_Manage ActionId 1)
    Add-Case 'add priest, no flag (default): A is the parish priest of P1' $f.A (Invoke-Sql "$q$($f.P1)")
    Add-Case 'add priest, flag 1: G is the parish priest of P2' $f.G (Invoke-Sql "$q$($f.P2)")
    Add-Case 'add priest, flag 0: B is a ParishClergy RoleId 6 row of P1' 1 (Invoke-Sql "SELECT COUNT(*) FROM dbo.ParishClergy WHERE ParishId = $($f.P1) AND UserId = $($f.B) AND RoleId = 6")
    Add-Case 'add priest, flag 0: the parish priest of P1 is untouched (A)' $f.A (Invoke-Sql "$q$($f.P1)")
    Add-Case 'add priest, flag 0: B serves P1 (UserDetails.ParishId)' $f.P1 (Invoke-Sql "SELECT ParishId FROM dbo.UserDetails WHERE Id = $($f.B)")
    Add-Case 'add priest: postings IsParishPriest A=1, B=0, G=1' '1,0,1' (Invoke-Sql "SELECT CONCAT((SELECT IsParishPriest FROM dbo.PriestHistory WHERE UserId = $($f.A) AND DateTo IS NULL), ',', (SELECT IsParishPriest FROM dbo.PriestHistory WHERE UserId = $($f.B) AND DateTo IS NULL), ',', (SELECT IsParishPriest FROM dbo.PriestHistory WHERE UserId = $($f.G) AND DateTo IS NULL))")
    Add-Case 'add priest, flag 0 on role 11 is ignored: E is not posted (no parish sent)' 0 (Invoke-Sql "SELECT COUNT(*) FROM dbo.ParishClergy WHERE UserId = $($f.E)")

    # --- Person get (ActionId 4) and list (ActionId 5)
    $detailA = Invoke-Proc 'Diocese.usp_Person_Manage' @{ ActionId = 4; DioceseId = $f.Dio; Id = $f.A }
    $detailB = Invoke-Proc 'Diocese.usp_Person_Manage' @{ ActionId = 4; DioceseId = $f.Dio; Id = $f.B }
    Add-Case 'person get: IsParishPriest A=True, B=False' 'True,False' ("$(First $detailA 'IsParishPriest'),$(First $detailB 'IsParishPriest')")
    Add-Case 'person get: history row of B has IsParishPriest False, role Pastor' 'False|Pastor' ("$($detailB.Tables[4].Rows[0].IsParishPriest)|$($detailB.Tables[4].Rows[0].RoleName)")
    $list = Invoke-Proc 'Diocese.usp_Person_Manage' @{ ActionId = 5; DioceseId = $f.Dio; PageSize = 50 }
    Add-Case 'person list: IsParishPriest A=True, B=False' 'True,False' ("$($list.Tables[0].Select("Id = $($f.A)")[0].IsParishPriest),$($list.Tables[0].Select("Id = $($f.B)")[0].IsParishPriest)")
    $search = Invoke-Proc 'Diocese.usp_Person_Manage' @{ ActionId = 5; DioceseId = $f.Dio; Search = 'parish priest'; PageSize = 50 }
    Add-Case 'person list: search "parish priest" finds A and G only (count)' 2 ($search.Tables[1].Rows[0].TotalCount)

    # --- Add parish with pastors (Diocese.usp_Parish_Manage ActionId 1)
    $values = New-ParishValues $f 'a'
    $values.PastorId = $f.C; $values.PastorIds = "[$($f.H),$($f.F)]"; $values.AssociatePastorIds = "[$($f.E)]"
    $newParish = [int](First (Invoke-Proc 'Diocese.usp_Parish_Manage' $values) 'Result')
    Add-Case 'parish add: a new id' $true ($newParish -gt 0)
    Add-Case 'parish add: C is the parish priest' $f.C (Invoke-Sql "$q$newParish")
    Add-Case 'parish add: the clergy rows (6,6,11)' '6,6,11' (Invoke-Sql "SELECT STRING_AGG(CAST(RoleId AS varchar(5)), ',') WITHIN GROUP (ORDER BY RoleId) FROM dbo.ParishClergy WHERE ParishId = $newParish")
    Add-Case 'parish add: H and F are the RoleId 6 rows' 2 (Invoke-Sql "SELECT COUNT(*) FROM dbo.ParishClergy WHERE ParishId = $newParish AND RoleId = 6 AND UserId IN ($($f.H), $($f.F))")
    $parishGet = Invoke-Proc 'Diocese.usp_Parish_Manage' @{ ActionId = 4; DioceseId = $f.Dio; Id = $newParish }
    Add-Case 'parish get: the clergy result set has the two pastors first' '6,6,11' (($parishGet.Tables[3].Rows | ForEach-Object { $_.RoleId }) -join ',')
    $options = Invoke-Proc 'Diocese.usp_Parish_Manage' @{ ActionId = 6; DioceseId = $f.Dio }
    $free = ($options.Tables[1].Rows | ForEach-Object { $_.Id }) -join ','
    Add-Case 'parish options: the free pastors are J only (A, B, G, C, H, F serve a parish)' "$($f.J)" $free

    # --- Pastor Transfer (Diocese.usp_PastorTransfer_Manage ActionId 1)
    $moved = First (Invoke-Proc 'Diocese.usp_PastorTransfer_Manage' @{ ActionId = 1; DioceseId = $f.Dio; Moves = "[{`"UserId`":$($f.J),`"TargetParishId`":$($f.P1),`"TargetRoleId`":6,`"AsParishPriest`":false}]" }) 'Result'
    Add-Case 'transfer as pastor: one moved' 1 $moved
    Add-Case 'transfer as pastor: J is a RoleId 6 clergy row of P1' 1 (Invoke-Sql "SELECT COUNT(*) FROM dbo.ParishClergy WHERE ParishId = $($f.P1) AND UserId = $($f.J) AND RoleId = 6")
    Add-Case 'transfer as pastor: the parish priest of P1 is untouched (A)' $f.A (Invoke-Sql "$q$($f.P1)")
    Add-Case 'transfer as pastor: posting IsParishPriest 0' 0 (Invoke-Sql "SELECT CAST(IsParishPriest AS int) FROM dbo.PriestHistory WHERE UserId = $($f.J) AND DateTo IS NULL")

    $list = Invoke-Proc 'Diocese.usp_PastorTransfer_Manage' @{ ActionId = 2; DioceseId = $f.Dio; ParishId = $f.P1; PageSize = 50 }
    Add-Case 'transfer list of P1: IsParishPriest A=True, B=False, J=False' 'True,False,False' ("$($list.Tables[0].Select("Id = $($f.A)")[0].IsParishPriest),$($list.Tables[0].Select("Id = $($f.B)")[0].IsParishPriest),$($list.Tables[0].Select("Id = $($f.J)")[0].IsParishPriest)")
    $roleSearch = Invoke-Proc 'Diocese.usp_PastorTransfer_Manage' @{ ActionId = 2; DioceseId = $f.Dio; Search = 'parish priest'; PageSize = 50 }
    Add-Case 'transfer list: search "parish priest" finds the three parish priests (A, G, C)' 3 ($roleSearch.Tables[1].Rows[0].TotalCount)
    $roleSort = Invoke-Proc 'Diocese.usp_PastorTransfer_Manage' @{ ActionId = 2; DioceseId = $f.Dio; ParishId = $f.P1; SortBy = 'roleName'; PageSize = 50 }
    Add-Case 'transfer list: role sort puts the parish priest (A) first in P1 ("Parish Priest" < "Pastor")' $f.A ($roleSort.Tables[0].Rows[0].Id)

    # Pastor promoted to parish priest of his own parish: B (pastor of P1) becomes its parish priest, A is detached.
    $moved = First (Invoke-Proc 'Diocese.usp_PastorTransfer_Manage' @{ ActionId = 1; DioceseId = $f.Dio; Moves = "[{`"UserId`":$($f.B),`"TargetParishId`":$($f.P1),`"TargetRoleId`":6,`"AsParishPriest`":true}]" }) 'Result'
    Add-Case 'transfer, pastor promoted to parish priest of his own parish: one moved (not a no-op)' 1 $moved
    Add-Case 'promoted: B is the parish priest of P1' $f.B (Invoke-Sql "$q$($f.P1)")
    Add-Case 'promoted: B no longer has a clergy row' 0 (Invoke-Sql "SELECT COUNT(*) FROM dbo.ParishClergy WHERE UserId = $($f.B)")
    Add-Case 'promoted: A (replaced) has no parish and no open posting' '0|0' (Invoke-Sql "SELECT CONCAT(ISNULL(ParishId, 0), '|', (SELECT COUNT(*) FROM dbo.PriestHistory WHERE UserId = $($f.A) AND DateTo IS NULL)) FROM dbo.UserDetails WHERE Id = $($f.A)")
    Add-Case 'promoted: B has postings 0 (closed) then 1 (open)' '0,1' (Invoke-Sql "SELECT STRING_AGG(CAST(IsParishPriest AS varchar(1)), ',') WITHIN GROUP (ORDER BY Id) FROM dbo.PriestHistory WHERE UserId = $($f.B)")

    # No-op: B is already the parish priest of P1.
    $moved = First (Invoke-Proc 'Diocese.usp_PastorTransfer_Manage' @{ ActionId = 1; DioceseId = $f.Dio; Moves = "[{`"UserId`":$($f.B),`"TargetParishId`":$($f.P1),`"TargetRoleId`":6,`"AsParishPriest`":true}]" }) 'Result'
    Add-Case 'transfer, already the parish priest there: no-op (0)' 0 $moved

    # Without AsParishPriest (a caller before 614): C, the parish priest of the new parish, goes to P2 as its parish priest, replacing G; the new parish is left without one.
    $moved = First (Invoke-Proc 'Diocese.usp_PastorTransfer_Manage' @{ ActionId = 1; DioceseId = $f.Dio; Moves = "[{`"UserId`":$($f.C),`"TargetParishId`":$($f.P2),`"TargetRoleId`":6}]" }) 'Result'
    Add-Case 'transfer, AsParishPriest missing = parish priest: one moved' 1 $moved
    Add-Case 'missing flag: C is the parish priest of P2' $f.C (Invoke-Sql "$q$($f.P2)")
    Add-Case 'missing flag: the parish C left has no parish priest' 0 (Invoke-Sql "$q$newParish")
    Add-Case 'missing flag: G (replaced) has no parish, keeps role 6' "0|6" (Invoke-Sql "SELECT CONCAT(ISNULL(ParishId, 0), '|', PrimaryRoleId) FROM dbo.UserDetails WHERE Id = $($f.G)")
    Add-Case 'missing flag: the new posting of C has IsParishPriest 1' 1 (Invoke-Sql "SELECT CAST(IsParishPriest AS int) FROM dbo.PriestHistory WHERE UserId = $($f.C) AND DateTo IS NULL")
    Add-Case 'missing flag: the pastors of the parish C left are untouched (H, F)' 2 (Invoke-Sql "SELECT COUNT(*) FROM dbo.ParishClergy WHERE ParishId = $newParish AND RoleId = 6")

    # The parish priest made one of the pastors of his own parish: P1 is left without a parish priest.
    $moved = First (Invoke-Proc 'Diocese.usp_PastorTransfer_Manage' @{ ActionId = 1; DioceseId = $f.Dio; Moves = "[{`"UserId`":$($f.B),`"TargetParishId`":$($f.P1),`"TargetRoleId`":6,`"AsParishPriest`":false}]" }) 'Result'
    Add-Case 'transfer, parish priest made a pastor of his parish: one moved' 1 $moved
    Add-Case 'parish priest moved out: P1 has no parish priest' 0 (Invoke-Sql "$q$($f.P1)")
    Add-Case 'parish priest moved out: B is a RoleId 6 clergy row of P1, open posting IsParishPriest 0' '1|0' (Invoke-Sql "SELECT CONCAT((SELECT COUNT(*) FROM dbo.ParishClergy WHERE ParishId = $($f.P1) AND UserId = $($f.B) AND RoleId = 6), '|', (SELECT CAST(IsParishPriest AS int) FROM dbo.PriestHistory WHERE UserId = $($f.B) AND DateTo IS NULL))")

    # Two pastors (not parish priests) to one parish in one call: allowed.
    $moved = First (Invoke-Proc 'Diocese.usp_PastorTransfer_Manage' @{ ActionId = 1; DioceseId = $f.Dio; Moves = "[{`"UserId`":$($f.H),`"TargetParishId`":$($f.P3),`"TargetRoleId`":6,`"AsParishPriest`":false},{`"UserId`":$($f.F),`"TargetParishId`":$($f.P3),`"TargetRoleId`":6,`"AsParishPriest`":false}]" }) 'Result'
    Add-Case 'transfer, two pastors to one parish: two moved' 2 $moved
    Add-Case 'two pastors: P3 has two RoleId 6 clergy rows and no parish priest' '2|0' (Invoke-Sql "SELECT CONCAT((SELECT COUNT(*) FROM dbo.ParishClergy WHERE ParishId = $($f.P3) AND RoleId = 6), '|', (SELECT ISNULL(PastorId, 0) FROM dbo.Parish WHERE Id = $($f.P3)))")

    # --- Reports (Diocese.usp_Report_Manage)
    $directory = Invoke-Proc 'Diocese.usp_Report_Manage' @{ ActionId = 1; DioceseId = $f.Dio; PageSize = 50 }
    $p2Row = $directory.Tables[0].Select("Id = $($f.P2)")[0]
    Add-Case 'report directory: the parish priest of P2 is labelled (Parish Priest)' $true ("$($p2Row.Pastors)".Contains('ZzC Pastor614 (Parish Priest)'))
    $p3Row = $directory.Tables[0].Select("Id = $($f.P3)")[0]
    Add-Case 'report directory: the pastors of P3 are labelled (Pastor)' 2 ([regex]::Matches("$($p3Row.Pastors)", '\(Pastor\)').Count)
    $transfers = Invoke-Proc 'Diocese.usp_Report_Manage' @{ ActionId = 8; DioceseId = $f.Dio; PageSize = 100 }
    $roles = $transfers.Tables[0].Rows | Group-Object RoleName | Sort-Object Name | ForEach-Object { "$($_.Name)=$($_.Count)" }
    $expectedPP = [int](Invoke-Sql "SELECT COUNT(*) FROM dbo.PriestHistory AS h INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId WHERE u.DioceseId = $($f.Dio) AND h.IsParishPriest = 1")
    Add-Case 'report transfers: RoleName "Parish Priest" for every IsParishPriest 1 posting' $expectedPP (@($transfers.Tables[0].Rows | Where-Object { $_.RoleName -eq 'Parish Priest' }).Count)
    $expectedP = [int](Invoke-Sql "SELECT COUNT(*) FROM dbo.PriestHistory AS h INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId WHERE u.DioceseId = $($f.Dio) AND h.IsParishPriest = 0 AND h.RoleId = 6")
    Add-Case 'report transfers: RoleName "Pastor" for every role 6 posting that is not as parish priest' $expectedP (@($transfers.Tables[0].Rows | Where-Object { $_.RoleName -eq 'Pastor' }).Count)
    Write-Host "  (report transfers by role: $($roles -join ', '))"
}
finally {
    if ($script:transaction -and $script:transaction.Connection) { $script:transaction.Rollback() }
    $script:transaction = $null
}

# ===== Refusals: each in its own short transaction with its own fixture =====
Test-Refusal 'parish add refused: a person in two lists (Pastors and Associate Pastors)' -2 {
    param($f) $v = New-ParishValues $f 'b'; $v.PastorIds = "[$($f.H)]"; $v.AssociatePastorIds = "[$($f.H)]"
    First (Invoke-Proc 'Diocese.usp_Parish_Manage' $v) 'Result' }
Test-Refusal 'parish add refused: the parish priest in the Pastors list' -2 {
    param($f) $v = New-ParishValues $f 'c'; $v.PastorId = $f.C; $v.PastorIds = "[$($f.C),$($f.H)]"
    First (Invoke-Proc 'Diocese.usp_Parish_Manage' $v) 'Result' }
Test-Refusal 'parish add refused: a pastor who already serves a parish (B, pastor of P1)' -2 {
    param($f) $v = New-ParishValues $f 'd'; $v.PastorIds = "[$($f.B)]"
    First (Invoke-Proc 'Diocese.usp_Parish_Manage' $v) 'Result' }
Test-Refusal 'parish add refused: a Pastors entry without the Pastor role (E, associate)' -2 {
    param($f) $v = New-ParishValues $f 'e'; $v.PastorIds = "[$($f.E)]"
    First (Invoke-Proc 'Diocese.usp_Parish_Manage' $v) 'Result' }
Test-Refusal 'transfer refused: two parish priests to one parish (-6)' '-6' {
    param($f) First (Invoke-Proc 'Diocese.usp_PastorTransfer_Manage' @{ ActionId = 1; DioceseId = $f.Dio; Moves = "[{`"UserId`":$($f.C),`"TargetParishId`":$($f.P3),`"TargetRoleId`":6,`"AsParishPriest`":true},{`"UserId`":$($f.H),`"TargetParishId`":$($f.P3),`"TargetRoleId`":6}]" }) 'Result' }

$after = Get-Snapshot
foreach ($key in $before.Keys | Sort-Object) { Add-Case "nothing left behind: $key (rows/checksum)" $before[$key] $after[$key] }
Add-Case 'nothing left behind: rows of the test marker' '0/0' $after['marker']

$connection.Close()
$results | Format-Table -AutoSize -Wrap | Out-String -Width 250 | Write-Host
$failed = @($results | Where-Object { -not $_.Pass }).Count
Write-Host "Cases: $($results.Count), passed: $($results.Count - $failed), failed: $failed"
if ($failed -gt 0) { exit 1 }
