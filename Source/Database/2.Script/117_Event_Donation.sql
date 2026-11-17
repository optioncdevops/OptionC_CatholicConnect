-- Event phase 8 (Donations and In-kind Items, Event side): the donations an organiser records for an event, the in-kind gift items of an event and the donor gifts
-- recorded against an item. Tables Event.Donation, Event.InKindItem, Event.InKindGift, procedures Event.usp_Donation_Manage and Event.usp_InKindItem_Manage. Replaces the
-- legacy procedures [EMS].[DonationsDetails] (ActionIds 1 list, 5 by id, 2 save, 3 delete) and [EMS].[DonationInKindItems] (1 list, 5 by id, 2 save, 3 delete, 6 donor
-- gifts, 7 activate / deactivate), whose bodies are not available: the rules are re-specified from the callers (EMS_DonationsController, ViewDonation.cshtml,
-- AddInKindItem.cshtml) and recorded as decisions P8-1 to P8-13 of .claude/phases/Event/phase-8-donations-and-in-kind-items/PHASE.md.
-- OWNER DECISION 2026-11-17 (P8-1): Event phase 8 uses its OWN tables in the Event schema; it does not depend on Donor phase 2 and reads and writes no Donor table
-- (the Donor service has its own donation tables). The menu features 13 Donations and 14 In-Kind Gifts and their default rights already exist (script 078): none is added.
-- A donation, an item and a gift belong to one event of the parish. The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is
-- "not found" (0), never data. Money is decimal(18,2) in the event's CurrencyCode. "Today" for the not-in-the-future rules is the date in the event's TimeZoneId (the
-- header returns it as Today). Computed here, never stored or sent by the client: ReceivedQuantity (the sum of the gifts of the item), GiftCount, the totals of the headers.
-- Result codes (a Result column): > 0 the new id, 1 done, 0 not found (event, donation, item or gift), -1 the item name is used in the event, -2 the payment type is not
-- a Payment Type (node 6) of the parish, -4 the item has gifts and cannot be deleted, -5 a donation or gift date in the future, -6 the event is Completed, -8 the event
-- already has 200 in-kind items, -9 the module switch of the event is off (Donation for donations, In-Kind Gifts for items and gifts), -28 the item is inactive and
-- takes no new gift. Every write first locks the event row (UPDLOCK) and checks, in this order: event of the parish (0), Completed (-6), module on (-9).
-- Event.usp_Donation_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)       Result = the new id, or 0 / -2 / -5 / -6 / -9
--   2 = update (Two)                     Result 1, or 0 / -2 / -5 / -6 / -9
--   3 = delete (Three)                   hard delete; Result 1, or 0 / -6 / -9
--   4 = by id (Four)                     three result sets: the header (EventName, IsCompleted, IsModuleEnabled, CurrencyCode, Today; no row = event not of the
--                                        parish), the donation (no row when @Id = 0 or not of the event), the payment types of the parish (node 6, seeded once as 080)
--   5 = list (Five)                      three result sets: the header with the total amount of the event (and Today), one page (prefix search on the donor name;
--                                        sort date (default, newest first) / name / amount; an unknown sort falls back to the date), the total count
-- Event.usp_InKindItem_Manage @ActionId, in ascending order with no gaps:
--   1  = insert item (One)               Result = the new id, or 0 / -1 / -6 / -8 / -9 (a new item is active)
--   2  = update item (Two)               Result 1, or 0 / -1 / -6 / -9
--   3  = delete item (Three)             hard delete of an item without gifts; Result 1, or 0 / -4 / -6 / -9
--   4  = item by id (Four)               two result sets: the header (EventName, IsCompleted, IsModuleEnabled; no row = event not of the parish), the item (none when
--                                        @Id = 0 or not of the event)
--   5  = list (Five)                     two result sets: the header (counts and the received total of the event), every item of the event (at most 200, by name)
--   6  = set active (Six)                @IsActive; Result 1, or 0 / -6 / -9
--   7  = insert gift (Seven)             @ItemId; Result = the new id, or 0 / -5 / -6 / -9 / -28
--   8  = update gift (Eight)             Result 1, or 0 / -5 / -6 / -9
--   9  = delete gift (Nine)              Result 1, or 0 / -6 / -9
--   10 = gift by id (Ten)                one row; none when not of the event
--   11 = gifts of an item (Eleven)       three result sets: the header (event flags, Today, the item with its totals; no row = item not of the event), one page (prefix
--                                        search on the donor name; sort date (default, newest first) / name / quantity), the total count
-- Indexes: IX_Donation_EventId_DonationDate (EventId, DonationDate DESC, Id DESC) INCLUDE the list columns: the default list and the event total without key lookups;
-- IX_Donation_EventId_Name and IX_Donation_EventId_Amount: the name and amount sorts and the name prefix search; IX_Donation_PaymentTypeId (the foreign key; a payment type
-- in use cannot be deleted in Support Data: error 547 answers -4 there); UX_InKindItem_EventId_Name (EventId, Name) INCLUDE (RequiredQuantity, IsActive): the unique name and
-- the list; IX_InKindGift_ItemId_GiftDate (ItemId, GiftDate DESC, Id DESC) INCLUDE (DonorName, DonorRole, Quantity): the item totals and the default gift page;
-- IX_InKindGift_ItemId_DonorName (ItemId, DonorName, Id) INCLUDE (...): the name sort and search; IX_InKindGift_EventId (EventId) INCLUDE (Quantity): the foreign key and the
-- received total of the list header.
-- Writes: SET XACT_ABORT ON, one transaction, the event row locked first, then the item row (UPDLOCK) before a gift is added or an item deleted, so a gift and a delete
-- cannot both pass. The unique-index errors 2601 / 2627 are answered -1.
-- Depends on: 078_Event_ModuleFeature.sql, 080_Event_SupportData.sql, 082_dbo_Event.sql, 083_Event_Event.sql (Event.EventSetting.DonationEnabled / InKindGiftsEnabled,
-- Event.fn_EventIsCompleted). Safe to run more than once. Run with sqlcmd -I.
-- Hand tests (2026-11-17, scratch database CcEventScratch, fictional rows, removed afterwards): every ActionId of both procedures for its success and each result code
-- (0 for another parish, a deleted event and an unknown row, -1 any letter case, -2 other parish and wrong node, -4, -5, -6, -8 at 200 items, -9, -28, trimming, the
-- seed of node 6 once, the sorts, the prefix search, THROW 50001 for an unknown ActionId).
-- Plan check (2026-11-17, scratch database, SET STATISTICS IO ON, logical reads; 100,001 donations of one event, one item with 100,003 gifts and 199 items without):
--   Donation list (ActionId 5), page size 10: header with the event total 726 reads (one pass over IX_Donation_EventId_DonationDate: the total of all donations is
--     inherent to the header); default page 1 (date desc) 3 reads + payment type names 30; page 5,000 366 reads (the index read to the offset); name asc / desc, amount
--     desc, date asc page 1: 3 to 5 reads; search "Donor 0999": 5 reads; total count 726 (no search) or 5 (search).
--   Found and fixed during the check: the page join read the whole donation table (300,194 reads) because the optimizer started from the 4 payment types and seeked
--     IX_Donation_PaymentTypeId, every donation being of one type -> OPTION (RECOMPILE, FORCE ORDER) on the page join (the page table, then the donation, then the
--     lookup: 30 reads). The item list read 184,400 (a scan of the gift index per item on skewed data) -> WITH (FORCESEEK) on the per-item totals (1,718 reads for
--     200 items, 922 of them the one item with 100,003 gifts).
--   Gifts of the big item (ActionId 11): header with the received total 922 reads (inherent: it sums the item's gifts), default page 156, name page 38, page 5,000 and
--     quantity sort 1,289 (a Top-N sort of the item's gifts: known limit, bounded by the gifts of one item), search "Giver 0999" 705 (the prefix over the date index:
--     known limit, bounded by one item), count 922 / 5.
--   Item list (ActionId 5): header 225 reads (IX_InKindGift_EventId), items 1,718 as above; the item by id 922 (its gift total). Writes: insert donation 28 reads,
--     insert gift 17 (the item row locked first), insert item at the limit 4, delete refused with gifts 3.
--   Known limits: the received quantities read the gifts of the event (all of them over the list; no stored total: the volume is a few hundred gifts per event), and
--     the quantity sort and the prefix search of one item's gifts read that item's gifts.

IF OBJECT_ID(N'Event.Donation', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Donation
    (
        Id            int            IDENTITY (1, 1) NOT NULL,
        EventId       int            NOT NULL,
        Name          nvarchar(100)  NOT NULL,
        PaymentTypeId int            NOT NULL,
        Amount        decimal(18, 2) NOT NULL,
        DonationDate  date           NOT NULL,
        CreatedBy     int            NULL,
        CreatedAt     datetime2(3)   NOT NULL CONSTRAINT DF_Donation_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int            NULL,
        UpdatedAt     datetime2(3)   NULL,
        CONSTRAINT PK_Donation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Donation_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT FK_Donation_PaymentType FOREIGN KEY (PaymentTypeId) REFERENCES Event.SupportData (Id),
        CONSTRAINT CK_Donation_Amount CHECK (Amount >= 0.01 AND Amount <= 99999999.99)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Donation') AND name = N'IX_Donation_EventId_DonationDate')
    CREATE INDEX IX_Donation_EventId_DonationDate ON Event.Donation (EventId, DonationDate DESC, Id DESC) INCLUDE (Name, PaymentTypeId, Amount);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Donation') AND name = N'IX_Donation_EventId_Name')
    CREATE INDEX IX_Donation_EventId_Name ON Event.Donation (EventId, Name, Id) INCLUDE (PaymentTypeId, Amount, DonationDate);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Donation') AND name = N'IX_Donation_EventId_Amount')
    CREATE INDEX IX_Donation_EventId_Amount ON Event.Donation (EventId, Amount, Id) INCLUDE (Name, PaymentTypeId, DonationDate);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Donation') AND name = N'IX_Donation_PaymentTypeId')
    CREATE INDEX IX_Donation_PaymentTypeId ON Event.Donation (PaymentTypeId);
GO

IF OBJECT_ID(N'Event.InKindItem', N'U') IS NULL
BEGIN
    CREATE TABLE Event.InKindItem
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        EventId          int           NOT NULL,
        Name             nvarchar(50)  NOT NULL,
        RequiredQuantity int           NOT NULL,
        IsActive         bit           NOT NULL CONSTRAINT DF_InKindItem_IsActive DEFAULT (1),
        CreatedBy        int           NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_InKindItem_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy        int           NULL,
        UpdatedAt        datetime2(3)  NULL,
        CONSTRAINT PK_InKindItem PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_InKindItem_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_InKindItem_RequiredQuantity CHECK (RequiredQuantity >= 0 AND RequiredQuantity <= 99999)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.InKindItem') AND name = N'UX_InKindItem_EventId_Name')
    CREATE UNIQUE INDEX UX_InKindItem_EventId_Name ON Event.InKindItem (EventId, Name) INCLUDE (RequiredQuantity, IsActive);
GO

IF OBJECT_ID(N'Event.InKindGift', N'U') IS NULL
BEGIN
    CREATE TABLE Event.InKindGift
    (
        Id         int           IDENTITY (1, 1) NOT NULL,
        ItemId     int           NOT NULL,
        EventId    int           NOT NULL,
        DonorName  nvarchar(100) NOT NULL,
        DonorRole  nvarchar(50)  NULL,
        Quantity   int           NOT NULL,
        GiftDate   date          NOT NULL,
        CreatedBy  int           NULL,
        CreatedAt  datetime2(3)  NOT NULL CONSTRAINT DF_InKindGift_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy  int           NULL,
        UpdatedAt  datetime2(3)  NULL,
        CONSTRAINT PK_InKindGift PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_InKindGift_InKindItem FOREIGN KEY (ItemId) REFERENCES Event.InKindItem (Id),
        CONSTRAINT FK_InKindGift_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_InKindGift_Quantity CHECK (Quantity >= 1 AND Quantity <= 99999)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.InKindGift') AND name = N'IX_InKindGift_ItemId_GiftDate')
    CREATE INDEX IX_InKindGift_ItemId_GiftDate ON Event.InKindGift (ItemId, GiftDate DESC, Id DESC) INCLUDE (DonorName, DonorRole, Quantity);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.InKindGift') AND name = N'IX_InKindGift_ItemId_DonorName')
    CREATE INDEX IX_InKindGift_ItemId_DonorName ON Event.InKindGift (ItemId, DonorName, Id) INCLUDE (DonorRole, Quantity, GiftDate);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.InKindGift') AND name = N'IX_InKindGift_EventId')
    CREATE INDEX IX_InKindGift_EventId ON Event.InKindGift (EventId) INCLUDE (Quantity);
GO

CREATE OR ALTER PROCEDURE Event.usp_Donation_Manage
    @ActionId       int,
    @ParishId       int            = NULL,
    @UserId         int            = NULL,
    @EventId        int            = NULL,
    @Id             int            = NULL,
    @Name           nvarchar(100)  = NULL,
    @PaymentTypeId  int            = NULL,
    @Amount         decimal(18, 2) = NULL,
    @DonationDate   date           = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Rows int, @Today date, @TimeZoneId nvarchar(50), @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @Name = LTRIM(RTRIM(@Name));

    -- An unknown or empty sort falls back to the date, newest first.
    IF @SortBy IS NULL OR @SortBy NOT IN (N'date', N'name', N'amount')
    BEGIN
        SET @SortBy = N'date';
        SET @SortDescending = 1;
    END

    -- The write guard: lock the event row, then the event of the parish (0), the Completed lock (-6) and the Donation switch (-9). The transaction it opens is
    -- committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1, @TimeZoneId = TimeZoneId FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND DonationEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END

        SET @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
    END
    ELSE
    BEGIN
        SELECT @Allowed = 1, @TimeZoneId = TimeZoneId FROM dbo.Event WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0;
        IF @Allowed = 1
            SET @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @PaymentTypeId AND ParishId = @ParishId AND NodeId = 6)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF @DonationDate > @Today
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            INSERT INTO Event.Donation (EventId, Name, PaymentTypeId, Amount, DonationDate, CreatedBy)
            VALUES (@EventId, @Name, @PaymentTypeId, @Amount, @DonationDate, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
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
            IF NOT EXISTS (SELECT 1 FROM Event.Donation WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @PaymentTypeId AND ParishId = @ParishId AND NodeId = 6)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF @DonationDate > @Today
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            UPDATE Event.Donation
            SET Name = @Name, PaymentTypeId = @PaymentTypeId, Amount = @Amount, DonationDate = @DonationDate, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (hard)
    BEGIN
        BEGIN TRY
            DELETE FROM Event.Donation WHERE Id = @Id AND EventId = @EventId;
            SET @Rows = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @Rows = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- by id (or the blank form for @Id = 0): header, donation, payment types
    BEGIN
        IF @Allowed = 1 AND NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE ParishId = @ParishId AND NodeId = 6)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                -- Two first reads of the same parish wait here; the second one finds the marker and copies nothing.
                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND NodeId = 6)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (ParishId, NodeId) VALUES (@ParishId, 6);

                    INSERT INTO Event.SupportData (ParishId, NodeId, Name)
                    SELECT @ParishId, 6, d.Name
                    FROM (VALUES (N'Cash'), (N'Cheque'), (N'Credit Card'), (N'Online')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.ParishId = @ParishId AND s.NodeId = 6 AND s.Name = d.Name);
                END

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                -- The unique indexes make a second copy harmless: only another error is real.
                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH
        END

        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.DonationEnabled, 1) AS bit) AS IsModuleEnabled, e.CurrencyCode,
               @Today AS Today
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        SELECT d.Id, d.Name, d.PaymentTypeId, t.Name AS PaymentTypeName, d.Amount, d.DonationDate, d.CreatedAt
        FROM Event.Donation AS d
        INNER JOIN Event.SupportData AS t ON t.Id = d.PaymentTypeId
        WHERE d.Id = @Id AND d.EventId = @EventId AND @Allowed = 1;

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.ParishId = @ParishId AND s.NodeId = 6 AND @Allowed = 1
        ORDER BY s.Name, s.Id;
    END
    ELSE IF @ActionId = 5   -- list: the header with the total, one page, then the total count
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.DonationEnabled, 1) AS bit) AS IsModuleEnabled, e.CurrencyCode,
               @Today AS Today, ISNULL(x.TotalAmount, 0) AS TotalAmount
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        OUTER APPLY (SELECT SUM(d.Amount) AS TotalAmount FROM Event.Donation AS d WHERE d.EventId = e.Id) AS x
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        DECLARE @Page TABLE (Id int NOT NULL PRIMARY KEY, RowNo int NOT NULL);

        -- The page is chosen first from the donation index of the sort, then the payment type name is read for its rows only (joining before the offset reads the
        -- lookup once per skipped row). The sort is a CASE whitelist folded by OPTION (RECOMPILE); the unique tie-breaker is the id, in the direction of the sort.
        INSERT INTO @Page (Id, RowNo)
        SELECT d.Id,
               ROW_NUMBER() OVER (ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN d.Name END ASC,
                                           CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN d.Name END DESC,
                                           CASE WHEN @SortBy = N'amount' AND @SortDescending = 0 THEN d.Amount END ASC,
                                           CASE WHEN @SortBy = N'amount' AND @SortDescending = 1 THEN d.Amount END DESC,
                                           CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN d.DonationDate END ASC,
                                           CASE WHEN @SortBy = N'date' AND @SortDescending = 1 THEN d.DonationDate END DESC,
                                           CASE WHEN @SortDescending = 0 THEN d.Id END ASC,
                                           CASE WHEN @SortDescending = 1 THEN d.Id END DESC)
        FROM Event.Donation AS d
        WHERE d.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR d.Name LIKE @Search + N'%')
        ORDER BY
            CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN d.Name END ASC,
            CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN d.Name END DESC,
            CASE WHEN @SortBy = N'amount' AND @SortDescending = 0 THEN d.Amount END ASC,
            CASE WHEN @SortBy = N'amount' AND @SortDescending = 1 THEN d.Amount END DESC,
            CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN d.DonationDate END ASC,
            CASE WHEN @SortBy = N'date' AND @SortDescending = 1 THEN d.DonationDate END DESC,
            CASE WHEN @SortDescending = 0 THEN d.Id END ASC,
            CASE WHEN @SortDescending = 1 THEN d.Id END DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT d.Id, d.Name, d.PaymentTypeId, t.Name AS PaymentTypeName, d.Amount, d.DonationDate, d.CreatedAt
        FROM @Page AS p
        INNER JOIN Event.Donation AS d ON d.Id = p.Id
        INNER JOIN Event.SupportData AS t ON t.Id = d.PaymentTypeId
        ORDER BY p.RowNo
        OPTION (RECOMPILE, FORCE ORDER);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Donation AS d
        WHERE d.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR d.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_InKindItem_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @EventId        int           = NULL,
    @Id             int           = NULL,
    @ItemId         int           = NULL,
    @Name           nvarchar(50)  = NULL,
    @RequiredQuantity int         = NULL,
    @IsActive       bit           = NULL,
    @DonorName      nvarchar(100) = NULL,
    @DonorRole      nvarchar(50)  = NULL,
    @Quantity       int           = NULL,
    @GiftDate       date          = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Rows int, @Today date, @TimeZoneId nvarchar(50), @ItemActive bit,
            @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @Name = LTRIM(RTRIM(@Name));
    SET @DonorName = LTRIM(RTRIM(@DonorName));
    SET @DonorRole = NULLIF(LTRIM(RTRIM(@DonorRole)), N'');

    -- An unknown or empty sort falls back to the date, newest first.
    IF @SortBy IS NULL OR @SortBy NOT IN (N'date', N'name', N'quantity')
    BEGIN
        SET @SortBy = N'date';
        SET @SortDescending = 1;
    END

    -- The write guard: lock the event row, then the event of the parish (0), the Completed lock (-6) and the In-Kind Gifts switch (-9). The transaction it opens is
    -- committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3, 6, 7, 8, 9)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1, @TimeZoneId = TimeZoneId FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND InKindGiftsEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END

        SET @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
    END
    ELSE
    BEGIN
        SELECT @Allowed = 1, @TimeZoneId = TimeZoneId FROM dbo.Event WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0;
        IF @Allowed = 1
            SET @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
    END

    IF @ActionId = 1        -- insert item
    BEGIN
        BEGIN TRY
            IF EXISTS (SELECT 1 FROM Event.InKindItem WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND Name = @Name)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF (SELECT COUNT(1) FROM Event.InKindItem WHERE EventId = @EventId) >= 200
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result;
                RETURN;
            END

            INSERT INTO Event.InKindItem (EventId, Name, RequiredQuantity, IsActive, CreatedBy)
            VALUES (@EventId, @Name, @RequiredQuantity, 1, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update item
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.InKindItem WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.InKindItem WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND Name = @Name AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            UPDATE Event.InKindItem
            SET Name = @Name, RequiredQuantity = @RequiredQuantity, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete item (only without gifts)
    BEGIN
        BEGIN TRY
            SELECT @NewId = Id FROM Event.InKindItem WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.InKindGift WHERE ItemId = @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -4 AS Result;
                RETURN;
            END

            DELETE FROM Event.InKindItem WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- item by id: header, item
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.InKindGiftsEnabled, 1) AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        SELECT i.Id, i.Name, i.RequiredQuantity, g.ReceivedQuantity, g.GiftCount, i.IsActive
        FROM Event.InKindItem AS i
        CROSS APPLY (SELECT ISNULL(SUM(CAST(x.Quantity AS bigint)), 0) AS ReceivedQuantity, COUNT(x.Id) AS GiftCount FROM Event.InKindGift AS x WITH (FORCESEEK) WHERE x.ItemId = i.Id) AS g
        WHERE i.Id = @Id AND i.EventId = @EventId AND @Allowed = 1;
    END
    ELSE IF @ActionId = 5   -- list: the header, then every item of the event (bounded: at most 200)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.InKindGiftsEnabled, 1) AS bit) AS IsModuleEnabled,
               (SELECT COUNT(1) FROM Event.InKindItem AS c WHERE c.EventId = e.Id) AS ItemCount,
               (SELECT ISNULL(SUM(CAST(x.Quantity AS bigint)), 0) FROM Event.InKindGift AS x WHERE x.EventId = e.Id) AS TotalReceived
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        SELECT TOP (200) i.Id, i.Name, i.RequiredQuantity, g.ReceivedQuantity, g.GiftCount, i.IsActive
        FROM Event.InKindItem AS i
        CROSS APPLY (SELECT ISNULL(SUM(CAST(x.Quantity AS bigint)), 0) AS ReceivedQuantity, COUNT(x.Id) AS GiftCount FROM Event.InKindGift AS x WITH (FORCESEEK) WHERE x.ItemId = i.Id) AS g
        WHERE i.EventId = @EventId AND @Allowed = 1
        ORDER BY i.Name, i.Id;
    END
    ELSE IF @ActionId = 6   -- set active
    BEGIN
        BEGIN TRY
            UPDATE Event.InKindItem
            SET IsActive = @IsActive, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;
            SET @Rows = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @Rows = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- insert gift
    BEGIN
        BEGIN TRY
            SELECT @NewId = Id, @ItemActive = IsActive FROM Event.InKindItem WITH (UPDLOCK) WHERE Id = @ItemId AND EventId = @EventId;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @ItemActive = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -28 AS Result;
                RETURN;
            END

            IF @GiftDate > @Today
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            INSERT INTO Event.InKindGift (ItemId, EventId, DonorName, DonorRole, Quantity, GiftDate, CreatedBy)
            VALUES (@ItemId, @EventId, @DonorName, @DonorRole, @Quantity, @GiftDate, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- update gift
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.InKindGift WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @GiftDate > @Today
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            UPDATE Event.InKindGift
            SET DonorName = @DonorName, DonorRole = @DonorRole, Quantity = @Quantity, GiftDate = @GiftDate, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 9   -- delete gift (hard)
    BEGIN
        BEGIN TRY
            DELETE FROM Event.InKindGift WHERE Id = @Id AND EventId = @EventId;
            SET @Rows = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @Rows = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 10  -- gift by id
    BEGIN
        SELECT g.Id, g.ItemId, g.DonorName, g.DonorRole, g.Quantity, g.GiftDate, g.CreatedAt
        FROM Event.InKindGift AS g
        WHERE g.Id = @Id AND g.EventId = @EventId AND @Allowed = 1;
    END
    ELSE IF @ActionId = 11  -- gifts of an item: the header with the item, one page, then the total count
    BEGIN
        SET @Allowed = CASE WHEN @Allowed = 1 AND EXISTS (SELECT 1 FROM Event.InKindItem WHERE Id = @ItemId AND EventId = @EventId) THEN 1 ELSE 0 END;

        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.InKindGiftsEnabled, 1) AS bit) AS IsModuleEnabled, @Today AS Today,
               i.Id AS ItemId, i.Name AS ItemName, i.IsActive, i.RequiredQuantity, g.ReceivedQuantity
        FROM Event.InKindItem AS i
        INNER JOIN dbo.Event AS e ON e.Id = i.EventId
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        CROSS APPLY (SELECT ISNULL(SUM(CAST(x.Quantity AS bigint)), 0) AS ReceivedQuantity FROM Event.InKindGift AS x WITH (FORCESEEK) WHERE x.ItemId = i.Id) AS g
        WHERE i.Id = @ItemId AND i.EventId = @EventId AND @Allowed = 1;

        SELECT g.Id, g.ItemId, g.DonorName, g.DonorRole, g.Quantity, g.GiftDate, g.CreatedAt
        FROM Event.InKindGift AS g
        WHERE g.ItemId = @ItemId AND @Allowed = 1 AND (@Search IS NULL OR g.DonorName LIKE @Search + N'%')
        ORDER BY
            CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN g.DonorName END ASC,
            CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN g.DonorName END DESC,
            CASE WHEN @SortBy = N'quantity' AND @SortDescending = 0 THEN g.Quantity END ASC,
            CASE WHEN @SortBy = N'quantity' AND @SortDescending = 1 THEN g.Quantity END DESC,
            CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN g.GiftDate END ASC,
            CASE WHEN @SortBy = N'date' AND @SortDescending = 1 THEN g.GiftDate END DESC,
            CASE WHEN @SortDescending = 0 THEN g.Id END ASC,
            CASE WHEN @SortDescending = 1 THEN g.Id END DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.InKindGift AS g
        WHERE g.ItemId = @ItemId AND @Allowed = 1 AND (@Search IS NULL OR g.DonorName LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
