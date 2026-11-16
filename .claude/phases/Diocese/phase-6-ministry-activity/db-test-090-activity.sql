-- Database test of scripts 090 to 093 (Diocese.usp_Program_Manage 1-5, usp_Activity_Manage 1-6, usp_Meeting_Manage 1-10, usp_MinistryGroup_Manage 1-5 and the delete guard of
-- usp_Ministry_Manage): every action and every result code, for all four ministry kinds and for programs, in ONE transaction that is rolled back at the end, with fictional data (a
-- temporary diocese, a second diocese to prove the scope). Nothing is left behind. The THROW cases (unknown action, unknown kind, invalid JSON) run after the rollback because a
-- THROW dooms an open transaction. Row-returning actions with several result sets (get, list, options) are checked through the tables they read and by the counts printed at the
-- end; their shapes are proved through the API by the e2e.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-090-activity.sql      (prints Seq, CaseName, Expected, Actual, Pass; then the summary)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #r (Seq int IDENTITY (1, 1), CaseName nvarchar(160), Expected nvarchar(120), Actual nvarchar(120), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
CREATE TABLE #x (Result int);
CREATE TABLE #xm (Result int, ErrorRow int);
CREATE TABLE #xa (StoredFileName nvarchar(100), OriginalFileName nvarchar(255));
CREATE TABLE #xf (Result int, StoredFileName nvarchar(100));
CREATE TABLE #hd (Id int, Kind tinyint, Name nvarchar(100), EstablishedOn date, IsActive bit, Vision nvarchar(500), Mission nvarchar(500), Description nvarchar(500), CanEdit bit);
GO

DECLARE @d int, @d2 int, @uP int, @uB int, @uA int, @uS int, @uX int, @uO int, @k tinyint, @id int, @id2 int, @r int, @t nvarchar(120), @mn int, @mn2 int, @mnI int, @mnX int,
        @pr int, @pr2 int, @a int, @a2 int, @nk tinyint, @bn nvarchar(100), @bn2 nvarchar(100), @mt int, @at int, @sf nvarchar(100), @n int, @g nvarchar(100), @name nvarchar(100), @oth int;
DECLARE @org nvarchar(200), @orgBad nvarchar(200), @items nvarchar(max), @orgTwice nvarchar(200), @orgOther nvarchar(200), @orgOutsider nvarchar(200), @orgBishop nvarchar(200), @orgS nvarchar(200),
        @itOutsider nvarchar(max), @itInactive nvarchar(max), @itLate nvarchar(max), @fn nvarchar(255), @sn nvarchar(100), @sn2 nvarchar(100);

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Activity Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Activity Other Diocese'); SET @d2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d, N'pastor@zza.local', 0x01, N'Pastor', N'Zed', 6, 1); SET @uP = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d, N'bishop@zza.local', 0x01, N'Bishop', N'Yank', 4, 1); SET @uB = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d, N'admin@zza.local', 0x01, N'Admin', N'Xray', 1, 1); SET @uA = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d, N'staff@zza.local', 0x01, N'Staffer', N'Whisky', 7, 1); SET @uS = SCOPE_IDENTITY();
INSERT INTO Diocese.Staff (UserId, DioceseId, Code) VALUES (@uS, @d, N'ZA1');
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d2, N'other@zza.local', 0x01, N'Pastor', N'Other', 6, 1); SET @uX = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d, N'outsider@zza.local', 0x01, N'Outsider', N'Oscar', 6, 1); SET @uO = SCOPE_IDENTITY();

-- ===== programs =====
DELETE #x; INSERT #x EXEC Diocese.usp_Program_Manage @ActionId = 1, @DioceseId = @d, @Name = N'ZZ Program A', @EstablishedOn = '2010-05-05', @Status = 1, @Vision = N'V', @Mission = N'M', @Description = N'D', @CreatedBy = @uA;
SELECT @pr = Result FROM #x; SET @t = CASE WHEN @pr > 0 THEN N'>0' ELSE CAST(@pr AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'program insert returns an id', N'>0', @t);
SET @t = (SELECT Name + N'|' + CONVERT(nvarchar(10), EstablishedOn, 23) + N'|' + CAST(Status AS nvarchar(2)) + N'|' + CAST(CreatedBy AS nvarchar(20)) FROM Diocese.Program WHERE Id = @pr);
INSERT #r (CaseName, Expected, Actual) VALUES (N'program row saved, CreatedBy stamped', CONCAT(N'ZZ Program A|2010-05-05|1|', @uA), @t);
DELETE #x; INSERT #x EXEC Diocese.usp_Program_Manage @ActionId = 1, @DioceseId = @d, @Name = N'ZZ Program A', @EstablishedOn = '2010-05-05', @Status = 1;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'program insert: same name -> -99', N'-99', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_Program_Manage @ActionId = 1, @DioceseId = @d2, @Name = N'ZZ Program A', @EstablishedOn = '2010-05-05', @Status = 2;
SELECT @r = Result FROM #x; SET @t = CASE WHEN @r > 0 THEN N'>0' ELSE CAST(@r AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'program insert: same name in another diocese is allowed', N'>0', @t);
DELETE #x; INSERT #x EXEC Diocese.usp_Program_Manage @ActionId = 1, @DioceseId = @d, @Name = N'ZZ Program B', @EstablishedOn = '2011-01-01', @Status = 3;
SELECT @pr2 = Result FROM #x;
DELETE #x; INSERT #x EXEC Diocese.usp_Program_Manage @ActionId = 2, @DioceseId = @d, @Id = @pr, @Name = N'ZZ Program A2', @EstablishedOn = '2010-06-06', @Status = 2, @Vision = N'V2', @UpdatedBy = @uP;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'program update -> 1', N'1', @r);
SET @t = (SELECT Name + N'|' + CONVERT(nvarchar(10), EstablishedOn, 23) + N'|' + CAST(Status AS nvarchar(2)) + N'|' + Vision + N'|' + CAST(UpdatedBy AS nvarchar(20)) + N'|' + CAST(CreatedBy AS nvarchar(20)) FROM Diocese.Program WHERE Id = @pr);
INSERT #r (CaseName, Expected, Actual) VALUES (N'program update: values saved, UpdatedBy stamped, CreatedBy kept', CONCAT(N'ZZ Program A2|2010-06-06|2|V2|', @uP, N'|', @uA), @t);
DELETE #x; INSERT #x EXEC Diocese.usp_Program_Manage @ActionId = 2, @DioceseId = @d, @Id = @pr, @Name = N'ZZ Program B', @EstablishedOn = '2010-06-06', @Status = 2;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'program update: name of another program -> -99', N'-99', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_Program_Manage @ActionId = 2, @DioceseId = @d, @Id = @pr, @Name = N'ZZ Program A2', @EstablishedOn = '2010-06-06', @Status = 2;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'program update: its own name is not a duplicate -> 1', N'1', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_Program_Manage @ActionId = 2, @DioceseId = @d, @Id = 0, @Name = N'Nothing', @EstablishedOn = '2010-06-06', @Status = 1;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'program update: unknown id -> 0', N'0', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_Program_Manage @ActionId = 2, @DioceseId = @d2, @Id = @pr, @Name = N'Hijack', @EstablishedOn = '2010-06-06', @Status = 1;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'program update: a program of another diocese -> 0', N'0', @r);
SET @n = (SELECT COUNT(1) FROM Diocese.Program WHERE DioceseId = @d AND IsDeleted = 0);
INSERT #r (CaseName, Expected, Actual) VALUES (N'program count of the diocese', N'2', CAST(@n AS nvarchar(10)));

