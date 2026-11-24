# Database cases of scripts 420 to 422 (phase RC9): every ActionId of dbo.usp_CongregationReport_Get for the Diocese scope (diocese, type and presence filters) and the portal scope
# (congregation, province, Local Superior's house), the filters, search and sort of each list, the scope errors (THROW 50002, unknown ActionId 50001), the two new counts of
# Diocese.usp_Dashboard_Get v5 and the menu row 37 of script 422.
# Why a PowerShell harness and not a .sql file: every list of the procedure answers TWO result sets (the page and the total count), which INSERT ... EXEC cannot capture
# (RC6 LOG.md, db-test); SqlDataAdapter reads every result set of one call.
# Everything runs inside ONE transaction on fictional dioceses, congregations, presences and persons, and is rolled back at the end; no row stays.
# Run: powershell -File db-test-420-congregation-report.ps1   (the connection string is read at run time from the Diocese API's appsettings.Development.json; never printed)
param([string]$Settings = (Join-Path $PSScriptRoot '..\..\..\..\Backend\src\Services\Diocese\CatholicConnect.Diocese.API\appsettings.Development.json'))

$ErrorActionPreference = 'Stop'
$json = Get-Content $Settings -Raw | ConvertFrom-Json
$builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($json.ConnectionStrings.ConnString)
$builder['Initial Catalog'] = 'optionccom_parish'
$builder['TrustServerCertificate'] = $true
$connection = New-Object System.Data.SqlClient.SqlConnection($builder.ConnectionString)
$connection.Open()
$transaction = $connection.BeginTransaction()
$script:pass = 0
$script:fail = 0

function Invoke-Sql([string]$sql) {
    $command = $connection.CreateCommand()
    $command.Transaction = $transaction
    $command.CommandText = $sql
    $command.CommandTimeout = 120
    $adapter = New-Object System.Data.SqlClient.SqlDataAdapter($command)
    $set = New-Object System.Data.DataSet
    [void]$adapter.Fill($set)
    return , $set
}

function Test-Case([string]$name, $actual, $expected) {
    if ("$actual" -eq "$expected") { $script:pass++; Write-Output "PASS  $name ($actual)" } else { $script:fail++; Write-Output "FAIL  $name (actual '$actual', expected '$expected')" }
}

function Test-Throws([string]$name, [string]$sql, [int]$number) {
    try { [void](Invoke-Sql $sql); Test-Case $name 'no error' $number } catch { $inner = $_.Exception.InnerException; if ($null -eq $inner) { $inner = $_.Exception }; Test-Case $name $inner.Number $number }
}

