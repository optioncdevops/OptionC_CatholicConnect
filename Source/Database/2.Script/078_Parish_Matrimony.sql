-- The Matrimony register of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 5.11, 5.12 and 5.17, phase 5 step C; decisions P16 and P29 to P32).
-- Replaces the legacy Parish.MatrimonyDetails (a heap with no key, parish name, address and city copied in, only one spouse linked to a member),
-- [Parish].[SaveMatrimonyDetails] (the code built from the member prefix and a row count, the code checked against every parish, the duplicate rule tied to the
-- family sent by the browser, no transaction), [Parish].[GetMatrimonyDetails] (the middle names not read back, so an edit blanked them; the operator-precedence leak
-- of deleted and other-parish rows; the sort on a formatted date string), [Parish].[DeleteMatrimonyDetails] (any entry of any parish by a bare id),
-- [Parish].[GetMatrimonyMemberDetailsById] (one row per family, the parents through the scalar dbo.GetFamilyRelationByID) and the anonymous certificate
-- [Parish].[GetMatrimonyCertificate].
--
-- Parish.Matrimony         one entry of the register: the code (unique per parish among the live rows); the groom and the bride, each an optional member of the
--                          parish (P30: both spouses linkable; the legacy linked one and typed the other) with the names always stored on the entry, the optional
--                          date of birth and the optional parents (prefilled from the member and the baptism); the date of the marriage, the two witnesses (required,
--                          the legacy form rule), the place and the minister, the optional book, page and entry numbers, notations and remarks, soft delete, audit.
--                          A spouse is never both groom and bride (CK_Matrimony_Spouses); a member has at most one live entry per marriage date (a widowed member
--                          may marry again, so the register is not one entry per member). The legacy family names are not kept: the family of a linked spouse
--                          is read from the member.
--
-- Parish.usp_Matrimony_Manage, @ActionId in ascending order with no gaps, the same contract as Parish.usp_Eucharist_Manage (script 077); @ParishId is always the
-- signed-in user's parish and @UserId / @RoleId the caller (a caller of role 10 sees only the entries where the groom or the bride is of the own family):
--   1 = insert (DefaultNumber.One)    Result: the new Id, or 0 parish gone, -2 a spouse is not a member of the parish, -3 code required, -4 the same member as groom
--                                     and bride, -96 a linked spouse has no baptism (neither a live baptism entry nor a baptism date on the sacrament summary, P31),
--                                     -97 a spouse already has a live entry with the same marriage date, -99 code used by a live entry of the parish. The code is
--                                     the matrimony prefix + the next number of Parish.CodeCounter (kind 7) when the parish has automatic codes (or no setting row)
--   2 = update (Two)                  Result: 1, 0 not found in the parish, -2, -4, -96 (only for a spouse who changes), -97 (the row itself excluded); the code is
--                                     not changed
--   3 = delete (Three)                soft delete; Result: 1, 0 not found
--   4 = get by id (Four)              one row with the member code and family name of each linked spouse, or none
--   5 = get list (Five)               one page (search: prefix of the groom's or the bride's last or first name, or of the code; optional date range on the marriage
--                                     date; sort code / groomName / brideName / ministerName / marriageDate, default the marriage date, newest first), then the count
--   6 = options (Six)                 one row: IsAutomaticCode, the matrimony prefix, the parish name (the default place) and the pastor name (the default minister)
--   7 = certificate (Seven)           two result sets: the entry as action 4 (none when not of the parish or the caller's family), then the parish header
-- Parish.usp_Baptism_Manage is re-created with the rule of P31 extended to matrimony: a baptism whose member has a live eucharist, confirmation or matrimony entry
--   (as groom or bride) cannot be deleted (3) nor moved to another person or to no member (2); Result -95. Its other actions are unchanged from script 077.
-- Depends on: 013_dbo_Parish.sql, 059_Parish_ParishSetting.sql, 064_Parish_People.sql, 076_Parish_Baptism.sql, 077_Parish_EucharistConfirmation.sql. Safe to run
-- more than once. Run with sqlcmd -I.
-- Indexes: UX_Matrimony_ParishId_Code (the code rule), IX_Matrimony_GroomMemberId and IX_Matrimony_BrideMemberId (the date rule, the baptism delete rule and the
-- family scope), IX_Matrimony_List (the list by date and the count), IX_Matrimony_GroomName and IX_Matrimony_BrideName (the name search and sort).
-- Plan check (2026-11-12, 100,000 entries of one parish inserted and rolled back; times include the OPTION (RECOMPILE) compile): page 1 by date 3 logical reads
-- plus 373 for the count (355 ms), a prefix search of the groom's last name 246 + 1,741 (949 ms, the first compile), of the bride's last name 262 + 1,741 (207 ms),
-- page 2,500 by the bride's name 3,137 + 373 (258 ms), a one-year range 3 + 67 (137 ms), get by id 3 reads (0 ms). A parish records a few dozen marriages a
-- year, so this is far above real volume.

IF OBJECT_ID(N'Parish.Matrimony', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Matrimony
    (
        Id                int            IDENTITY (1, 1) NOT NULL,
        ParishId          int            NOT NULL,
        Code              nvarchar(20)   NOT NULL,
        GroomMemberId     int            NULL,
        GroomFirstName    nvarchar(100)  NOT NULL,
        GroomMiddleName   nvarchar(100)  NULL,
        GroomLastName     nvarchar(100)  NOT NULL,
        GroomDateOfBirth  date           NULL,
        GroomFatherName   nvarchar(150)  NULL,
        GroomMotherName   nvarchar(150)  NULL,
        BrideMemberId     int            NULL,
        BrideFirstName    nvarchar(100)  NOT NULL,
        BrideMiddleName   nvarchar(100)  NULL,
        BrideLastName     nvarchar(100)  NOT NULL,
        BrideDateOfBirth  date           NULL,
        BrideFatherName   nvarchar(150)  NULL,
        BrideMotherName   nvarchar(150)  NULL,
        MarriageDate      date           NOT NULL,
        FirstWitnessName  nvarchar(150)  NOT NULL,
        SecondWitnessName nvarchar(150)  NOT NULL,
        Place             nvarchar(150)  NOT NULL,
        MinisterName      nvarchar(150)  NOT NULL,
        BookNumber        nvarchar(20)   NULL,
        BookPage          nvarchar(20)   NULL,
        EntryNumber       nvarchar(20)   NULL,
        Notations         nvarchar(1000) NULL,
        Remarks           nvarchar(500)  NULL,
        IsDeleted         bit            NOT NULL CONSTRAINT DF_Matrimony_IsDeleted DEFAULT (0),
        CreatedBy         int            NULL,
        CreatedAt         datetime2(3)   NOT NULL CONSTRAINT DF_Matrimony_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int            NULL,
        UpdatedAt         datetime2(3)   NULL,
        CONSTRAINT PK_Matrimony PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Matrimony_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Matrimony_GroomMember FOREIGN KEY (GroomMemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT FK_Matrimony_BrideMember FOREIGN KEY (BrideMemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT CK_Matrimony_Spouses CHECK (GroomMemberId IS NULL OR BrideMemberId IS NULL OR GroomMemberId <> BrideMemberId)
    );
    CREATE UNIQUE INDEX UX_Matrimony_ParishId_Code ON Parish.Matrimony (ParishId, Code) WHERE IsDeleted = 0;
    CREATE INDEX IX_Matrimony_GroomMemberId ON Parish.Matrimony (GroomMemberId, MarriageDate) WHERE IsDeleted = 0 AND GroomMemberId IS NOT NULL;
    CREATE INDEX IX_Matrimony_BrideMemberId ON Parish.Matrimony (BrideMemberId, MarriageDate) WHERE IsDeleted = 0 AND BrideMemberId IS NOT NULL;
    CREATE INDEX IX_Matrimony_List ON Parish.Matrimony (ParishId, MarriageDate DESC, Id DESC)
        INCLUDE (Code, GroomMemberId, GroomFirstName, GroomLastName, BrideMemberId, BrideFirstName, BrideLastName, MinisterName) WHERE IsDeleted = 0;
    CREATE INDEX IX_Matrimony_GroomName ON Parish.Matrimony (ParishId, GroomLastName, GroomFirstName) INCLUDE (Code, MarriageDate) WHERE IsDeleted = 0;
    CREATE INDEX IX_Matrimony_BrideName ON Parish.Matrimony (ParishId, BrideLastName, BrideFirstName) INCLUDE (Code, MarriageDate) WHERE IsDeleted = 0;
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
        -- P31: the baptism of a member with a live eucharist, confirmation or matrimony entry stays: it is not deleted, nor moved to another person or to no member.
        IF EXISTS (SELECT 1
                   FROM Parish.Baptism AS b
                   WHERE b.Id = @Id AND b.ParishId = @ParishId AND b.IsDeleted = 0 AND b.MemberId IS NOT NULL
                     AND (@ActionId = 3 OR @MemberId IS NULL OR @MemberId <> b.MemberId)
                     AND (EXISTS (SELECT 1 FROM Parish.Eucharist AS e WHERE e.MemberId = b.MemberId AND e.IsDeleted = 0)
                          OR EXISTS (SELECT 1 FROM Parish.Confirmation AS c WHERE c.MemberId = b.MemberId AND c.IsDeleted = 0)
                          OR EXISTS (SELECT 1 FROM Parish.Matrimony AS mg WHERE mg.GroomMemberId = b.MemberId AND mg.IsDeleted = 0)
                          OR EXISTS (SELECT 1 FROM Parish.Matrimony AS mb WHERE mb.BrideMemberId = b.MemberId AND mb.IsDeleted = 0)))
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

CREATE OR ALTER PROCEDURE Parish.usp_Matrimony_Manage
    @ActionId          int,
    @ParishId          int,
    @UserId            int            = NULL,
    @RoleId            int            = NULL,
    @Id                int            = NULL,
    @Code              nvarchar(20)   = NULL,
    @GroomMemberId     int            = NULL,
    @GroomFirstName    nvarchar(100)  = NULL,
    @GroomMiddleName   nvarchar(100)  = NULL,
    @GroomLastName     nvarchar(100)  = NULL,
    @GroomDateOfBirth  date           = NULL,
    @GroomFatherName   nvarchar(150)  = NULL,
    @GroomMotherName   nvarchar(150)  = NULL,
    @BrideMemberId     int            = NULL,
    @BrideFirstName    nvarchar(100)  = NULL,
    @BrideMiddleName   nvarchar(100)  = NULL,
    @BrideLastName     nvarchar(100)  = NULL,
    @BrideDateOfBirth  date           = NULL,
    @BrideFatherName   nvarchar(150)  = NULL,
    @BrideMotherName   nvarchar(150)  = NULL,
    @MarriageDate      date           = NULL,
    @FirstWitnessName  nvarchar(150)  = NULL,
    @SecondWitnessName nvarchar(150)  = NULL,
    @Place             nvarchar(150)  = NULL,
    @MinisterName      nvarchar(150)  = NULL,
    @BookNumber        nvarchar(20)   = NULL,
    @BookPage          nvarchar(20)   = NULL,
    @EntryNumber       nvarchar(20)   = NULL,
    @Notations         nvarchar(1000) = NULL,
    @Remarks           nvarchar(500)  = NULL,
    @CreatedBy         int            = NULL,
    @UpdatedBy         int            = NULL,
    @FromDate          date           = NULL,
    @ToDate            date           = NULL,
    @PageNumber        int            = 1,
    @PageSize          int            = 10,
    @Search            nvarchar(100)  = NULL,
    @SortBy            nvarchar(50)   = NULL,
    @SortDescending    bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MatrimonyKind tinyint = 7, @MemberRoleId int = 10;
    -- A caller of role 10 (a parishioner with sign-in) sees the entries where the groom or the bride is of the own family only; -1 finds nothing when the account
    -- has no member.
    DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Matrimony WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF (@GroomMemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @GroomMemberId AND ParishId = @ParishId AND IsDeleted = 0))
           OR (@BrideMemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @BrideMemberId AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @GroomMemberId = @BrideMemberId
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        -- One live entry per member and marriage date (a member may marry again, but the same marriage is not entered twice).
        IF EXISTS (SELECT 1 FROM Parish.Matrimony
                   WHERE IsDeleted = 0 AND MarriageDate = @MarriageDate AND (@ActionId = 1 OR Id <> @Id)
                     AND (GroomMemberId IN (@GroomMemberId, @BrideMemberId) OR BrideMemberId IN (@GroomMemberId, @BrideMemberId)))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        -- P31: a linked spouse needs a baptism (a live entry, or a baptism date on the sacrament summary); an update checks only a spouse who changes.
        IF (@GroomMemberId IS NOT NULL
            AND (@ActionId = 1 OR NOT EXISTS (SELECT 1 FROM Parish.Matrimony WHERE Id = @Id AND GroomMemberId = @GroomMemberId))
            AND NOT EXISTS (SELECT 1 FROM Parish.Baptism WHERE MemberId = @GroomMemberId AND IsDeleted = 0)
            AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament WHERE MemberId = @GroomMemberId AND BaptismDate IS NOT NULL))
           OR (@BrideMemberId IS NOT NULL
               AND (@ActionId = 1 OR NOT EXISTS (SELECT 1 FROM Parish.Matrimony WHERE Id = @Id AND BrideMemberId = @BrideMemberId))
               AND NOT EXISTS (SELECT 1 FROM Parish.Baptism WHERE MemberId = @BrideMemberId AND IsDeleted = 0)
               AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament WHERE MemberId = @BrideMemberId AND BaptismDate IS NOT NULL))
        BEGIN
            SELECT -96 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @IsAutoCode bit = 1, @Prefix nvarchar(5), @NextNumber int, @NewId int;
        SELECT @IsAutoCode = IsAutomaticCode, @Prefix = MatrimonyCodePrefix FROM Parish.ParishSetting WHERE ParishId = @ParishId;

        IF @IsAutoCode = 0 AND NULLIF(LTRIM(RTRIM(@Code)), N'') IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Matrimony WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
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
                WHERE ParishId = @ParishId AND CodeKind = @MatrimonyKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @MatrimonyKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));

                -- A code typed while the parish used manual codes can hold the number the counter gives now: the save is refused and the number stays used.
                IF EXISTS (SELECT 1 FROM Parish.Matrimony WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result;
                    RETURN;
                END
            END

            INSERT INTO Parish.Matrimony (ParishId, Code, GroomMemberId, GroomFirstName, GroomMiddleName, GroomLastName, GroomDateOfBirth, GroomFatherName,
                                          GroomMotherName, BrideMemberId, BrideFirstName, BrideMiddleName, BrideLastName, BrideDateOfBirth, BrideFatherName,
                                          BrideMotherName, MarriageDate, FirstWitnessName, SecondWitnessName, Place, MinisterName, BookNumber, BookPage, EntryNumber,
                                          Notations, Remarks, CreatedBy)
            VALUES (@ParishId, @Code, @GroomMemberId, @GroomFirstName, @GroomMiddleName, @GroomLastName, @GroomDateOfBirth, @GroomFatherName, @GroomMotherName,
                    @BrideMemberId, @BrideFirstName, @BrideMiddleName, @BrideLastName, @BrideDateOfBirth, @BrideFatherName, @BrideMotherName, @MarriageDate,
                    @FirstWitnessName, @SecondWitnessName, @Place, @MinisterName, @BookNumber, @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy);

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
        UPDATE Parish.Matrimony
        SET GroomMemberId = @GroomMemberId, GroomFirstName = @GroomFirstName, GroomMiddleName = @GroomMiddleName, GroomLastName = @GroomLastName,
            GroomDateOfBirth = @GroomDateOfBirth, GroomFatherName = @GroomFatherName, GroomMotherName = @GroomMotherName, BrideMemberId = @BrideMemberId,
            BrideFirstName = @BrideFirstName, BrideMiddleName = @BrideMiddleName, BrideLastName = @BrideLastName, BrideDateOfBirth = @BrideDateOfBirth,
            BrideFatherName = @BrideFatherName, BrideMotherName = @BrideMotherName, MarriageDate = @MarriageDate, FirstWitnessName = @FirstWitnessName,
            SecondWitnessName = @SecondWitnessName, Place = @Place, MinisterName = @MinisterName, BookNumber = @BookNumber, BookPage = @BookPage,
            EntryNumber = @EntryNumber, Notations = @Notations, Remarks = @Remarks, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.Matrimony
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4 OR @ActionId = 7
    BEGIN
        SELECT x.Id, x.Code, x.GroomMemberId, gm.Code AS GroomMemberCode, gf.Name AS GroomFamilyName, x.GroomFirstName, x.GroomMiddleName, x.GroomLastName,
               x.GroomDateOfBirth, x.GroomFatherName, x.GroomMotherName, x.BrideMemberId, bm.Code AS BrideMemberCode, bf.Name AS BrideFamilyName, x.BrideFirstName,
               x.BrideMiddleName, x.BrideLastName, x.BrideDateOfBirth, x.BrideFatherName, x.BrideMotherName, x.MarriageDate, x.FirstWitnessName, x.SecondWitnessName,
               x.Place, x.MinisterName, x.BookNumber, x.BookPage, x.EntryNumber, x.Notations, x.Remarks
        FROM Parish.Matrimony AS x
             LEFT JOIN Parish.Member AS gm ON gm.Id = x.GroomMemberId
             LEFT JOIN Parish.Family AS gf ON gf.Id = gm.FamilyId
             LEFT JOIN Parish.Member AS bm ON bm.Id = x.BrideMemberId
             LEFT JOIN Parish.Family AS bf ON bf.Id = bm.FamilyId
        WHERE x.Id = @Id AND x.ParishId = @ParishId AND x.IsDeleted = 0
          AND (@OwnFamilyId IS NULL OR gm.FamilyId = @OwnFamilyId OR bm.FamilyId = @OwnFamilyId);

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
        FROM Parish.Matrimony AS x
        WHERE x.ParishId = @ParishId AND x.IsDeleted = 0
          AND (@FromDate IS NULL OR x.MarriageDate >= @FromDate)
          AND (@ToDate IS NULL OR x.MarriageDate <= @ToDate)
          AND (@Search IS NULL OR x.GroomLastName LIKE @Search + N'%' OR x.GroomFirstName LIKE @Search + N'%' OR x.BrideLastName LIKE @Search + N'%'
               OR x.BrideFirstName LIKE @Search + N'%' OR x.Code LIKE @Search + N'%')
          AND (@OwnFamilyId IS NULL
               OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = x.GroomMemberId AND m.FamilyId = @OwnFamilyId)
               OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = x.BrideMemberId AND m.FamilyId = @OwnFamilyId))
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN x.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN x.Code END DESC,
                 CASE WHEN @SortBy = N'groomName' AND @SortDescending = 0 THEN x.GroomLastName END ASC,
                 CASE WHEN @SortBy = N'groomName' AND @SortDescending = 0 THEN x.GroomFirstName END ASC,
                 CASE WHEN @SortBy = N'groomName' AND @SortDescending = 1 THEN x.GroomLastName END DESC,
                 CASE WHEN @SortBy = N'groomName' AND @SortDescending = 1 THEN x.GroomFirstName END DESC,
                 CASE WHEN @SortBy = N'brideName' AND @SortDescending = 0 THEN x.BrideLastName END ASC,
                 CASE WHEN @SortBy = N'brideName' AND @SortDescending = 0 THEN x.BrideFirstName END ASC,
                 CASE WHEN @SortBy = N'brideName' AND @SortDescending = 1 THEN x.BrideLastName END DESC,
                 CASE WHEN @SortBy = N'brideName' AND @SortDescending = 1 THEN x.BrideFirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN x.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN x.MinisterName END DESC,
                 CASE WHEN @SortBy = N'marriageDate' AND @SortDescending = 0 THEN x.MarriageDate END ASC,
                 x.MarriageDate DESC,
                 x.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT x.Id, x.Code, x.GroomMemberId, x.GroomFirstName, x.GroomMiddleName, x.GroomLastName, x.BrideMemberId, x.BrideFirstName, x.BrideMiddleName,
               x.BrideLastName, x.MarriageDate, x.FirstWitnessName, x.SecondWitnessName, x.MinisterName
        FROM @Page AS pg
             INNER JOIN Parish.Matrimony AS x ON x.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Matrimony AS x
        WHERE x.ParishId = @ParishId AND x.IsDeleted = 0
          AND (@FromDate IS NULL OR x.MarriageDate >= @FromDate)
          AND (@ToDate IS NULL OR x.MarriageDate <= @ToDate)
          AND (@Search IS NULL OR x.GroomLastName LIKE @Search + N'%' OR x.GroomFirstName LIKE @Search + N'%' OR x.BrideLastName LIKE @Search + N'%'
               OR x.BrideFirstName LIKE @Search + N'%' OR x.Code LIKE @Search + N'%')
          AND (@OwnFamilyId IS NULL
               OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = x.GroomMemberId AND m.FamilyId = @OwnFamilyId)
               OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = x.BrideMemberId AND m.FamilyId = @OwnFamilyId))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT ISNULL(s.IsAutomaticCode, CAST(1 AS bit)) AS IsAutomaticCode, s.MatrimonyCodePrefix AS CodePrefix, p.Name AS ParishName,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS s ON s.ParishId = p.Id
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Matrimony_Manage: unknown @ActionId.', 1;
END
GO