-- ===== ministries (one per kind) with members =====
DECLARE @mk TABLE (Kind tinyint PRIMARY KEY, MinistryId int);
SET @k = 1;
WHILE @k <= 4
BEGIN
    INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive) VALUES (@d, @k, CONCAT(N'ZZ Body K', @k), '2005-01-01', 1); SET @mn = SCOPE_IDENTITY();
    INSERT INTO @mk VALUES (@k, @mn);
    INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, Status) VALUES (@mn, @uP, 1, '2005-01-01', 1);   -- the pastor: Director, active
    INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, Status) VALUES (@mn, @uS, 8, '2005-01-01', 1);   -- staff: Member, active
    INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, Status) VALUES (@mn, @uA, 5, '2005-01-01', 2);   -- admin: Secretary, INACTIVE member
    SET @k += 1;
END
INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive) VALUES (@d, 2, N'ZZ Inactive Council', '2005-01-01', 0); SET @mnI = SCOPE_IDENTITY();
INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, Status) VALUES (@mnI, @uP, 1, '2005-01-01', 1);
INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive) VALUES (@d2, 2, N'ZZ Other Council', '2005-01-01', 1); SET @mnX = SCOPE_IDENTITY();
INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, Status) VALUES (@mnX, @uX, 1, '2005-01-01', 1);

SET @org = CONCAT(N'[', @uP, N',', @uS, N']');
SET @orgBad = CONCAT(N'[', @uA, N']');
SET @orgTwice = CONCAT(N'[', @uP, N',', @uP, N']');
SET @orgOther = CONCAT(N'[', @uX, N']');
SET @orgOutsider = CONCAT(N'[', @uO, N']');
SET @orgBishop = CONCAT(N'[', @uB, N',', @uA, N']');
SET @orgS = CONCAT(N'[', @uS, N']');
SET @itOutsider = CONCAT(N'[{"Item":"x","ResponsibleUserId":', @uO, N',"Deadline":"2024-07-01"}]');
SET @itInactive = CONCAT(N'[{"Item":"x","ResponsibleUserId":', @uA, N',"Deadline":"2024-07-01"}]');
SET @itLate = CONCAT(N'[{"Item":"x","ResponsibleUserId":', @uP, N',"Deadline":"2024-06-01"}]');