try {
    $fixture = @"
SET NOCOUNT ON;
DECLARE @t date = CAST(GETDATE() AS date);
DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @abroad int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 AND Id <> @country ORDER BY Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
DECLARE @purpose int = (SELECT TOP (1) Id FROM dbo.AbsencePurpose ORDER BY Id);
DECLARE @d1 int, @d2 int, @c int, @w int, @vA int, @vB int, @p1 int, @p2 int, @pw int, @h1 int, @h1b int, @h2 int, @hw int, @pa1 int;
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ RC9 Diocese One', @country); SET @d1 = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ RC9 Diocese Two', @country); SET @d2 = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC9 Men', N'ZRM', 1, 1); SET @c = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm) VALUES (2, N'ZZ RC9 Women', N'ZRW', 1, 1); SET @w = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@c, N'ZZ RC9 Province A'); SET @vA = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@c, N'ZZ RC9 Province B'); SET @vB = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId) VALUES (@d1, @c, @vA); SET @p1 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId) VALUES (@d2, @c, @vB); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d1, @w); SET @pw = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, City) VALUES (@p1, N'ZZ RC9 House One', 1, N'Town'); SET @h1 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, City, IsActive) VALUES (@p1, N'ZZ RC9 House One B', 1, N'Town', 0); SET @h1b = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@p2, N'ZZ RC9 House Two', 1); SET @h2 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@pw, N'ZZ RC9 House W', 1); SET @hw = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@d1, N'ZZRC9P1', N'ZZ RC9 Parish One', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Parish Town', N'00001', @country, N'0000000000'); SET @pa1 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn) VALUES (@p1, @pa1, 1, '2010-01-01');
DECLARE @wk1 int;
INSERT INTO dbo.CongregationWork (PresenceId, WorkTypeId, Name, ParishId, City) VALUES (@p1, 1, N'ZZ RC9 School', @pa1, N'Town'); SET @wk1 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationWork (PresenceId, WorkTypeId, Name, IsActive) VALUES (@p1, 2, N'ZZ RC9 Old School', 0);
DECLARE @rA int, @rB int, @rC int, @rD int, @rE int, @rF int;
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d1, N'Zza', N'Zzrcnine A', '1970-01-01', @desig, N'0000000000', N'zz.rc9.a@example.org', N'Line', N'Town', N'00001', @country); SET @rA = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d1, N'Zzb', N'Zzrcnine B', '2000-01-01', @desig, N'0000000000', N'zz.rc9.b@example.org', N'Line', N'Town', N'00001', @country); SET @rB = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d1, N'Zzc', N'Zzrcnine C', '1971-01-01', @desig, N'0000000000', N'zz.rc9.c@example.org', N'Line', N'Town', N'00001', @country); SET @rC = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d2, N'Zzd', N'Zzrcnine D', '1972-01-01', @desig, N'0000000000', N'zz.rc9.d@example.org', N'Line', N'Town', N'00001', @country); SET @rD = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d1, N'Zze', N'Zzrcnine E', '1973-01-01', @desig, N'0000000000', N'zz.rc9.e@example.org', N'Line', N'Town', N'00001', @country); SET @rE = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (9, @d1, N'Zzf', N'Zzrcnine F', '1974-01-01', @desig, N'0000000000', N'zz.rc9.f@example.org', N'Line', N'Town', N'00001', @country); SET @rF = SCOPE_IDENTITY();
DECLARE @mA int, @mB int, @mC int, @mD int, @mE int, @mF int;
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, PerpetualProfessionDate) VALUES (@p1, @rA, '2000-01-01'); SET @mA = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, MemberStatus) VALUES (@p1, @rB, 2); SET @mB = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, PerpetualProfessionDate) VALUES (@p1, @rC, '2000-01-01'); SET @mC = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, PerpetualProfessionDate) VALUES (@p2, @rD, '2000-01-01'); SET @mD = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, MemberStatus) VALUES (@p1, @rE, 6); SET @mE = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, PerpetualProfessionDate) VALUES (@pw, @rF, '2000-01-01'); SET @mF = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate) VALUES (@mA, 1, @h1, 1, '2020-01-01');
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate) VALUES (@mB, 1, @h1, 7, '2020-01-01');
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate) VALUES (@mC, 1, @h1b, 7, '2020-01-01');
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, WorkId, RoleId, StartDate, IsTemporary, ExpectedEndDate) VALUES (@mB, 2, @wk1, 12, '2024-01-01', 1, DATEADD(DAY, 10, @t));
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, WorkId, RoleId, StartDate, IsTemporary, ExpectedEndDate) VALUES (@mC, 2, @wk1, 11, '2024-01-01', 1, DATEADD(DAY, -5, @t));
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, PlaceName, RoleId, StartDate, IsTemporary, ExpectedEndDate) VALUES (@mD, 5, N'ZZ RC9 Hospital', 10, '2024-01-01', 1, DATEADD(DAY, 60, @t));
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, PlaceName, RoleId, StartDate, IsTemporary, ExpectedEndDate, EndDate) VALUES (@mD, 5, N'ZZ RC9 Ended', 10, '2024-01-01', 1, DATEADD(DAY, 5, @t), '2025-01-01');
INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, StartDate) VALUES (@mA, @purpose, @abroad, N'Rome', DATEADD(DAY, -3, @t));
INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, StartDate, ExpectedReturnDate) VALUES (@mC, @purpose, @country, N'Away Town', DATEADD(DAY, -30, @t), DATEADD(DAY, -2, @t));
INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, StartDate) VALUES (@mF, @purpose, @country, N'Away Town', DATEADD(DAY, -1, @t));
INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, StartDate) VALUES (@mD, @purpose, @country, N'Planned Town', DATEADD(DAY, 5, @t));
INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, StartDate, ReturnDate) VALUES (@mB, @purpose, @country, N'Back Town', '2024-01-01', '2024-02-01');
SELECT @d1 AS d1, @d2 AS d2, @c AS c, @w AS w, @vA AS vA, @vB AS vB, @p1 AS p1, @p2 AS p2, @pw AS pw, @h1 AS h1;
"@
    $ids = (Invoke-Sql $fixture).Tables[0].Rows[0]
    $d1 = $ids.d1; $d2 = $ids.d2; $c = $ids.c; $vA = $ids.vA; $vB = $ids.vB; $p1 = $ids.p1; $p2 = $ids.p2; $h1 = $ids.h1

    # ===== 1 summary =====
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 1, @DioceseId = $d1, @PageSize = 50"
    Test-Case 'S1 diocese summary: two presences (total)' $s.Tables[1].Rows[0].TotalCount 2
    $row = $s.Tables[0].Select("PresenceId = $p1")[0]
    Test-Case 'S2 men row: active houses 1 (the inactive house not counted)' $row.HouseCount 1
    Test-Case 'S3 men row: members status 1 to 5' $row.MemberCount 3
    Test-Case 'S4 men row: status Left 1, In Formation 1, Active 2' "$($row.StatusLeftCount),$($row.StatusInFormationCount),$($row.StatusActiveCount)" '1,1,2'
    Test-Case 'S5 men row: in formation (RC3 rule) 1' $row.InFormationCount 1
    Test-Case 'S6 men row: away now 2, overdue 1' "$($row.AwayNowCount),$($row.OverdueCount)" '2,1'
    Test-Case 'S7 men row: works 1 (active), parishes 1' "$($row.WorkCount),$($row.ParishCount)" '1,1'
    Test-Case 'S8 men row: names' "$($row.CongregationName)|$($row.Abbreviation)|$($row.DioceseName)|$($row.ProvinceName)|$($row.CongregationType)" 'ZZ RC9 Men|ZRM|ZZ RC9 Diocese One|ZZ RC9 Province A|1'
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 1, @DioceseId = $d1, @CongregationType = 2"
    Test-Case 'S9 type filter Women: one row' $s.Tables[1].Rows[0].TotalCount 1
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 1, @DioceseId = $d1, @Search = N'ZRW'"
    Test-Case 'S10 search by abbreviation prefix' "$($s.Tables[1].Rows[0].TotalCount)|$($s.Tables[0].Rows[0].CongregationName)" '1|ZZ RC9 Women'
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 1, @DioceseId = $d1, @SortBy = N'members', @SortDescending = 1"
    Test-Case 'S11 sort members descending: men first' $s.Tables[0].Rows[0].PresenceId $p1
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 1, @DioceseId = $d1, @PageNumber = 2, @PageSize = 1"
    Test-Case 'S12 page 2 of size 1: one row, total 2' "$($s.Tables[0].Rows.Count)|$($s.Tables[1].Rows[0].TotalCount)" '1|2'
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 1, @CongregationId = $c"
    Test-Case 'S13 portal whole congregation: two dioceses' $s.Tables[1].Rows[0].TotalCount 2
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 1, @CongregationId = $c, @ProvinceId = $vB"
    Test-Case 'S14 portal province B: diocese two only' "$($s.Tables[1].Rows[0].TotalCount)|$($s.Tables[0].Rows[0].DioceseName)" '1|ZZ RC9 Diocese Two'
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 1, @CongregationId = $c, @ProvinceId = $vA, @HouseId = $h1"
    $row = $s.Tables[0].Rows[0]
    Test-Case 'S15 Local Superior: one presence, house 1, residents 2, away 1, works 0' "$($s.Tables[1].Rows[0].TotalCount)|$($row.HouseCount)|$($row.MemberCount)|$($row.AwayNowCount)|$($row.WorkCount)" '1|1|2|1|0'
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 1, @DioceseId = $d1, @Status = 2"
    Test-Case 'S16 presence status Withdrawn: none' $s.Tables[1].Rows[0].TotalCount 0

    # ===== 2 away members =====
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 2, @DioceseId = $d1, @PageSize = 50"
    Test-Case 'A1 diocese away now: A, C, F (planned and returned not listed, other diocese not listed)' $s.Tables[1].Rows[0].TotalCount 3
    Test-Case 'A2 default sort member: first is A' $s.Tables[0].Rows[0].LastName 'Zzrcnine A'
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 2, @DioceseId = $d1, @Status = 2"
    $row = $s.Tables[0].Rows[0]
    Test-Case 'A3 overdue only: C, 2 days overdue, status 3' "$($s.Tables[1].Rows[0].TotalCount)|$($row.LastName)|$($row.DaysOverdue)|$($row.AbsenceStatus)" '1|Zzrcnine C|2|3'
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 2, @DioceseId = $d1, @IsAbroad = 1"
    Test-Case 'A4 abroad only: A in Rome' "$($s.Tables[1].Rows[0].TotalCount)|$($s.Tables[0].Rows[0].City)|$($s.Tables[0].Rows[0].IsAbroad)" '1|Rome|True'
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 2, @DioceseId = $d1, @CongregationType = 1"
    Test-Case 'A5 type Men: A and C' $s.Tables[1].Rows[0].TotalCount 2
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 2, @DioceseId = $d1, @Search = N'Rom'"
    Test-Case 'A6 search by city prefix' $s.Tables[1].Rows[0].TotalCount 1
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 2, @DioceseId = $d1, @SortBy = N'startDate', @SortDescending = 1"
    Test-Case 'A7 sort start date descending: F (yesterday) first' $s.Tables[0].Rows[0].LastName 'Zzrcnine F'
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 2, @CongregationId = $c"
    Test-Case 'A8 portal congregation: A and C (not the women)' $s.Tables[1].Rows[0].TotalCount 2
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 2, @CongregationId = $c, @ProvinceId = $vB"
    Test-Case 'A9 portal province B: none' $s.Tables[1].Rows[0].TotalCount 0
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 2, @CongregationId = $c, @ProvinceId = $vA, @HouseId = $h1"
    Test-Case 'A10 Local Superior of house One: A only (C lives in house One B)' "$($s.Tables[1].Rows[0].TotalCount)|$($s.Tables[0].Rows[0].LastName)" '1|Zzrcnine A'

    # ===== 3 assignments ending =====
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 3, @DioceseId = $d1"
    Test-Case 'E1 diocese, 30 days: B (10 days) and C (overdue)' $s.Tables[1].Rows[0].TotalCount 2
    Test-Case 'E2 default sort expected end: C (overdue) first, DaysLeft -5, status 3' "$($s.Tables[0].Rows[0].LastName)|$($s.Tables[0].Rows[0].DaysLeft)|$($s.Tables[0].Rows[0].AssignmentStatus)" 'Zzrcnine C|-5|3'
    Test-Case 'E3 place of a kind 2 assignment is the work name' $s.Tables[0].Rows[0].TargetName 'ZZ RC9 School'
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 3, @DioceseId = $d1, @Status = 1"
    Test-Case 'E4 ending soon only: B, 10 days left, status 2' "$($s.Tables[1].Rows[0].TotalCount)|$($s.Tables[0].Rows[0].DaysLeft)|$($s.Tables[0].Rows[0].AssignmentStatus)" '1|10|2'
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 3, @DioceseId = $d1, @Status = 2"
    Test-Case 'E5 overdue only: C' $s.Tables[1].Rows[0].TotalCount 1
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 3, @DioceseId = $d2, @Days = 30"
    Test-Case 'E6 diocese two, 30 days: none (D ends in 60 days; the ended one is not listed)' $s.Tables[1].Rows[0].TotalCount 0
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 3, @CongregationId = $c, @Days = 90"
    Test-Case 'E7 portal congregation, 90 days: B, C, D' $s.Tables[1].Rows[0].TotalCount 3
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 3, @CongregationId = $c, @ProvinceId = $vA, @HouseId = $h1, @Days = 90"
    Test-Case 'E8 Local Superior of house One: B only' "$($s.Tables[1].Rows[0].TotalCount)|$($s.Tables[0].Rows[0].LastName)" '1|Zzrcnine B'
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 3, @DioceseId = $d1, @Search = N'ZZ RC9 Sch'"
    Test-Case 'E9 search by place prefix' $s.Tables[1].Rows[0].TotalCount 2

    # ===== 4 houses =====
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 4, @DioceseId = $d1, @PageSize = 50"
    Test-Case 'H1 diocese houses: three (both types, inactive included)' $s.Tables[1].Rows[0].TotalCount 3
    $row = $s.Tables[0].Select("Id = $h1")[0]
    Test-Case 'H2 house One: Local Superior A, residents 2' "$($row.LocalSuperiorName)|$($row.ResidentCount)" 'Zza Zzrcnine A|2'
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 4, @DioceseId = $d1, @IsActive = 0"
    Test-Case 'H3 inactive only: house One B' $s.Tables[0].Rows[0].Name 'ZZ RC9 House One B'
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 4, @DioceseId = $d1, @PresenceId = $p2"
    Test-Case 'H4 presence of another diocese: none' $s.Tables[1].Rows[0].TotalCount 0

    # ===== 5 works =====
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 5, @DioceseId = $d1"
    Test-Case 'W1 diocese works: two' $s.Tables[1].Rows[0].TotalCount 2
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 5, @DioceseId = $d1, @IsActive = 1"
    Test-Case 'W2 active only: the school, head C (Principal), parish' "$($s.Tables[1].Rows[0].TotalCount)|$($s.Tables[0].Rows[0].HeadName)|$($s.Tables[0].Rows[0].ParishName)" '1|Zzc Zzrcnine C|ZZ RC9 Parish One'
    $s = Invoke-Sql "EXEC dbo.usp_CongregationReport_Get @ActionId = 5, @CongregationId = $c, @ProvinceId = $vA, @HouseId = $h1"
    Test-Case 'W3 Local Superior: no works' $s.Tables[1].Rows[0].TotalCount 0

    # ===== scope errors =====
    Test-Throws 'X1 neither diocese nor congregation: THROW 50002' 'EXEC dbo.usp_CongregationReport_Get @ActionId = 1' 50002
    Test-Throws 'X2 both diocese and congregation: THROW 50002' "EXEC dbo.usp_CongregationReport_Get @ActionId = 1, @DioceseId = $d1, @CongregationId = $c" 50002
    Test-Throws 'X3 unknown ActionId 6: THROW 50001' "EXEC dbo.usp_CongregationReport_Get @ActionId = 6, @DioceseId = $d1" 50001

    # ===== dashboard v5 and menu =====
    $s = Invoke-Sql "EXEC Diocese.usp_Dashboard_Get @DioceseId = $d1, @RoleId = 1"
    Test-Case 'D1 dashboard diocese one: Congregations 2, Religious Away Now 3' "$($s.Tables[0].Rows[0].Congregations)|$($s.Tables[0].Rows[0].ReligiousAwayNow)" '2|3'
    $s = Invoke-Sql "EXEC Diocese.usp_Dashboard_Get @DioceseId = $d2, @RoleId = 1"
    Test-Case 'D2 dashboard diocese two: Congregations 1, Religious Away Now 0 (planned absence)' "$($s.Tables[0].Rows[0].Congregations)|$($s.Tables[0].Rows[0].ReligiousAwayNow)" '1|0'
    Test-Case 'D3 dashboard still returns six result sets' $s.Tables.Count 6
    $s = Invoke-Sql 'SELECT Title, RoutePath, IsActive, ParentId FROM Diocese.ModuleFeature WHERE Id = 37'
    Test-Case 'M1 menu 37 is the Congregation Report' "$($s.Tables[0].Rows[0].Title)|$($s.Tables[0].Rows[0].RoutePath)|$($s.Tables[0].Rows[0].IsActive)|$($s.Tables[0].Rows[0].ParentId)" 'Congregation Report|/reports/congregations|True|31'
    $s = Invoke-Sql 'SELECT COUNT(1) AS n FROM Diocese.ModuleRight WHERE FeatureId = 37'
    Test-Case 'M2 rights rows of feature 37 kept' ($s.Tables[0].Rows[0].n -gt 0) 'True'
}
finally {
    if ($transaction.Connection) { $transaction.Rollback() }
    $check = $connection.CreateCommand()
    $check.CommandText = "SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ RC9%') + (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC9%')"
    Write-Output "Rows left after the rollback: $($check.ExecuteScalar())"
    $connection.Close()
}
Write-Output "Result: $script:pass passed, $script:fail failed"
if ($script:fail -gt 0) { exit 1 }
