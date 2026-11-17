-- Event phase 8 (Donations and In-kind Items, Event side) on the legacy Event/Donor database optionccom_ed (owner decision 2026-11-16 for the database, owner decision
-- 2026-11-17 for the phase: Event phase 8 uses its OWN Event.* tables, no Donor table is read or written). Run ONLY against optionccom_ed, after 104 to 112 (the tables of
-- 105 and 107: dbo.Event, Event.SupportData, Event.SupportDataSeed, Event.EventSetting, Event.fn_EventIsCompleted). The text of 117_Event_Donation.sql (Event.Donation,
-- Event.InKindItem, Event.InKindGift, Event.usp_Donation_Manage, Event.usp_InKindItem_Manage) with only these changes; the procedure names, parameters, ActionIds and
-- result columns are those of 117, which the Event API (DonationRepository, InKindItemRepository) calls, so the C# is unchanged:
--   * the tenant column is OrgId, as in 105, 107 and 113: every "event of the parish" check reads dbo.Event.OrgId, the payment types (node 6) are read and seeded by
--     Event.SupportData.OrgId / Event.SupportDataSeed.OrgId. Every procedure keeps its parameter @ParishId, which carries the organisation id.
--   * no menu block: script 106 already holds the features 13 Donations and 14 In-Kind Gifts and every active page is Read/Write for the organiser (104,
--     Event.usp_ModuleRight_GetAccess); there is no Event.ModuleRight table here (and 117 has no menu block either: 078 holds them).
-- The rules, ActionIds, result codes, indexes and the plan check are those of the header of 117 (read it; the plan check ran on the scratch database; the dry run and the
-- figures on optionccom_ed are in the phase 8 LOG.md / TEST.md). Legacy objects on optionccom_ed that overlap (read-only look at sys.tables, 2026-11-17) are NOT touched,
-- copied or altered (decision EV13: new Event.* tables, legacy data is not copied): see LOG.md. No Donor table is read or written.
-- Never run 117 on optionccom_ed, and never run this script on a database built from 001 to 103. Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.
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

        SELECT @Found = 1, @TimeZoneId = TimeZoneId FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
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
        SELECT @Allowed = 1, @TimeZoneId = TimeZoneId FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
        IF @Allowed = 1
            SET @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @PaymentTypeId AND OrgId = @ParishId AND NodeId = 6)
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

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @PaymentTypeId AND OrgId = @ParishId AND NodeId = 6)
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
        IF @Allowed = 1 AND NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = 6)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                -- Two first reads of the same parish wait here; the second one finds the marker and copies nothing.
                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 6)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, 6);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name)
                    SELECT @ParishId, 6, d.Name
                    FROM (VALUES (N'Cash'), (N'Cheque'), (N'Credit Card'), (N'Online')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 6 AND s.Name = d.Name);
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
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT d.Id, d.Name, d.PaymentTypeId, t.Name AS PaymentTypeName, d.Amount, d.DonationDate, d.CreatedAt
        FROM Event.Donation AS d
        INNER JOIN Event.SupportData AS t ON t.Id = d.PaymentTypeId
        WHERE d.Id = @Id AND d.EventId = @EventId AND @Allowed = 1;

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.OrgId = @ParishId AND s.NodeId = 6 AND @Allowed = 1
        ORDER BY s.Name, s.Id;
    END
    ELSE IF @ActionId = 5   -- list: the header with the total, one page, then the total count
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.DonationEnabled, 1) AS bit) AS IsModuleEnabled, e.CurrencyCode,
               @Today AS Today, ISNULL(x.TotalAmount, 0) AS TotalAmount
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        OUTER APPLY (SELECT SUM(d.Amount) AS TotalAmount FROM Event.Donation AS d WHERE d.EventId = e.Id) AS x
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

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

        SELECT @Found = 1, @TimeZoneId = TimeZoneId FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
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
        SELECT @Allowed = 1, @TimeZoneId = TimeZoneId FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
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
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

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
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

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
