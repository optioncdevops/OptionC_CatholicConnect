-- Event phase 3 (Content), part 2: the sponsors of an event. Table Event.Sponsor and procedure Event.usp_Sponsor_Manage. Replaces the legacy procedure
-- [EMS].[SponsorsDetails] (ActionIds 1 list, 2 save, 3 delete, 5 get by id), whose body is not available: the rules are re-specified from the callers
-- (EMS_SponsorsController, sponsor.js, Sponsors.cshtml) and recorded as decisions of .claude/phases/Event/phase-3-content/PHASE.md (P3-4, P3-5, P3-8 to P3-10, P3-14).
-- A sponsor belongs to one event of the parish: a name, the type of sponsorship (1 Title Sponsor, 2 Associate Sponsor: the legacy fixed list) and the type of
-- donation (1 Amount: Amount decimal(18,2) > 0; 2 In Kind Gifts: ItemName and ItemCount > 0). The fields of the other donation type are stored NULL (the legacy sent
-- 0 and ''). No duplicate check (the legacy had none; a sponsor may give money and goods as two rows). One logo file per sponsor (server-chosen name).
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data.
-- Result codes (a Result column with a FileName column): > 0 the new id, 1 done, 0 the event or the sponsor is not found in the parish, -6 the event is Completed
-- (Event.fn_EventIsCompleted), -9 the Sponsors module of the event is switched off (Event.EventSetting.SponsorsEnabled = 0).
-- Every write (ActionIds 1, 2, 3, 6) first locks the event row (UPDLOCK) and checks, in this order: event of the parish (0), Completed (-6), module on (-9).
-- Event.usp_Sponsor_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)               Result = the new id, or 0 / -6 / -9
--   2 = update (Two)                             Result 1, or 0 / -6 / -9 (0 also for a sponsor that is not of the event or is deleted)
--   3 = delete (Three)                           soft delete (IsDeleted = 1; the logo file stays, decision P3-8); Result 1, or 0 / -6 / -9
--   4 = get by id (Four)                         one sponsor row; no row when it is not of the event, the event is not of the parish, or it is deleted
--   5 = list (Five)                              three result sets: the event header (EventName, IsCompleted, IsModuleEnabled; no row when the event is not of the
--                                                parish), one page (prefix search on the name; sort name / sponsorshipType, ascending or descending), the total count
--   6 = set logo (Six)                           @FileName (NULL removes it); Result 1 with FileName = the previous file (the service removes it), or 0 / -6 / -9
--   7 = get logo file name (Seven)               one row: Result 1 with FileName, or Result 0
-- Indexes: IX_Sponsor_EventId_Name (EventId, Name, Id) and IX_Sponsor_EventId_SponsorshipType (EventId, SponsorshipType, Name, Id), both WHERE IsDeleted = 0 and
-- covering the list columns (each sort reads one index in its order, no key lookup).
-- Writes: SET XACT_ABORT ON, one transaction. Depends on: 082_dbo_Event.sql, 083_Event_Event.sql (Event.EventSetting, Event.fn_EventIsCompleted).
-- Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-13, scratch database CcEventScratch, 100,000 sponsors of one event plus 3 of another, inserted inside a transaction that was rolled back;
-- SET STATISTICS IO ON, actual plans): see the figures below and .claude/phases/Event/phase-3-content/TEST.md.
--   ActionId 5, default sort (name ascending), page 1:   3 reads, Index Seek IX_Sponsor_EventId_Name ORDERED FORWARD + Top, no Sort, no key lookup
--   name descending, page 1:                              3 reads, the same index ORDERED BACKWARD + Top, no Sort
--   sponsorshipType ascending / descending, page 1:       3 / 3 reads, Index Seek IX_Sponsor_EventId_SponsorshipType forward / backward + Top, no Sort
--   search "Sponsor0001" (prefix of the name):            page 3 reads, count 5 reads (100 matches), range seek on IX_Sponsor_EventId_Name
--   last page (10,000):                                   758 reads (the index is read to the offset)
--   total count:                                          758 reads, Stream Aggregate over a seek of IX_Sponsor_EventId_Name
--   another event (3 sponsors):                           page 3 reads, count 4 reads

