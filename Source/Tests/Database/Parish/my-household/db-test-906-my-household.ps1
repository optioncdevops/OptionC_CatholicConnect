# Database test of script 906 (household information in the Member Portal): Parish.usp_MyHousehold_Manage (1 summary, 2 families and members), the My Household
# menu (feature 313) of Parish.usp_Authentication_GetUser version 4 (result set 3) and Parish.usp_ModuleRight_GetAccess version 4. The sign-in procedure answers
# result sets of different shapes, which INSERT ... EXEC cannot capture, so this test reads them through SqlClient. Nothing stays in the database: the changes of
# a case (another member made Head of Household, the family's association ended) run inside one transaction that is rolled back, and a checksum of
# Parish.Household and Parish.HouseholdFamily is compared before and after.
# Uses: the first live member login (dbo.UserDetails with a live Parish.Member) that is Head of Household of a live household holding its family, with another
# live member in its family.
# Run: $env:ConnectionStrings__ConnString = '<connection string of the database>'; powershell -File db-test-906-my-household.ps1      (prints each case and the summary; exit 1 on a failure)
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

function Get-Household([int]$actionId, [int]$parishId, [int]$userId) {
    return Invoke-Set "EXEC Parish.usp_MyHousehold_Manage @ActionId = $actionId, @ParishId = $parishId, @UserId = $userId;"
}

$checksumSql = 'SELECT CONCAT(CHECKSUM_AGG(CHECKSUM(Id, HeadMemberId, UpdatedAt)), N''|'', (SELECT CHECKSUM_AGG(CHECKSUM(Id, HouseholdId, FamilyId, EndedOn)) FROM Parish.HouseholdFamily)) FROM Parish.Household;'
$before = Invoke-Sql $checksumSql

$fixture = Invoke-Set @"
SELECT TOP (1) u.Id AS UserId, u.ParishId, u.PrimaryRoleId AS RoleId, m.Id AS MemberId, m.FamilyId, h.Id AS HouseholdId,
       (SELECT TOP (1) o.Id FROM Parish.Member AS o WHERE o.FamilyId = m.FamilyId AND o.Id <> m.Id AND o.IsDeleted = 0 AND o.IsArchived = 0 ORDER BY o.Id) AS OtherMemberId
FROM dbo.UserDetails AS u
     INNER JOIN Parish.Member AS m ON m.UserId = u.Id AND m.ParishId = u.ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0
     INNER JOIN Parish.HouseholdFamily AS hf ON hf.FamilyId = m.FamilyId AND hf.EndedOn IS NULL
     INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId AND h.ParishId = m.ParishId AND h.IsDeleted = 0 AND h.HeadMemberId = m.Id
WHERE u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0
  AND EXISTS (SELECT 1 FROM Parish.Member AS o WHERE o.FamilyId = m.FamilyId AND o.Id <> m.Id AND o.IsDeleted = 0 AND o.IsArchived = 0)
ORDER BY u.Id;
"@
if ($fixture.Tables[0].Rows.Count -eq 0) { throw 'No member login is Head of Household with another member in its family: the test needs one.' }
$row = $fixture.Tables[0].Rows[0]
$user = [int]$row.UserId; $parish = [int]$row.ParishId; $role = [int]$row.RoleId; $family = [int]$row.FamilyId; $household = [int]$row.HouseholdId; $other = [int]$row.OtherMemberId

