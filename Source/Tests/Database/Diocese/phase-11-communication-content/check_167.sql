-- Database check of script 167 (dbo.usp_Circular_Manage: the three security-review fixes of 2026-11-24), Diocese phase 11 / Parish phase 15 step D (Circulars).
-- Everything runs inside ONE transaction that is rolled back at the end: a fictional diocese (Code starting 'CHK167') with main parishes A and B, a sub-parish S of A,
-- accounts of roles 1 and 7, then
--   part 1: the supersede: a direct and a longer cycle refused (-4); a save that sets a supersede holds the owner's application lock to the end of its transaction (the
--           serialisation of two saves of one owner); a stored bad chain (a live circular -> a deleted one -> X <-> Y, written past the procedure) answers -4 to a save
--           and never the MAXRECURSION error, also through the supersede options (13);
--   part 2: the superseding circular (actions 4 and 5): a diocese circular targeted to parish B supersedes an all-parish one. Actions 4 and 5 return result sets of
--           different shapes, which INSERT ... EXEC cannot capture, so this part prints them (labelled, the expected values in the label) and e2e-circulars.ps1 (C-15)
--           asserts the same through the API;
--   part 3: the sub-parish: it sees the all-parish circular (9), its acknowledgment is refused (11: -12, no row stored), a main parish still acknowledges (1); the
--           list row and the Pending Acknowledgment filter are printed as in part 2 (asserted by e2e-circulars.ps1 C-16);
--   part 4: the plan check of the changed paths at 100,000 circulars (as check_165): the update and the insert that set a supersede (lock and chain walk), the list of
--           parish A and of the sub-parish (all sources and pending), the get by id of a superseded circular by a reader.
-- Run: sqlcmd -C -I -b -i check_167.sql (the password through SQLCMDPASSWORD). The result sets end with the case table (every row must say PASS) and the timing table.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @Case TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(300), Actual nvarchar(300));
DECLARE @R TABLE (Result int);
DECLARE @F TABLE (StoredName nvarchar(100), OriginalName nvarchar(255) NULL, ContentType nvarchar(100));
DECLARE @O TABLE (Id int, CircularNumber nvarchar(50), Title nvarchar(200), IssueDate char(10));
DECLARE @NoIds dbo.NewsIdListType, @ParishB dbo.NewsIdListType;
DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
DECLARE @Past datetime2(0) = DATEADD(DAY, -1, @Now);
DECLARE @Bishop int = (SELECT Id FROM dbo.CircularIssuer WHERE DioceseId IS NULL AND Name = N'Bishop');
DECLARE @Decree int = (SELECT Id FROM dbo.CircularCategory WHERE DioceseId IS NULL AND Name = N'Decree');

INSERT INTO dbo.Diocese (Code, Name) VALUES (N'CHK167', N'CHK167 Diocese');
DECLARE @D int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@D, N'CHK167A', N'CHK167 Parish A', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PA int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@D, N'CHK167B', N'CHK167 Parish B', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PB int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@D, @PA, N'CHK167S', N'CHK167 Sub-Parish S', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PS int = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@D, NULL, N'chk167.dadmin@check.local', 0x00, N'D', N'Admin', 1);
DECLARE @UDiocese int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@D, @PA, N'chk167.aadmin@check.local', 0x00, N'A', N'Admin', 1);
DECLARE @UAAdmin int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@D, @PA, N'chk167.astaff@check.local', 0x00, N'A7', N'Staff', 7);
DECLARE @UAStaff int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@D, @PB, N'chk167.bstaff@check.local', 0x00, N'B7', N'Staff', 7);
DECLARE @UBStaff int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@D, @PS, N'chk167.sadmin@check.local', 0x00, N'S', N'Admin', 1);
DECLARE @USAdmin int = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO @ParishB (Id) VALUES (@PB);

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 1: the supersede
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @C1 int, @C2 int, @C3 int;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'One', @IssueDate = '2026-01-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @Status = 1, @PublishAt = @Past, @AllParishes = 1;
SELECT @C1 = Result FROM @R;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'Two', @IssueDate = '2026-01-02',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @SupersedesId = @C1, @Status = 1, @PublishAt = @Past, @AllParishes = 1;
SELECT @C2 = Result FROM @R;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'Three', @IssueDate = '2026-01-03',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @SupersedesId = @C2, @Status = 1, @PublishAt = @Past, @AllParishes = 1;
SELECT @C3 = Result FROM @R;
DECLARE @LockResource nvarchar(255) = CONCAT(N'dbo.Circular.Supersede:', @D, N':0');
DECLARE @LockAfterSave nvarchar(32) = APPLOCK_MODE(N'public', @LockResource, N'Transaction');

DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C1, @Title = N'One', @IssueDate = '2026-01-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @SupersedesId = @C2, @Status = 1, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C1, @Title = N'One', @IssueDate = '2026-01-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @SupersedesId = @C3, @Status = 1, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @Case VALUES (N'Supersede: Two > One, Three > Two saved; One > Two (cycle) and One > Three (longer cycle) refused; the owner''s lock held by the save''s transaction',
    N'> 0, > 0; -4, -4; Exclusive; One supersedes nothing',
    CONCAT(CASE WHEN @C2 > 0 THEN N'> 0' ELSE CAST(@C2 AS nvarchar(10)) END, N', ', CASE WHEN @C3 > 0 THEN N'> 0' ELSE CAST(@C3 AS nvarchar(10)) END, N'; ',
           (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R), N'; ', @LockAfterSave, N'; One supersedes ',
           ISNULL((SELECT CAST(SupersedesId AS nvarchar(10)) FROM dbo.Circular WHERE Id = @C1), N'nothing')));

-- A stored bad chain written past the procedure: L (live) -> Dd (deleted) -> X <-> Y. Before 167 a save superseding L walked the cycle into the MAXRECURSION error 530.
DECLARE @L int, @Dd int, @X int, @Y int, @Z int, @Err nvarchar(200) = N'no error';
INSERT INTO dbo.Circular (DioceseId, ParishId, CircularNumber, Title, IssueDate, IssuedById, CategoryId, ShortDescription, Status, PublishAt, AllParishes, CreatedBy)
VALUES (@D, NULL, N'BAD/X', N'X', '2025-01-01', @Bishop, @Decree, N'S', 2, @Past, 1, @UDiocese);
SET @X = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Circular (DioceseId, ParishId, CircularNumber, Title, IssueDate, IssuedById, CategoryId, ShortDescription, SupersedesId, Status, PublishAt, AllParishes, CreatedBy)
VALUES (@D, NULL, N'BAD/Y', N'Y', '2025-01-02', @Bishop, @Decree, N'S', @X, 2, @Past, 1, @UDiocese);
SET @Y = CAST(SCOPE_IDENTITY() AS int);
UPDATE dbo.Circular SET SupersedesId = @Y WHERE Id = @X;
INSERT INTO dbo.Circular (DioceseId, ParishId, CircularNumber, Title, IssueDate, IssuedById, CategoryId, ShortDescription, SupersedesId, Status, PublishAt, AllParishes, IsDeleted, CreatedBy)
VALUES (@D, NULL, N'BAD/D', N'Dd', '2025-01-03', @Bishop, @Decree, N'S', @X, 2, @Past, 1, 1, @UDiocese);
SET @Dd = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Circular (DioceseId, ParishId, CircularNumber, Title, IssueDate, IssuedById, CategoryId, ShortDescription, SupersedesId, Status, PublishAt, AllParishes, CreatedBy)
VALUES (@D, NULL, N'BAD/L', N'L', '2025-01-04', @Bishop, @Decree, N'S', @Dd, 2, @Past, 1, @UDiocese);
SET @L = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Circular (DioceseId, ParishId, CircularNumber, Title, IssueDate, IssuedById, CategoryId, ShortDescription, Status, PublishAt, AllParishes, CreatedBy)
VALUES (@D, NULL, N'BAD/Z', N'Z', '2025-01-05', @Bishop, @Decree, N'S', 1, @Past, 1, @UDiocese);
SET @Z = CAST(SCOPE_IDENTITY() AS int);