-- ===== activities: the same battery for the four ministry kinds and for a program (kind 6) =====
SET @k = 1;
WHILE @k <= 5
BEGIN
    DECLARE @ok tinyint = CASE WHEN @k = 5 THEN 6 ELSE @k END;
    SET @mn = CASE WHEN @ok = 6 THEN @pr ELSE (SELECT MinistryId FROM @mk WHERE Kind = @ok) END;
    SET @g = CONCAT(N'K', @ok);
    DECLARE @badKind tinyint = CASE WHEN @ok = 6 THEN 1 WHEN @ok = 4 THEN 1 ELSE @ok + 1 END;

    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @ok, @OwnerId = @mn, @Title = N'ZZ Walk', @StartsAt = '2024-03-10T09:30:00', @Status = 1,
        @Objective = N'Obj', @SponsoredBy = N'Sponsor', @ParticipantsMen = 3, @ParticipantsWomen = 4, @ParticipantsChildren = 5, @Expenses = 1234.56, @ResultsAchieved = N'Res', @Organizers = @org, @CreatedBy = @uA;
    SELECT @a = Result FROM #x; SET @t = CASE WHEN @a > 0 THEN N'>0' ELSE CAST(@a AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' activity insert returns an id'), N'>0', @t);
    SET @t = (SELECT Title + N'|' + CONVERT(nvarchar(19), StartsAt, 126) + N'|' + CAST(Expenses AS nvarchar(20)) + N'|' + CAST(ParticipantsChildren AS nvarchar(5)) + N'|' + CAST(CreatedBy AS nvarchar(20)) + N'|' + CAST(DioceseId AS nvarchar(20)) FROM Diocese.Activity WHERE Id = @a);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' activity row saved'), CONCAT(N'ZZ Walk|2024-03-10T09:30:00|1234.56|5|', @uA, N'|', @d), @t);
    SET @t = (SELECT CASE WHEN MinistryId IS NOT NULL AND ProgramId IS NULL THEN N'ministry' WHEN ProgramId IS NOT NULL AND MinistryId IS NULL THEN N'program' ELSE N'bad' END FROM Diocese.Activity WHERE Id = @a);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' activity owner column'), CASE WHEN @ok = 6 THEN N'program' ELSE N'ministry' END, @t);
    SET @n = (SELECT COUNT(1) FROM Diocese.ActivityOrganizer WHERE ActivityId = @a);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' two organizers saved'), N'2', CAST(@n AS nvarchar(5)));

    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @ok, @OwnerId = @mn, @Title = N'ZZ Walk', @StartsAt = '2024-03-10T18:00:00', @Organizers = @org;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: same title, same day -> -99'), N'-99', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @ok, @OwnerId = @mn, @Title = N'ZZ Walk', @StartsAt = '2024-03-11T09:30:00', @Organizers = @org;
    SELECT @a2 = Result FROM #x; SET @t = CASE WHEN @a2 > 0 THEN N'>0' ELSE CAST(@a2 AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: same title another day is allowed'), N'>0', @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @ok, @OwnerId = 0, @Title = N'ZZ Walk', @StartsAt = '2024-03-10T09:30:00', @Organizers = @org;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: owner not found -> 0'), N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = @d2, @OwnerKind = @ok, @OwnerId = @mn, @Title = N'ZZ Walk', @StartsAt = '2024-03-10T09:30:00', @Organizers = @org;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: owner of another diocese -> 0'), N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @ok, @OwnerId = @mn, @Title = N'ZZ Early', @StartsAt = '2001-01-01T09:00:00', @Organizers = @org;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: before the owner was established -> -4'), N'-4', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @ok, @OwnerId = @mn, @Title = N'ZZ NoOrg', @StartsAt = '2024-04-01T09:00:00', @Organizers = N'[]';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: no organizer -> -10'), N'-10', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @ok, @OwnerId = @mn, @Title = N'ZZ NoOrg', @StartsAt = '2024-04-01T09:00:00';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: organizers not given -> -10'), N'-10', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @ok, @OwnerId = @mn, @Title = N'ZZ Twice', @StartsAt = '2024-04-01T09:00:00', @Organizers = @orgTwice;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: the same organizer twice -> -10'), N'-10', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @ok, @OwnerId = @mn, @Title = N'ZZ OtherDio', @StartsAt = '2024-04-01T09:00:00', @Organizers = @orgOther;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: an organizer of another diocese -> -2'), N'-2', @r);
    IF @ok <> 6
    BEGIN
        DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @ok, @OwnerId = @mn, @Title = N'ZZ Inactive Member', @StartsAt = '2024-04-01T09:00:00', @Organizers = @orgBad;
        SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: an INACTIVE member cannot head it -> -2'), N'-2', @r);
        DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @ok, @OwnerId = @mn, @Title = N'ZZ Outsider', @StartsAt = '2024-04-01T09:00:00', @Organizers = @orgOutsider;
        SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: a person who is not a member -> -2'), N'-2', @r);
    END
    ELSE
    BEGIN
        DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @ok, @OwnerId = @mn, @Title = N'ZZ Program Bishop', @StartsAt = '2024-04-01T09:00:00', @Organizers = @orgBishop;
        SELECT @r = Result FROM #x; SET @t = CASE WHEN @r > 0 THEN N'>0' ELSE CAST(@r AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'K6 insert: a program may be headed by the bishop and the administrator', N'>0', @t);
    END

    -- update
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 2, @DioceseId = @d, @OwnerKind = @ok, @Id = @a, @Title = N'ZZ Walk Renamed', @StartsAt = '2024-03-12T10:00:00', @Status = 4, @Expenses = 0.5,
        @Organizers = @orgS, @UpdatedBy = @uP;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update -> 1'), N'1', @r);
    SET @t = (SELECT Title + N'|' + CONVERT(nvarchar(19), StartsAt, 126) + N'|' + CAST(Status AS nvarchar(2)) + N'|' + CAST(Expenses AS nvarchar(20)) + N'|' + CAST(UpdatedBy AS nvarchar(20)) + N'|' + CAST(CreatedBy AS nvarchar(20)) FROM Diocese.Activity WHERE Id = @a);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update: values saved, UpdatedBy stamped, CreatedBy kept'), CONCAT(N'ZZ Walk Renamed|2024-03-12T10:00:00|4|0.50|', @uP, N'|', @uA), @t);
    SET @t = (SELECT STRING_AGG(CAST(UserId AS nvarchar(10)), N',') FROM Diocese.ActivityOrganizer WHERE ActivityId = @a);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update: the organizers are replaced'), CAST(@uS AS nvarchar(10)), @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 2, @DioceseId = @d, @OwnerKind = @ok, @Id = @a, @Title = N'ZZ Walk', @StartsAt = '2024-03-11T09:30:00', @Organizers = @org;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update: title and day of another activity -> -99'), N'-99', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 2, @DioceseId = @d, @OwnerKind = @ok, @Id = @a, @Title = N'ZZ Walk Renamed', @StartsAt = '2024-03-12T10:00:00', @Organizers = @org;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update: its own title and day are not a duplicate -> 1'), N'1', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 2, @DioceseId = @d, @OwnerKind = @ok, @Id = 0, @Title = N'Nothing', @StartsAt = '2024-03-12T10:00:00', @Organizers = @org;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update: unknown id -> 0'), N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 2, @DioceseId = @d2, @OwnerKind = @ok, @Id = @a, @Title = N'Hijack', @StartsAt = '2024-03-12T10:00:00', @Organizers = @org;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update: an activity of another diocese -> 0'), N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 2, @DioceseId = @d, @OwnerKind = @badKind, @Id = @a, @Title = N'Hijack', @StartsAt = '2024-03-12T10:00:00', @Organizers = @org;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update: an activity of another owner kind -> 0'), N'0', @r);

    -- get through the tables it reads, and the guard of delete
    SET @n = (SELECT COUNT(1) FROM Diocese.Activity WHERE DioceseId = @d AND IsDeleted = 0 AND ((@ok = 6 AND ProgramId = @mn) OR (@ok <> 6 AND MinistryId = @mn)));
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' live activities of the owner'), CASE WHEN @ok = 6 THEN N'3' ELSE N'2' END, CAST(@n AS nvarchar(5)));

    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 3, @DioceseId = @d2, @OwnerKind = @ok, @Id = @a2;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' delete: another diocese -> 0'), N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 3, @DioceseId = @d, @OwnerKind = @ok, @Id = @a2, @UpdatedBy = @uP;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' delete -> 1'), N'1', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 3, @DioceseId = @d, @OwnerKind = @ok, @Id = @a2;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' delete: already deleted -> 0'), N'0', @r);
    SET @t = (SELECT CAST(IsDeleted AS nvarchar(2)) + N'|' + CAST(UpdatedBy AS nvarchar(20)) FROM Diocese.Activity WHERE Id = @a2);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' delete is soft, UpdatedBy stamped'), CONCAT(N'1|', @uP), @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @ok, @OwnerId = @mn, @Title = N'ZZ Walk', @StartsAt = '2024-03-11T09:30:00', @Organizers = @org;
    SELECT @r = Result FROM #x; SET @t = CASE WHEN @r > 0 THEN N'>0' ELSE CAST(@r AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' a deleted activity does not block its title and day'), N'>0', @t);

    SET @k += 1;