IF OBJECT_ID(N'Event.Sponsor', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Sponsor
    (
        Id              int            IDENTITY (1, 1) NOT NULL,
        EventId         int            NOT NULL,
        Name            nvarchar(100)  NOT NULL,
        SponsorshipType tinyint        NOT NULL,
        DonationType    tinyint        NOT NULL,
        Amount          decimal(18, 2) NULL,
        ItemName        nvarchar(150)  NULL,
        ItemCount       int            NULL,
        LogoFileName    nvarchar(255)  NULL,
        IsDeleted       bit            NOT NULL CONSTRAINT DF_Sponsor_IsDeleted DEFAULT (0),
        CreatedBy       int            NULL,
        CreatedAt       datetime2(3)   NOT NULL CONSTRAINT DF_Sponsor_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy       int            NULL,
        UpdatedAt       datetime2(3)   NULL,
        CONSTRAINT PK_Sponsor PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Sponsor_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_Sponsor_SponsorshipType CHECK (SponsorshipType IN (1, 2)),
        CONSTRAINT CK_Sponsor_Donation CHECK ((DonationType = 1 AND Amount > 0 AND ItemName IS NULL AND ItemCount IS NULL)
                                              OR (DonationType = 2 AND Amount IS NULL AND ItemName IS NOT NULL AND ItemCount > 0))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Sponsor') AND name = N'IX_Sponsor_EventId_Name')
    CREATE INDEX IX_Sponsor_EventId_Name ON Event.Sponsor (EventId, Name, Id) INCLUDE (SponsorshipType, DonationType, Amount, ItemName, ItemCount, LogoFileName) WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Sponsor') AND name = N'IX_Sponsor_EventId_SponsorshipType')
    CREATE INDEX IX_Sponsor_EventId_SponsorshipType ON Event.Sponsor (EventId, SponsorshipType, Name, Id) INCLUDE (DonationType, Amount, ItemName, ItemCount, LogoFileName) WHERE IsDeleted = 0;
GO

CREATE OR ALTER PROCEDURE Event.usp_Sponsor_Manage
    @ActionId        int,
    @ParishId        int            = NULL,
    @UserId          int            = NULL,
    @EventId         int            = NULL,
    @Id              int            = NULL,
    @Name            nvarchar(100)  = NULL,
    @SponsorshipType tinyint        = NULL,
    @DonationType    tinyint        = NULL,
    @Amount          decimal(18, 2) = NULL,
    @ItemName        nvarchar(150)  = NULL,
    @ItemCount       int            = NULL,
    @FileName        nvarchar(255)  = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Previous nvarchar(255), @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @Name = LTRIM(RTRIM(@Name));
    -- Only the fields of the chosen donation type are kept (the check constraint CK_Sponsor_Donation holds the same rule).
    SET @Amount = CASE WHEN @DonationType = 1 THEN @Amount END;
    SET @ItemName = CASE WHEN @DonationType = 2 THEN NULLIF(LTRIM(RTRIM(@ItemName)), N'') END;
    SET @ItemCount = CASE WHEN @DonationType = 2 THEN @ItemCount END;

    -- The write guard of ActionIds 1, 2, 3 and 6: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3, 6)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND SponsorsEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            INSERT INTO Event.Sponsor (EventId, Name, SponsorshipType, DonationType, Amount, ItemName, ItemCount, CreatedBy)
            VALUES (@EventId, @Name, @SponsorshipType, @DonationType, @Amount, @ItemName, @ItemCount, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            UPDATE Event.Sponsor
            SET Name = @Name, SponsorshipType = @SponsorshipType, DonationType = @DonationType, Amount = @Amount, ItemName = @ItemName, ItemCount = @ItemCount,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            UPDATE Event.Sponsor SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT s.Id, s.Name, CAST(s.SponsorshipType AS int) AS SponsorshipType, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
        FROM Event.Sponsor AS s
        WHERE s.Id = @Id AND s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1;
    END
    ELSE IF @ActionId = 5   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.SponsorsEnabled, 1) AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        -- One statement per sort and direction, so each reads one index in its order (no sort operator); an unknown sort falls back to the name.
        IF @SortBy = N'sponsorshipType' AND @SortDescending = 1
            SELECT s.Id, s.Name, CAST(s.SponsorshipType AS int) AS SponsorshipType, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR s.Name LIKE @Search + N'%')
            ORDER BY s.SponsorshipType DESC, s.Name DESC, s.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'sponsorshipType'
            SELECT s.Id, s.Name, CAST(s.SponsorshipType AS int) AS SponsorshipType, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR s.Name LIKE @Search + N'%')
            ORDER BY s.SponsorshipType ASC, s.Name ASC, s.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortDescending = 1
            SELECT s.Id, s.Name, CAST(s.SponsorshipType AS int) AS SponsorshipType, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR s.Name LIKE @Search + N'%')
            ORDER BY s.Name DESC, s.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT s.Id, s.Name, CAST(s.SponsorshipType AS int) AS SponsorshipType, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR s.Name LIKE @Search + N'%')
            ORDER BY s.Name ASC, s.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Sponsor AS s
        WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR s.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- set the logo (NULL removes it): returns the previous FileName so the service removes that file
    BEGIN
        BEGIN TRY
            SELECT @Previous = LogoFileName, @NewId = Id FROM Event.Sponsor WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            UPDATE Event.Sponsor SET LogoFileName = @FileName, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- get the logo FileName (for serving): one result set, one row
    BEGIN
        SET @Previous = (SELECT s.LogoFileName FROM Event.Sponsor AS s WHERE s.Id = @Id AND s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1);
        SELECT CAST(CASE WHEN @Previous IS NULL THEN 0 ELSE 1 END AS int) AS Result, @Previous AS FileName;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