DELETE FROM @R;
BEGIN TRY
    INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @Z, @Title = N'Z', @IssueDate = '2025-01-05',
        @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @SupersedesId = @L, @Status = 1, @PublishAt = @Past, @AllParishes = 1;
    DELETE FROM @O;
    INSERT INTO @O EXEC dbo.usp_Circular_Manage @ActionId = 13, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @ExcludeId = @X;
    INSERT INTO @O EXEC dbo.usp_Circular_Manage @ActionId = 13, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @ExcludeId = @Y;
END TRY
BEGIN CATCH
    SET @Err = CONCAT(N'error ', ERROR_NUMBER());
END CATCH
INSERT INTO @Case VALUES (N'A stored bad chain (L -> deleted -> X <-> Y): a save superseding L is refused, the supersede options of X and Y answer; never the MAXRECURSION error',
    N'-4; no error; Z supersedes nothing', CONCAT((SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R), N'; ', @Err, N'; Z supersedes ',
                                               ISNULL((SELECT CAST(SupersedesId AS nvarchar(10)) FROM dbo.Circular WHERE Id = @Z), N'nothing')));
-- The bad rows leave the later parts alone.
UPDATE dbo.Circular SET SupersedesId = NULL WHERE Id IN (@X, @Y, @Dd, @L);
UPDATE dbo.Circular SET IsDeleted = 1 WHERE Id IN (@X, @Y, @L, @Z);

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 2: the superseding circular is shown only to a caller who may open it
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @Old int, @New int;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'Old For All', @IssueDate = '2026-02-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @IsAcknowledgmentRequired = 1, @AcknowledgmentDueDate = '2099-12-31', @Status = 1,
    @PublishAt = @Past, @AllParishes = 1;
SELECT @Old = Result FROM @R;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'New For B', @IssueDate = '2026-02-02',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @SupersedesId = @Old, @Status = 1, @PublishAt = @Past, @AllParishes = 0, @ParishIds = @ParishB;
SELECT @New = Result FROM @R;
INSERT INTO dbo.CircularFile (CircularId, Kind, OriginalName, StoredName, ContentType, SizeBytes) VALUES (@Old, 2, N'o.pdf', N'chk167-old.pdf', N'application/pdf', 1);
UPDATE dbo.Circular SET Status = 2 WHERE Id IN (@Old, @New);

-- Visibility of the two (action 9 has one shape): parish A sees Old only; parish B sees both; the sub-parish sees Old (all parishes, as News).
DELETE FROM @F;
INSERT INTO @F EXEC dbo.usp_Circular_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @CircularId = @Old, @Kind = 2;
INSERT INTO @F EXEC dbo.usp_Circular_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PS, @CallerId = @USAdmin, @CanManage = 1, @CircularId = @Old, @Kind = 2;
INSERT INTO @Case VALUES (N'Old (all parishes) is visible to parish A and to the sub-parish; New (parish B only) supersedes Old', N'2 visible; New > Old',
    CONCAT((SELECT COUNT(*) FROM @F), N' visible; ', (SELECT CASE WHEN SupersedesId = @Old THEN N'New > Old' ELSE N'not linked' END FROM dbo.Circular WHERE Id = @New)));