END

-- an inactive ministry: its activities are read only
DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = 2, @OwnerId = @mnI, @Title = N'ZZ Frozen', @StartsAt = '2024-03-10T09:30:00', @Organizers = @org;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'activity insert: the ministry is inactive -> -7', N'-7', @r);
INSERT INTO Diocese.Activity (DioceseId, MinistryId, Title, StartsAt, Status) VALUES (@d, @mnI, N'ZZ Frozen Seed', '2024-03-10T09:30:00', 1); SET @a = SCOPE_IDENTITY();
DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 2, @DioceseId = @d, @OwnerKind = 2, @Id = @a, @Title = N'ZZ Frozen Seed', @StartsAt = '2024-03-10T09:30:00', @Organizers = @org;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'activity update: the ministry is inactive -> -7', N'-7', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 3, @DioceseId = @d, @OwnerKind = 2, @Id = @a;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'activity delete: the ministry is inactive -> -7', N'-7', @r);
-- the other diocese's activity is invisible to this diocese
INSERT INTO Diocese.Activity (DioceseId, MinistryId, Title, StartsAt, Status) VALUES (@d2, @mnX, N'ZZ Foreign', '2024-03-10T09:30:00', 1); SET @oth = SCOPE_IDENTITY();
DELETE #x; INSERT #x EXEC Diocese.usp_Activity_Manage @ActionId = 3, @DioceseId = @d, @OwnerKind = 2, @Id = @oth;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'activity delete: the other diocese''s activity -> 0', N'0', @r);

-- ===== the delete guard of a program and of a ministry =====
DELETE #x; INSERT #x EXEC Diocese.usp_Program_Manage @ActionId = 3, @DioceseId = @d, @Id = @pr;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'program delete: it has live activities -> -4', N'-4', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_Program_Manage @ActionId = 3, @DioceseId = @d2, @Id = @pr2;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'program delete: another diocese -> 0', N'0', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_Program_Manage @ActionId = 3, @DioceseId = @d, @Id = @pr2, @UpdatedBy = @uP;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'program delete: no activities -> 1', N'1', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_Program_Manage @ActionId = 3, @DioceseId = @d, @Id = @pr2;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'program delete: already deleted -> 0', N'0', @r);
SET @mn = (SELECT MinistryId FROM @mk WHERE Kind = 3);
DELETE #xm; INSERT #xm EXEC Diocese.usp_Ministry_Manage @ActionId = 3, @DioceseId = @d, @Kind = 3, @Id = @mn;
SELECT @r = Result FROM #xm; INSERT #r (CaseName, Expected, Actual) VALUES (N'ministry delete: it has live activities -> -11', N'-11', @r);
SET @n = (SELECT COUNT(1) FROM Diocese.Ministry WHERE Id = @mn AND IsDeleted = 0);
INSERT #r (CaseName, Expected, Actual) VALUES (N'ministry delete refused: the ministry is still live', N'1', CAST(@n AS nvarchar(5)));

