-- Database cases of scripts 471 to 478 (phase RC2): every ActionId of dbo.usp_CongregationMember_Manage (version 3; 1 to 6: success, not found, other diocese, other type, type mismatch,
-- dates, duplicate person), the constraints of dbo.CongregationMember, the changed actions 3, 4, 5 of dbo.usp_CongregationPresence_Manage version 3 (members guard, MemberCount),
-- the RC10 step of the approval of dbo.usp_CongregationRequest_Manage version 3 (pastors of the legacy institute become members; already a member skipped; other diocese and
-- women skipped; the result row unchanged), and the new Congregation columns of dbo.usp_ReligiousPerson_Manage (action 5) and Diocese.usp_Person_Manage (action 5).
-- Everything runs inside ONE transaction on fictional dioceses, masters, presences, persons and pastors and is rolled back at the end; no row stays. Single-result actions are
-- asserted (a Pass / FAIL line per case and a summary); the lists are read into table variables and asserted on their rows. The unknown-ActionId case runs after the rollback.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-471-member.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @log TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Actual int NULL, Expected int NULL, Positive bit NOT NULL DEFAULT (0));
DECLARE @r TABLE (Result int);
DECLARE @ap TABLE (Result int, CongregationId int, PresenceId int);
DECLARE @opt TABLE (ReligiousPersonId int, UserId int, FirstName nvarchar(100), LastName nvarchar(100), MemberKind tinyint, Email nvarchar(255));
DECLARE @get TABLE (Id int, PresenceId int, ReligiousPersonId int, UserId int, MemberKind tinyint, FirstName nvarchar(100), LastName nvarchar(100), MemberStatus tinyint,
                    StatusDate date, EntryDate date, FirstProfessionDate date, PerpetualProfessionDate date, Notes nvarchar(2000), PrefixName nvarchar(100), DateOfBirth date,
                    Email nvarchar(255), Mobile nvarchar(50), ParishName nvarchar(500), CongregationName nvarchar(250), Abbreviation nvarchar(20));
DECLARE @none TABLE (Id int);
DECLARE @v int, @n int, @s nvarchar(250);

-- ===== test data =====
DECLARE @d int, @o int;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ RC2 Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ RC2 Other Diocese'); SET @o = SCOPE_IDENTITY();
DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);

DECLARE @cm int, @cm2 int, @cw int;
INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC2 Men One', N'ZR2M', 1, 1); SET @cm = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC2 Men Two', 1, 1); SET @cm2 = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm) VALUES (2, N'ZZ RC2 Women One', N'ZR2W', 1, 1); SET @cw = SCOPE_IDENTITY();

DECLARE @pm int, @pm2 int, @pw int, @po int;
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cm); SET @pm = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cm2); SET @pm2 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cw); SET @pw = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@o, @cm); SET @po = SCOPE_IDENTITY();

-- religious persons: a priest (ordained), a brother, a seminarian, a sister, a man of the other diocese, a deleted man
DECLARE @rPriest int, @rBrother int, @rSem int, @rSister int, @rOther int, @rDel int;
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d, N'Zzpaul', N'Zzrctwo Priest', '1970-01-01', @desig, N'0000000000', N'zz.rc2.priest@example.org', N'Line', N'Town', N'00001', @country); SET @rPriest = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPersonSacrament (PersonId, OrdinationDate) VALUES (@rPriest, '1998-06-01');
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d, N'Zzbob', N'Zzrctwo Brother', '1975-01-01', @desig, N'0000000000', N'zz.rc2.brother@example.org', N'Line', N'Town', N'00001', @country); SET @rBrother = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (35, @d, N'Zzsam', N'Zzrctwo Seminarian', '2000-01-01', @desig, N'0000000000', N'zz.rc2.sem@example.org', N'Line', N'Town', N'00001', @country); SET @rSem = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (9, @d, N'Zzmary', N'Zzrctwo Sister', '1980-01-01', @desig, N'0000000000', N'zz.rc2.sister@example.org', N'Line', N'Town', N'00001', @country); SET @rSister = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @o, N'Zzoscar', N'Zzrctwo Other', '1970-01-01', @desig, N'0000000000', N'zz.rc2.other@example.org', N'Line', N'Town', N'00001', @country); SET @rOther = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId, IsDeleted)
VALUES (8, @d, N'Zzdan', N'Zzrctwo Deleted', '1970-01-01', @desig, N'0000000000', N'zz.rc2.deleted@example.org', N'Line', N'Town', N'00001', @country, 1); SET @rDel = SCOPE_IDENTITY();