SELECT N'Part 2, action 4, parish A reader on Old: expected SupersededById NULL, SupersededByNumber NULL, IsSuperseded 0' AS Label;
EXEC dbo.usp_Circular_Manage @ActionId = 4, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @Id = @Old;
SELECT N'Part 2, action 4, parish B reader on Old: expected SupersededById = New, IsSuperseded 1' AS Label, @New AS NewId;
EXEC dbo.usp_Circular_Manage @ActionId = 4, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 0, @Id = @Old;
SELECT N'Part 2, action 5, parish A manager (diocese source): expected the Old row with IsSuperseded 0' AS Label;
EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Source = 2, @Search = N'Old', @PageNumber = 1, @PageSize = 10;
SELECT N'Part 2, action 5, Diocese manager: expected the Old row with IsSuperseded 1' AS Label;
EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Search = N'Old', @PageNumber = 1, @PageSize = 10;

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 3: the sub-parish does not acknowledge
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PS, @CallerId = @USAdmin, @CanManage = 1, @CircularId = @Old;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PS, @CallerId = @USAdmin, @CanManage = 0, @CircularId = @Old;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @CircularId = @Old;
INSERT INTO @Case VALUES (N'11 acknowledge: the sub-parish (Read/Write) refused -12, a sub-parish reader 0, main parish A 1; no acknowledgment row of the sub-parish',
    N'-12, 0, 1; 0 sub-parish rows, 1 parish A row',
    CONCAT((SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R), N'; ',
           (SELECT COUNT(*) FROM dbo.CircularAcknowledgment WHERE CircularId = @Old AND ParishId = @PS), N' sub-parish rows, ',
           (SELECT COUNT(*) FROM dbo.CircularAcknowledgment WHERE CircularId = @Old AND ParishId = @PA), N' parish A row'));

SELECT N'Part 3, action 5, sub-parish (all sources): expected the Old row with IsAcknowledgmentRequired 0, AcknowledgmentDueDate NULL, AcknowledgedAt NULL, AcknowledgmentStatus 0' AS Label;
EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PS, @CallerId = @USAdmin, @CanManage = 1, @Search = N'Old', @PageNumber = 1, @PageSize = 10;
SELECT N'Part 3, action 5, sub-parish Pending Acknowledgment: expected no row and TotalCount 0' AS Label;
EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PS, @CallerId = @USAdmin, @CanManage = 1, @PendingAcknowledgment = 1, @PageNumber = 1, @PageSize = 10;
SELECT N'Part 3, action 5, parish B Pending Acknowledgment: expected the Old row with AcknowledgmentStatus 2 and TotalCount 1' AS Label;
EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 0, @PendingAcknowledgment = 1, @PageNumber = 1, @PageSize = 10;

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 4: the plan check at 100,000 circulars (the data of check_165, the changed paths)
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @Parishes TABLE (No int PRIMARY KEY, Id int NOT NULL);
DECLARE @i int = 1;
INSERT INTO @Parishes (No, Id) VALUES (0, @PA);
WHILE @i < 100
BEGIN
    INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
    VALUES (@D, CONCAT(N'CHK167P', @i), CONCAT(N'CHK167 Parish ', @i), N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
    INSERT INTO @Parishes (No, Id) VALUES (@i, CAST(SCOPE_IDENTITY() AS int));
    SET @i += 1;
END

DECLARE @Cats TABLE (No int PRIMARY KEY, Id int NOT NULL);
INSERT INTO @Cats (No, Id) SELECT ROW_NUMBER() OVER (ORDER BY Id) - 1, Id FROM dbo.CircularCategory WHERE DioceseId IS NULL AND IsSystem = 1 AND IsDeleted = 0;
DECLARE @English int = (SELECT TOP (1) Id FROM dbo.Language WHERE IsActive = 1 ORDER BY Id);

WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b),
     d AS (SELECT i, DATEADD(DAY, -(i % 7300), DATEADD(DAY, 365, CAST(SYSUTCDATETIME() AS date))) AS IssueDate FROM n)
INSERT INTO dbo.Circular (DioceseId, ParishId, CircularNumber, Title, IssueDate, IssuedById, CategoryId, LanguageId, ShortDescription, IsAcknowledgmentRequired, AcknowledgmentDueDate,
                          Status, PublishAt, IsFeatured, AllParishes, CreatedBy)
