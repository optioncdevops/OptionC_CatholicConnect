-- The Baptism register of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 5.1, 5.2, 5.10 and 5.17, phase 5 step A; decisions P16 and P29 to P32).
-- Replaces the legacy dbo.BaptismDetails (identity key only, IsDeleted NULL in every row, parish and pastor names copied in, request state on the row),
-- [Parish].[SaveBaptismDetails] (code = prefix + count of rows + 1, no parish check on update or delete, no transaction for its two writes),
-- [Parish].[FetchBaptismDetails] (whole six-month list sorted on a formatted date string, any entry readable by id) and [Parish].[GetBaptismCertificate]
-- (by id only, behind an anonymous controller). The member picker of the legacy forms ([Parish].[GetConfirmationDetails] 2 and 3, whose family filter
-- returned the whole parish) is replaced by Parish.usp_Person_Search (script 074, type 10) and Parish.usp_SacramentMember_Get below.
--
-- Parish.CodeCounter       the kind check widened to 1..9: 4 baptism, 5 eucharist, 6 confirmation, 7 matrimony, 8 anointing, 9 funeral (P32)
-- Parish.Baptism           one entry of the register: the code (unique per parish among the live rows), the optional member (P30: a non-member is typed),
--                          the names, gender, birth, parents and Christian name always stored on the entry, the date, place and minister, the godparents
--                          (at least one), the optional book, page and entry numbers, notations and remarks, soft delete, audit. At most one live entry
--                          per member (UX_Baptism_MemberId, P31).
--
-- Parish.usp_Baptism_Manage, @ActionId in ascending order with no gaps; @ParishId is always the signed-in user's parish and @UserId / @RoleId the caller
-- (a caller of role 10 sees only the entries of the members of the own family, as the Families list of script 065):
--   1 = insert (DefaultNumber.One)    Result: the new Id, or 0 parish gone, -2 member not of the parish, -3 code required (the parish types its codes),
--                                     -97 the member already has a live baptism, -99 code used by a live entry of the parish. The code is the register prefix
--                                     + the next number of Parish.CodeCounter kind 4 when the parish has automatic codes (or no setting row)
--   2 = update (Two)                  Result: 1, 0 not found in the parish, -2, -97 (the row itself excluded); the code is not changed (the legacy rule)
--   3 = delete (Three)                soft delete; Result: 1, 0 not found (the rule "not while a later sacrament exists" comes with those registers, step B)
--   4 = get by id (Four)              one row with the member code and family name, or none
--   5 = get list (Five)               one page (search: prefix of the last name, the first name or the code; optional date range on the baptism date; sort code
--                                     / name / baptismName / ministerName / baptismDate, default the baptism date, newest first), then the count
--   6 = options (Six)                 one row: IsAutomaticCode, the baptism prefix, the parish name (the default place) and the pastor name (the default minister)
--   7 = certificate (Seven)           two result sets: the entry as action 4 (none when not of the parish or the caller's family), then the parish header
--                                     (name, address, state, country, diocese, pastor name, logo file name)
-- Parish.usp_SacramentMember_Get (a distinct job, no @ActionId): one live member of the parish with the names, gender, date of birth, family name, and the
--   baptism data (the live baptism entry, else the date of the member's sacrament summary, P31), or none. Shared by the register forms.
-- Depends on: 013_dbo_Parish.sql, 059_Parish_ParishSetting.sql, 064_Parish_People.sql, 074_Parish_Institution.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_Baptism_ParishId_Code (the code rule), UX_Baptism_MemberId (one live baptism per member), IX_Baptism_List (the list by date and the count),
-- IX_Baptism_Name (the name search and sort).
-- Plan check (2026-11-12, 100,000 baptisms of one parish inserted and rolled back): page 1 by date 3 logical reads plus 373 for the count (40 ms), a prefix
-- search 1,714 + 919 reads (300 ms: the OR of the names and the code reads the parish range), page 2,500 by name 2,789 reads (216 ms), a one-year date range
-- 3 + 34 reads (23 ms), a role 10 caller 3 reads plus 2,789 for the count (98 ms). A parish records a few dozen baptisms a year, so this is far above real volume.

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ParishCodeCounter_CodeKind' AND parent_object_id = OBJECT_ID(N'Parish.CodeCounter')
           AND definition NOT LIKE N'%<=(9)%')
BEGIN
    ALTER TABLE Parish.CodeCounter DROP CONSTRAINT CK_ParishCodeCounter_CodeKind;
    ALTER TABLE Parish.CodeCounter ADD CONSTRAINT CK_ParishCodeCounter_CodeKind CHECK (CodeKind BETWEEN 1 AND 9);
END
GO

IF OBJECT_ID(N'Parish.Baptism', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Baptism
    (
        Id            int            IDENTITY (1, 1) NOT NULL,
        ParishId      int            NOT NULL,
        Code          nvarchar(20)   NOT NULL,
        MemberId      int            NULL,
        FirstName     nvarchar(100)  NOT NULL,
        MiddleName    nvarchar(100)  NULL,
        LastName      nvarchar(100)  NOT NULL,
        Gender        tinyint        NOT NULL,
        DateOfBirth   date           NULL,
        PlaceOfBirth  nvarchar(150)  NULL,
        FatherName    nvarchar(150)  NOT NULL,
        MotherName    nvarchar(150)  NOT NULL,
        BaptismName   nvarchar(100)  NOT NULL,
        BaptismDate   date           NOT NULL,
        Place         nvarchar(150)  NOT NULL,
        MinisterName  nvarchar(150)  NOT NULL,
        GodfatherName nvarchar(150)  NULL,
        GodmotherName nvarchar(150)  NULL,
        BookNumber    nvarchar(20)   NULL,
        BookPage      nvarchar(20)   NULL,
        EntryNumber   nvarchar(20)   NULL,
        Notations     nvarchar(1000) NULL,
        Remarks       nvarchar(500)  NULL,
        IsDeleted     bit            NOT NULL CONSTRAINT DF_Baptism_IsDeleted DEFAULT (0),
        CreatedBy     int            NULL,
        CreatedAt     datetime2(3)   NOT NULL CONSTRAINT DF_Baptism_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int            NULL,
        UpdatedAt     datetime2(3)   NULL,
        CONSTRAINT PK_Baptism PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Baptism_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Baptism_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT CK_Baptism_Gender CHECK (Gender IN (0, 1)),
        CONSTRAINT CK_Baptism_Godparent CHECK (GodfatherName IS NOT NULL OR GodmotherName IS NOT NULL),
        CONSTRAINT CK_Baptism_Dates CHECK (DateOfBirth IS NULL OR BaptismDate >= DateOfBirth)
    );
    CREATE UNIQUE INDEX UX_Baptism_ParishId_Code ON Parish.Baptism (ParishId, Code) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Baptism_MemberId ON Parish.Baptism (MemberId) WHERE IsDeleted = 0 AND MemberId IS NOT NULL;
    CREATE INDEX IX_Baptism_List ON Parish.Baptism (ParishId, BaptismDate DESC, Id DESC)
        INCLUDE (Code, MemberId, FirstName, LastName, BaptismName, GodfatherName, GodmotherName, MinisterName) WHERE IsDeleted = 0;
    CREATE INDEX IX_Baptism_Name ON Parish.Baptism (ParishId, LastName, FirstName) INCLUDE (Code, BaptismDate) WHERE IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Baptism_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int            = NULL,
    @RoleId         int            = NULL,
    @Id             int            = NULL,
    @Code           nvarchar(20)   = NULL,
    @MemberId       int            = NULL,
    @FirstName      nvarchar(100)  = NULL,
    @MiddleName     nvarchar(100)  = NULL,
    @LastName       nvarchar(100)  = NULL,
    @Gender         tinyint        = NULL,
    @DateOfBirth    date           = NULL,
    @PlaceOfBirth   nvarchar(150)  = NULL,
    @FatherName     nvarchar(150)  = NULL,
    @MotherName     nvarchar(150)  = NULL,
    @BaptismName    nvarchar(100)  = NULL,
    @BaptismDate    date           = NULL,
    @Place          nvarchar(150)  = NULL,
    @MinisterName   nvarchar(150)  = NULL,
    @GodfatherName  nvarchar(150)  = NULL,
    @GodmotherName  nvarchar(150)  = NULL,
    @BookNumber     nvarchar(20)   = NULL,
    @BookPage       nvarchar(20)   = NULL,
    @EntryNumber    nvarchar(20)   = NULL,
    @Notations      nvarchar(1000) = NULL,
    @Remarks        nvarchar(500)  = NULL,
    @CreatedBy      int            = NULL,
    @UpdatedBy      int            = NULL,
    @FromDate       date           = NULL,
    @ToDate         date           = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @BaptismKind tinyint = 4, @MemberRoleId int = 10;
    -- A caller of role 10 (a parishioner with sign-in) sees the entries of the members of the own family only; -1 finds nothing when the account has no member.
    DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Baptism WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @MemberId AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.Baptism WHERE MemberId = @MemberId AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @IsAutoCode bit = 1, @Prefix nvarchar(5), @NextNumber int, @NewId int;
        SELECT @IsAutoCode = IsAutomaticCode, @Prefix = BaptismCodePrefix FROM Parish.ParishSetting WHERE ParishId = @ParishId;

        IF @IsAutoCode = 0 AND NULLIF(LTRIM(RTRIM(@Code)), N'') IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Baptism WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @BaptismKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @BaptismKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));

                -- A code typed while the parish used manual codes can hold the number the counter gives now: the save is refused, not duplicated, and the
                -- number stays used so the next save gets the next one.
                IF EXISTS (SELECT 1 FROM Parish.Baptism WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result;
                    RETURN;
                END
            END

            INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, MiddleName, LastName, Gender, DateOfBirth, PlaceOfBirth, FatherName, MotherName, BaptismName,
                                        BaptismDate, Place, MinisterName, GodfatherName, GodmotherName, BookNumber, BookPage, EntryNumber, Notations, Remarks, CreatedBy)
            VALUES (@ParishId, @Code, @MemberId, @FirstName, @MiddleName, @LastName, @Gender, @DateOfBirth, @PlaceOfBirth, @FatherName, @MotherName, @BaptismName,
                    @BaptismDate, @Place, @MinisterName, @GodfatherName, @GodmotherName, @BookNumber, @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        UPDATE Parish.Baptism
        SET MemberId = @MemberId, FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName, Gender = @Gender, DateOfBirth = @DateOfBirth,
            PlaceOfBirth = @PlaceOfBirth, FatherName = @FatherName, MotherName = @MotherName, BaptismName = @BaptismName, BaptismDate = @BaptismDate, Place = @Place,
            MinisterName = @MinisterName, GodfatherName = @GodfatherName, GodmotherName = @GodmotherName, BookNumber = @BookNumber, BookPage = @BookPage,
            EntryNumber = @EntryNumber, Notations = @Notations, Remarks = @Remarks, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.Baptism
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4 OR @ActionId = 7
    BEGIN
        SELECT b.Id, b.Code, b.MemberId, m.Code AS MemberCode, f.Name AS FamilyName, b.FirstName, b.MiddleName, b.LastName, b.Gender, b.DateOfBirth, b.PlaceOfBirth,
               b.FatherName, b.MotherName, b.BaptismName, b.BaptismDate, b.Place, b.MinisterName, b.GodfatherName, b.GodmotherName, b.BookNumber, b.BookPage,
               b.EntryNumber, b.Notations, b.Remarks
        FROM Parish.Baptism AS b
             LEFT JOIN Parish.Member AS m ON m.Id = b.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE b.Id = @Id AND b.ParishId = @ParishId AND b.IsDeleted = 0
          AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId);

        IF @ActionId = 7
            SELECT p.Name AS ParishName, p.AddressLine1, p.AddressLine2, p.City, st.Name AS StateName, p.ZipCode, c.Name AS CountryName, d.Name AS DioceseName,
                   NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName, p.LogoFileName
            FROM dbo.Parish AS p
                 INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
                 LEFT JOIN dbo.State AS st ON st.Id = p.StateId
                 LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
            WHERE p.Id = @ParishId;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT b.Id
        FROM Parish.Baptism AS b
        WHERE b.ParishId = @ParishId AND b.IsDeleted = 0
          AND (@FromDate IS NULL OR b.BaptismDate >= @FromDate)
          AND (@ToDate IS NULL OR b.BaptismDate <= @ToDate)
          AND (@Search IS NULL OR b.LastName LIKE @Search + N'%' OR b.FirstName LIKE @Search + N'%' OR b.Code LIKE @Search + N'%')
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = b.MemberId AND m.FamilyId = @OwnFamilyId))
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN b.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN b.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN b.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN b.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN b.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN b.FirstName END DESC,
                 CASE WHEN @SortBy = N'baptismName' AND @SortDescending = 0 THEN b.BaptismName END ASC,
                 CASE WHEN @SortBy = N'baptismName' AND @SortDescending = 1 THEN b.BaptismName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN b.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN b.MinisterName END DESC,
                 CASE WHEN @SortBy = N'baptismDate' AND @SortDescending = 0 THEN b.BaptismDate END ASC,
                 b.BaptismDate DESC,
                 b.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT b.Id, b.Code, b.MemberId, f.Name AS FamilyName, b.FirstName, b.MiddleName, b.LastName, b.BaptismName, b.BaptismDate, b.GodfatherName, b.GodmotherName,
               b.MinisterName
        FROM @Page AS pg
             INNER JOIN Parish.Baptism AS b ON b.Id = pg.Id
             LEFT JOIN Parish.Member AS m ON m.Id = b.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Baptism AS b
        WHERE b.ParishId = @ParishId AND b.IsDeleted = 0
          AND (@FromDate IS NULL OR b.BaptismDate >= @FromDate)
          AND (@ToDate IS NULL OR b.BaptismDate <= @ToDate)
          AND (@Search IS NULL OR b.LastName LIKE @Search + N'%' OR b.FirstName LIKE @Search + N'%' OR b.Code LIKE @Search + N'%')
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = b.MemberId AND m.FamilyId = @OwnFamilyId))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT ISNULL(s.IsAutomaticCode, CAST(1 AS bit)) AS IsAutomaticCode, s.BaptismCodePrefix AS CodePrefix, p.Name AS ParishName,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS s ON s.ParishId = p.Id
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Baptism_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_SacramentMember_Get
    @ParishId int,
    @MemberId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT m.Id, m.Code, m.FirstName, m.MiddleName, m.LastName, m.Gender, m.DateOfBirth, f.Name AS FamilyName,
           b.Id AS BaptismId, ISNULL(b.BaptismDate, s.BaptismDate) AS BaptismDate, b.BaptismName, b.FatherName, b.MotherName,
           ISNULL(b.Place, s.BaptismPlace) AS BaptismPlace
    FROM Parish.Member AS m
         INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
         LEFT JOIN Parish.Baptism AS b ON b.MemberId = m.Id AND b.IsDeleted = 0
         LEFT JOIN Parish.MemberSacrament AS s ON s.MemberId = m.Id
    WHERE m.Id = @MemberId AND m.ParishId = @ParishId AND m.IsDeleted = 0;
END
GO
