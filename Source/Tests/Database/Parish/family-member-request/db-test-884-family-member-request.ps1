# Database test of script 884 (family member requests of the member portal): Parish.usp_Registration_Manage ActionIds 9 (a Head of Family's request), 10 (the
# family's requests), 11 (the lists of the dialog), the source flag on ActionIds 4 and 5, the fixed family of ActionId 2 (approve) and the THROW of an unknown
# ActionId. Nothing stays in the database: every case runs inside one transaction that is rolled back, and a checksum of Parish.Registration and the count of
# Parish.Member are compared before and after.
# Uses: the first live member login (dbo.UserDetails with a live, not archived Parish.Member) that is Head of an active family of a parish with a diocese, with a
# date of birth and another live member in the family. The approval sends another live family of the same parish when there is one, else no family (which
# would make a one-person family of a public request); either way it must be ignored.
# Run: $env:ConnectionStrings__ConnString = '<connection string of the database>'; powershell -File db-test-884-family-member-request.ps1      (prints each case and the summary; exit 1 on a failure)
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

# ActionId 9 with one person; answers the Result of the procedure.
function Submit-Request([int]$userId, [string]$first, [string]$last, [string]$dateOfBirth, [int]$ethnicityId) {
    $first = $first.Replace("'", "''"); $last = $last.Replace("'", "''")
    return [int](Invoke-Sql @"
DECLARE @m Parish.RegistrationMemberType;
INSERT INTO @m (RowNo, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, IsHead) VALUES (1, N'$first', N'$last', '$dateOfBirth', 0, $ethnicityId, $relationship, N'5550001234', 1);
EXEC Parish.usp_Registration_Manage @ActionId = 9, @ParishId = $parish, @UserId = $userId, @Members = @m;
"@)
}

$checksumSql = 'SELECT CONCAT(CHECKSUM_AGG(CHECKSUM(Id, Status, FamilyId, IsFromApplication, SubmittedBy, DecidedAt)), N''|'', (SELECT COUNT(1) FROM Parish.Member)) FROM Parish.Registration;'
$before = Invoke-Sql $checksumSql

$fixture = Invoke-Set @"
SELECT TOP (1) u.Id AS UserId, u.ParishId, m.Id AS MemberId, m.FamilyId, m.FirstName, m.LastName, CONVERT(char(10), m.DateOfBirth, 23) AS DateOfBirth,
       (SELECT TOP (1) o.Id FROM Parish.Member AS o WHERE o.FamilyId = m.FamilyId AND o.Id <> m.Id AND o.IsDeleted = 0 AND o.IsArchived = 0 ORDER BY o.Id) AS OtherMemberId,
       (SELECT TOP (1) x.Id FROM Parish.Family AS x WHERE x.ParishId = m.ParishId AND x.Id <> m.FamilyId AND x.IsDeleted = 0 AND x.IsActive = 1 ORDER BY x.Id) AS OtherFamilyId
FROM dbo.UserDetails AS u
     INNER JOIN Parish.Member AS m ON m.UserId = u.Id AND m.ParishId = u.ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0 AND m.DateOfBirth IS NOT NULL
     INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.ParishId = m.ParishId AND f.IsDeleted = 0 AND f.IsActive = 1 AND f.HeadMemberId = m.Id
     INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId AND p.DioceseId IS NOT NULL
WHERE u.IsDeleted = 0 AND u.IsActive = 1
  AND EXISTS (SELECT 1 FROM Parish.Member AS o WHERE o.FamilyId = m.FamilyId AND o.Id <> m.Id AND o.IsDeleted = 0 AND o.IsArchived = 0)
ORDER BY u.Id;
"@
if ($fixture.Tables[0].Rows.Count -eq 0) { throw 'No member login is Head of an active family with another member: the test needs one.' }
$row = $fixture.Tables[0].Rows[0]
$user = [int]$row.UserId; $parish = [int]$row.ParishId; $family = [int]$row.FamilyId; $other = [int]$row.OtherMemberId; $otherFamily = if ($row.OtherFamilyId -is [DBNull]) { 'NULL' } else { [int]$row.OtherFamilyId }
$ethnicity = [int](Invoke-Sql 'SELECT TOP (1) Id FROM dbo.Ethnicity WHERE IsActive = 1 ORDER BY Id;')
$relationship = [int](Invoke-Sql 'SELECT TOP (1) Id FROM Parish.RelationshipType WHERE IsActive = 1 ORDER BY Id;')
$first = 'DbTest884'; $last = 'Request'; $birth = '2020-01-15'

$script:transaction = $connection.BeginTransaction()
try {
    $newId = Submit-Request $user $first $last $birth $ethnicity
    Add-Case 'S1 head: the request is saved (new id > 0)' 'True' ($newId -gt 0)
    $saved = (Invoke-Set "SELECT Kind, Status, FamilyId, IsFromApplication, SubmittedBy, (SELECT COUNT(1) FROM Parish.RegistrationMember WHERE RegistrationId = r.Id AND IsHead = 0) AS People FROM Parish.Registration AS r WHERE r.Id = $newId;").Tables[0].Rows[0]
    Add-Case 'S2 the row is kind 2, waiting, of the head''s family, from the application, sent by the head, one person not head' "2|1|$family|True|$user|1" ("{0}|{1}|{2}|{3}|{4}|{5}" -f $saved.Kind, $saved.Status, $saved.FamilyId, $saved.IsFromApplication, $saved.SubmittedBy, $saved.People)
    Add-Case 'S3 the same person again: -96 (a waiting request)' '-96' (Submit-Request $user $first $last $birth $ethnicity)
    Add-Case 'S4 a person who is a member of the family already: -96' '-96' (Submit-Request $user $row.FirstName $row.LastName $row.DateOfBirth $ethnicity)
    Add-Case 'S5 an ethnicity that is not valid: -15' '-15' (Submit-Request $user 'DbTest884b' $last $birth -1)
    Add-Case 'S6 an account that is no member: 0' '0' (Submit-Request -1 'DbTest884c' $last $birth $ethnicity)

    $mine = Invoke-Set "EXEC Parish.usp_Registration_Manage @ActionId = 10, @ParishId = $parish, @UserId = $user;"
    $listed = @($mine.Tables[1].Rows | Where-Object { [int]$_.Id -eq $newId })
    Add-Case 'L1 head: IsHead 1 and the request is listed, waiting' 'True|1|1' ("{0}|{1}|{2}" -f $mine.Tables[0].Rows[0].IsHead, $listed.Count, $listed[0].Status)
    $page = Invoke-Set "EXEC Parish.usp_Registration_Manage @ActionId = 5, @ParishId = $parish, @UserId = $user, @Kind = 2, @Status = 1, @PageSize = 100, @Search = N'$first';"
    Add-Case 'L2 staff list: the row carries IsFromApplication 1' 'True' (@($page.Tables[0].Rows | Where-Object { [int]$_.Id -eq $newId })[0].IsFromApplication)
    $bySource = Invoke-Set "EXEC Parish.usp_Registration_Manage @ActionId = 5, @ParishId = $parish, @UserId = $user, @Kind = 2, @Status = 1, @PageSize = 100, @Search = N'Application';"
    Add-Case 'L3 staff list: the search Application finds the row' '1' (@($bySource.Tables[0].Rows | Where-Object { [int]$_.Id -eq $newId }).Count)
    $public = [int](Invoke-Sql "SELECT COUNT(1) FROM Parish.Registration WHERE ParishId = $parish AND IsFromApplication = 0;")
    $publicFound = Invoke-Set "EXEC Parish.usp_Registration_Manage @ActionId = 5, @ParishId = $parish, @UserId = $user, @PageSize = 100, @Search = N'Public Registration';"
    Add-Case 'L4 staff list: the search Public Registration counts the public rows' $public $publicFound.Tables[1].Rows[0][0]
    $detail = (Invoke-Set "EXEC Parish.usp_Registration_Manage @ActionId = 4, @ParishId = $parish, @UserId = $user, @Id = $newId;").Tables[0].Rows[0]
    Add-Case 'G1 staff detail: IsFromApplication 1 and the submitter''s name' 'True|True' ("{0}|{1}" -f $detail.IsFromApplication, (-not [string]::IsNullOrEmpty("$($detail.SubmittedByName)")))
    $lists = Invoke-Set "EXEC Parish.usp_Registration_Manage @ActionId = 11, @ParishId = $parish;"
    Add-Case 'O1 dialog lists: four result sets, each with rows' '4|True' ("{0}|{1}" -f $lists.Tables.Count, (@($lists.Tables | Where-Object { $_.Rows.Count -eq 0 }).Count -eq 0))

    $approved = [int](Invoke-Sql "EXEC Parish.usp_Registration_Manage @ActionId = 2, @ParishId = $parish, @UserId = $user, @Id = $newId, @FamilyId = $otherFamily;")
    Add-Case 'A1 approve with another family (or none) sent: the head''s family is answered' $family $approved
    $member = (Invoke-Set "SELECT r.Status, x.FamilyId FROM Parish.Registration AS r INNER JOIN Parish.RegistrationMember AS rm ON rm.RegistrationId = r.Id INNER JOIN Parish.Member AS x ON x.Id = rm.MemberId WHERE r.Id = $newId;").Tables[0]
    Add-Case 'A2 the person is a member of the head''s family, the request approved' "1|2|$family" ("{0}|{1}|{2}" -f $member.Rows.Count, $member.Rows[0].Status, $member.Rows[0].FamilyId)
    $mine = Invoke-Set "EXEC Parish.usp_Registration_Manage @ActionId = 10, @ParishId = $parish, @UserId = $user;"
    $listed = @($mine.Tables[1].Rows | Where-Object { [int]$_.Id -eq $newId })
    Add-Case 'A3 head: the request shows approved with the member id' '2|True' ("{0}|{1}" -f $listed[0].Status, (-not [string]::IsNullOrEmpty("$($listed[0].MemberCode)")))

    [void](Invoke-Sql "UPDATE Parish.Family SET HeadMemberId = $other WHERE Id = $family;")
    Add-Case 'N1 not the head: -3' '-3' (Submit-Request $user 'DbTest884d' $last $birth $ethnicity)
    $mine = Invoke-Set "EXEC Parish.usp_Registration_Manage @ActionId = 10, @ParishId = $parish, @UserId = $user;"
    Add-Case 'N2 not the head: IsHead 0 and no list' 'False|1' ("{0}|{1}" -f $mine.Tables[0].Rows[0].IsHead, $mine.Tables.Count)

    [void](Invoke-Sql "UPDATE Parish.Family SET HeadMemberId = $($row.MemberId), IsActive = 0 WHERE Id = $family;")
    Add-Case 'I1 inactive family: -9' '-9' (Submit-Request $user 'DbTest884e' $last $birth $ethnicity)

    $unknown = 'no error'
    try { [void](Invoke-Set "EXEC Parish.usp_Registration_Manage @ActionId = 12, @ParishId = $parish;") } catch { $unknown = if ($_.Exception.InnerException) { $_.Exception.InnerException.Number } else { $_.Exception.Message } }
    Add-Case 'X1 unknown ActionId 12 throws 50001' '50001' $unknown
}
finally {
    if ($script:transaction.Connection) { $script:transaction.Rollback() }
    $script:transaction = $null
}

Add-Case 'R1 nothing stays: Parish.Registration checksum and Parish.Member count unchanged' $before (Invoke-Sql $checksumSql)
$connection.Close()

$results | Format-Table -AutoSize -Wrap
$failed = @($results | Where-Object { -not $_.Pass }).Count
Write-Output ("{0} of {1} passed" -f ($results.Count - $failed), $results.Count)
if ($failed -gt 0) { exit 1 }
