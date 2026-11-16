-- The Holy Eucharist and Confirmation registers of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 5.4, 5.5, 5.7, 5.8, 5.10 and 5.17, phase 5 step B;
-- decisions P16 and P29 to P32). Replaces the legacy Parish.HolyEucharistDetails (dates stored as varchar(max), parish and pastor names copied in),
-- Parish.ConfirmationDetails (a heap with no key), [Parish].[SaveEucharistDetails] (the automatic-code flag read from parish 7, the code of the member's deleted
-- rows rewritten, no transaction), [Parish].[SaveConfirmationDetails] (the code checked against every parish and the deleted rows), [Parish].[GetEucharistDetails]
-- and [Parish].[GetConfirmationDetails] 1 (the operator-precedence leak of deleted and other-parish rows, the sort on a formatted date string), and the anonymous
-- certificates [Parish].[GetCommunionCertificate] and [Parish].[GetConfirmationCertificate].
--
-- Parish.Eucharist         one entry of the register: the code (unique per parish among the live rows), the optional member (P30), the names always stored on
--                          the entry, the optional parents (prefilled from the baptism), the date of the first Holy Eucharist and the optional date of the first
--                          reconciliation (not after the eucharist, the legacy form rule), the place and minister, the optional book, page and entry numbers,
--                          notations and remarks, soft delete, audit. At most one live entry per member (UX_Eucharist_MemberId, P31).
-- Parish.Confirmation      the same frame with the optional parents, the optional confirmation name, the date of the confirmation and the optional sponsor
--                          (canon 892: "insofar as possible"; the legacy form had it optional). At most one live entry per member (UX_Confirmation_MemberId).
--
-- Parish.usp_Eucharist_Manage and Parish.usp_Confirmation_Manage, @ActionId in ascending order with no gaps, the same contract as Parish.usp_Baptism_Manage
-- (script 076); @ParishId is always the signed-in user's parish and @UserId / @RoleId the caller (a caller of role 10 sees only the entries of the own family):
--   1 = insert (DefaultNumber.One)    Result: the new Id, or 0 parish gone, -2 member not of the parish, -3 code required, -96 the member has no baptism (neither a
--                                     live baptism entry nor a baptism date on the sacrament summary, P31), -97 the member already has a live entry of the register,
--                                     -99 code used by a live entry of the parish. The code is the register prefix + the next number of Parish.CodeCounter
--                                     (kind 5 eucharist, 6 confirmation) when the parish has automatic codes (or no setting row)
--   2 = update (Two)                  Result: 1, 0 not found in the parish, -2, -96 (only when the member changes), -97 (the row itself excluded); the code is not changed
--   3 = delete (Three)                soft delete; Result: 1, 0 not found
--   4 = get by id (Four)              one row with the member code and family name (the confirmation adds the member's baptism: the live entry, else the summary), or none
--   5 = get list (Five)               one page (search: prefix of the last name, the first name or the code; optional date range on the sacrament date; sort code /
--                                     name / ministerName / the sacrament date, and confirmationName for the confirmation; default the sacrament date, newest first),
--                                     then the count
--   6 = options (Six)                 one row: IsAutomaticCode, the register prefix, the parish name (the default place) and the pastor name (the default minister)
--   7 = certificate (Seven)           two result sets: the entry as action 4 (none when not of the parish or the caller's family), then the parish header
-- Parish.usp_Baptism_Manage is re-created with the rule of P31: a baptism whose member has a live eucharist or confirmation entry cannot be deleted (3) nor moved to
--   another person or to no member (2); Result -95. Matrimony joins the rule in step C. Its other actions are unchanged from script 076.
-- Depends on: 013_dbo_Parish.sql, 059_Parish_ParishSetting.sql, 064_Parish_People.sql, 076_Parish_Baptism.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_{Register}_ParishId_Code (the code rule), UX_{Register}_MemberId (one live entry per member, and the baptism delete rule), IX_{Register}_List (the
-- list by date and the count), IX_{Register}_Name (the name search and sort).
-- Plan check (2026-11-12, 100,000 entries in each register of one parish inserted and rolled back; times include the OPTION (RECOMPILE) compile):
-- eucharist page 1 by date 3 logical reads plus 373 for the count (262 ms), a prefix search 918 + 918 (633 ms), page 2,500 by name 1,889 + 373 (199 ms), a
-- one-year range 3 + 47 (109 ms); confirmation page 1 3 + 373 (257 ms), a prefix search 918 + 918 (621 ms), page 2,500 by confirmation name 2,134 + 373
-- (339 ms), get by id 9 reads with the baptism joins (1 ms). A parish records a few dozen entries a year, so this is far above real volume.

IF OBJECT_ID(N'Parish.Eucharist', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Eucharist
    (
        Id                 int            IDENTITY (1, 1) NOT NULL,
        ParishId           int            NOT NULL,
        Code               nvarchar(20)   NOT NULL,
        MemberId           int            NULL,
        FirstName          nvarchar(100)  NOT NULL,
        MiddleName         nvarchar(100)  NULL,
        LastName           nvarchar(100)  NOT NULL,
        FatherName         nvarchar(150)  NULL,
        MotherName         nvarchar(150)  NULL,
        EucharistDate      date           NOT NULL,
        ReconciliationDate date           NULL,
        Place              nvarchar(150)  NOT NULL,
        MinisterName       nvarchar(150)  NOT NULL,
        BookNumber         nvarchar(20)   NULL,
        BookPage           nvarchar(20)   NULL,
        EntryNumber        nvarchar(20)   NULL,
        Notations          nvarchar(1000) NULL,
        Remarks            nvarchar(500)  NULL,
        IsDeleted          bit            NOT NULL CONSTRAINT DF_Eucharist_IsDeleted DEFAULT (0),
        CreatedBy          int            NULL,
        CreatedAt          datetime2(3)   NOT NULL CONSTRAINT DF_Eucharist_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy          int            NULL,
        UpdatedAt          datetime2(3)   NULL,
        CONSTRAINT PK_Eucharist PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Eucharist_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Eucharist_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT CK_Eucharist_Dates CHECK (ReconciliationDate IS NULL OR ReconciliationDate <= EucharistDate)
    );
    CREATE UNIQUE INDEX UX_Eucharist_ParishId_Code ON Parish.Eucharist (ParishId, Code) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Eucharist_MemberId ON Parish.Eucharist (MemberId) WHERE IsDeleted = 0 AND MemberId IS NOT NULL;
    CREATE INDEX IX_Eucharist_List ON Parish.Eucharist (ParishId, EucharistDate DESC, Id DESC)
        INCLUDE (Code, MemberId, FirstName, LastName, ReconciliationDate, MinisterName) WHERE IsDeleted = 0;
    CREATE INDEX IX_Eucharist_Name ON Parish.Eucharist (ParishId, LastName, FirstName) INCLUDE (Code, EucharistDate) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.Confirmation', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Confirmation
    (
        Id               int            IDENTITY (1, 1) NOT NULL,
        ParishId         int            NOT NULL,
        Code             nvarchar(20)   NOT NULL,
        MemberId         int            NULL,
        FirstName        nvarchar(100)  NOT NULL,
        MiddleName       nvarchar(100)  NULL,
        LastName         nvarchar(100)  NOT NULL,
        FatherName       nvarchar(150)  NULL,
        MotherName       nvarchar(150)  NULL,
        ConfirmationName nvarchar(100)  NULL,
        ConfirmationDate date           NOT NULL,
        SponsorName      nvarchar(150)  NULL,
        Place            nvarchar(150)  NOT NULL,
        MinisterName     nvarchar(150)  NOT NULL,
        BookNumber       nvarchar(20)   NULL,
        BookPage         nvarchar(20)   NULL,
        EntryNumber      nvarchar(20)   NULL,
        Notations        nvarchar(1000) NULL,
        Remarks          nvarchar(500)  NULL,
        IsDeleted        bit            NOT NULL CONSTRAINT DF_Confirmation_IsDeleted DEFAULT (0),
        CreatedBy        int            NULL,
        CreatedAt        datetime2(3)   NOT NULL CONSTRAINT DF_Confirmation_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy        int            NULL,
        UpdatedAt        datetime2(3)   NULL,
        CONSTRAINT PK_Confirmation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Confirmation_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Confirmation_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id)
    );
    CREATE UNIQUE INDEX UX_Confirmation_ParishId_Code ON Parish.Confirmation (ParishId, Code) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Confirmation_MemberId ON Parish.Confirmation (MemberId) WHERE IsDeleted = 0 AND MemberId IS NOT NULL;
    CREATE INDEX IX_Confirmation_List ON Parish.Confirmation (ParishId, ConfirmationDate DESC, Id DESC)
        INCLUDE (Code, MemberId, FirstName, LastName, ConfirmationName, SponsorName, MinisterName) WHERE IsDeleted = 0;
    CREATE INDEX IX_Confirmation_Name ON Parish.Confirmation (ParishId, LastName, FirstName) INCLUDE (Code, ConfirmationDate) WHERE IsDeleted = 0;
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

    IF @ActionId = 2 OR @ActionId = 3
    BEGIN
        -- P31: the baptism of a member with a live eucharist or confirmation entry stays: it is not deleted, nor moved to another person or to no member.
        IF EXISTS (SELECT 1
                   FROM Parish.Baptism AS b
                   WHERE b.Id = @Id AND b.ParishId = @ParishId AND b.IsDeleted = 0 AND b.MemberId IS NOT NULL
                     AND (@ActionId = 3 OR @MemberId IS NULL OR @MemberId <> b.MemberId)
                     AND (EXISTS (SELECT 1 FROM Parish.Eucharist AS e WHERE e.MemberId = b.MemberId AND e.IsDeleted = 0)
                          OR EXISTS (SELECT 1 FROM Parish.Confirmation AS c WHERE c.MemberId = b.MemberId AND c.IsDeleted = 0)))
        BEGIN
            SELECT -95 AS Result;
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

CREATE OR ALTER PROCEDURE Parish.usp_Eucharist_Manage
    @ActionId           int,
    @ParishId           int,
    @UserId             int            = NULL,
    @RoleId             int            = NULL,
    @Id                 int            = NULL,
    @Code               nvarchar(20)   = NULL,
    @MemberId           int            = NULL,
    @FirstName          nvarchar(100)  = NULL,
    @MiddleName         nvarchar(100)  = NULL,
    @LastName           nvarchar(100)  = NULL,
    @FatherName         nvarchar(150)  = NULL,
    @MotherName         nvarchar(150)  = NULL,
    @EucharistDate      date           = NULL,
    @ReconciliationDate date           = NULL,
    @Place              nvarchar(150)  = NULL,
    @MinisterName       nvarchar(150)  = NULL,
    @BookNumber         nvarchar(20)   = NULL,
    @BookPage           nvarchar(20)   = NULL,
    @EntryNumber        nvarchar(20)   = NULL,
    @Notations          nvarchar(1000) = NULL,
    @Remarks            nvarchar(500)  = NULL,
    @CreatedBy          int            = NULL,
    @UpdatedBy          int            = NULL,
    @FromDate           date           = NULL,
    @ToDate             date           = NULL,
    @PageNumber         int            = 1,
    @PageSize           int            = 10,
    @Search             nvarchar(100)  = NULL,
    @SortBy             nvarchar(50)   = NULL,
    @SortDescending     bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EucharistKind tinyint = 5, @MemberRoleId int = 10;
    -- A caller of role 10 (a parishioner with sign-in) sees the entries of the members of the own family only; -1 finds nothing when the account has no member.
    DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Eucharist WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @MemberId AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.Eucharist WHERE MemberId = @MemberId AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        -- P31: a linked member needs a baptism (a live entry, or a baptism date on the sacrament summary); an update checks it only when the member changes.
        IF @MemberId IS NOT NULL
           AND (@ActionId = 1 OR NOT EXISTS (SELECT 1 FROM Parish.Eucharist WHERE Id = @Id AND MemberId = @MemberId))
           AND NOT EXISTS (SELECT 1 FROM Parish.Baptism WHERE MemberId = @MemberId AND IsDeleted = 0)
           AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament WHERE MemberId = @MemberId AND BaptismDate IS NOT NULL)
        BEGIN
            SELECT -96 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @IsAutoCode bit = 1, @Prefix nvarchar(5), @NextNumber int, @NewId int;
        SELECT @IsAutoCode = IsAutomaticCode, @Prefix = EucharistCodePrefix FROM Parish.ParishSetting WHERE ParishId = @ParishId;

        IF @IsAutoCode = 0 AND NULLIF(LTRIM(RTRIM(@Code)), N'') IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Eucharist WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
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
                WHERE ParishId = @ParishId AND CodeKind = @EucharistKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @EucharistKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));

                -- A code typed while the parish used manual codes can hold the number the counter gives now: the save is refused and the number stays used.
                IF EXISTS (SELECT 1 FROM Parish.Eucharist WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result;
                    RETURN;
                END
            END

            INSERT INTO Parish.Eucharist (ParishId, Code, MemberId, FirstName, MiddleName, LastName, FatherName, MotherName, EucharistDate, ReconciliationDate, Place,
                                          MinisterName, BookNumber, BookPage, EntryNumber, Notations, Remarks, CreatedBy)
            VALUES (@ParishId, @Code, @MemberId, @FirstName, @MiddleName, @LastName, @FatherName, @MotherName, @EucharistDate, @ReconciliationDate, @Place,
                    @MinisterName, @BookNumber, @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy);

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
        UPDATE Parish.Eucharist
        SET MemberId = @MemberId, FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName, FatherName = @FatherName, MotherName = @MotherName,
            EucharistDate = @EucharistDate, ReconciliationDate = @ReconciliationDate, Place = @Place, MinisterName = @MinisterName, BookNumber = @BookNumber,
            BookPage = @BookPage, EntryNumber = @EntryNumber, Notations = @Notations, Remarks = @Remarks, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.Eucharist
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4 OR @ActionId = 7
    BEGIN
        SELECT e.Id, e.Code, e.MemberId, m.Code AS MemberCode, f.Name AS FamilyName, e.FirstName, e.MiddleName, e.LastName, e.FatherName, e.MotherName,
               e.EucharistDate, e.ReconciliationDate, e.Place, e.MinisterName, e.BookNumber, e.BookPage, e.EntryNumber, e.Notations, e.Remarks
        FROM Parish.Eucharist AS e
             LEFT JOIN Parish.Member AS m ON m.Id = e.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE e.Id = @Id AND e.ParishId = @ParishId AND e.IsDeleted = 0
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
        SELECT e.Id
        FROM Parish.Eucharist AS e
        WHERE e.ParishId = @ParishId AND e.IsDeleted = 0
          AND (@FromDate IS NULL OR e.EucharistDate >= @FromDate)
          AND (@ToDate IS NULL OR e.EucharistDate <= @ToDate)
          AND (@Search IS NULL OR e.LastName LIKE @Search + N'%' OR e.FirstName LIKE @Search + N'%' OR e.Code LIKE @Search + N'%')
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = e.MemberId AND m.FamilyId = @OwnFamilyId))
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN e.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN e.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN e.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN e.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN e.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN e.FirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN e.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN e.MinisterName END DESC,
                 CASE WHEN @SortBy = N'eucharistDate' AND @SortDescending = 0 THEN e.EucharistDate END ASC,
                 e.EucharistDate DESC,
                 e.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT e.Id, e.Code, e.MemberId, f.Name AS FamilyName, e.FirstName, e.MiddleName, e.LastName, e.EucharistDate, e.ReconciliationDate, e.MinisterName
        FROM @Page AS pg
             INNER JOIN Parish.Eucharist AS e ON e.Id = pg.Id
             LEFT JOIN Parish.Member AS m ON m.Id = e.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Eucharist AS e
        WHERE e.ParishId = @ParishId AND e.IsDeleted = 0
          AND (@FromDate IS NULL OR e.EucharistDate >= @FromDate)
          AND (@ToDate IS NULL OR e.EucharistDate <= @ToDate)
          AND (@Search IS NULL OR e.LastName LIKE @Search + N'%' OR e.FirstName LIKE @Search + N'%' OR e.Code LIKE @Search + N'%')
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = e.MemberId AND m.FamilyId = @OwnFamilyId))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT ISNULL(s.IsAutomaticCode, CAST(1 AS bit)) AS IsAutomaticCode, s.EucharistCodePrefix AS CodePrefix, p.Name AS ParishName,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS s ON s.ParishId = p.Id
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Eucharist_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Confirmation_Manage
    @ActionId         int,
    @ParishId         int,
    @UserId           int            = NULL,
    @RoleId           int            = NULL,
    @Id               int            = NULL,
    @Code             nvarchar(20)   = NULL,
    @MemberId         int            = NULL,
    @FirstName        nvarchar(100)  = NULL,
    @MiddleName       nvarchar(100)  = NULL,
    @LastName         nvarchar(100)  = NULL,
    @FatherName       nvarchar(150)  = NULL,
    @MotherName       nvarchar(150)  = NULL,
    @ConfirmationName nvarchar(100)  = NULL,
    @ConfirmationDate date           = NULL,
    @SponsorName      nvarchar(150)  = NULL,
    @Place            nvarchar(150)  = NULL,
    @MinisterName     nvarchar(150)  = NULL,
    @BookNumber       nvarchar(20)   = NULL,
    @BookPage         nvarchar(20)   = NULL,
    @EntryNumber      nvarchar(20)   = NULL,
    @Notations        nvarchar(1000) = NULL,
    @Remarks          nvarchar(500)  = NULL,
    @CreatedBy        int            = NULL,
    @UpdatedBy        int            = NULL,
    @FromDate         date           = NULL,
    @ToDate           date           = NULL,
    @PageNumber       int            = 1,
    @PageSize         int            = 10,
    @Search           nvarchar(100)  = NULL,
    @SortBy           nvarchar(50)   = NULL,
    @SortDescending   bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @ConfirmationKind tinyint = 6, @MemberRoleId int = 10;
    -- A caller of role 10 (a parishioner with sign-in) sees the entries of the members of the own family only; -1 finds nothing when the account has no member.
    DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Confirmation WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @MemberId AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.Confirmation WHERE MemberId = @MemberId AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        -- P31: a linked member needs a baptism (a live entry, or a baptism date on the sacrament summary); an update checks it only when the member changes.
        IF @MemberId IS NOT NULL
           AND (@ActionId = 1 OR NOT EXISTS (SELECT 1 FROM Parish.Confirmation WHERE Id = @Id AND MemberId = @MemberId))
           AND NOT EXISTS (SELECT 1 FROM Parish.Baptism WHERE MemberId = @MemberId AND IsDeleted = 0)
           AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament WHERE MemberId = @MemberId AND BaptismDate IS NOT NULL)
        BEGIN
            SELECT -96 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @IsAutoCode bit = 1, @Prefix nvarchar(5), @NextNumber int, @NewId int;
        SELECT @IsAutoCode = IsAutomaticCode, @Prefix = ConfirmationCodePrefix FROM Parish.ParishSetting WHERE ParishId = @ParishId;

        IF @IsAutoCode = 0 AND NULLIF(LTRIM(RTRIM(@Code)), N'') IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Confirmation WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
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
                WHERE ParishId = @ParishId AND CodeKind = @ConfirmationKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @ConfirmationKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));

                -- A code typed while the parish used manual codes can hold the number the counter gives now: the save is refused and the number stays used.
                IF EXISTS (SELECT 1 FROM Parish.Confirmation WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result;
                    RETURN;
                END
            END

            INSERT INTO Parish.Confirmation (ParishId, Code, MemberId, FirstName, MiddleName, LastName, FatherName, MotherName, ConfirmationName, ConfirmationDate,
                                             SponsorName, Place, MinisterName, BookNumber, BookPage, EntryNumber, Notations, Remarks, CreatedBy)
            VALUES (@ParishId, @Code, @MemberId, @FirstName, @MiddleName, @LastName, @FatherName, @MotherName, @ConfirmationName, @ConfirmationDate,
                    @SponsorName, @Place, @MinisterName, @BookNumber, @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy);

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
        UPDATE Parish.Confirmation
        SET MemberId = @MemberId, FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName, FatherName = @FatherName, MotherName = @MotherName,
            ConfirmationName = @ConfirmationName, ConfirmationDate = @ConfirmationDate, SponsorName = @SponsorName, Place = @Place, MinisterName = @MinisterName,
            BookNumber = @BookNumber, BookPage = @BookPage, EntryNumber = @EntryNumber, Notations = @Notations, Remarks = @Remarks, UpdatedBy = @UpdatedBy,
            UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.Confirmation
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4 OR @ActionId = 7
    BEGIN
        -- The member's baptism (the live entry, else the sacrament summary) is printed on the certificate (the legacy contract) and shown on the form.
        SELECT c.Id, c.Code, c.MemberId, m.Code AS MemberCode, f.Name AS FamilyName, c.FirstName, c.MiddleName, c.LastName, c.FatherName, c.MotherName,
               c.ConfirmationName, c.ConfirmationDate, c.SponsorName, c.Place, c.MinisterName, c.BookNumber, c.BookPage, c.EntryNumber, c.Notations, c.Remarks,
               b.BaptismName, ISNULL(b.BaptismDate, s.BaptismDate) AS BaptismDate, ISNULL(b.Place, s.BaptismPlace) AS BaptismPlace,
               ISNULL(bp.Name, s.BaptismParish) AS BaptismParishName
        FROM Parish.Confirmation AS c
             LEFT JOIN Parish.Member AS m ON m.Id = c.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
             LEFT JOIN Parish.Baptism AS b ON b.MemberId = c.MemberId AND b.IsDeleted = 0
             LEFT JOIN dbo.Parish AS bp ON bp.Id = b.ParishId
             LEFT JOIN Parish.MemberSacrament AS s ON s.MemberId = c.MemberId
        WHERE c.Id = @Id AND c.ParishId = @ParishId AND c.IsDeleted = 0
          AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId);

        IF @ActionId = 7
            SELECT p.Name AS ParishName, p.AddressLine1, p.AddressLine2, p.City, st.Name AS StateName, p.ZipCode, cn.Name AS CountryName, d.Name AS DioceseName,
                   NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName, p.LogoFileName
            FROM dbo.Parish AS p
                 INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
                 LEFT JOIN dbo.State AS st ON st.Id = p.StateId
                 LEFT JOIN dbo.Country AS cn ON cn.Id = p.CountryId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
            WHERE p.Id = @ParishId;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT c.Id
        FROM Parish.Confirmation AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0
          AND (@FromDate IS NULL OR c.ConfirmationDate >= @FromDate)
          AND (@ToDate IS NULL OR c.ConfirmationDate <= @ToDate)
          AND (@Search IS NULL OR c.LastName LIKE @Search + N'%' OR c.FirstName LIKE @Search + N'%' OR c.Code LIKE @Search + N'%')
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = c.MemberId AND m.FamilyId = @OwnFamilyId))
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN c.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN c.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN c.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN c.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN c.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN c.FirstName END DESC,
                 CASE WHEN @SortBy = N'confirmationName' AND @SortDescending = 0 THEN c.ConfirmationName END ASC,
                 CASE WHEN @SortBy = N'confirmationName' AND @SortDescending = 1 THEN c.ConfirmationName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN c.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN c.MinisterName END DESC,
                 CASE WHEN @SortBy = N'confirmationDate' AND @SortDescending = 0 THEN c.ConfirmationDate END ASC,
                 c.ConfirmationDate DESC,
                 c.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT c.Id, c.Code, c.MemberId, f.Name AS FamilyName, c.FirstName, c.MiddleName, c.LastName, c.ConfirmationName, c.ConfirmationDate, c.SponsorName,
               c.MinisterName
        FROM @Page AS pg
             INNER JOIN Parish.Confirmation AS c ON c.Id = pg.Id
             LEFT JOIN Parish.Member AS m ON m.Id = c.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Confirmation AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0
          AND (@FromDate IS NULL OR c.ConfirmationDate >= @FromDate)
          AND (@ToDate IS NULL OR c.ConfirmationDate <= @ToDate)
          AND (@Search IS NULL OR c.LastName LIKE @Search + N'%' OR c.FirstName LIKE @Search + N'%' OR c.Code LIKE @Search + N'%')
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = c.MemberId AND m.FamilyId = @OwnFamilyId))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT ISNULL(s.IsAutomaticCode, CAST(1 AS bit)) AS IsAutomaticCode, s.ConfirmationCodePrefix AS CodePrefix, p.Name AS ParishName,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS s ON s.ParishId = p.Id
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Confirmation_Manage: unknown @ActionId.', 1;
END
GO