-- pastors: two of the test diocese in legacy institute A, one in A of the other diocese, one staff user (not a pastor role), one already a member elsewhere
DECLARE @instA int, @instO int, @uP1 int, @uP2 int, @uPO int, @uStaff int, @uP3 int;
INSERT INTO Diocese.Institute (DioceseId, Code, Name, ManageBy) VALUES (@d, N'ZZA', N'ZZ RC2 Legacy Institute', 1); SET @instA = SCOPE_IDENTITY();
INSERT INTO Diocese.Institute (DioceseId, Code, Name, ManageBy) VALUES (@o, N'ZZO', N'ZZ RC2 Legacy Institute Other', 1); SET @instO = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, N'zz.rc2.p1@example.org', 0x00, N'Zzpeter', N'Zzrctwo Pastor', 6); SET @uP1 = SCOPE_IDENTITY();
INSERT INTO Diocese.Person (UserId, DioceseId, InstituteId) VALUES (@uP1, @d, @instA);
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, N'zz.rc2.p2@example.org', 0x00, N'Zzandrew', N'Zzrctwo Associate', 11); SET @uP2 = SCOPE_IDENTITY();
INSERT INTO Diocese.Person (UserId, DioceseId, InstituteId) VALUES (@uP2, @d, @instA);
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@o, N'zz.rc2.po@example.org', 0x00, N'Zzolaf', N'Zzrctwo Pastor Other', 6); SET @uPO = SCOPE_IDENTITY();
INSERT INTO Diocese.Person (UserId, DioceseId, InstituteId) VALUES (@uPO, @o, @instO);
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, N'zz.rc2.staff@example.org', 0x00, N'Zzstan', N'Zzrctwo Staff', 7); SET @uStaff = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, N'zz.rc2.p3@example.org', 0x00, N'Zzjames', N'Zzrctwo Pastor Three', 12); SET @uP3 = SCOPE_IDENTITY();
INSERT INTO Diocese.Person (UserId, DioceseId, InstituteId) VALUES (@uP3, @d, @instA);

-- ===== dbo.usp_CongregationMember_Manage: insert =====
DECLARE @mPriest int, @mSem int, @mSister int, @mPastor int, @mBrother int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @ReligiousPersonId = @rPriest,
    @EntryDate = '1990-09-01', @FirstProfessionDate = '1992-09-01', @PerpetualProfessionDate = '1996-09-01', @MemberStatus = 1, @Notes = N'Note', @CreatedBy = 1;
SELECT @mPriest = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'M1 insert religious man (new id)', @mPriest, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @ReligiousPersonId = @rSem, @MemberStatus = 2, @CreatedBy = 1;
SELECT @mSem = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'M2 insert seminarian on men (new id)', @mSem, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @UserId = @uP3, @CreatedBy = 1;
SELECT @mPastor = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'M3 insert pastor on men (new id)', @mPastor, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pw, @ReligiousPersonId = @rSister, @CreatedBy = 1;
SELECT @mSister = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'M4 insert sister on women (new id)', @mSister, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm2, @ReligiousPersonId = @rPriest, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M5 same person in a second congregation', @v, -99);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm2, @UserId = @uP3, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M6 same pastor in a second congregation', @v, -99);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @ReligiousPersonId = @rSister, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M7 sister on a men''s congregation', @v, -6);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pw, @ReligiousPersonId = @rBrother, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M8 brother on a women''s congregation', @v, -6);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pw, @UserId = @uP1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M9 pastor on a women''s congregation', @v, -6);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @ReligiousPersonId = @rOther, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M10 person of another diocese', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @ReligiousPersonId = @rDel, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M11 deleted person', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @UserId = @uStaff, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M12 user who is not a pastor', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @ReligiousPersonId = @rBrother, @UserId = @uP1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M13 both a person and a pastor', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M14 neither a person nor a pastor', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @ReligiousPersonId = @rBrother,
    @EntryDate = '2000-01-01', @FirstProfessionDate = '1999-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M15 first profession before entry', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @ReligiousPersonId = @rBrother,
    @FirstProfessionDate = '2005-01-01', @PerpetualProfessionDate = '2004-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M16 perpetual before first profession', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pw, @ReligiousPersonId = @rBrother, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M17 presence of the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @o, @CongregationType = 1, @PresenceId = @pm, @ReligiousPersonId = @rOther, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M18 presence of another diocese', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @ReligiousPersonId = @rBrother, @CreatedBy = 1;
SELECT @mBrother = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'M19 insert brother (new id)', @mBrother, 1);