-- ===== minutes of meeting: the same battery for the four ministry kinds =====
SET @items = CONCAT(N'[{"Item":"Buy chairs. Quickly | now","ResponsibleUserId":', @uP, N',"Deadline":"2024-06-30"},{"Item":"Book the hall","ResponsibleUserId":', @uS, N',"Deadline":"2024-07-01"}]');
SET @k = 1;
WHILE @k <= 4
BEGIN
    SET @mn = (SELECT MinistryId FROM @mk WHERE Kind = @k);
    SET @nk = CASE WHEN @k = 4 THEN 1 ELSE @k + 1 END;
    SET @mn2 = (SELECT MinistryId FROM @mk WHERE Kind = @nk);
    SET @g = CONCAT(N'K', @k); SET @bn = CONCAT(N'ZZ Board ', @k); SET @bn2 = CONCAT(N'ZZ Board Renamed ', @k);

    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @k, @OwnerId = @mn, @Name = @bn, @Venue = N'Hall', @Attendees = 12, @StartsAt = '2024-06-01T10:00:00',
        @EndsAt = '2024-06-01T12:00:00', @Agenda = N'Ag', @Proceedings = N'Pr', @Remarks = N'Re', @ActionItems = @items, @CreatedBy = @uA;
    SELECT @mt = Result FROM #x; SET @t = CASE WHEN @mt > 0 THEN N'>0' ELSE CAST(@mt AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' meeting insert returns an id'), N'>0', @t);
    SET @t = (SELECT Name + N'|' + CAST(Attendees AS nvarchar(5)) + N'|' + CONVERT(nvarchar(19), StartsAt, 126) + N'|' + CONVERT(nvarchar(19), EndsAt, 126) + N'|' + CAST(CreatedBy AS nvarchar(20)) + N'|' + CAST(DioceseId AS nvarchar(20)) FROM Diocese.MinutesOfMeeting WHERE Id = @mt);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' meeting row saved'), CONCAT(@bn, N'|12|2024-06-01T10:00:00|2024-06-01T12:00:00|', @uA, N'|', @d), @t);
    SET @t = (SELECT STRING_AGG(Item, N'#') WITHIN GROUP (ORDER BY RowNo) FROM Diocese.MeetingActionItem WHERE MeetingId = @mt);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' action items saved in order, a dot and a bar in the text are kept'), N'Buy chairs. Quickly | now#Book the hall', @t);

    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @k, @OwnerId = @mn, @Name = @bn, @Attendees = 1, @StartsAt = '2024-06-02T10:00:00', @EndsAt = '2024-06-02T11:00:00';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: same name in the ministry -> -99'), N'-99', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @nk, @OwnerId = @mn2, @Name = @bn, @Attendees = 1, @StartsAt = '2024-06-02T10:00:00', @EndsAt = '2024-06-02T11:00:00';
    SELECT @r = Result FROM #x; SET @t = CASE WHEN @r > 0 THEN N'>0' ELSE CAST(@r AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: same name in another ministry is allowed'), N'>0', @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @k, @OwnerId = 0, @Name = N'ZZ X', @Attendees = 1, @StartsAt = '2024-06-02T10:00:00', @EndsAt = '2024-06-02T11:00:00';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: ministry not found -> 0'), N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 1, @DioceseId = @d2, @OwnerKind = @k, @OwnerId = @mn, @Name = N'ZZ X', @Attendees = 1, @StartsAt = '2024-06-02T10:00:00', @EndsAt = '2024-06-02T11:00:00';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: ministry of another diocese -> 0'), N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @k, @OwnerId = @mn, @Name = N'ZZ Early', @Attendees = 1, @StartsAt = '2001-06-02T10:00:00', @EndsAt = '2001-06-02T11:00:00';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: before the ministry was established -> -4'), N'-4', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @k, @OwnerId = @mn, @Name = N'ZZ Backwards', @Attendees = 1, @StartsAt = '2024-06-02T10:00:00', @EndsAt = '2024-06-02T10:00:00';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: end not after start -> -3'), N'-3', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @k, @OwnerId = @mn, @Name = N'ZZ Stranger', @Attendees = 1, @StartsAt = '2024-06-02T10:00:00', @EndsAt = '2024-06-02T11:00:00',
        @ActionItems = @itOutsider;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: responsible person is not a member -> -2'), N'-2', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @k, @OwnerId = @mn, @Name = N'ZZ Inactive Member', @Attendees = 1, @StartsAt = '2024-06-02T10:00:00', @EndsAt = '2024-06-02T11:00:00',
        @ActionItems = @itInactive;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: responsible person is an inactive member -> -2'), N'-2', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @k, @OwnerId = @mn, @Name = N'ZZ Late Deadline', @Attendees = 1, @StartsAt = '2024-06-02T10:00:00', @EndsAt = '2024-06-02T11:00:00',
        @ActionItems = @itLate;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' insert: a deadline before the meeting day -> -5'), N'-5', @r);

    -- update: items kept when NULL, replaced when given
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 2, @DioceseId = @d, @OwnerKind = @k, @Id = @mt, @Name = @bn2, @Attendees = 20, @StartsAt = '2024-06-01T10:30:00', @EndsAt = '2024-06-01T12:30:00', @UpdatedBy = @uP;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update (items NULL) -> 1'), N'1', @r);
    SET @n = (SELECT COUNT(1) FROM Diocese.MeetingActionItem WHERE MeetingId = @mt);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update with NULL items keeps them'), N'2', CAST(@n AS nvarchar(5)));
    SET @t = (SELECT Name + N'|' + CAST(Attendees AS nvarchar(5)) + N'|' + CAST(UpdatedBy AS nvarchar(20)) + N'|' + CAST(CreatedBy AS nvarchar(20)) FROM Diocese.MinutesOfMeeting WHERE Id = @mt);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update: values saved, UpdatedBy stamped, CreatedBy kept'), CONCAT(@bn2, N'|20|', @uP, N'|', @uA), @t);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 2, @DioceseId = @d, @OwnerKind = @k, @Id = @mt, @Name = @bn2, @Attendees = 20, @StartsAt = '2024-06-01T10:30:00', @EndsAt = '2024-06-01T12:30:00', @ActionItems = N'[]';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update with [] -> 1'), N'1', @r);
    SET @n = (SELECT COUNT(1) FROM Diocese.MeetingActionItem WHERE MeetingId = @mt);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update with [] clears the items'), N'0', CAST(@n AS nvarchar(5)));
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 2, @DioceseId = @d, @OwnerKind = @k, @Id = @mt, @Name = @bn2, @Attendees = 20, @StartsAt = '2024-06-01T10:30:00', @EndsAt = '2024-06-01T12:30:00', @ActionItems = @items;
    SELECT @r = Result FROM #x; SET @n = (SELECT COUNT(1) FROM Diocese.MeetingActionItem WHERE MeetingId = @mt);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update with items replaces them'), N'1|2', CONCAT(@r, N'|', @n));
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 2, @DioceseId = @d, @OwnerKind = @k, @Id = @mt, @Name = @bn2, @Attendees = 20, @StartsAt = '2024-06-01T10:30:00', @EndsAt = '2024-06-01T12:30:00';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update: its own name is not a duplicate -> 1'), N'1', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 2, @DioceseId = @d, @OwnerKind = @k, @Id = 0, @Name = N'Nothing', @Attendees = 1, @StartsAt = '2024-06-01T10:30:00', @EndsAt = '2024-06-01T12:30:00';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update: unknown id -> 0'), N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 2, @DioceseId = @d2, @OwnerKind = @k, @Id = @mt, @Name = N'Hijack', @Attendees = 1, @StartsAt = '2024-06-01T10:30:00', @EndsAt = '2024-06-01T12:30:00';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update: a meeting of another diocese -> 0'), N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 2, @DioceseId = @d, @OwnerKind = @nk, @Id = @mt, @Name = N'Hijack', @Attendees = 1, @StartsAt = '2024-06-01T10:30:00', @EndsAt = '2024-06-01T12:30:00';
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' update: a meeting of another ministry kind -> 0'), N'0', @r);

    -- attachments: five at most
    SET @n = 1;
    WHILE @n <= 5
    BEGIN
        SET @fn = CONCAT(N'minutes ', @n, N'.pdf'); SET @sn = CONCAT(N'zz-', @k, N'-', @n, N'-', REPLACE(CAST(NEWID() AS nvarchar(40)), N'-', N''));
        DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 7, @DioceseId = @d, @OwnerKind = @k, @Id = @mt, @OriginalFileName = @fn, @StoredFileName = @sn, @SizeBytes = 1000, @CreatedBy = @uA;
        SELECT @r = Result FROM #x; IF @n = 1 SET @at = @r;
        SET @t = CASE WHEN @r > 0 THEN N'>0' ELSE CAST(@r AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' attachment ', @n, N' added'), N'>0', @t);
        SET @n += 1;
    END
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 7, @DioceseId = @d, @OwnerKind = @k, @Id = @mt, @OriginalFileName = N'sixth.pdf', @StoredFileName = N'zz-sixth', @SizeBytes = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' the sixth attachment -> -12'), N'-12', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 7, @DioceseId = @d2, @OwnerKind = @k, @Id = @mt, @OriginalFileName = N'x.pdf', @StoredFileName = N'zz-foreign', @SizeBytes = 1;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' attachment of a meeting of another diocese -> 0'), N'0', @r);
    SET @n = (SELECT COUNT(1) FROM Diocese.MeetingAttachment WHERE MeetingId = @mt);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' five attachments stored'), N'5', CAST(@n AS nvarchar(5)));

    -- the file of an attachment is found only by attachment id AND meeting id AND diocese (the legacy traversal / unscoped delete)
    DELETE #xa; INSERT #xa EXEC Diocese.usp_Meeting_Manage @ActionId = 9, @DioceseId = @d, @OwnerKind = @k, @Id = @mt, @AttachmentId = @at;
    SET @sf = (SELECT TOP (1) StoredFileName FROM #xa); SET @t = CASE WHEN @sf LIKE CONCAT(N'zz-', @k, N'-1-%') THEN N'found' ELSE ISNULL(@sf, N'none') END; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' attachment file found'), N'found', @t);
    DELETE #xa; INSERT #xa EXEC Diocese.usp_Meeting_Manage @ActionId = 9, @DioceseId = @d2, @OwnerKind = @k, @Id = @mt, @AttachmentId = @at;
    SET @t = ISNULL((SELECT TOP (1) StoredFileName FROM #xa), N'none'); INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' attachment file: another diocese -> none'), N'none', @t);
    DELETE #xa; INSERT #xa EXEC Diocese.usp_Meeting_Manage @ActionId = 9, @DioceseId = @d, @OwnerKind = @k, @Id = 0, @AttachmentId = @at;
    SET @t = ISNULL((SELECT TOP (1) StoredFileName FROM #xa), N'none'); INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' attachment file: another meeting id -> none'), N'none', @t);

    -- remove: an attachment of ANOTHER meeting cannot be removed through this meeting (the legacy delete was not limited to the meeting)
    DELETE #xf; INSERT #xf EXEC Diocese.usp_Meeting_Manage @ActionId = 8, @DioceseId = @d, @OwnerKind = @k, @Id = @mt, @AttachmentId = @at;
    SELECT @r = Result, @sf = StoredFileName FROM #xf; SET @t = CONCAT(@r, N'|', CASE WHEN @sf LIKE CONCAT(N'zz-', @k, N'-1-%') THEN N'name' ELSE ISNULL(@sf, N'none') END);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' attachment removed, its stored name returned'), N'1|name', @t);
    DELETE #xf; INSERT #xf EXEC Diocese.usp_Meeting_Manage @ActionId = 8, @DioceseId = @d, @OwnerKind = @k, @Id = @mt, @AttachmentId = @at;
    SELECT @r = Result FROM #xf; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' remove again -> 0'), N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @nk, @OwnerId = @mn2, @Name = N'ZZ Second Meeting', @Attendees = 1, @StartsAt = '2024-06-02T10:00:00', @EndsAt = '2024-06-02T11:00:00';
    SELECT @id2 = Result FROM #x;
    SET @sn2 = CONCAT(N'zz-other-', @k);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 7, @DioceseId = @d, @OwnerKind = @nk, @Id = @id2, @OriginalFileName = N'other.pdf', @StoredFileName = @sn2, @SizeBytes = 1;
    SELECT @id = Result FROM #x;
    DELETE #xf; INSERT #xf EXEC Diocese.usp_Meeting_Manage @ActionId = 8, @DioceseId = @d, @OwnerKind = @k, @Id = @mt, @AttachmentId = @id;
    SELECT @r = Result FROM #xf; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' remove: an attachment of another meeting through this one -> 0 (traversal closed)'), N'0', @r);
    SET @n = (SELECT COUNT(1) FROM Diocese.MeetingAttachment WHERE Id = @id);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' ...and that attachment is still there'), N'1', CAST(@n AS nvarchar(5)));
    DELETE #xf; INSERT #xf (StoredFileName) EXEC Diocese.usp_Meeting_Manage @ActionId = 10, @DioceseId = @d, @OwnerKind = @k, @Id = @mt;
    SET @n = (SELECT COUNT(1) FROM #xf);
    INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' file names of the meeting: four left'), N'4', CAST(@n AS nvarchar(5)));

    -- delete
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 3, @DioceseId = @d2, @OwnerKind = @k, @Id = @mt;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' meeting delete: another diocese -> 0'), N'0', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 3, @DioceseId = @d, @OwnerKind = @k, @Id = @mt, @UpdatedBy = @uP;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' meeting delete -> 1'), N'1', @r);
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 3, @DioceseId = @d, @OwnerKind = @k, @Id = @mt;
    SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' meeting delete: already deleted -> 0'), N'0', @r);

    -- recreate one live meeting for the groups battery below
    DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = @k, @OwnerId = @mn, @Name = N'ZZ Board Final', @Attendees = 8, @StartsAt = '2024-09-01T10:00:00', @EndsAt = '2024-09-01T11:00:00';
    SELECT @r = Result FROM #x; SET @t = CASE WHEN @r > 0 THEN N'>0' ELSE CAST(@r AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (CONCAT(@g, N' a deleted meeting does not block its name'), N'>0', @t);

    SET @k += 1;