SELECT @D,
       CASE WHEN d.i <= 40000 THEN NULL WHEN d.i <= 70000 THEN @PA ELSE (SELECT p.Id FROM @Parishes AS p WHERE p.No = 1 + d.i % 99) END,
       CONCAT(N'B/', d.i), CONCAT(N'Circular ', d.i), d.IssueDate, @Bishop, (SELECT c.Id FROM @Cats AS c WHERE c.No = d.i % 7), CASE WHEN d.i % 2 = 0 THEN @English END, N'S',
       CASE WHEN d.i <= 40000 AND d.i % 5 = 0 THEN 1 ELSE 0 END, CASE WHEN d.i <= 40000 AND d.i % 5 = 0 THEN DATEADD(DAY, 30, d.IssueDate) END,
       1 + d.i % 3, @Past, CASE WHEN d.i % 10 = 0 THEN 1 ELSE 0 END, CASE WHEN d.i <= 20000 THEN 1 ELSE 0 END, @UDiocese
FROM d;

INSERT INTO dbo.CircularParish (CircularId, ParishId)
SELECT x.Id, p.Id
FROM dbo.Circular AS x
INNER JOIN @Parishes AS p ON p.No = x.Id % 100
WHERE x.DioceseId = @D AND x.ParishId IS NULL AND x.AllParishes = 0 AND x.Title LIKE N'Circular %';

INSERT INTO dbo.CircularRole (CircularId, RoleId)
SELECT x.Id, 7 FROM dbo.Circular AS x WHERE x.DioceseId = @D AND x.Title LIKE N'Circular %' AND x.Id % 3 = 0;

-- A chain of 50 diocese circulars (each supersedes the one before), so the cycle check of a save walks 50 rows; one of every ten diocese all-parish circulars is
-- superseded by a circular targeted to one parish (the visibility probes of IsSuperseded).
DECLARE @Chain TABLE (No int PRIMARY KEY, Id int NOT NULL);
INSERT INTO @Chain (No, Id)
SELECT TOP (50) ROW_NUMBER() OVER (ORDER BY x.Id), x.Id FROM dbo.Circular AS x WHERE x.DioceseId = @D AND x.ParishId IS NULL AND x.AllParishes = 0 AND x.Title LIKE N'Circular %' ORDER BY x.Id;
UPDATE x SET SupersedesId = prev.Id FROM dbo.Circular AS x INNER JOIN @Chain AS c ON c.Id = x.Id INNER JOIN @Chain AS prev ON prev.No = c.No - 1;
WITH s AS (SELECT x.Id, ROW_NUMBER() OVER (ORDER BY x.Id) AS No FROM dbo.Circular AS x
           WHERE x.DioceseId = @D AND x.ParishId IS NULL AND x.AllParishes = 1 AND x.Title LIKE N'Circular %' AND x.Id % 10 = 0),
     t AS (SELECT x.Id, ROW_NUMBER() OVER (ORDER BY x.Id) AS No FROM dbo.Circular AS x
           WHERE x.DioceseId = @D AND x.ParishId IS NULL AND x.AllParishes = 0 AND x.Title LIKE N'Circular %' AND x.SupersedesId IS NULL
             AND NOT EXISTS (SELECT 1 FROM @Chain AS c WHERE c.Id = x.Id))
UPDATE x SET SupersedesId = s.Id FROM dbo.Circular AS x INNER JOIN t ON t.Id = x.Id INNER JOIN s ON s.No = t.No;

UPDATE STATISTICS dbo.Circular;
UPDATE STATISTICS dbo.CircularParish;
UPDATE STATISTICS dbo.CircularRole;
UPDATE STATISTICS dbo.CircularAcknowledgment;

DECLARE @Timing TABLE (No int IDENTITY (1, 1), CallName nvarchar(200), Ms int, Reads bigint);
DECLARE @T0 datetime2(7), @R0 bigint, @Warm int = 0;
DECLARE @Top int = (SELECT Id FROM @Chain WHERE No = 50);
DECLARE @Free int = (SELECT MIN(x.Id) FROM dbo.Circular AS x WHERE x.DioceseId = @D AND x.ParishId IS NULL AND x.Title LIKE N'Circular %' AND x.SupersedesId IS NULL
                     AND NOT EXISTS (SELECT 1 FROM dbo.Circular AS s WHERE s.SupersedesId = x.Id) AND NOT EXISTS (SELECT 1 FROM @Chain AS c WHERE c.Id = x.Id));
