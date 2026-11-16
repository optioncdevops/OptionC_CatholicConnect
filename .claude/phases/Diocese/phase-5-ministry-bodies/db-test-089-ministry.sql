-- Database test of script 089 (Diocese.usp_Ministry_Manage, actions 1 to 9, and Diocese.usp_AssociationProcess_Manage, actions 1 to 6): every action and every result code, for
-- all four kinds, in ONE transaction that is rolled back at the end, with fictional data (a temporary diocese, a second diocese to prove the scope, users of every group). Nothing
-- is left behind. The three THROW cases (unknown action, unknown kind, invalid members JSON) run after the rollback because a THROW dooms an open transaction.
-- The row-returning actions (4 get, 5 list, 6 options) have more than one result set, so their shapes are printed at the end for inspection and proved through the API by the e2e.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-089-ministry.sql      (prints Seq, CaseName, Expected, Actual, Pass; then the summary)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #r (Seq int IDENTITY (1, 1), CaseName nvarchar(160), Expected nvarchar(120), Actual nvarchar(120), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
CREATE TABLE #x (Result int, ErrorRow int);
CREATE TABLE #px (Result int);
GO

DECLARE @d int, @d2 int, @uP int, @uB int, @uA int, @uS int, @uI int, @uX int, @uN int, @k tinyint, @k2 tinyint, @id int, @id2 int, @idX int, @m1 int, @m2 int, @m3 int, @r int, @e int, @t nvarchar(120),
        @json nvarchar(max), @pid1 int, @pid2 int, @n int, @b nvarchar(100), @br nvarchar(100), @s2n nvarchar(100), @wm nvarchar(100), @bm nvarchar(100), @bp nvarchar(100);

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Ministry Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Ministry Other Diocese'); SET @d2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d, N'pastor@zzm.local', 0x01, N'Pastor', N'Zed', 6, 1); SET @uP = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d, N'bishop@zzm.local', 0x01, N'Bishop', N'Yank', 4, 1); SET @uB = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d, N'admin@zzm.local', 0x01, N'Admin', N'Xray', 1, 1); SET @uA = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d, N'staff@zzm.local', 0x01, N'Staffer', N'Whisky', 7, 1); SET @uS = SCOPE_IDENTITY();
INSERT INTO Diocese.Staff (UserId, DioceseId, Code) VALUES (@uS, @d, N'ZS1');
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess, IsActive) VALUES (@d, N'inactive@zzm.local', 0x01, N'Pastor', N'Inactive', 6, 1, 0); SET @uI = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d2, N'other@zzm.local', 0x01, N'Pastor', N'Other', 6, 1); SET @uX = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d, N'nostaffrow@zzm.local', 0x01, N'Nobody', N'Victor', 7, 1); SET @uN = SCOPE_IDENTITY();

