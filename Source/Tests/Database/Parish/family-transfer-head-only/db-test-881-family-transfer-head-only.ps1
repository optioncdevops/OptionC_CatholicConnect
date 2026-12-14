# Database test of script 881 (Family Transfer, feature 306, for the Head of Family only): Parish.usp_Authentication_GetUser version 3 (the menu, result set 3)
# and Parish.usp_ModuleRight_GetAccess version 3. The sign-in procedure answers three result sets of different shapes, which INSERT ... EXEC cannot capture, so
# this test reads them through SqlClient. Nothing stays in the database: every case runs inside one transaction that is rolled back (the non-head case makes
# another member of the family its head for the duration of the transaction), and a checksum of Parish.Family is compared before and after.
# Uses: the first live member login (dbo.UserDetails with a live Parish.Member) that heads a live family with another live member.
# Run: $env:ConnectionStrings__ConnString = '<connection string of the database>'; powershell -File db-test-881-family-transfer-head-only.ps1      (prints each case and the summary; exit 1 on a failure)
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

function Add-Case([string]$name, $expected, $actual) {
    $results.Add([pscustomobject]@{ Case = $name; Expected = "$expected"; Actual = "$actual"; Pass = ("$expected" -eq "$actual") })
}

# The menu feature ids of a user's sign-in (result set 3 of usp_Authentication_GetUser).
function Get-MenuIds([int]$userId) {
    $set = Invoke-Set "EXEC Parish.usp_Authentication_GetUser @UserId = $userId;"
    return @($set.Tables[2].Rows | ForEach-Object { [int]$_.FeatureId })
}

function Get-Access([int]$parishId, [int]$userId, [int]$roleId, [int]$featureId) {
    return [int](Invoke-Sql "EXEC Parish.usp_ModuleRight_GetAccess @ParishId = $parishId, @UserId = $userId, @RoleId = $roleId, @FeatureId = $featureId;")
}

$checksumSql = 'SELECT CHECKSUM_AGG(CHECKSUM(Id, HeadMemberId, UpdatedAt)) FROM Parish.Family;'
$before = Invoke-Sql $checksumSql

$fixture = Invoke-Set @"
SELECT TOP (1) u.Id AS UserId, u.ParishId, u.PrimaryRoleId AS RoleId, m.Id AS MemberId, f.Id AS FamilyId,
       (SELECT TOP (1) o.Id FROM Parish.Member AS o WHERE o.FamilyId = f.Id AND o.Id <> m.Id AND o.IsDeleted = 0 AND o.IsArchived = 0 ORDER BY o.Id) AS OtherMemberId
FROM dbo.UserDetails AS u
     INNER JOIN Parish.Member AS m ON m.UserId = u.Id AND m.ParishId = u.ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0
     INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.IsDeleted = 0 AND f.HeadMemberId = m.Id
WHERE u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0
  AND EXISTS (SELECT 1 FROM Parish.Member AS o WHERE o.FamilyId = f.Id AND o.Id <> m.Id AND o.IsDeleted = 0 AND o.IsArchived = 0)
ORDER BY u.Id;
"@
if ($fixture.Tables[0].Rows.Count -eq 0) { throw 'No member login heads a family with another member: the test needs one.' }
$row = $fixture.Tables[0].Rows[0]
$user = [int]$row.UserId; $parish = [int]$row.ParishId; $role = [int]$row.RoleId; $family = [int]$row.FamilyId; $other = [int]$row.OtherMemberId

$script:transaction = $connection.BeginTransaction()
try {
    $headMenu = Get-MenuIds $user
    Add-Case 'H1 head: the menu holds 306 Family Transfer' 'True' ($headMenu -contains 306)
    Add-Case 'H2 head: access to 306 is the role right (1 Read/Write for role 10)' '1' (Get-Access $parish $user $role 306)
    $headFamilyProfile = Get-Access $parish $user $role 301

    [void](Invoke-Sql "UPDATE Parish.Family SET HeadMemberId = $other WHERE Id = $family;")
    $memberMenu = Get-MenuIds $user
    Add-Case 'N1 non-head: the menu leaves out 306' 'False' ($memberMenu -contains 306)
    Add-Case 'N2 non-head: access to 306 is 0 (Deny, so the API answers 403)' '0' (Get-Access $parish $user $role 306)
    Add-Case 'N3 non-head: only 306 left the menu' ((@($headMenu | Where-Object { $_ -ne 306 }) | Sort-Object) -join ',') ((@($memberMenu) | Sort-Object) -join ',')
    Add-Case 'N4 non-head: access to 301 Family Profile unchanged' $headFamilyProfile (Get-Access $parish $user $role 301)
}
finally {
    $script:transaction.Rollback(); $script:transaction = $null
}

Add-Case 'R1 nothing stays: Parish.Family checksum unchanged' $before (Invoke-Sql $checksumSql)
$connection.Close()

$results | Format-Table -AutoSize -Wrap
$failed = @($results | Where-Object { -not $_.Pass }).Count
Write-Output ("{0} of {1} passed" -f ($results.Count - $failed), $results.Count)
if ($failed -gt 0) { exit 1 }