END

-- an inactive ministry: its minutes are read only
DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 1, @DioceseId = @d, @OwnerKind = 2, @OwnerId = @mnI, @Name = N'ZZ Frozen', @Attendees = 1, @StartsAt = '2024-06-02T10:00:00', @EndsAt = '2024-06-02T11:00:00';
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'meeting insert: the ministry is inactive -> -7', N'-7', @r);
INSERT INTO Diocese.MinutesOfMeeting (DioceseId, MinistryId, Name, Attendees, StartsAt, EndsAt) VALUES (@d, @mnI, N'ZZ Frozen Seed', 1, '2024-06-02T10:00:00', '2024-06-02T11:00:00'); SET @mt = SCOPE_IDENTITY();
DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 2, @DioceseId = @d, @OwnerKind = 2, @Id = @mt, @Name = N'ZZ Frozen Seed', @Attendees = 1, @StartsAt = '2024-06-02T10:00:00', @EndsAt = '2024-06-02T11:00:00';
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'meeting update: the ministry is inactive -> -7', N'-7', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 3, @DioceseId = @d, @OwnerKind = 2, @Id = @mt;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'meeting delete: the ministry is inactive -> -7', N'-7', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_Meeting_Manage @ActionId = 7, @DioceseId = @d, @OwnerKind = 2, @Id = @mt, @OriginalFileName = N'x.pdf', @StoredFileName = N'zz-frozen', @SizeBytes = 1;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'attachment add: the ministry is inactive -> -7', N'-7', @r);