-- ===== the same battery for every kind: 1 association, 2 council, 3 commission, 4 community =====
SET @k = 1;
WHILE @k <= 4
BEGIN
    SET @k2 = CASE WHEN @k = 4 THEN 1 ELSE @k + 1 END;
    SELECT @b = CONCAT(N'ZZ Body K', @k), @br = CONCAT(N'ZZ Body Renamed K', @k), @s2n = CONCAT(N'ZZ Second K', @k), @wm = CONCAT(N'ZZ With Members K', @k), @bm = CONCAT(N'ZZ Bad Members K', @k), @bp = CONCAT(N'ZZ Bad Person K', @k);

    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 1, @DioceseId = @d, @Kind = @k, @Name = @b, @EstablishedOn = '2000-01-01', @IsActive = 1, @Vision = N'V', @Mission = N'M', @Description = N'D', @CreatedBy = @uA;
    SELECT @id = Result FROM #x; SET @t = CASE WHEN @id > 0 THEN N'>0' ELSE CAST(@id AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'insert returns an id', N'>0', @t);
    SET @t = (SELECT CAST(Kind AS nvarchar(2)) + N'|' + Name + N'|' + CAST(IsActive AS nvarchar(2)) + N'|' + Vision FROM Diocese.Ministry WHERE Id = @id); INSERT #r (CaseName, Expected, Actual) VALUES (N'row: kind, name, active, vision', CONCAT(@k, N'|', @b, N'|1|V'), @t);
    SET @t = CAST((SELECT CreatedBy FROM Diocese.Ministry WHERE Id = @id) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'CreatedBy stamped from the caller', CAST(@uA AS nvarchar(20)), @t);

    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 1, @DioceseId = @d, @Kind = @k, @Name = @b, @EstablishedOn = '2000-01-01';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'insert: same name, same kind -> -99', N'-99', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 1, @DioceseId = @d, @Kind = @k2, @Name = @b, @EstablishedOn = '2000-01-01';
    SELECT @r = Result FROM #x; SET @t = CASE WHEN @r > 0 THEN N'>0' ELSE CAST(@r AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'insert: same name in another kind is allowed', N'>0', @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 1, @DioceseId = @d2, @Kind = @k, @Name = @b, @EstablishedOn = '2000-01-01';
    SELECT @idX = Result FROM #x; SET @t = CASE WHEN @idX > 0 THEN N'>0' ELSE CAST(@idX AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'insert: same name in another diocese is allowed', N'>0', @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 1, @DioceseId = 0, @Kind = @k, @Name = N'Nobody', @EstablishedOn = '2000-01-01';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'insert: diocese gone -> 0', N'0', @r);

    -- update
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 2, @DioceseId = @d, @Kind = @k, @Id = @id, @Name = @br, @EstablishedOn = '2001-02-03', @IsActive = 1, @Vision = N'V2', @UpdatedBy = @uP;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'update -> 1', N'1', @r);
    SET @t = (SELECT Name + N'|' + CONVERT(nvarchar(10), EstablishedOn, 23) + N'|' + Vision + N'|' + CAST(UpdatedBy AS nvarchar(20)) + N'|' + CAST(CreatedBy AS nvarchar(20)) FROM Diocese.Ministry WHERE Id = @id);
    INSERT #r (CaseName, Expected, Actual) VALUES (N'update: values saved, UpdatedBy stamped, CreatedBy kept', CONCAT(@br, N'|2001-02-03|V2|', @uP, N'|', @uA), @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 1, @DioceseId = @d, @Kind = @k, @Name = @s2n, @EstablishedOn = '2000-01-01';
    SELECT @id2 = Result FROM #x;
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 2, @DioceseId = @d, @Kind = @k, @Id = @id2, @Name = @br, @EstablishedOn = '2000-01-01';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'update: name of another body of the kind -> -99', N'-99', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 2, @DioceseId = @d, @Kind = @k, @Id = @id2, @Name = @s2n, @EstablishedOn = '2000-01-01';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'update: its own name is not a duplicate -> 1', N'1', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 2, @DioceseId = @d, @Kind = @k, @Id = 0, @Name = N'Nothing', @EstablishedOn = '2000-01-01';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'update: unknown id -> 0', N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 2, @DioceseId = @d2, @Kind = @k, @Id = @id, @Name = N'Hijack', @EstablishedOn = '2000-01-01';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'update: a body of another diocese -> 0', N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 2, @DioceseId = @d, @Kind = @k2, @Id = @id, @Name = N'Hijack', @EstablishedOn = '2000-01-01';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'update: a body of another kind -> 0', N'0', @r);

    -- member add (7)
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id, @UserId = @uP, @ManagementRoleId = 1, @DateFrom = '2005-01-01', @Status = 1, @CreatedBy = @uA;
    SELECT @m1 = Result FROM #x; SET @t = CASE WHEN @m1 > 0 THEN N'>0' ELSE CAST(@m1 AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: a pastor as Director', N'>0', @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id, @UserId = @uS, @ManagementRoleId = 8, @DateFrom = '2005-01-01', @Status = 1;
    SELECT @m2 = Result FROM #x; SET @t = CASE WHEN @m2 > 0 THEN N'>0' ELSE CAST(@m2 AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: a staff member as Member', N'>0', @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id, @UserId = @uA, @ManagementRoleId = 5, @DateFrom = '2005-01-01', @Status = 2;
    SELECT @m3 = Result FROM #x; SET @t = CASE WHEN @m3 > 0 THEN N'>0' ELSE CAST(@m3 AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: the administrator as Secretary, status Inactive', N'>0', @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id, @UserId = @uB, @ManagementRoleId = 2, @DateFrom = '2005-01-01', @DateTo = '2006-01-01', @Status = 3;
    SELECT @r = Result FROM #x; SET @t = CASE WHEN @r > 0 THEN N'>0' ELSE CAST(@r AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: the bishop with an exit date and the Exit status', N'>0', @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id, @UserId = @uX, @ManagementRoleId = 8, @DateFrom = '2005-01-01', @Status = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: a person of another diocese -> -2', N'-2', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id, @UserId = @uI, @ManagementRoleId = 8, @DateFrom = '2005-01-01', @Status = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: an inactive account -> -2', N'-2', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id, @UserId = @uN, @ManagementRoleId = 8, @DateFrom = '2005-01-01', @Status = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: a staff-role account that is not in Diocese.Staff -> -2', N'-2', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id, @UserId = @uP, @ManagementRoleId = 99, @DateFrom = '2005-01-01', @Status = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: unknown role -> -3', N'-3', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id, @UserId = @uS, @ManagementRoleId = 3, @DateFrom = '2000-12-31', @Status = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: joined before the establishment date (2001-02-03) -> -4', N'-4', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id, @UserId = @uS, @ManagementRoleId = 3, @DateFrom = '2005-01-01', @DateTo = '2004-01-01', @Status = 3;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: exit before joining -> -5', N'-5', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id, @UserId = @uS, @ManagementRoleId = 3, @DateFrom = '2005-01-01', @Status = 3;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: Exit status without an exit date -> -6', N'-6', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id, @UserId = @uS, @ManagementRoleId = 3, @DateFrom = '2005-01-01', @DateTo = '2006-01-01', @Status = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: an exit date without the Exit status -> -6', N'-6', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id, @UserId = @uP, @ManagementRoleId = 1, @DateFrom = '2006-01-01', @Status = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: the same person in the same role -> -8', N'-8', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id, @UserId = @uP, @ManagementRoleId = 7, @DateFrom = '2006-01-01', @Status = 1;
    SELECT @r = Result FROM #x; SET @t = CASE WHEN @r > 0 THEN N'>0' ELSE CAST(@r AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: the same person in another role is allowed', N'>0', @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = 0, @UserId = @uS, @ManagementRoleId = 3, @DateFrom = '2005-01-01', @Status = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: unknown body -> 0', N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d2, @Kind = @k, @Id = @id, @UserId = @uX, @ManagementRoleId = 3, @DateFrom = '2005-01-01', @Status = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member add: a body of another diocese -> 0', N'0', @r);

    -- member update (8)
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 8, @DioceseId = @d, @Kind = @k, @MemberId = @m2, @UserId = @uS, @ManagementRoleId = 4, @DateFrom = '2005-06-01', @DateTo = '2007-01-01', @Status = 3, @UpdatedBy = @uA;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member update: role and exit -> 1', N'1', @r);
    SET @t = (SELECT CAST(ManagementRoleId AS nvarchar(5)) + N'|' + CONVERT(nvarchar(10), DateTo, 23) + N'|' + CAST(Status AS nvarchar(5)) FROM Diocese.MinistryMember WHERE Id = @m2);
    INSERT #r (CaseName, Expected, Actual) VALUES (N'member update: values saved', N'4|2007-01-01|3', @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 8, @DioceseId = @d, @Kind = @k, @MemberId = @m3, @UserId = @uA, @ManagementRoleId = 5, @DateFrom = '2005-01-01', @Status = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member update: itself is not a duplicate -> 1', N'1', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 8, @DioceseId = @d, @Kind = @k, @MemberId = @m3, @UserId = @uP, @ManagementRoleId = 1, @DateFrom = '2005-01-01', @Status = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member update: onto another member''s person and role -> -8', N'-8', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 8, @DioceseId = @d, @Kind = @k, @MemberId = 0, @UserId = @uP, @ManagementRoleId = 1, @DateFrom = '2005-01-01', @Status = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member update: unknown member -> 0', N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 8, @DioceseId = @d2, @Kind = @k, @MemberId = @m1, @UserId = @uX, @ManagementRoleId = 1, @DateFrom = '2005-01-01', @Status = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member update: a member of another diocese -> 0', N'0', @r);

    -- the list rows through the table (shapes are printed at the end)
    SET @t = (SELECT CAST(COUNT(*) AS nvarchar(5)) FROM Diocese.MinistryMember WHERE MinistryId = @id AND IsDeleted = 0 AND Status = 1);
    INSERT #r (CaseName, Expected, Actual) VALUES (N'active members counted (pastor Director, admin Secretary after the update, pastor role 7)', N'3', @t);

    -- member remove (9)
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 9, @DioceseId = @d, @Kind = @k, @MemberId = @m3, @UpdatedBy = @uA;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member remove -> 1', N'1', @r);
    SET @t = CAST((SELECT IsDeleted FROM Diocese.MinistryMember WHERE Id = @m3) AS nvarchar(5)); INSERT #r (CaseName, Expected, Actual) VALUES (N'member remove: soft deleted', N'1', @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 9, @DioceseId = @d, @Kind = @k, @MemberId = @m3;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member remove: again -> 0', N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 9, @DioceseId = @d2, @Kind = @k, @MemberId = @m1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'member remove: a member of another diocese -> 0', N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id, @UserId = @uA, @ManagementRoleId = 5, @DateFrom = '2005-01-01', @Status = 1;
    SELECT @r = Result FROM #x; SET @t = CASE WHEN @r > 0 THEN N'>0' ELSE CAST(@r AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'a removed role can be given again', N'>0', @t);

    -- an inactive body refuses member changes (-7)
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 2, @DioceseId = @d, @Kind = @k, @Id = @id2, @Name = @s2n, @EstablishedOn = '2000-01-01', @IsActive = 0;
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id2, @UserId = @uS, @ManagementRoleId = 3, @DateFrom = '2005-01-01', @Status = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'inactive body: member add -> -7', N'-7', @r);
    UPDATE Diocese.Ministry SET IsActive = 1 WHERE Id = @id2;
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = @k, @Id = @id2, @UserId = @uS, @ManagementRoleId = 3, @DateFrom = '2005-01-01', @Status = 1;
    SELECT @m1 = Result FROM #x;
    UPDATE Diocese.Ministry SET IsActive = 0 WHERE Id = @id2;
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 8, @DioceseId = @d, @Kind = @k, @MemberId = @m1, @UserId = @uS, @ManagementRoleId = 3, @DateFrom = '2005-01-01', @Status = 2;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'inactive body: member update -> -7', N'-7', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 9, @DioceseId = @d, @Kind = @k, @MemberId = @m1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'inactive body: member remove -> -7', N'-7', @r);
    UPDATE Diocese.Ministry SET IsActive = 1 WHERE Id = @id2;

    -- save with the member list (1, 2)
    SET @json = CONCAT(N'[{"UserId":', @uP, N',"ManagementRoleId":1,"DateFrom":"2005-01-01","Status":1},{"UserId":', @uS, N',"ManagementRoleId":8,"DateFrom":"2005-02-01","Status":1}]');
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 1, @DioceseId = @d, @Kind = @k, @Name = @wm, @EstablishedOn = '2000-01-01', @Members = @json, @CreatedBy = @uA;
    SELECT @id = Result FROM #x; SET @t = CASE WHEN @id > 0 THEN N'>0' ELSE CAST(@id AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'insert with two members -> id', N'>0', @t);
    SET @t = (SELECT CAST(COUNT(*) AS nvarchar(5)) FROM Diocese.MinistryMember WHERE MinistryId = @id AND IsDeleted = 0); INSERT #r (CaseName, Expected, Actual) VALUES (N'insert with members: both saved', N'2', @t);
    SET @json = CONCAT(N'[{"UserId":', @uP, N',"ManagementRoleId":1,"DateFrom":"2005-01-01","Status":1},{"UserId":', @uP, N',"ManagementRoleId":1,"DateFrom":"2005-02-01","Status":1}]');
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 1, @DioceseId = @d, @Kind = @k, @Name = @bm, @EstablishedOn = '2000-01-01', @Members = @json;
    SELECT @r = Result, @e = ErrorRow FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'insert with a repeated person and role -> -8 at row 2', N'-8|2', CONCAT(@r, N'|', @e));
    SET @t = (SELECT CAST(COUNT(*) AS nvarchar(5)) FROM Diocese.Ministry WHERE DioceseId = @d AND Name = @bm); INSERT #r (CaseName, Expected, Actual) VALUES (N'a refused save writes nothing', N'0', @t);
    SET @json = CONCAT(N'[{"UserId":', @uP, N',"ManagementRoleId":1,"DateFrom":"2005-01-01","Status":1},{"UserId":', @uX, N',"ManagementRoleId":8,"DateFrom":"2005-02-01","Status":1}]');
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 1, @DioceseId = @d, @Kind = @k, @Name = @bp, @EstablishedOn = '2000-01-01', @Members = @json;
    SELECT @r = Result, @e = ErrorRow FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'insert with a foreign person -> -2 at row 2', N'-2|2', CONCAT(@r, N'|', @e));

    SELECT @m1 = MIN(Id), @m2 = MAX(Id) FROM Diocese.MinistryMember WHERE MinistryId = @id AND IsDeleted = 0;
    SET @json = CONCAT(N'[{"Id":', @m1, N',"UserId":', @uP, N',"ManagementRoleId":2,"DateFrom":"2005-01-01","Status":1},{"UserId":', @uB, N',"ManagementRoleId":8,"DateFrom":"2005-03-01","Status":1}]');
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 2, @DioceseId = @d, @Kind = @k, @Id = @id, @Name = @wm, @EstablishedOn = '2000-01-01', @Members = @json, @UpdatedBy = @uA;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'update with a member list -> 1', N'1', @r);
    SET @t = CONCAT((SELECT CAST(COUNT(*) AS nvarchar(5)) FROM Diocese.MinistryMember WHERE MinistryId = @id AND IsDeleted = 0), N'|', (SELECT CAST(ManagementRoleId AS nvarchar(5)) FROM Diocese.MinistryMember WHERE Id = @m1),
                    N'|', (SELECT CAST(IsDeleted AS nvarchar(5)) FROM Diocese.MinistryMember WHERE Id = @m2));
    INSERT #r (CaseName, Expected, Actual) VALUES (N'the kept row keeps its id and gets the new role, the omitted row is removed, the new row is added', N'2|2|1', @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 2, @DioceseId = @d, @Kind = @k, @Id = @id, @Name = @wm, @EstablishedOn = '2000-01-01', @Members = NULL;
    SET @t = (SELECT CAST(COUNT(*) AS nvarchar(5)) FROM Diocese.MinistryMember WHERE MinistryId = @id AND IsDeleted = 0); INSERT #r (CaseName, Expected, Actual) VALUES (N'update with NULL members leaves the members alone', N'2', @t);
    SET @json = CONCAT(N'[{"Id":', @m2, N',"UserId":', @uS, N',"ManagementRoleId":8,"DateFrom":"2005-02-01","Status":1}]');
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 2, @DioceseId = @d, @Kind = @k, @Id = @id, @Name = @wm, @EstablishedOn = '2000-01-01', @Members = @json;
    SELECT @r = Result, @e = ErrorRow FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'update with the Id of a removed member -> -10 at row 1', N'-10|1', CONCAT(@r, N'|', @e));
    SET @json = N'[]';
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 2, @DioceseId = @d, @Kind = @k, @Id = @id, @Name = @wm, @EstablishedOn = '2000-01-01', @Members = @json;
    SET @t = (SELECT CAST(COUNT(*) AS nvarchar(5)) FROM Diocese.MinistryMember WHERE MinistryId = @id AND IsDeleted = 0); INSERT #r (CaseName, Expected, Actual) VALUES (N'update with an empty list removes every member', N'0', @t);
    SET @json = CONCAT(N'[{"UserId":', @uP, N',"ManagementRoleId":1,"DateFrom":"1999-01-01","Status":1}]');
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 2, @DioceseId = @d, @Kind = @k, @Id = @id, @Name = @wm, @EstablishedOn = '2000-01-01', @Members = @json;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'update with a member joined before the establishment date -> -4', N'-4', @r);

    -- delete
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 3, @DioceseId = @d2, @Kind = @k, @Id = @id;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'delete: a body of another diocese -> 0', N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 3, @DioceseId = @d, @Kind = @k, @Id = @id, @UpdatedBy = @uA;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'delete -> 1', N'1', @r);
    SET @t = CONCAT((SELECT CAST(IsDeleted AS nvarchar(5)) FROM Diocese.Ministry WHERE Id = @id), N'|', (SELECT CAST(COUNT(*) AS nvarchar(5)) FROM Diocese.MinistryMember WHERE MinistryId = @id AND IsDeleted = 0));
    INSERT #r (CaseName, Expected, Actual) VALUES (N'delete: soft, the members go with it', N'1|0', @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 3, @DioceseId = @d, @Kind = @k, @Id = @id;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'delete: again -> 0', N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 1, @DioceseId = @d, @Kind = @k, @Name = @wm, @EstablishedOn = '2000-01-01';
    SELECT @r = Result FROM #x; SET @t = CASE WHEN @r > 0 THEN N'>0' ELSE CAST(@r AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'a deleted name can be used again', N'>0', @t);

    SET @k = @k + 1;
