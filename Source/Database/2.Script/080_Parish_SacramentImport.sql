-- The four register imports of the Parish portal: baptism, holy eucharist, confirmation and matrimony (Doc/Migration/ParishPortal/MAPPING.md rows 5.3, 5.6, 5.9
-- and 5.13, phase 5 step E; decisions P26 and P29 to P32). The API reads the uploaded workbook (the shared ExcelWorkbookHelper) and passes every cell as text;
-- this procedure stages the rows of the parish, checks them set-based with the rules of the register forms (each failed rule sets a bit of ErrorFlags; the
-- service turns the bits into catalog messages), and on confirm saves the valid rows in one transaction, the pattern of the staff import (script 075).
-- Replaces the legacy Parish.DataImport_Baptism / _Eucharist / _Confirmation / _Matrimony staging tables and their 28 procedures (every cell varchar, a cursor
-- per row, the step kept in dbo.ImportSettings, the matrimony code checked against "Duplicate Eucharist Code", the eucharist import with no baptism rule, codes
-- from row counts) and the templates of GemBox read from the public wwwroot folder.
--
-- Parish.ImportBatch          the kind check widened to 1..6: 3 baptism, 4 eucharist, 5 confirmation, 6 matrimony (the legacy typeId of the import steps).
-- Parish.SacramentImportRow   one row of the sheet of any of the four registers: the text as typed (cut to the column), the resolved values (the member of the
--                             member code, the spouse member, the gender, the dates), ErrorFlags and the persisted HasError. The columns a register does not use
--                             stay NULL. The person columns hold the person of the register (the groom of a matrimony); the Spouse columns the bride.
--                             Christian name = the baptism name or the confirmation name; FirstPerson / SecondPerson = godfather / godmother, the sponsor, or
--                             witness 1 / witness 2; OtherDate = the date of the first reconciliation.
-- Parish.SacramentImportRowType  the rows of one upload, every cell as text.
--
-- ErrorFlags of a row (one bit per rule; the service names the register's own message): 1 code required (typed codes), 2 code too long (20), 4 code used (in
--   the file, by a live entry of the parish, or by a generated code at confirm), 8 the member code is not a live member of the parish, 16 the member already has
--   a live entry (baptism, eucharist, confirmation: any; matrimony: on the same date) or appears twice in the file, 32 a linked member (or spouse) has no baptism
--   (eucharist, confirmation, matrimony: P31), 64 first name required (the groom's for matrimony), 128 last name required, 256 a name too long (100), 512 gender
--   not Male or Female (baptism, required), 1024 a date of birth not a yyyy-MM-dd date or in the future, 2048 the sacrament date required, 4096 the sacrament
--   date not a yyyy-MM-dd date, 8192 the sacrament date in the future, 16384 the reconciliation date not a date or after the eucharist, 32768 father or mother
--   required (baptism), 65536 baptism name required, 131072 godfather or godmother required (baptism), 262144 place required, 524288 minister required, 1048576
--   a text too long for its column (place, minister, parents, people 150; Christian name 100; book references 20; notations 1000; remarks 500), 2097152 witness 1
--   or witness 2 required (matrimony), 4194304 the bride's first or last name required (matrimony), 8388608 the bride's member code is not a live member of the
--   parish, 16777216 the groom and the bride are the same member, 33554432 a date of birth after the baptism date (baptism) or not before the marriage
--   (matrimony).
--
-- Parish.usp_SacramentImport_Manage, @ActionId in ascending order with no gaps; @Kind selects the register (3 to 6); @ParishId is always the signed-in user's
-- parish:
--   1 = stage (DefaultNumber.One)     replaces the parish's pending upload of the kind with @Rows and checks every row; answers the summary row (BatchId 0:
--                                     parish gone)
--   2 = confirm (Two)                 @BatchId must be the pending upload; the conflicts are checked again; the rows without an error become entries of the
--                                     register (codes from Parish.CodeCounter kinds 4 to 7 with the register prefix when generated; a generated code that a typed
--                                     code already holds skips its row) in one transaction and the upload is deleted; Result 1 with Imported / Skipped, 0 not the
--                                     pending upload, -1 no row without an error
--   3 = discard (Three)               deletes the pending upload; Result 1, 0 none
--   4 = summary (Four)                the pending upload (file, time, uploader, rows, rows with an error, IsAutoCode), or no row
--   5 = rows (Five)                   one page of the pending rows (@HasErrors NULL all, 1 with an error, 0 without; search: prefix of the last or first name or
--                                     the member code; sort rowNo only), then the count
-- Depends on: 059_Parish_ParishSetting.sql, 064_Parish_People.sql, 075_Parish_Import.sql, 076 to 078 (the registers). Safe to run more than once. Run with
-- sqlcmd -I.
-- Volume check (2026-11-12, rolled back): staging 2,000 baptism rows 579 ms, the rows page 150 of the upload 32 + 6 logical reads (16 ms), confirming the 2,000
-- rows 406 ms. The service accepts at most 2,000 rows per upload.

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ImportBatch_Kind' AND definition NOT LIKE N'%6%')
    ALTER TABLE Parish.ImportBatch DROP CONSTRAINT CK_ImportBatch_Kind;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ImportBatch_Kind')
    ALTER TABLE Parish.ImportBatch ADD CONSTRAINT CK_ImportBatch_Kind CHECK (Kind BETWEEN 1 AND 6);