-- ===== update, get =====
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @mBrother, @EntryDate = '2001-01-01',
    @FirstProfessionDate = '2003-01-01', @MemberStatus = 3, @StatusDate = '2024-01-01', @Notes = N'Retired', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M20 update member', @v, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M21 update stored (status 3, status date, notes)', COUNT(1), 1 FROM dbo.CongregationMember WHERE Id = @mBrother AND MemberStatus = 3 AND StatusDate = '2024-01-01' AND Notes = N'Retired' AND UpdatedBy = 1;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @mBrother, @EntryDate = '2001-01-01', @PerpetualProfessionDate = '2000-01-01', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M22 update perpetual before entry', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 2, @Id = @mBrother, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M23 update through the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 2, @DioceseId = @o, @CongregationType = 1, @Id = @mBrother, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M24 update from another diocese', @v, 0);

DELETE FROM @get; INSERT INTO @get EXEC dbo.usp_CongregationMember_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @mPriest;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M25 get priest: kind 1, names, dates, congregation', COUNT(1), 1 FROM @get
WHERE MemberKind = 1 AND FirstName = N'Zzpaul' AND EntryDate = '1990-09-01' AND PerpetualProfessionDate = '1996-09-01' AND Email = N'zz.rc2.priest@example.org' AND CongregationName = N'ZZ RC2 Men One' AND Abbreviation = N'ZR2M';
DELETE FROM @get; INSERT INTO @get EXEC dbo.usp_CongregationMember_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @mPastor;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M26 get pastor: kind 1, user id, e-mail of the account', COUNT(1), 1 FROM @get WHERE MemberKind = 1 AND UserId = @uP3 AND ReligiousPersonId IS NULL AND Email = N'zz.rc2.p3@example.org';
DELETE FROM @none; INSERT INTO @none EXEC dbo.usp_CongregationMember_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 2, @Id = @mPriest;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M27 get through the other type: no row', COUNT(1), 0 FROM @none;
DELETE FROM @none; INSERT INTO @none EXEC dbo.usp_CongregationMember_Manage @ActionId = 4, @DioceseId = @o, @CongregationType = 1, @Id = @mPriest;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M28 get from another diocese: no row', COUNT(1), 0 FROM @none;

-- ===== list =====
PRINT '--- R1 members of pm, default sort: Zzrctwo Brother (kind 2, status 3), Zzrctwo Pastor Three (kind 1, pastor), Zzrctwo Priest (kind 1, 1990/1992/1996), Zzrctwo Seminarian (kind 3, status 2); total 4';
EXEC dbo.usp_CongregationMember_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @PageSize = 100;
PRINT '--- R2 status filter 2: Zzrctwo Seminarian only; total 1';
EXEC dbo.usp_CongregationMember_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @MemberStatus = 2;
PRINT '--- R3 search Zzpet (a pastor who is not a member): no row, total 0; search Zzjam: Zzrctwo Pastor Three, total 1';
EXEC dbo.usp_CongregationMember_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Search = N'Zzpet';
EXEC dbo.usp_CongregationMember_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Search = N'Zzjam';
PRINT '--- R4 sort entryDate descending, page size 1: Zzrctwo Brother (2001-01-01); total 4';
EXEC dbo.usp_CongregationMember_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @SortBy = N'entryDate', @SortDescending = 1, @PageNumber = 1, @PageSize = 1;
PRINT '--- R5 sort kind, descending: Seminarian (3) first; total 4';
EXEC dbo.usp_CongregationMember_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @SortBy = N'kind', @SortDescending = 1, @PageSize = 100;
PRINT '--- M36 list of pm from another diocese: an empty one-column set, then TotalCount 0';
EXEC dbo.usp_CongregationMember_Manage @ActionId = 5, @DioceseId = @o, @CongregationType = 1, @PresenceId = @pm;

-- ===== person options =====
DELETE FROM @opt; INSERT INTO @opt EXEC dbo.usp_CongregationMember_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @Search = N'Zz', @PageSize = 50;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M37 men options: the free pastors P1 and P2 only (members, sister, staff, other diocese, deleted left out)', COUNT(1), 2 FROM @opt;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M38 men options are P1 and P2', COUNT(1), 2 FROM @opt WHERE UserId IN (@uP1, @uP2) AND MemberKind = 1;
DELETE FROM @opt; INSERT INTO @opt EXEC dbo.usp_CongregationMember_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 2, @Search = N'Zz', @PageSize = 50;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M39 women options: none (the sister is a member)', COUNT(1), 0 FROM @opt;