END

-- ===== association settings: the groups an association refuses =====
DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 1, @DioceseId = @d, @Kind = 1, @Name = N'ZZ Lay Only', @EstablishedOn = '2000-01-01', @AllowPriestNun = 0, @AllowStaff = 1;
SELECT @id = Result FROM #x;
DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = 1, @Id = @id, @UserId = @uP, @ManagementRoleId = 8, @DateFrom = '2005-01-01', @Status = 1;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'association that refuses clergy: a pastor -> -2', N'-2', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = 1, @Id = @id, @UserId = @uS, @ManagementRoleId = 8, @DateFrom = '2005-01-01', @Status = 1;
SELECT @r = Result FROM #x; SET @t = CASE WHEN @r > 0 THEN N'>0' ELSE CAST(@r AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'association that refuses clergy: a staff member is allowed', N'>0', @t);
SELECT @m1 = Id FROM Diocese.MinistryMember WHERE MinistryId = @id AND UserId = @uS AND IsDeleted = 0;
SET @json = CONCAT(N'[{"Id":', @m1, N',"UserId":', @uS, N',"ManagementRoleId":8,"DateFrom":"2005-01-01","Status":1}]');
DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 2, @DioceseId = @d, @Kind = 1, @Id = @id, @Name = N'ZZ Lay Only', @EstablishedOn = '2000-01-01', @AllowPriestNun = 1, @AllowStaff = 0, @Members = @json;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'association now refusing staff: a staff member already in the list (same row) is not re-checked -> 1', N'1', @r);
SET @json = CONCAT(N'[{"Id":', @m1, N',"UserId":', @uS, N',"ManagementRoleId":8,"DateFrom":"2005-01-01","Status":1},{"UserId":', @uS, N',"ManagementRoleId":3,"DateFrom":"2005-01-01","Status":1}]');
DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 2, @DioceseId = @d, @Kind = 1, @Id = @id, @Name = N'ZZ Lay Only', @EstablishedOn = '2000-01-01', @AllowPriestNun = 1, @AllowStaff = 0, @Members = @json;
SELECT @r = Result, @e = ErrorRow FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'association refusing staff: a new row for a staff member -> -2 at row 2', N'-2|2', CONCAT(@r, N'|', @e));DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = 1, @Id = @id, @UserId = @uN, @ManagementRoleId = 3, @DateFrom = '2005-01-01', @Status = 1;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'association that refuses staff: another staff-role account -> -2', N'-2', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = 1, @Id = @id, @UserId = @uA, @ManagementRoleId = 3, @DateFrom = '2005-01-01', @Status = 1;
SELECT @r = Result FROM #x; SET @t = CASE WHEN @r > 0 THEN N'>0' ELSE CAST(@r AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'association that refuses staff: the administrator is always allowed', N'>0', @t);
DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 1, @DioceseId = @d, @Kind = 2, @Name = N'ZZ Council Flags', @EstablishedOn = '2000-01-01', @AllowPriestNun = 0, @AllowStaff = 0;
SELECT @id2 = Result FROM #x;
SET @t = (SELECT CAST(AllowPriestNun AS nvarchar(2)) + CAST(AllowStaff AS nvarchar(2)) FROM Diocese.Ministry WHERE Id = @id2); INSERT #r (CaseName, Expected, Actual) VALUES (N'the settings apply to associations only: a council stores both as allowed', N'11', @t);