$script:transaction = $connection.BeginTransaction()
try {
    $headMenu = Get-MenuIds $user
    Add-Case 'H1 head: the menu holds 313 My Household' 'True' ($headMenu -contains 313)
    Add-Case 'H2 head: access to 313 is the role right (2 Read Only for role 10)' '2' (Get-Access $parish $user $role 313)
    $summary = (Get-Household 1 $parish $user).Tables[0]
    Add-Case 'H3 head: the summary is one row of the household with IsHead 1' "1|$household|True" ("{0}|{1}|{2}" -f $summary.Rows.Count, $summary.Rows[0].Id, $summary.Rows[0].IsHead)
    $families = Get-Household 2 $parish $user
    Add-Case 'H4 head: the families flag is IsHead 1' 'True' $families.Tables[0].Rows[0].IsHead
    Add-Case 'H5 head: the families are the summary FamilyCount' $summary.Rows[0].FamilyCount $families.Tables[1].Rows.Count
    Add-Case 'H6 head: the members are the summary MemberCount' $summary.Rows[0].MemberCount $families.Tables[2].Rows.Count
    Add-Case 'H7 head: the own family comes first, flagged' "$family|True" ("{0}|{1}" -f $families.Tables[1].Rows[0].Id, $families.Tables[1].Rows[0].IsOwnFamily)
    Add-Case 'H8 head: exactly one member is flagged Head of Household' '1' (@($families.Tables[2].Rows | Where-Object { $_.IsHouseholdHead }).Count)
    $headFamilyProfile = Get-Access $parish $user $role 301

    [void](Invoke-Sql "UPDATE Parish.Household SET HeadMemberId = $other WHERE Id = $household;")
    $memberMenu = Get-MenuIds $user
    Add-Case 'N1 member: the menu leaves out 313' 'False' ($memberMenu -contains 313)
    Add-Case 'N2 member: access to 313 is 0 (Deny, so the API answers 403)' '0' (Get-Access $parish $user $role 313)
    Add-Case 'N3 member: only 313 left the menu' ((@($headMenu | Where-Object { $_ -ne 313 }) | Sort-Object) -join ',') ((@($memberMenu) | Sort-Object) -join ',')
    $summary = (Get-Household 1 $parish $user).Tables[0]
    Add-Case 'N4 member: the summary is still the household, IsHead 0' "1|$household|False" ("{0}|{1}|{2}" -f $summary.Rows.Count, $summary.Rows[0].Id, $summary.Rows[0].IsHead)
    $families = Get-Household 2 $parish $user
    Add-Case 'N5 member: the families flag is IsHead 0, no family and no member' 'False|0|0' ("{0}|{1}|{2}" -f $families.Tables[0].Rows[0].IsHead, $families.Tables[1].Rows.Count, $families.Tables[2].Rows.Count)
    Add-Case 'N6 member: access to 301 Family Profile unchanged' $headFamilyProfile (Get-Access $parish $user $role 301)

    [void](Invoke-Sql "UPDATE Parish.Household SET HeadMemberId = $($row.MemberId) WHERE Id = $household; UPDATE Parish.HouseholdFamily SET EndedOn = CAST(SYSUTCDATETIME() AS date), EndReason = 1, Reason = N'db-test-906' WHERE HouseholdId = $household AND FamilyId = $family AND EndedOn IS NULL;")
    Add-Case 'O1 family left the household: no summary row' '0' (Get-Household 1 $parish $user).Tables[0].Rows.Count
    Add-Case 'O2 family left the household: the menu leaves out 313' 'False' ((Get-MenuIds $user) -contains 313)
    Add-Case 'O3 family left the household: access to 313 is 0' '0' (Get-Access $parish $user $role 313)

    $unknown = 'no error'
    try { [void](Get-Household 3 $parish $user) } catch { $unknown = if ($_.Exception.InnerException) { $_.Exception.InnerException.Number } else { $_.Exception.Message } }
    Add-Case 'X1 unknown ActionId 3 throws 50001' '50001' $unknown
}
finally {
    if ($script:transaction.Connection) { $script:transaction.Rollback() }
    $script:transaction = $null
}

Add-Case 'R1 nothing stays: Parish.Household and Parish.HouseholdFamily checksum unchanged' $before (Invoke-Sql $checksumSql)
$connection.Close()

$results | Format-Table -AutoSize -Wrap
$failed = @($results | Where-Object { -not $_.Pass }).Count
Write-Output ("{0} of {1} passed" -f ($results.Count - $failed), $results.Count)
if ($failed -gt 0) { exit 1 }