-- ===== the ministry delete guard on minutes, then success =====
SET @mn = (SELECT MinistryId FROM @mk WHERE Kind = 4);
UPDATE Diocese.Activity SET IsDeleted = 1 WHERE MinistryId = @mn;
DELETE #xm; INSERT #xm EXEC Diocese.usp_Ministry_Manage @ActionId = 3, @DioceseId = @d, @Kind = 4, @Id = @mn;
SELECT @r = Result FROM #xm; INSERT #r (CaseName, Expected, Actual) VALUES (N'ministry delete: no activities but live minutes -> -11', N'-11', @r);
UPDATE Diocese.MinutesOfMeeting SET IsDeleted = 1 WHERE MinistryId = @mn;
DELETE #xm; INSERT #xm EXEC Diocese.usp_Ministry_Manage @ActionId = 3, @DioceseId = @d, @Kind = 4, @Id = @mn, @UpdatedBy = @uP;
SELECT @r = Result FROM #xm; INSERT #r (CaseName, Expected, Actual) VALUES (N'ministry delete: nothing live under it -> 1', N'1', @r);

-- ===== groups: the header (one result set) proves the scoping rules; the list, members, activities and minutes pages have two result sets and are printed below and proved by the e2e =====
DECLARE @gm int = (SELECT MinistryId FROM @mk WHERE Kind = 2);
DELETE #hd; INSERT #hd EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 2, @DioceseId = @d, @CallerId = @uP, @MinistryId = @gm;
SET @t = (SELECT CAST(Kind AS nvarchar(2)) + N'|' + CAST(CanEdit AS nvarchar(2)) FROM #hd WHERE Id = @gm);
INSERT #r (CaseName, Expected, Actual) VALUES (N'group header of an own body: the Director of an active body can edit', N'2|1', @t);
DELETE #hd; INSERT #hd EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 2, @DioceseId = @d, @CallerId = @uP, @MinistryId = @mnI;
SET @t = (SELECT CAST(CanEdit AS nvarchar(2)) FROM #hd WHERE Id = @mnI);
INSERT #r (CaseName, Expected, Actual) VALUES (N'group header: nobody can edit an inactive body', N'0', @t);
DELETE #hd; INSERT #hd EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 2, @DioceseId = @d, @CallerId = @uS, @MinistryId = @gm;
SET @t = (SELECT CAST(CanEdit AS nvarchar(2)) FROM #hd WHERE Id = @gm);
INSERT #r (CaseName, Expected, Actual) VALUES (N'group header: staff is a plain Member, may view but not edit', N'0', @t);
DELETE #hd; INSERT #hd EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 2, @DioceseId = @d, @CallerId = @uA, @MinistryId = @gm;
SET @n = (SELECT COUNT(1) FROM #hd);
INSERT #r (CaseName, Expected, Actual) VALUES (N'group header: an INACTIVE membership shows no group', N'0', CAST(@n AS nvarchar(5)));
DELETE #hd; INSERT #hd EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 2, @DioceseId = @d, @CallerId = @uO, @MinistryId = @gm;
SET @n = (SELECT COUNT(1) FROM #hd);
INSERT #r (CaseName, Expected, Actual) VALUES (N'group header: a body the caller is not in answers as if it did not exist', N'0', CAST(@n AS nvarchar(5)));
DELETE #hd; INSERT #hd EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 2, @DioceseId = @d, @CallerId = @uX, @MinistryId = @mnX;
SET @n = (SELECT COUNT(1) FROM #hd);
INSERT #r (CaseName, Expected, Actual) VALUES (N'group header: a member of another diocese''s body asking this diocese -> none', N'0', CAST(@n AS nvarchar(5)));
DELETE #hd; INSERT #hd EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 2, @DioceseId = @d2, @CallerId = @uP, @MinistryId = @gm;
SET @n = (SELECT COUNT(1) FROM #hd);
INSERT #r (CaseName, Expected, Actual) VALUES (N'group header: this diocese''s body asked as another diocese -> none', N'0', CAST(@n AS nvarchar(5)));
DELETE #hd; INSERT #hd EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 2, @DioceseId = @d, @CallerId = @uP, @MinistryId = 0;
SET @n = (SELECT COUNT(1) FROM #hd);
INSERT #r (CaseName, Expected, Actual) VALUES (N'group header: unknown body -> none', N'0', CAST(@n AS nvarchar(5)));
GO

-- ===== summary and the shapes the API reads (printed for inspection) =====
SELECT Seq, CaseName, Expected, Actual, Pass FROM #r WHERE Pass = 'FAIL' ORDER BY Seq;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Pass = 'FAIL' THEN 1 ELSE 0 END) AS Failed FROM #r;

DECLARE @dd int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE Name = N'ZZ Activity Test Diocese');
DECLARE @caller int = (SELECT TOP (1) Id FROM dbo.UserDetails WHERE Email = N'pastor@zza.local');
DECLARE @m int = (SELECT TOP (1) Id FROM Diocese.Ministry WHERE DioceseId = @dd AND Kind = 2 AND IsActive = 1);
DECLARE @pp int = (SELECT TOP (1) Id FROM Diocese.Program WHERE DioceseId = @dd AND IsDeleted = 0);
DECLARE @act int = (SELECT TOP (1) Id FROM Diocese.Activity WHERE MinistryId = @m AND IsDeleted = 0);
DECLARE @mee int = (SELECT TOP (1) Id FROM Diocese.MinutesOfMeeting WHERE MinistryId = @m AND IsDeleted = 0);
PRINT 'program list'; EXEC Diocese.usp_Program_Manage @ActionId = 5, @DioceseId = @dd, @SortBy = N'status', @SortDescending = 1;
PRINT 'activity get'; EXEC Diocese.usp_Activity_Manage @ActionId = 4, @DioceseId = @dd, @OwnerKind = 2, @Id = @act;
PRINT 'activity list'; EXEC Diocese.usp_Activity_Manage @ActionId = 5, @DioceseId = @dd, @OwnerKind = 2, @OwnerId = @m;
PRINT 'activity options (program)'; EXEC Diocese.usp_Activity_Manage @ActionId = 6, @DioceseId = @dd, @OwnerKind = 6, @OwnerId = @pp, @PageSize = 5;
PRINT 'meeting get'; EXEC Diocese.usp_Meeting_Manage @ActionId = 4, @DioceseId = @dd, @OwnerKind = 2, @Id = @mee;
PRINT 'meeting list'; EXEC Diocese.usp_Meeting_Manage @ActionId = 5, @DioceseId = @dd, @OwnerKind = 2, @OwnerId = @m;
PRINT 'meeting options'; EXEC Diocese.usp_Meeting_Manage @ActionId = 6, @DioceseId = @dd, @OwnerKind = 2, @OwnerId = @m, @PageSize = 5;
PRINT 'groups of the pastor'; EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 1, @DioceseId = @dd, @CallerId = @caller;
PRINT 'groups of a person with none'; EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 1, @DioceseId = @dd, @CallerId = 0;
PRINT 'group members'; EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 3, @DioceseId = @dd, @CallerId = @caller, @MinistryId = @m;
PRINT 'group activities'; EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 4, @DioceseId = @dd, @CallerId = @caller, @MinistryId = @m;
PRINT 'group minutes'; EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 5, @DioceseId = @dd, @CallerId = @caller, @MinistryId = @m;
GO

ROLLBACK TRANSACTION;
GO

-- ===== THROW cases (after the rollback) =====
SET NOCOUNT ON;
CREATE TABLE #t (CaseName nvarchar(120), Expected int, Actual int, Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
BEGIN TRY EXEC Diocese.usp_Program_Manage @ActionId = 9, @DioceseId = 1; END TRY BEGIN CATCH INSERT #t VALUES (N'program: unknown action', 50001, ERROR_NUMBER()); END CATCH
BEGIN TRY EXEC Diocese.usp_Activity_Manage @ActionId = 9, @DioceseId = 1, @OwnerKind = 2; END TRY BEGIN CATCH INSERT #t VALUES (N'activity: unknown action', 50001, ERROR_NUMBER()); END CATCH
BEGIN TRY EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = 1, @OwnerKind = 5; END TRY BEGIN CATCH INSERT #t VALUES (N'activity: unknown owner kind', 50002, ERROR_NUMBER()); END CATCH
BEGIN TRY EXEC Diocese.usp_Activity_Manage @ActionId = 1, @DioceseId = 1, @OwnerKind = 2, @Organizers = N'{"a":1}'; END TRY BEGIN CATCH INSERT #t VALUES (N'activity: organizers is not an array', 50003, ERROR_NUMBER()); END CATCH
BEGIN TRY EXEC Diocese.usp_Meeting_Manage @ActionId = 99, @DioceseId = 1, @OwnerKind = 2; END TRY BEGIN CATCH INSERT #t VALUES (N'meeting: unknown action', 50001, ERROR_NUMBER()); END CATCH
BEGIN TRY EXEC Diocese.usp_Meeting_Manage @ActionId = 1, @DioceseId = 1, @OwnerKind = 6; END TRY BEGIN CATCH INSERT #t VALUES (N'meeting: unknown owner kind (a program has no minutes)', 50002, ERROR_NUMBER()); END CATCH
BEGIN TRY EXEC Diocese.usp_Meeting_Manage @ActionId = 1, @DioceseId = 1, @OwnerKind = 2, @ActionItems = N'not json'; END TRY BEGIN CATCH INSERT #t VALUES (N'meeting: action items is not JSON', 50003, ERROR_NUMBER()); END CATCH
BEGIN TRY EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 9, @DioceseId = 1, @CallerId = 1; END TRY BEGIN CATCH INSERT #t VALUES (N'group: unknown action', 50001, ERROR_NUMBER()); END CATCH
SELECT * FROM #t;
SELECT COUNT(1) AS ThrowCases, SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END) AS ThrowPassed FROM #t;
SELECT COUNT(1) AS LeftOverDioceses FROM dbo.Diocese WHERE Name LIKE N'ZZ Activity%';
SELECT COUNT(1) AS LeftOverActivities FROM Diocese.Activity WHERE Title LIKE N'ZZ%';
GO