-- ===== association process =====
DELETE #px; INSERT #px EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 1, @DioceseId = @d, @MinistryId = @id, @Title = N'Step One', @Description = N'First, with a comma, and <b>markup</b>.', @CreatedBy = @uA;
SELECT @pid1 = Result FROM #px; SET @t = CASE WHEN @pid1 > 0 THEN N'>0' ELSE CAST(@pid1 AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'process insert -> id', N'>0', @t);
SET @t = (SELECT Description + N'|' + CAST(IsActive AS nvarchar(2)) FROM Diocese.AssociationProcess WHERE Id = @pid1); INSERT #r (CaseName, Expected, Actual) VALUES (N'process: description saved as typed (commas and markup kept), inactive', N'First, with a comma, and <b>markup</b>.|0', @t);
DELETE #px; INSERT #px EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 1, @DioceseId = @d, @MinistryId = @id, @Title = N'Step One', @Description = N'dup';
SELECT @r = Result FROM #px; INSERT #r (CaseName, Expected, Actual) VALUES (N'process insert: same title -> -99', N'-99', @r);
DELETE #px; INSERT #px EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 1, @DioceseId = @d, @MinistryId = @id, @Title = N'Step Two', @Description = N'Second';
SELECT @pid2 = Result FROM #px; SET @t = CASE WHEN @pid2 > 0 THEN N'>0' ELSE CAST(@pid2 AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'process insert: a second title', N'>0', @t);
DELETE #px; INSERT #px EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 1, @DioceseId = @d, @MinistryId = @id2, @Title = N'Not An Association', @Description = N'x';
SELECT @r = Result FROM #px; INSERT #r (CaseName, Expected, Actual) VALUES (N'process insert: the body is a council -> 0', N'0', @r);
DELETE #px; INSERT #px EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 1, @DioceseId = @d2, @MinistryId = @id, @Title = N'Hijack', @Description = N'x';
SELECT @r = Result FROM #px; INSERT #r (CaseName, Expected, Actual) VALUES (N'process insert: an association of another diocese -> 0', N'0', @r);
DELETE #px; INSERT #px EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 2, @DioceseId = @d, @MinistryId = @id, @Id = @pid2, @Title = N'Step Two Renamed', @Description = N'Second v2', @UpdatedBy = @uA;
SELECT @r = Result FROM #px; INSERT #r (CaseName, Expected, Actual) VALUES (N'process update -> 1', N'1', @r);
DELETE #px; INSERT #px EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 2, @DioceseId = @d, @MinistryId = @id, @Id = @pid2, @Title = N'Step One', @Description = N'x';
SELECT @r = Result FROM #px; INSERT #r (CaseName, Expected, Actual) VALUES (N'process update: title of another process -> -99', N'-99', @r);
DELETE #px; INSERT #px EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 2, @DioceseId = @d, @MinistryId = @id, @Id = 0, @Title = N'Nothing', @Description = N'x';
SELECT @r = Result FROM #px; INSERT #r (CaseName, Expected, Actual) VALUES (N'process update: unknown id -> 0', N'0', @r);
CREATE TABLE #pl (Id int, MinistryId int, Title nvarchar(150), Description nvarchar(4000), IsActive bit, CreatedAt datetime2(3));
INSERT #pl EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 4, @DioceseId = @d, @MinistryId = @id;
SET @t = (SELECT CAST(COUNT(*) AS nvarchar(5)) FROM #pl); INSERT #r (CaseName, Expected, Actual) VALUES (N'process list: both processes', N'2', @t);
DELETE #px; INSERT #px EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 5, @DioceseId = @d, @MinistryId = @id, @Id = @pid1, @UpdatedBy = @uA;
SELECT @r = Result FROM #px; INSERT #r (CaseName, Expected, Actual) VALUES (N'process activate -> 1', N'1', @r);
DELETE #px; INSERT #px EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 5, @DioceseId = @d, @MinistryId = @id, @Id = @pid2;
SELECT @r = Result FROM #px; INSERT #r (CaseName, Expected, Actual) VALUES (N'process activate another -> 1', N'1', @r);
SET @t = CONCAT((SELECT CAST(IsActive AS nvarchar(2)) FROM Diocese.AssociationProcess WHERE Id = @pid1), (SELECT CAST(IsActive AS nvarchar(2)) FROM Diocese.AssociationProcess WHERE Id = @pid2));
INSERT #r (CaseName, Expected, Actual) VALUES (N'process: only one is active at a time', N'01', @t);
DELETE #px; INSERT #px EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 5, @DioceseId = @d, @MinistryId = @id, @Id = 0;
SELECT @r = Result FROM #px; INSERT #r (CaseName, Expected, Actual) VALUES (N'process activate: unknown id -> 0', N'0', @r);
DELETE #px; INSERT #px EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 3, @DioceseId = @d, @MinistryId = @id, @Id = @pid2;
SELECT @r = Result FROM #px; INSERT #r (CaseName, Expected, Actual) VALUES (N'process delete: the active one -> -4', N'-4', @r);
DELETE #px; INSERT #px EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 3, @DioceseId = @d, @MinistryId = @id, @Id = @pid1, @UpdatedBy = @uA;
SELECT @r = Result FROM #px; INSERT #r (CaseName, Expected, Actual) VALUES (N'process delete: an inactive one -> 1', N'1', @r);
DELETE #px; INSERT #px EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 3, @DioceseId = @d, @MinistryId = @id, @Id = @pid1;
SELECT @r = Result FROM #px; INSERT #r (CaseName, Expected, Actual) VALUES (N'process delete: again -> 0', N'0', @r);
DELETE #px; INSERT #px EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 6, @DioceseId = @d, @MinistryId = @id, @Id = @pid2, @UpdatedBy = @uA;
SELECT @r = Result FROM #px; INSERT #r (CaseName, Expected, Actual) VALUES (N'process deactivate -> 1', N'1', @r);
SET @t = CAST((SELECT IsActive FROM Diocese.AssociationProcess WHERE Id = @pid2) AS nvarchar(2)); INSERT #r (CaseName, Expected, Actual) VALUES (N'process deactivate: saved', N'0', @t);
DELETE #pl; INSERT #pl EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 4, @DioceseId = @d2, @MinistryId = @id;
SET @t = (SELECT CAST(COUNT(*) AS nvarchar(5)) FROM #pl); INSERT #r (CaseName, Expected, Actual) VALUES (N'process list: an association of another diocese -> nothing', N'0', @t);
DELETE #x; INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 3, @DioceseId = @d, @Kind = 1, @Id = @id;
SET @t = (SELECT CAST(COUNT(*) AS nvarchar(5)) FROM Diocese.AssociationProcess WHERE MinistryId = @id AND IsDeleted = 0); INSERT #r (CaseName, Expected, Actual) VALUES (N'deleting the association removes its processes', N'0', @t);

-- ===== shapes of the multi-result actions: printed =====
DECLARE @shapeD int = @d;
INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn) VALUES (@shapeD, 2, N'ZZ Shape Council', '2000-01-01');
SET @id = SCOPE_IDENTITY();
INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom) VALUES (@id, @uP, 1, '2005-01-01'), (@id, @uS, 8, '2005-01-01');
PRINT '--- action 4 (get): expect 1 body row (Id, Kind, Name, EstablishedOn, IsActive, Vision, Mission, Description, AllowPriestNun, AllowStaff) then 2 member rows';
EXEC Diocese.usp_Ministry_Manage @ActionId = 4, @DioceseId = @d, @Kind = 2, @Id = @id;
PRINT '--- action 5 (list, search ZZ Sh): expect the page row with DirectorNames = Pastor Zed and ActiveMemberCount 2, then TotalCount 1';
EXEC Diocese.usp_Ministry_Manage @ActionId = 5, @DioceseId = @d, @Kind = 2, @Search = N'ZZ Sh', @PageNumber = 1, @PageSize = 10;
PRINT '--- action 6 (options, search Pa): expect 8 management roles, then Pastor Zed (Clergy) only (not the inactive pastor, not another diocese)';
EXEC Diocese.usp_Ministry_Manage @ActionId = 6, @DioceseId = @d, @Kind = 2, @Search = N'Pa', @PageSize = 10;

