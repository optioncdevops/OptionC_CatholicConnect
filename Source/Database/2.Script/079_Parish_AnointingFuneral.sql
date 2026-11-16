-- The Anointing of the Sick and the Bereavement and Funerals registers of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 5.14, 5.15 and 5.17,
-- phase 5 step D; decisions P16 and P29 to P32). Replaces the legacy Parish.AnointingoftheSickDetails and Parish.BereavementAndFuneralDetails (dates as
-- 'MM/DD/YYYY' strings converted by the server language, parish and pastor names copied in), [Parish].[SaveAnointingoftheSickDetails] (the Parish/Hospital field
-- never saved, a typed code free when another member did not use it), [Parish].[GetAnointingoftheSickDetails] and [Parish].[GetBereavementAndFuneralDetails] (the
-- delete by a bare id of any parish through an anonymous controller, a member in two families listed twice, the operator-precedence leak, a list that read a
-- second result set that did not exist), [Parish].[SaveBereavementAndFuneralDetails] (the funeral number appended twice to the code, the member and account
-- deactivated on every save and never restored, a date of burial written into a place column, an update with no rule, the edit that could overwrite the name
-- with another person's) and the anonymous certificate [Parish].[GetBereavementAndFuneralCertificate].
--
-- Parish.AnointingOfTheSick  one anointing: the code (unique per parish among the live rows), the optional member (P30) and the names stored on the entry, the
--                            date of the anointing, the optional location (the parish or the hospital: the legacy form field that was never saved), the place,
--                            the minister, the optional date of the Mass, the optional book, page and entry numbers, notations and remarks, soft delete, audit.
--                            A member may be anointed several times, once per date (UX_AnointingOfTheSick_MemberId_Date, the legacy rule).
-- Parish.Funeral             one funeral: the code, the optional member and the names, the date and place of death, the optional cause of death and spouse,
--                            the place of the funeral, the date of burial (not before the death, CK_Funeral_Dates) and the optional burial place (cemetery),
--                            the minister, the register frame. At most one live funeral per member (UX_Funeral_MemberId, P31). A funeral of a member marks the
--                            member (Parish.Member.IsActive) and the member's sign-in account (dbo.UserDetails.IsActive) inactive in the same transaction and
--                            keeps their previous states (MemberWasActive, AccountWasActive) so that a delete, or a move of the funeral to another person,
--                            restores them exactly (P31; the legacy never restored them).
--
-- Parish.usp_AnointingOfTheSick_Manage, @ActionId in ascending order with no gaps; @ParishId is always the signed-in user's parish and @UserId / @RoleId the
-- caller (a caller of role 10 sees only the entries of the own family). The legacy had no anointing certificate, so there is no certificate action:
--   1 = insert (DefaultNumber.One)    Result: the new Id, or 0 parish gone, -2 member not of the parish, -3 code required, -97 the member already has a live entry
--                                     on that date, -99 code used by a live entry of the parish. Code: the anointing prefix + the counter kind 8
--   2 = update (Two)                  Result: 1, 0 not found in the parish, -2, -97 (the row itself excluded); the code is not changed
--   3 = delete (Three)                soft delete; Result: 1, 0 not found
--   4 = get by id (Four)              one row with the member code and family name, or none
--   5 = get list (Five)               one page (search: prefix of the last name, the first name or the code; optional date range on the anointing date; sort code /
--                                     name / ministerName / anointingDate, default the newest first), then the count
--   6 = options (Six)                 one row: IsAutomaticCode, the anointing prefix, the parish name and the pastor name
-- Parish.usp_Funeral_Manage, the same contract with the certificate:
--   1 = insert                        Result: the new Id, or 0, -2, -3, -97 the member already has a live funeral, -99. Code: the bereavement prefix + the counter
--                                     kind 9. A member's funeral deactivates the member and the account (the previous states kept on the row)
--   2 = update                        Result: 1, 0, -2, -97; a funeral moved to another person (or to no member) restores the previous person and deactivates the
--                                     new one; the code is not changed
--   3 = delete                        soft delete and the restore of the member and the account; Result: 1, 0 not found
--   4 = get by id, 5 = get list (sort code / name / ministerName / deathDate / burialDate, default the date of death, newest first), 6 = options,
--   7 = certificate (Seven)           two result sets: the entry as action 4 (none when not of the parish or the caller's family), then the parish header
-- Anointing and funerals do not need a baptism and do not hold a baptism (P31 names eucharist, confirmation and matrimony only).
-- Depends on: 005_dbo_UserDetails.sql, 013_dbo_Parish.sql, 059_Parish_ParishSetting.sql, 064_Parish_People.sql, 076_Parish_Baptism.sql. Safe to run more than
-- once. Run with sqlcmd -I.
-- Indexes: UX_{Register}_ParishId_Code (the code rule), UX_AnointingOfTheSick_MemberId_Date and UX_Funeral_MemberId (the member rules), IX_{Register}_List (the
-- list by date and the count), IX_{Register}_Name (the name search and sort).
-- Plan check (2026-11-12, 100,000 entries in each register of one parish inserted and rolled back; times include the OPTION (RECOMPILE) compile): anointing
-- page 1 3 logical reads plus 373 for the count (186 ms), a prefix search 233 + 918 (549 ms), page 2,500 by name 2,009 + 373 (238 ms); funeral page 1 3 + 373
-- (274 ms), a prefix search 184 + 918 (550 ms), page 2,500 by burial date 2,049 + 373 (234 ms), a one-year range 3 + 51 (109 ms). A parish records a few
-- dozen of each a year, so this is far above real volume.

IF OBJECT_ID(N'Parish.AnointingOfTheSick', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.AnointingOfTheSick
    (
        Id            int            IDENTITY (1, 1) NOT NULL,
        ParishId      int            NOT NULL,
        Code          nvarchar(20)   NOT NULL,
        MemberId      int            NULL,
        FirstName     nvarchar(100)  NOT NULL,
        MiddleName    nvarchar(100)  NULL,
        LastName      nvarchar(100)  NOT NULL,
        AnointingDate date           NOT NULL,
        Location      nvarchar(150)  NULL,
        Place         nvarchar(150)  NOT NULL,
        MinisterName  nvarchar(150)  NOT NULL,
        MassDate      date           NULL,
        BookNumber    nvarchar(20)   NULL,
        BookPage      nvarchar(20)   NULL,
        EntryNumber   nvarchar(20)   NULL,
        Notations     nvarchar(1000) NULL,
        Remarks       nvarchar(500)  NULL,
        IsDeleted     bit            NOT NULL CONSTRAINT DF_AnointingOfTheSick_IsDeleted DEFAULT (0),
        CreatedBy     int            NULL,
        CreatedAt     datetime2(3)   NOT NULL CONSTRAINT DF_AnointingOfTheSick_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int            NULL,
        UpdatedAt     datetime2(3)   NULL,
        CONSTRAINT PK_AnointingOfTheSick PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_AnointingOfTheSick_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_AnointingOfTheSick_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id)
    );
    CREATE UNIQUE INDEX UX_AnointingOfTheSick_ParishId_Code ON Parish.AnointingOfTheSick (ParishId, Code) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_AnointingOfTheSick_MemberId_Date ON Parish.AnointingOfTheSick (MemberId, AnointingDate) WHERE IsDeleted = 0 AND MemberId IS NOT NULL;
    CREATE INDEX IX_AnointingOfTheSick_List ON Parish.AnointingOfTheSick (ParishId, AnointingDate DESC, Id DESC)
        INCLUDE (Code, MemberId, FirstName, LastName, Location, Place, MinisterName, MassDate) WHERE IsDeleted = 0;
    CREATE INDEX IX_AnointingOfTheSick_Name ON Parish.AnointingOfTheSick (ParishId, LastName, FirstName) INCLUDE (Code, AnointingDate) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.Funeral', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Funeral
    (
        Id               int            IDENTITY (1, 1) NOT NULL,
        ParishId         int            NOT NULL,
        Code             nvarchar(20)   NOT NULL,
        MemberId         int            NULL,
        FirstName        nvarchar(100)  NOT NULL,
        MiddleName       nvarchar(100)  NULL,
        LastName         nvarchar(100)  NOT NULL,
        DateOfDeath      date           NOT NULL,
        PlaceOfDeath     nvarchar(150)  NOT NULL,
        CauseOfDeath     nvarchar(150)  NULL,
        SpouseName       nvarchar(150)  NULL,
        Place            nvarchar(150)  NOT NULL,
        BurialDate       date           NOT NULL,
        BurialPlace      nvarchar(150)  NULL,
        MinisterName     nvarchar(150)  NOT NULL,
        BookNumber       nvarchar(20)   NULL,
        BookPage         nvarchar(20)   NULL,
        EntryNumber      nvarchar(20)   NULL,
        Notations        nvarchar(1000) NULL,
        Remarks          nvarchar(500)  NULL,
        MemberWasActive  bit            NULL,
        AccountWasActive bit            NULL,
        IsDeleted        bit            NOT NULL CONSTRAINT DF_Funeral_IsDeleted DEFAULT (0),
        CreatedBy        int            NULL,
        CreatedAt        datetime2(3)   NOT NULL CONSTRAINT DF_Funeral_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy        int            NULL,
        UpdatedAt        datetime2(3)   NULL,
        CONSTRAINT PK_Funeral PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Funeral_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Funeral_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT CK_Funeral_Dates CHECK (BurialDate >= DateOfDeath)
    );
    CREATE UNIQUE INDEX UX_Funeral_ParishId_Code ON Parish.Funeral (ParishId, Code) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Funeral_MemberId ON Parish.Funeral (MemberId) WHERE IsDeleted = 0 AND MemberId IS NOT NULL;
    CREATE INDEX IX_Funeral_List ON Parish.Funeral (ParishId, DateOfDeath DESC, Id DESC)
        INCLUDE (Code, MemberId, FirstName, LastName, PlaceOfDeath, BurialDate, MinisterName) WHERE IsDeleted = 0;
    CREATE INDEX IX_Funeral_Name ON Parish.Funeral (ParishId, LastName, FirstName) INCLUDE (Code, DateOfDeath) WHERE IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_AnointingOfTheSick_Manage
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
    @AnointingDate  date           = NULL,
    @Location       nvarchar(150)  = NULL,
    @Place          nvarchar(150)  = NULL,
    @MinisterName   nvarchar(150)  = NULL,
    @MassDate       date           = NULL,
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

    DECLARE @AnointingKind tinyint = 8, @MemberRoleId int = 10;
    -- A caller of role 10 (a parishioner with sign-in) sees the entries of the members of the own family only; -1 finds nothing when the account has no member.
    DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.AnointingOfTheSick WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @MemberId AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        -- A member is anointed once per date (the legacy rule); several anointings of one member are normal.
        IF @MemberId IS NOT NULL
           AND EXISTS (SELECT 1 FROM Parish.AnointingOfTheSick WHERE MemberId = @MemberId AND AnointingDate = @AnointingDate AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @IsAutoCode bit = 1, @Prefix nvarchar(5), @NextNumber int, @NewId int;
        SELECT @IsAutoCode = IsAutomaticCode, @Prefix = AnointingCodePrefix FROM Parish.ParishSetting WHERE ParishId = @ParishId;

        IF @IsAutoCode = 0 AND NULLIF(LTRIM(RTRIM(@Code)), N'') IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.AnointingOfTheSick WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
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
                WHERE ParishId = @ParishId AND CodeKind = @AnointingKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @AnointingKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));

                -- A code typed while the parish used manual codes can hold the number the counter gives now: the save is refused and the number stays used.
                IF EXISTS (SELECT 1 FROM Parish.AnointingOfTheSick WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result;
                    RETURN;
                END
            END

            INSERT INTO Parish.AnointingOfTheSick (ParishId, Code, MemberId, FirstName, MiddleName, LastName, AnointingDate, Location, Place, MinisterName, MassDate,
                                                   BookNumber, BookPage, EntryNumber, Notations, Remarks, CreatedBy)
            VALUES (@ParishId, @Code, @MemberId, @FirstName, @MiddleName, @LastName, @AnointingDate, @Location, @Place, @MinisterName, @MassDate, @BookNumber,
                    @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy);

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
        UPDATE Parish.AnointingOfTheSick
        SET MemberId = @MemberId, FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName, AnointingDate = @AnointingDate, Location = @Location,
            Place = @Place, MinisterName = @MinisterName, MassDate = @MassDate, BookNumber = @BookNumber, BookPage = @BookPage, EntryNumber = @EntryNumber,
            Notations = @Notations, Remarks = @Remarks, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.AnointingOfTheSick
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT a.Id, a.Code, a.MemberId, m.Code AS MemberCode, f.Name AS FamilyName, a.FirstName, a.MiddleName, a.LastName, a.AnointingDate, a.Location, a.Place,
               a.MinisterName, a.MassDate, a.BookNumber, a.BookPage, a.EntryNumber, a.Notations, a.Remarks
        FROM Parish.AnointingOfTheSick AS a
             LEFT JOIN Parish.Member AS m ON m.Id = a.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE a.Id = @Id AND a.ParishId = @ParishId AND a.IsDeleted = 0
          AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId);
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT a.Id
        FROM Parish.AnointingOfTheSick AS a
        WHERE a.ParishId = @ParishId AND a.IsDeleted = 0
          AND (@FromDate IS NULL OR a.AnointingDate >= @FromDate)
          AND (@ToDate IS NULL OR a.AnointingDate <= @ToDate)
          AND (@Search IS NULL OR a.LastName LIKE @Search + N'%' OR a.FirstName LIKE @Search + N'%' OR a.Code LIKE @Search + N'%')
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = a.MemberId AND m.FamilyId = @OwnFamilyId))
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN a.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN a.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN a.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN a.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN a.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN a.FirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN a.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN a.MinisterName END DESC,
                 CASE WHEN @SortBy = N'anointingDate' AND @SortDescending = 0 THEN a.AnointingDate END ASC,
                 a.AnointingDate DESC,
                 a.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT a.Id, a.Code, a.MemberId, f.Name AS FamilyName, a.FirstName, a.MiddleName, a.LastName, a.AnointingDate, a.Location, a.Place, a.MassDate, a.MinisterName
        FROM @Page AS pg
             INNER JOIN Parish.AnointingOfTheSick AS a ON a.Id = pg.Id
             LEFT JOIN Parish.Member AS m ON m.Id = a.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.AnointingOfTheSick AS a
        WHERE a.ParishId = @ParishId AND a.IsDeleted = 0
          AND (@FromDate IS NULL OR a.AnointingDate >= @FromDate)
          AND (@ToDate IS NULL OR a.AnointingDate <= @ToDate)
          AND (@Search IS NULL OR a.LastName LIKE @Search + N'%' OR a.FirstName LIKE @Search + N'%' OR a.Code LIKE @Search + N'%')
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = a.MemberId AND m.FamilyId = @OwnFamilyId))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT ISNULL(s.IsAutomaticCode, CAST(1 AS bit)) AS IsAutomaticCode, s.AnointingCodePrefix AS CodePrefix, p.Name AS ParishName,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS s ON s.ParishId = p.Id
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_AnointingOfTheSick_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Funeral_Manage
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
    @DateOfDeath    date           = NULL,
    @PlaceOfDeath   nvarchar(150)  = NULL,
    @CauseOfDeath   nvarchar(150)  = NULL,
    @SpouseName     nvarchar(150)  = NULL,
    @Place          nvarchar(150)  = NULL,
    @BurialDate     date           = NULL,
    @BurialPlace    nvarchar(150)  = NULL,
    @MinisterName   nvarchar(150)  = NULL,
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

    DECLARE @FuneralKind tinyint = 9, @MemberRoleId int = 10;
    -- A caller of role 10 (a parishioner with sign-in) sees the entries of the members of the own family only; -1 finds nothing when the account has no member.
    DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;
    DECLARE @OldMemberId int, @OldMemberWasActive bit, @OldAccountWasActive bit, @NewMemberWasActive bit, @NewAccountWasActive bit, @NewId int;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Funeral WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @MemberId AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.Funeral WHERE MemberId = @MemberId AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @IsAutoCode bit = 1, @Prefix nvarchar(5), @NextNumber int;
        SELECT @IsAutoCode = IsAutomaticCode, @Prefix = BereavementCodePrefix FROM Parish.ParishSetting WHERE ParishId = @ParishId;

        IF @IsAutoCode = 0 AND NULLIF(LTRIM(RTRIM(@Code)), N'') IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Funeral WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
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
                WHERE ParishId = @ParishId AND CodeKind = @FuneralKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @FuneralKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));

                -- A code typed while the parish used manual codes can hold the number the counter gives now: the save is refused and the number stays used.
                IF EXISTS (SELECT 1 FROM Parish.Funeral WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result;
                    RETURN;
                END
            END

            -- P31: the deceased member and the member's sign-in account become inactive; their states are kept for the restore.
            IF @MemberId IS NOT NULL
            BEGIN
                SELECT @NewMemberWasActive = m.IsActive, @NewAccountWasActive = u.IsActive
                FROM Parish.Member AS m WITH (UPDLOCK)
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                WHERE m.Id = @MemberId;

                UPDATE Parish.Member SET IsActive = 0, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @MemberId;
                UPDATE u SET u.IsActive = 0, u.UpdatedBy = @CreatedBy, u.UpdatedAt = SYSUTCDATETIME()
                FROM dbo.UserDetails AS u INNER JOIN Parish.Member AS m ON m.UserId = u.Id
                WHERE m.Id = @MemberId;
            END

            INSERT INTO Parish.Funeral (ParishId, Code, MemberId, FirstName, MiddleName, LastName, DateOfDeath, PlaceOfDeath, CauseOfDeath, SpouseName, Place, BurialDate,
                                        BurialPlace, MinisterName, BookNumber, BookPage, EntryNumber, Notations, Remarks, MemberWasActive, AccountWasActive, CreatedBy)
            VALUES (@ParishId, @Code, @MemberId, @FirstName, @MiddleName, @LastName, @DateOfDeath, @PlaceOfDeath, @CauseOfDeath, @SpouseName, @Place, @BurialDate,
                    @BurialPlace, @MinisterName, @BookNumber, @BookPage, @EntryNumber, @Notations, @Remarks, @NewMemberWasActive, @NewAccountWasActive, @CreatedBy);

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

    IF @ActionId = 2 OR @ActionId = 3
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @OldMemberId = MemberId, @OldMemberWasActive = MemberWasActive, @OldAccountWasActive = AccountWasActive
            FROM Parish.Funeral WITH (UPDLOCK)
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            -- A delete, or a move to another person (or to no member), gives the previous person back the states the funeral took.
            IF @OldMemberId IS NOT NULL AND (@ActionId = 3 OR @MemberId IS NULL OR @MemberId <> @OldMemberId)
            BEGIN
                UPDATE Parish.Member SET IsActive = ISNULL(@OldMemberWasActive, 1), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @OldMemberId;
                UPDATE u SET u.IsActive = ISNULL(@OldAccountWasActive, u.IsActive), u.UpdatedBy = @UpdatedBy, u.UpdatedAt = SYSUTCDATETIME()
                FROM dbo.UserDetails AS u INNER JOIN Parish.Member AS m ON m.UserId = u.Id
                WHERE m.Id = @OldMemberId;
            END

            IF @ActionId = 3
            BEGIN
                UPDATE Parish.Funeral
                SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                COMMIT TRANSACTION;
                SELECT 1 AS Result;
                RETURN;
            END

            -- The new person of a moved funeral becomes inactive, the states kept as on an insert; an unchanged person keeps the stored states.
            IF @MemberId IS NOT NULL AND (@OldMemberId IS NULL OR @MemberId <> @OldMemberId)
            BEGIN
                SELECT @NewMemberWasActive = m.IsActive, @NewAccountWasActive = u.IsActive
                FROM Parish.Member AS m WITH (UPDLOCK)
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                WHERE m.Id = @MemberId;

                UPDATE Parish.Member SET IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @MemberId;
                UPDATE u SET u.IsActive = 0, u.UpdatedBy = @UpdatedBy, u.UpdatedAt = SYSUTCDATETIME()
                FROM dbo.UserDetails AS u INNER JOIN Parish.Member AS m ON m.UserId = u.Id
                WHERE m.Id = @MemberId;
            END
            ELSE IF @MemberId IS NOT NULL
                SELECT @NewMemberWasActive = @OldMemberWasActive, @NewAccountWasActive = @OldAccountWasActive;

            UPDATE Parish.Funeral
            SET MemberId = @MemberId, FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName, DateOfDeath = @DateOfDeath, PlaceOfDeath = @PlaceOfDeath,
                CauseOfDeath = @CauseOfDeath, SpouseName = @SpouseName, Place = @Place, BurialDate = @BurialDate, BurialPlace = @BurialPlace,
                MinisterName = @MinisterName, BookNumber = @BookNumber, BookPage = @BookPage, EntryNumber = @EntryNumber, Notations = @Notations, Remarks = @Remarks,
                MemberWasActive = @NewMemberWasActive, AccountWasActive = @NewAccountWasActive, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 4 OR @ActionId = 7
    BEGIN
        SELECT x.Id, x.Code, x.MemberId, m.Code AS MemberCode, f.Name AS FamilyName, x.FirstName, x.MiddleName, x.LastName, x.DateOfDeath, x.PlaceOfDeath,
               x.CauseOfDeath, x.SpouseName, x.Place, x.BurialDate, x.BurialPlace, x.MinisterName, x.BookNumber, x.BookPage, x.EntryNumber, x.Notations, x.Remarks
        FROM Parish.Funeral AS x
             LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE x.Id = @Id AND x.ParishId = @ParishId AND x.IsDeleted = 0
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
        SELECT x.Id
        FROM Parish.Funeral AS x
        WHERE x.ParishId = @ParishId AND x.IsDeleted = 0
          AND (@FromDate IS NULL OR x.DateOfDeath >= @FromDate)
          AND (@ToDate IS NULL OR x.DateOfDeath <= @ToDate)
          AND (@Search IS NULL OR x.LastName LIKE @Search + N'%' OR x.FirstName LIKE @Search + N'%' OR x.Code LIKE @Search + N'%')
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = x.MemberId AND m.FamilyId = @OwnFamilyId))
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN x.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN x.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN x.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN x.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN x.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN x.FirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN x.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN x.MinisterName END DESC,
                 CASE WHEN @SortBy = N'burialDate' AND @SortDescending = 0 THEN x.BurialDate END ASC,
                 CASE WHEN @SortBy = N'burialDate' AND @SortDescending = 1 THEN x.BurialDate END DESC,
                 CASE WHEN @SortBy = N'deathDate' AND @SortDescending = 0 THEN x.DateOfDeath END ASC,
                 x.DateOfDeath DESC,
                 x.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT x.Id, x.Code, x.MemberId, f.Name AS FamilyName, x.FirstName, x.MiddleName, x.LastName, x.DateOfDeath, x.PlaceOfDeath, x.BurialDate, x.MinisterName
        FROM @Page AS pg
             INNER JOIN Parish.Funeral AS x ON x.Id = pg.Id
             LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Funeral AS x
        WHERE x.ParishId = @ParishId AND x.IsDeleted = 0
          AND (@FromDate IS NULL OR x.DateOfDeath >= @FromDate)
          AND (@ToDate IS NULL OR x.DateOfDeath <= @ToDate)
          AND (@Search IS NULL OR x.LastName LIKE @Search + N'%' OR x.FirstName LIKE @Search + N'%' OR x.Code LIKE @Search + N'%')
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = x.MemberId AND m.FamilyId = @OwnFamilyId))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT ISNULL(s.IsAutomaticCode, CAST(1 AS bit)) AS IsAutomaticCode, s.BereavementCodePrefix AS CodePrefix, p.Name AS ParishName,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS s ON s.ParishId = p.Id
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Funeral_Manage: unknown @ActionId.', 1;
END
GO