GO

IF OBJECT_ID(N'Parish.SacramentImportRow', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.SacramentImportRow
    (
        BatchId                int            NOT NULL,
        RowNo                  int            NOT NULL,
        Code                   nvarchar(20)   NULL,
        MemberCode             nvarchar(20)   NULL,
        FirstName              nvarchar(100)  NULL,
        MiddleName             nvarchar(100)  NULL,
        LastName               nvarchar(100)  NULL,
        Gender                 nvarchar(20)   NULL,
        DateOfBirth            nvarchar(20)   NULL,
        PlaceOfBirth           nvarchar(150)  NULL,
        FatherName             nvarchar(150)  NULL,
        MotherName             nvarchar(150)  NULL,
        ChristianName          nvarchar(100)  NULL,
        SacramentDate          nvarchar(20)   NULL,
        OtherDate              nvarchar(20)   NULL,
        Place                  nvarchar(150)  NULL,
        MinisterName           nvarchar(150)  NULL,
        FirstPerson            nvarchar(150)  NULL,
        SecondPerson           nvarchar(150)  NULL,
        SpouseMemberCode       nvarchar(20)   NULL,
        SpouseFirstName        nvarchar(100)  NULL,
        SpouseMiddleName       nvarchar(100)  NULL,
        SpouseLastName         nvarchar(100)  NULL,
        SpouseDateOfBirth      nvarchar(20)   NULL,
        SpouseFatherName       nvarchar(150)  NULL,
        SpouseMotherName       nvarchar(150)  NULL,
        BookNumber             nvarchar(20)   NULL,
        BookPage               nvarchar(20)   NULL,
        EntryNumber            nvarchar(20)   NULL,
        Notations              nvarchar(1000) NULL,
        Remarks                nvarchar(500)  NULL,
        MemberId               int            NULL,
        SpouseMemberId         int            NULL,
        GenderValue            tinyint        NULL,
        DateOfBirthValue       date           NULL,
        SpouseDateOfBirthValue date           NULL,
        SacramentDateValue     date           NULL,
        OtherDateValue         date           NULL,
        ErrorFlags             bigint         NOT NULL,
        HasError               AS CAST(CASE WHEN ErrorFlags <> 0 THEN 1 ELSE 0 END AS bit) PERSISTED,
        CONSTRAINT PK_SacramentImportRow PRIMARY KEY CLUSTERED (BatchId, RowNo),
        CONSTRAINT FK_SacramentImportRow_ImportBatch FOREIGN KEY (BatchId) REFERENCES Parish.ImportBatch (Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_SacramentImportRow_Error ON Parish.SacramentImportRow (BatchId, HasError, RowNo);
END
GO

IF TYPE_ID(N'Parish.SacramentImportRowType') IS NULL
    CREATE TYPE Parish.SacramentImportRowType AS TABLE
    (
        RowNo             int           NOT NULL PRIMARY KEY,
        Code              nvarchar(max) NULL,
        MemberCode        nvarchar(max) NULL,
        FirstName         nvarchar(max) NULL,
        MiddleName        nvarchar(max) NULL,
        LastName          nvarchar(max) NULL,
        Gender            nvarchar(max) NULL,
        DateOfBirth       nvarchar(max) NULL,
        PlaceOfBirth      nvarchar(max) NULL,
        FatherName        nvarchar(max) NULL,
        MotherName        nvarchar(max) NULL,
        ChristianName     nvarchar(max) NULL,
        SacramentDate     nvarchar(max) NULL,
        OtherDate         nvarchar(max) NULL,
        Place             nvarchar(max) NULL,
        MinisterName      nvarchar(max) NULL,
        FirstPerson       nvarchar(max) NULL,
        SecondPerson      nvarchar(max) NULL,
        SpouseMemberCode  nvarchar(max) NULL,
        SpouseFirstName   nvarchar(max) NULL,
        SpouseMiddleName  nvarchar(max) NULL,
        SpouseLastName    nvarchar(max) NULL,
        SpouseDateOfBirth nvarchar(max) NULL,
        SpouseFatherName  nvarchar(max) NULL,
        SpouseMotherName  nvarchar(max) NULL,
        BookNumber        nvarchar(max) NULL,
        BookPage          nvarchar(max) NULL,
        EntryNumber       nvarchar(max) NULL,
        Notations         nvarchar(max) NULL,
        Remarks           nvarchar(max) NULL
    );
GO

CREATE OR ALTER PROCEDURE Parish.usp_SacramentImport_Manage
    @ActionId       int,
    @Kind           tinyint,
    @ParishId       int,
    @UserId         int                            = NULL,
    @BatchId        int                            = NULL,
    @FileName       nvarchar(255)                  = NULL,
    @Rows           Parish.SacramentImportRowType READONLY,
    @HasErrors      bit                            = NULL,
    @PageNumber     int                            = 1,
    @PageSize       int                            = 10,
    @Search         nvarchar(100)                  = NULL,
    @SortBy         nvarchar(50)                   = NULL,
    @SortDescending bit                            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Kind NOT BETWEEN 3 AND 6
        THROW 50001, N'Parish.usp_SacramentImport_Manage: unknown @Kind.', 1;

    DECLARE @Baptism tinyint = 3, @Eucharist tinyint = 4, @Confirmation tinyint = 5, @Matrimony tinyint = 6;
    -- The code counter kinds of the registers are the import kinds + 1 (Parish.CodeCounter 4 baptism to 7 matrimony).
    DECLARE @CounterKind tinyint = @Kind + 1;
    DECLARE @DioceseId int, @IsAutoCode bit, @Prefix nvarchar(5), @Today date = CAST(DATEADD(HOUR, 14, SYSUTCDATETIME()) AS date);

    SELECT @DioceseId = p.DioceseId, @IsAutoCode = ISNULL(ps.IsAutomaticCode, 1),
           @Prefix = CASE @Kind WHEN @Baptism THEN ps.BaptismCodePrefix WHEN @Eucharist THEN ps.EucharistCodePrefix WHEN @Confirmation THEN ps.ConfirmationCodePrefix
                                ELSE ps.MatrimonyCodePrefix END
    FROM dbo.Parish AS p
         LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id
    WHERE p.Id = @ParishId AND p.IsDeleted = 0;

    IF @ActionId = 1
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS BatchId;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            -- One pending upload per parish and kind: the key-range lock makes a second upload of the same parish wait.
            DELETE b
            FROM Parish.ImportBatch AS b WITH (UPDLOCK, HOLDLOCK)
            WHERE b.ParishId = @ParishId AND b.Kind = @Kind;

            INSERT INTO Parish.ImportBatch (ParishId, Kind, FileName, CreatedBy) VALUES (@ParishId, @Kind, @FileName, @UserId);
            SET @BatchId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Parish.SacramentImportRow (BatchId, RowNo, Code, MemberCode, FirstName, MiddleName, LastName, Gender, DateOfBirth, PlaceOfBirth, FatherName,
                                                   MotherName, ChristianName, SacramentDate, OtherDate, Place, MinisterName, FirstPerson, SecondPerson, SpouseMemberCode,
                                                   SpouseFirstName, SpouseMiddleName, SpouseLastName, SpouseDateOfBirth, SpouseFatherName, SpouseMotherName, BookNumber,
                                                   BookPage, EntryNumber, Notations, Remarks, MemberId, SpouseMemberId, GenderValue, DateOfBirthValue,
                                                   SpouseDateOfBirthValue, SacramentDateValue, OtherDateValue, ErrorFlags)
            SELECT @BatchId, r.RowNo, LEFT(r.Code, 20), LEFT(r.MemberCode, 20), LEFT(r.FirstName, 100), LEFT(r.MiddleName, 100), LEFT(r.LastName, 100), LEFT(r.Gender, 20),
                   LEFT(r.DateOfBirth, 20), LEFT(r.PlaceOfBirth, 150), LEFT(r.FatherName, 150), LEFT(r.MotherName, 150), LEFT(r.ChristianName, 100),
                   LEFT(r.SacramentDate, 20), LEFT(r.OtherDate, 20), LEFT(r.Place, 150), LEFT(r.MinisterName, 150), LEFT(r.FirstPerson, 150), LEFT(r.SecondPerson, 150),
                   LEFT(r.SpouseMemberCode, 20), LEFT(r.SpouseFirstName, 100), LEFT(r.SpouseMiddleName, 100), LEFT(r.SpouseLastName, 100), LEFT(r.SpouseDateOfBirth, 20),
                   LEFT(r.SpouseFatherName, 150), LEFT(r.SpouseMotherName, 150), LEFT(r.BookNumber, 20), LEFT(r.BookPage, 20), LEFT(r.EntryNumber, 20),
                   LEFT(r.Notations, 1000), LEFT(r.Remarks, 500), m.Id, sm.Id, g.Value, db.Value, sdb.Value, sd.Value, od.Value,
                   CAST(0 AS bigint)
                   + CASE WHEN @IsAutoCode = 0 AND r.Code IS NULL THEN 1 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND LEN(r.Code) > 20 THEN 2 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND r.Code IS NOT NULL AND CASE @Kind
                              WHEN @Baptism THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Eucharist THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Eucharist AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Confirmation THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Confirmation AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              ELSE CASE WHEN EXISTS (SELECT 1 FROM Parish.Matrimony AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END END = 1 THEN 4 ELSE 0 END
                   + CASE WHEN r.MemberCode IS NOT NULL AND m.Id IS NULL THEN 8 ELSE 0 END
                   + CASE WHEN m.Id IS NOT NULL AND CASE @Kind
                              WHEN @Baptism THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.MemberId = m.Id AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Eucharist THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Eucharist AS x WHERE x.MemberId = m.Id AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Confirmation THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Confirmation AS x WHERE x.MemberId = m.Id AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              ELSE CASE WHEN EXISTS (SELECT 1 FROM Parish.Matrimony AS x WHERE x.IsDeleted = 0 AND x.MarriageDate = sd.Value
                                                                AND (x.GroomMemberId IN (m.Id, sm.Id) OR x.BrideMemberId IN (m.Id, sm.Id))) THEN 1 ELSE 0 END END = 1 THEN 16 ELSE 0 END
                   + CASE WHEN @Kind <> @Baptism
                           AND ((m.Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.MemberId = m.Id AND x.IsDeleted = 0)
                                                  AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament AS x WHERE x.MemberId = m.Id AND x.BaptismDate IS NOT NULL))
                                OR (@Kind = @Matrimony AND sm.Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.MemberId = sm.Id AND x.IsDeleted = 0)
                                                                            AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament AS x WHERE x.MemberId = sm.Id AND x.BaptismDate IS NOT NULL)))
                          THEN 32 ELSE 0 END
                   + CASE WHEN r.FirstName IS NULL THEN 64 ELSE 0 END
                   + CASE WHEN r.LastName IS NULL THEN 128 ELSE 0 END
                   + CASE WHEN LEN(r.FirstName) > 100 OR LEN(r.MiddleName) > 100 OR LEN(r.LastName) > 100
                               OR (@Kind = @Matrimony AND (LEN(r.SpouseFirstName) > 100 OR LEN(r.SpouseMiddleName) > 100 OR LEN(r.SpouseLastName) > 100)) THEN 256 ELSE 0 END
                   + CASE WHEN @Kind = @Baptism AND g.Value IS NULL THEN 512 ELSE 0 END
                   + CASE WHEN (@Kind IN (@Baptism, @Matrimony) AND r.DateOfBirth IS NOT NULL AND (db.Value IS NULL OR db.Value > @Today))
                               OR (@Kind = @Matrimony AND r.SpouseDateOfBirth IS NOT NULL AND (sdb.Value IS NULL OR sdb.Value > @Today)) THEN 1024 ELSE 0 END
                   + CASE WHEN r.SacramentDate IS NULL THEN 2048 WHEN sd.Value IS NULL THEN 4096 WHEN sd.Value > @Today THEN 8192 ELSE 0 END
                   + CASE WHEN @Kind = @Eucharist AND r.OtherDate IS NOT NULL AND (od.Value IS NULL OR (sd.Value IS NOT NULL AND od.Value > sd.Value)) THEN 16384 ELSE 0 END
                   + CASE WHEN @Kind = @Baptism AND (r.FatherName IS NULL OR r.MotherName IS NULL) THEN 32768 ELSE 0 END
                   + CASE WHEN @Kind = @Baptism AND r.ChristianName IS NULL THEN 65536 ELSE 0 END
                   + CASE WHEN @Kind = @Baptism AND r.FirstPerson IS NULL AND r.SecondPerson IS NULL THEN 131072 ELSE 0 END
                   + CASE WHEN r.Place IS NULL THEN 262144 ELSE 0 END
                   + CASE WHEN r.MinisterName IS NULL THEN 524288 ELSE 0 END
                   + CASE WHEN LEN(r.Place) > 150 OR LEN(r.MinisterName) > 150 OR LEN(r.PlaceOfBirth) > 150 OR LEN(r.FatherName) > 150 OR LEN(r.MotherName) > 150
                               OR LEN(r.FirstPerson) > 150 OR LEN(r.SecondPerson) > 150 OR LEN(r.SpouseFatherName) > 150 OR LEN(r.SpouseMotherName) > 150
                               OR LEN(r.ChristianName) > 100 OR LEN(r.BookNumber) > 20 OR LEN(r.BookPage) > 20 OR LEN(r.EntryNumber) > 20 OR LEN(r.Notations) > 1000
                               OR LEN(r.Remarks) > 500 OR LEN(r.MemberCode) > 20 OR LEN(r.SpouseMemberCode) > 20 THEN 1048576 ELSE 0 END
                   + CASE WHEN @Kind = @Matrimony AND (r.FirstPerson IS NULL OR r.SecondPerson IS NULL) THEN 2097152 ELSE 0 END
                   + CASE WHEN @Kind = @Matrimony AND (r.SpouseFirstName IS NULL OR r.SpouseLastName IS NULL) THEN 4194304 ELSE 0 END
                   + CASE WHEN @Kind = @Matrimony AND r.SpouseMemberCode IS NOT NULL AND sm.Id IS NULL THEN 8388608 ELSE 0 END
                   + CASE WHEN @Kind = @Matrimony AND m.Id = sm.Id THEN 16777216 ELSE 0 END
                   + CASE WHEN @Kind = @Baptism AND db.Value > sd.Value THEN 33554432
                          WHEN @Kind = @Matrimony AND (db.Value >= sd.Value OR sdb.Value >= sd.Value) THEN 33554432 ELSE 0 END
            FROM @Rows AS r
                 OUTER APPLY (SELECT TOP (1) x.Id FROM Parish.Member AS x WHERE x.ParishId = @ParishId AND x.Code = r.MemberCode AND x.IsDeleted = 0 ORDER BY x.Id) AS m
                 OUTER APPLY (SELECT TOP (1) x.Id FROM Parish.Member AS x
                              WHERE @Kind = @Matrimony AND x.ParishId = @ParishId AND x.Code = r.SpouseMemberCode AND x.IsDeleted = 0 ORDER BY x.Id) AS sm
                 CROSS APPLY (SELECT CAST(CASE r.Gender WHEN N'Male' THEN 0 WHEN N'Female' THEN 1 END AS tinyint) AS Value) AS g
                 CROSS APPLY (SELECT CASE WHEN r.DateOfBirth LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' THEN TRY_CONVERT(date, r.DateOfBirth, 23) END AS Value) AS db
                 CROSS APPLY (SELECT CASE WHEN r.SpouseDateOfBirth LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' THEN TRY_CONVERT(date, r.SpouseDateOfBirth, 23) END AS Value) AS sdb
                 CROSS APPLY (SELECT CASE WHEN r.SacramentDate LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' THEN TRY_CONVERT(date, r.SacramentDate, 23) END AS Value) AS sd
                 CROSS APPLY (SELECT CASE WHEN r.OtherDate LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' THEN TRY_CONVERT(date, r.OtherDate, 23) END AS Value) AS od;

            -- A typed code on two rows of the file.
            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY Code) AS Uses FROM Parish.SacramentImportRow WHERE BatchId = @BatchId AND Code IS NOT NULL AND @IsAutoCode = 0)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 4 WHERE Uses > 1;

            -- A member on two rows of the file (matrimony: the same member on two rows of the same date, as groom or bride).
            WITH People AS (SELECT BatchId, RowNo, MemberId AS PersonId, SacramentDateValue FROM Parish.SacramentImportRow WHERE BatchId = @BatchId AND MemberId IS NOT NULL
                            UNION ALL
                            SELECT BatchId, RowNo, SpouseMemberId, SacramentDateValue FROM Parish.SacramentImportRow WHERE BatchId = @BatchId AND SpouseMemberId IS NOT NULL),
                 Twice AS (SELECT DISTINCT p.RowNo
                           FROM People AS p
                           WHERE EXISTS (SELECT 1 FROM People AS q
                                         WHERE q.PersonId = p.PersonId AND q.RowNo <> p.RowNo
                                           AND (@Kind <> @Matrimony OR q.SacramentDateValue = p.SacramentDateValue)))
            UPDATE r SET r.ErrorFlags = r.ErrorFlags | 16
            FROM Parish.SacramentImportRow AS r
                 INNER JOIN Twice AS t ON t.RowNo = r.RowNo
            WHERE r.BatchId = @BatchId;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SET @ActionId = 4;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @Total int, @Valid int, @LastNumber int;
        DECLARE @Codes TABLE (RowNo int NOT NULL PRIMARY KEY, Code nvarchar(20) NOT NULL);

        BEGIN TRY
            BEGIN TRANSACTION;

            -- The pending upload, locked: a new upload of the parish waits until this confirm ends.
            IF @DioceseId IS NULL OR NOT EXISTS (SELECT 1 FROM Parish.ImportBatch WITH (UPDLOCK, HOLDLOCK) WHERE Id = @BatchId AND ParishId = @ParishId AND Kind = @Kind)
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result, 0 AS Imported, 0 AS Skipped;
                RETURN;
            END

            -- Saves made since the upload: a code or a member taken in the meantime, or a baptism removed, skips the row.
            UPDATE r
            SET r.ErrorFlags = r.ErrorFlags
                   | CASE WHEN @IsAutoCode = 0 AND CASE @Kind
                              WHEN @Baptism THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Eucharist THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Eucharist AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Confirmation THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Confirmation AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              ELSE CASE WHEN EXISTS (SELECT 1 FROM Parish.Matrimony AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END END = 1 THEN 4 ELSE 0 END
                   | CASE WHEN (r.MemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member AS x WHERE x.Id = r.MemberId AND x.IsDeleted = 0))
                               OR (r.SpouseMemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member AS x WHERE x.Id = r.SpouseMemberId AND x.IsDeleted = 0)) THEN 8 ELSE 0 END
                   | CASE WHEN r.MemberId IS NOT NULL AND CASE @Kind
                              WHEN @Baptism THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.MemberId = r.MemberId AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Eucharist THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Eucharist AS x WHERE x.MemberId = r.MemberId AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Confirmation THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Confirmation AS x WHERE x.MemberId = r.MemberId AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              ELSE CASE WHEN EXISTS (SELECT 1 FROM Parish.Matrimony AS x WHERE x.IsDeleted = 0 AND x.MarriageDate = r.SacramentDateValue
                                                                AND (x.GroomMemberId IN (r.MemberId, r.SpouseMemberId) OR x.BrideMemberId IN (r.MemberId, r.SpouseMemberId))) THEN 1 ELSE 0 END END = 1 THEN 16 ELSE 0 END
                   | CASE WHEN @Kind <> @Baptism
                           AND ((r.MemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.MemberId = r.MemberId AND x.IsDeleted = 0)
                                                       AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament AS x WHERE x.MemberId = r.MemberId AND x.BaptismDate IS NOT NULL))
                                OR (r.SpouseMemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.MemberId = r.SpouseMemberId AND x.IsDeleted = 0)
                                                             AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament AS x WHERE x.MemberId = r.SpouseMemberId AND x.BaptismDate IS NOT NULL)))
                          THEN 32 ELSE 0 END
            FROM Parish.SacramentImportRow AS r WITH (UPDLOCK)
            WHERE r.BatchId = @BatchId AND r.ErrorFlags = 0;

            SELECT @Valid = COUNT(1) FROM Parish.SacramentImportRow WHERE BatchId = @BatchId AND ErrorFlags = 0;

            IF @Valid > 0 AND @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @LastNumber = LastNumber = LastNumber + @Valid
                WHERE ParishId = @ParishId AND CodeKind = @CounterKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @LastNumber = @Valid;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @CounterKind, @LastNumber);
                END

                INSERT INTO @Codes (RowNo, Code)
                SELECT RowNo, ISNULL(@Prefix, N'') + CAST(@LastNumber - @Valid + ROW_NUMBER() OVER (ORDER BY RowNo) AS nvarchar(10))
                FROM Parish.SacramentImportRow WHERE BatchId = @BatchId AND ErrorFlags = 0;

                -- A code typed while the parish used manual codes can hold a generated number: that row is skipped, the number stays used.
                UPDATE r SET r.ErrorFlags = r.ErrorFlags | 4
                FROM Parish.SacramentImportRow AS r
                     INNER JOIN @Codes AS c ON c.RowNo = r.RowNo
                WHERE r.BatchId = @BatchId
                  AND CASE @Kind
                          WHEN @Baptism THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.ParishId = @ParishId AND x.Code = c.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                          WHEN @Eucharist THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Eucharist AS x WHERE x.ParishId = @ParishId AND x.Code = c.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                          WHEN @Confirmation THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Confirmation AS x WHERE x.ParishId = @ParishId AND x.Code = c.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                          ELSE CASE WHEN EXISTS (SELECT 1 FROM Parish.Matrimony AS x WHERE x.ParishId = @ParishId AND x.Code = c.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END END = 1;
            END
            ELSE
                INSERT INTO @Codes (RowNo, Code) SELECT RowNo, Code FROM Parish.SacramentImportRow WHERE BatchId = @BatchId AND ErrorFlags = 0;

            SELECT @Total = COUNT(1), @Valid = ISNULL(SUM(CASE WHEN ErrorFlags = 0 THEN 1 ELSE 0 END), 0) FROM Parish.SacramentImportRow WHERE BatchId = @BatchId;

            IF @Valid = 0
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result, 0 AS Imported, @Total AS Skipped;
                RETURN;
            END

            IF @Kind = @Baptism
                INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, MiddleName, LastName, Gender, DateOfBirth, PlaceOfBirth, FatherName, MotherName, BaptismName,
                                            BaptismDate, Place, MinisterName, GodfatherName, GodmotherName, BookNumber, BookPage, EntryNumber, Notations, Remarks, CreatedBy)
                SELECT @ParishId, c.Code, r.MemberId, r.FirstName, r.MiddleName, r.LastName, r.GenderValue, r.DateOfBirthValue, r.PlaceOfBirth, r.FatherName, r.MotherName,
                       r.ChristianName, r.SacramentDateValue, r.Place, r.MinisterName, r.FirstPerson, r.SecondPerson, r.BookNumber, r.BookPage, r.EntryNumber, r.Notations,
                       r.Remarks, @UserId
                FROM Parish.SacramentImportRow AS r INNER JOIN @Codes AS c ON c.RowNo = r.RowNo
                WHERE r.BatchId = @BatchId AND r.ErrorFlags = 0;
            ELSE IF @Kind = @Eucharist
                INSERT INTO Parish.Eucharist (ParishId, Code, MemberId, FirstName, MiddleName, LastName, FatherName, MotherName, EucharistDate, ReconciliationDate, Place,
                                              MinisterName, BookNumber, BookPage, EntryNumber, Notations, Remarks, CreatedBy)
                SELECT @ParishId, c.Code, r.MemberId, r.FirstName, r.MiddleName, r.LastName, r.FatherName, r.MotherName, r.SacramentDateValue, r.OtherDateValue, r.Place,
                       r.MinisterName, r.BookNumber, r.BookPage, r.EntryNumber, r.Notations, r.Remarks, @UserId
                FROM Parish.SacramentImportRow AS r INNER JOIN @Codes AS c ON c.RowNo = r.RowNo
                WHERE r.BatchId = @BatchId AND r.ErrorFlags = 0;
            ELSE IF @Kind = @Confirmation
                INSERT INTO Parish.Confirmation (ParishId, Code, MemberId, FirstName, MiddleName, LastName, FatherName, MotherName, ConfirmationName, ConfirmationDate,
                                                 SponsorName, Place, MinisterName, BookNumber, BookPage, EntryNumber, Notations, Remarks, CreatedBy)
                SELECT @ParishId, c.Code, r.MemberId, r.FirstName, r.MiddleName, r.LastName, r.FatherName, r.MotherName, r.ChristianName, r.SacramentDateValue,
                       r.FirstPerson, r.Place, r.MinisterName, r.BookNumber, r.BookPage, r.EntryNumber, r.Notations, r.Remarks, @UserId
                FROM Parish.SacramentImportRow AS r INNER JOIN @Codes AS c ON c.RowNo = r.RowNo
                WHERE r.BatchId = @BatchId AND r.ErrorFlags = 0;
            ELSE
                INSERT INTO Parish.Matrimony (ParishId, Code, GroomMemberId, GroomFirstName, GroomMiddleName, GroomLastName, GroomDateOfBirth, GroomFatherName,
                                              GroomMotherName, BrideMemberId, BrideFirstName, BrideMiddleName, BrideLastName, BrideDateOfBirth, BrideFatherName,
                                              BrideMotherName, MarriageDate, FirstWitnessName, SecondWitnessName, Place, MinisterName, BookNumber, BookPage, EntryNumber,
                                              Notations, Remarks, CreatedBy)
                SELECT @ParishId, c.Code, r.MemberId, r.FirstName, r.MiddleName, r.LastName, r.DateOfBirthValue, r.FatherName, r.MotherName, r.SpouseMemberId,
                       r.SpouseFirstName, r.SpouseMiddleName, r.SpouseLastName, r.SpouseDateOfBirthValue, r.SpouseFatherName, r.SpouseMotherName, r.SacramentDateValue,
                       r.FirstPerson, r.SecondPerson, r.Place, r.MinisterName, r.BookNumber, r.BookPage, r.EntryNumber, r.Notations, r.Remarks, @UserId
                FROM Parish.SacramentImportRow AS r INNER JOIN @Codes AS c ON c.RowNo = r.RowNo
                WHERE r.BatchId = @BatchId AND r.ErrorFlags = 0;

            DELETE FROM Parish.ImportBatch WHERE Id = @BatchId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Valid AS Imported, @Total - @Valid AS Skipped;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DELETE FROM Parish.ImportBatch WHERE ParishId = @ParishId AND Kind = @Kind;
        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT b.Id AS BatchId, b.FileName, b.CreatedAt AS UploadedAt, CONCAT_WS(N' ', u.FirstName, u.LastName) AS UploadedBy, ISNULL(@IsAutoCode, 1) AS IsAutoCode,
               (SELECT COUNT(1) FROM Parish.SacramentImportRow AS r WHERE r.BatchId = b.Id) AS TotalRows,
               (SELECT COUNT(1) FROM Parish.SacramentImportRow AS r WHERE r.BatchId = b.Id AND r.HasError = 1) AS ErrorRows
        FROM Parish.ImportBatch AS b
             LEFT JOIN dbo.UserDetails AS u ON u.Id = b.CreatedBy
        WHERE b.ParishId = @ParishId AND b.Kind = @Kind;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @PendingId int = (SELECT Id FROM Parish.ImportBatch WHERE ParishId = @ParishId AND Kind = @Kind);
        DECLARE @Like nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        SELECT r.RowNo, r.Code, r.MemberCode, r.FirstName, r.MiddleName, r.LastName, r.SacramentDate, r.SpouseMemberCode, r.SpouseFirstName, r.SpouseLastName,
               r.Place, r.MinisterName, r.ErrorFlags
        FROM Parish.SacramentImportRow AS r
        WHERE r.BatchId = @PendingId
          AND (@HasErrors IS NULL OR r.HasError = @HasErrors)
          AND (@Like IS NULL OR r.LastName LIKE @Like OR r.FirstName LIKE @Like OR r.MemberCode LIKE @Like OR r.SpouseLastName LIKE @Like)
        ORDER BY CASE WHEN @SortDescending = 1 THEN r.RowNo END DESC, r.RowNo
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.SacramentImportRow AS r
        WHERE r.BatchId = @PendingId
          AND (@HasErrors IS NULL OR r.HasError = @HasErrors)
          AND (@Like IS NULL OR r.LastName LIKE @Like OR r.FirstName LIKE @Like OR r.MemberCode LIKE @Like OR r.SpouseLastName LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_SacramentImport_Manage: unknown @ActionId.', 1;
END
GO