-- ===== delete (unlink), then the freed person is offered again =====
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 2, @Id = @mSister, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M40 delete member', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 2, @Id = @mSister, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M41 delete again: not found', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @mPriest, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M42 delete priest (unlink)', @v, 1);
DELETE FROM @opt; INSERT INTO @opt EXEC dbo.usp_CongregationMember_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 2, @Search = N'Zzmar', @PageSize = 20;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M43 unlinked sister offered again, kind 4', COUNT(1), 1 FROM @opt WHERE ReligiousPersonId = @rSister AND MemberKind = 4;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm2, @ReligiousPersonId = @rPriest, @CreatedBy = 1;
SELECT @mPriest = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'M44 unlinked priest joins another congregation', @mPriest, 1);

-- ===== constraints (XACT_ABORT off so a refused statement does not doom the transaction) =====
SET XACT_ABORT OFF;
BEGIN TRY INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, UserId) VALUES (@pm, @rOther, @uPO); SET @v = 0; END TRY BEGIN CATCH SET @v = ERROR_NUMBER(); END CATCH
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C1 CHECK exactly one person (547)', @v, 547);
BEGIN TRY INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, MemberStatus) VALUES (@pm2, @rSister, 8); SET @v = 0; END TRY BEGIN CATCH SET @v = ERROR_NUMBER(); END CATCH
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C2 CHECK status 1 to 7 (547)', @v, 547);
BEGIN TRY INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, EntryDate, FirstProfessionDate) VALUES (@pm2, @rSister, '2020-01-01', '2019-01-01'); SET @v = 0; END TRY BEGIN CATCH SET @v = ERROR_NUMBER(); END CATCH
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C3 CHECK dates in order (547)', @v, 547);
BEGIN TRY INSERT INTO dbo.CongregationMember (PresenceId, UserId) VALUES (@pm2, @uP3); SET @v = 0; END TRY BEGIN CATCH SET @v = ERROR_NUMBER(); END CATCH
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C4 unique live person key (2601)', @v, 2601);
SET XACT_ABORT ON;