SELECT Seq, CaseName, Expected, Actual, Pass FROM #r ORDER BY Seq;
SELECT COUNT(*) AS Cases, SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Pass = 'FAIL' THEN 1 ELSE 0 END) AS Failed FROM #r;
GO

ROLLBACK TRANSACTION;
GO

-- ===== after the rollback: the THROW cases =====
SET NOCOUNT ON;
CREATE TABLE #t (CaseName nvarchar(120), Expected int, Actual int, Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
DECLARE @n int;
BEGIN TRY EXEC Diocese.usp_Ministry_Manage @ActionId = 10, @DioceseId = 1, @Kind = 1; SET @n = 0; END TRY BEGIN CATCH SET @n = ERROR_NUMBER(); END CATCH
INSERT #t VALUES (N'ministry: unknown ActionId throws 50001', 50001, @n);
BEGIN TRY EXEC Diocese.usp_Ministry_Manage @ActionId = 5, @DioceseId = 1, @Kind = 9; SET @n = 0; END TRY BEGIN CATCH SET @n = ERROR_NUMBER(); END CATCH
INSERT #t VALUES (N'ministry: unknown Kind throws 50002', 50002, @n);
BEGIN TRY EXEC Diocese.usp_Ministry_Manage @ActionId = 1, @DioceseId = 1, @Kind = 1, @Name = N'x', @EstablishedOn = '2000-01-01', @Members = N'{"a":1}'; SET @n = 0; END TRY BEGIN CATCH SET @n = ERROR_NUMBER(); END CATCH
INSERT #t VALUES (N'ministry: members that are not a JSON array throw 50003', 50003, @n);
BEGIN TRY EXEC Diocese.usp_Ministry_Manage @ActionId = 1, @DioceseId = 1, @Kind = 1, @Name = N'x', @EstablishedOn = '2000-01-01', @Members = N'not json'; SET @n = 0; END TRY BEGIN CATCH SET @n = ERROR_NUMBER(); END CATCH
INSERT #t VALUES (N'ministry: invalid members JSON throws 50003', 50003, @n);
BEGIN TRY EXEC Diocese.usp_AssociationProcess_Manage @ActionId = 7, @DioceseId = 1, @MinistryId = 1; SET @n = 0; END TRY BEGIN CATCH SET @n = ERROR_NUMBER(); END CATCH
INSERT #t VALUES (N'process: unknown ActionId throws 50001', 50001, @n);
SELECT * FROM #t;
SELECT COUNT(*) AS LeftOverMinistries FROM Diocese.Ministry WHERE Name LIKE N'ZZ %';
SELECT COUNT(*) AS LeftOverDioceses FROM dbo.Diocese WHERE Name LIKE N'ZZ Ministry%';
GO