DECLARE @Superseded int = (SELECT MIN(s.SupersedesId) FROM dbo.Circular AS s INNER JOIN dbo.Circular AS x ON x.Id = s.SupersedesId
                           WHERE s.DioceseId = @D AND x.AllParishes = 1 AND x.Status = 2 AND s.Status = 2
                             AND NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS r WHERE r.CircularId = x.Id));
DECLARE @Saved nvarchar(100) = N'';

-- Each call runs twice; the second (steady state, compiled) is measured.
WHILE @Warm < 2
BEGIN
    DELETE FROM @Timing;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    DELETE FROM @R;
    INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @Free, @Title = N'Supersedes The Chain',
        @IssueDate = '2026-07-01', @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @SupersedesId = @Top, @Status = 1, @PublishAt = @Past,
        @AllParishes = 1;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'Update that supersedes the top of a 50-circular chain (lock and chain walk)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    SET @Saved = CONCAT(@Saved, (SELECT TOP (1) Result FROM @R), N' ');

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    DELETE FROM @R;
    INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'Numbered Superseding', @IssueDate = '2026-07-01',
        @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @SupersedesId = @Top, @Status = 1, @PublishAt = @Past, @AllParishes = 1;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'Insert that supersedes the chain top (lock, checks; refused -4: already superseded)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    SET @Saved = CONCAT(@Saved, (SELECT TOP (1) Result FROM @R), N' ');

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Parish A Read/Write, all sources, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @Source = 2, @PageNumber = 1, @PageSize = 50;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Parish A Read Only role 7, diocese source, page of 50 (IsSuperseded probes)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PS, @CallerId = @USAdmin, @CanManage = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List sub-parish Read/Write, all sources, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PS, @CallerId = @USAdmin, @CanManage = 1, @PendingAcknowledgment = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List sub-parish, pending acknowledgment (none)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @PendingAcknowledgment = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Parish A Read/Write, pending acknowledgment', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 4, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @Id = @Superseded;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'Get by id of a superseded all-parish circular (parish A reader)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SET @Warm += 1;
END

INSERT INTO @Case VALUES (N'Plan part: the update superseding the chain top saved (both runs: the same circular may keep it); the insert refused (already superseded)',
    N'1 -4 1 -4', RTRIM(@Saved));

SELECT No, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'PASS' ELSE N'FAIL' END AS Outcome FROM @Case ORDER BY No;
SELECT No, CallName, Ms, Reads FROM @Timing ORDER BY No;
SELECT (SELECT COUNT(*) FROM dbo.Circular WHERE DioceseId = @D) AS CircularRows,
       (SELECT COUNT(*) FROM dbo.Circular WHERE DioceseId = @D AND SupersedesId IS NOT NULL) AS SupersedingRows;

ROLLBACK TRANSACTION;

-- The unknown ActionId still THROWs 50001.
BEGIN TRY
    EXEC dbo.usp_Circular_Manage @ActionId = 14, @DioceseId = 1, @CallerId = 1;
    SELECT N'Unknown ActionId 14' AS CaseName, N'THROW 50001' AS Expected, N'no error' AS Actual, N'FAIL' AS Outcome;
END TRY
BEGIN CATCH
    SELECT N'Unknown ActionId 14' AS CaseName, N'THROW 50001' AS Expected, CONCAT(N'THROW ', ERROR_NUMBER()) AS Actual,
           CASE WHEN ERROR_NUMBER() = 50001 THEN N'PASS' ELSE N'FAIL' END AS Outcome;
END CATCH
SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Code LIKE N'CHK167%') AS RowsLeftAfterRollback;