-- ===== presence version 3: MemberCount and the delete guard =====
PRINT '--- P1 presence list (search ZZ RC2, men): Men One MemberCount 3 (brother, seminarian, pastor), Men Two MemberCount 1 (priest); total 2';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Search = N'ZZ RC2';
SELECT @n = (SELECT COUNT(1) FROM dbo.CongregationMember WHERE PresenceId = @pm AND IsDeleted = 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @pm, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P3 presence delete refused with members', @v, -4);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @o, @CongregationType = 1, @Id = @pm, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P4 presence delete from another diocese: not found', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 2, @Id = @pw, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P5 presence delete allowed once the only member was unlinked', @v, 1);
DECLARE @pget TABLE (Id int, CongregationId int, CongregationName nvarchar(250), Abbreviation nvarchar(20), CongregationType tinyint, ProvinceId int, ProvinceName nvarchar(150),
                     ArrivedOn date, Status tinyint, WithdrawnOn date, AgreementSignedOn date, AgreementValidTo date, ContactName nvarchar(150), ContactEmail nvarchar(255),
                     ContactPhone nvarchar(20), Notes nvarchar(max), CanonicalRight tinyint, InstituteForm tinyint, IsClerical bit, HomeDioceseName nvarchar(500),
                     Founder nvarchar(150), FoundedPlace nvarchar(150), FoundedYear smallint, Charism nvarchar(1000), FeastDay nvarchar(100), GeneralateAddress nvarchar(255),
                     GeneralateCity nvarchar(100), GeneralateCountryName nvarchar(200), Website nvarchar(255), HouseCount int, ParishCount int, DocumentCount int, MemberCount int);
INSERT INTO @pget EXEC dbo.usp_CongregationPresence_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @pm;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P6 get MemberCount', MemberCount, @n FROM @pget;

-- ===== Congregation column of the person lists =====
UPDATE dbo.CongregationMember SET MemberStatus = 6 WHERE Id = @mSem;   -- Left The Congregation: shown as diocesan
PRINT '--- L1 religious men list (search Zzrctwo): Zzrctwo Brother -> ZZ RC2 Men One / ZR2M; Zzrctwo Priest -> ZZ RC2 Men Two / NULL; total 2';
EXEC dbo.usp_ReligiousPerson_Manage @ActionId = 5, @DioceseId = @d, @PersonType = 8, @PageSize = 100, @Search = N'Zzrctwo';
PRINT '--- L2 seminarians list: Zzrctwo Seminarian -> NULL (status 6 Left The Congregation shows Diocesan); total 1';
EXEC dbo.usp_ReligiousPerson_Manage @ActionId = 5, @DioceseId = @d, @PersonType = 35, @PageSize = 100, @Search = N'Zzrctwo';
PRINT '--- L3 religious women list: Zzrctwo Sister -> NULL (unlinked); total 1';
EXEC dbo.usp_ReligiousPerson_Manage @ActionId = 5, @DioceseId = @d, @PersonType = 9, @PageSize = 100, @Search = N'Zzrctwo';
PRINT '--- L4 pastors list (search Zz, test diocese): Zzandrew -> NULL, Zzjames -> ZZ RC2 Men One / ZR2M, Zzpeter -> NULL; total 3 (staff not listed)';
EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 100, @Search = N'Zz';

-- ===== request version 3: approval moves the legacy institute's pastors in =====
DECLARE @rq int, @rqW int, @rqO int, @rqN int;
INSERT INTO dbo.CongregationRequest (DioceseId, CongregationType, Name, Status, LegacyInstituteId) VALUES (@d, 1, N'ZZ RC2 Legacy Institute', 1, @instA); SET @rq = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationRequest (DioceseId, CongregationType, Name, Status, LegacyInstituteId) VALUES (@d, 2, N'ZZ RC2 Legacy Women', 1, @instA); SET @rqW = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationRequest (DioceseId, CongregationType, Name, Status) VALUES (@d, 1, N'ZZ RC2 No Legacy', 1); SET @rqN = SCOPE_IDENTITY();
DELETE FROM @ap; INSERT INTO @ap EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = @rq, @UpdatedBy = 1;
SELECT @v = Result, @n = PresenceId FROM @ap; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R1 approve as new (result row unchanged: 1, master, presence)', @v, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R2 the pastors P1 and P2 of the institute became active members of the new presence', COUNT(1), 2 FROM dbo.CongregationMember
WHERE PresenceId = @n AND UserId IN (@uP1, @uP2) AND MemberStatus = 1 AND IsDeleted = 0;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R3 P3 (already a member of Men One) skipped', COUNT(1), 1 FROM dbo.CongregationMember WHERE UserId = @uP3 AND IsDeleted = 0;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R4 the pastor of the other diocese is not moved', COUNT(1), 0 FROM dbo.CongregationMember WHERE UserId = @uPO;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R5 the new presence has exactly 2 members', COUNT(1), 2 FROM dbo.CongregationMember WHERE PresenceId = @n;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R6 InstituteId kept on the pastors', COUNT(1), 3 FROM Diocese.Person WHERE InstituteId = @instA;
DELETE FROM @ap; INSERT INTO @ap EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = @rqW, @UpdatedBy = 1;
SELECT @v = Result, @n = PresenceId FROM @ap; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R7 approve a women''s request with a legacy institute', @v, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R8 no pastor moved into a women''s presence', COUNT(1), 0 FROM dbo.CongregationMember WHERE PresenceId = @n;
DELETE FROM @ap; INSERT INTO @ap EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = @rqN, @UpdatedBy = 1;
SELECT @v = Result, @n = PresenceId FROM @ap; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R9 approve without a legacy institute', @v, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R10 no member added without a legacy institute', COUNT(1), 0 FROM dbo.CongregationMember WHERE PresenceId = @n;
DELETE FROM @ap; INSERT INTO @ap EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = @rq, @UpdatedBy = 1;
SELECT @v = Result FROM @ap; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R11 approve again: not pending (unchanged code)', @v, -97);

PRINT '--- Assertions';
SELECT No, CaseName, Actual, CASE WHEN Positive = 1 THEN N'> 0' ELSE CAST(Expected AS nvarchar(20)) END AS Expected,
       CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN N'Pass' ELSE N'FAIL' END AS Outcome
FROM @log ORDER BY No;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN 1 ELSE 0 END) AS Passed FROM @log;

ROLLBACK TRANSACTION;
GO

-- unknown ActionId (after the rollback: nothing to undo)
BEGIN TRY EXEC dbo.usp_CongregationMember_Manage @ActionId = 99, @DioceseId = 0, @CongregationType = 1; PRINT 'U1 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('U1 Pass: usp_CongregationMember_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ RC2%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC2%') AS LeftoverDioceses,
       (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE LastName LIKE N'Zzrctwo%') AS LeftoverPersons, (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'zz.rc2.%') AS LeftoverUsers,
       (SELECT COUNT(1) FROM dbo.CongregationMember) AS Members;
GO
