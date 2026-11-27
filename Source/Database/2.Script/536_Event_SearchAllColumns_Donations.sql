-- Event: the search box of the Donations, In-Kind Gifts (the gifts of one item) and Pledges grids matches every column the grid shows, anywhere in the text and in any case (script 168 is the model).
-- Event.usp_Donation_Manage ActionId 5: donor name, donation date (MM/DD/YYYY, also written 18 Nov 2026 and 2026-11-18), payment type and amount ("1,250.00" and "1250.00"; the currency code the grid appends is not searched).
-- Event.usp_InKindItem_Manage ActionId 11 (the gifts of one item): donor name, role, quantity (as "1,250" and "1250") and gift date. Event.usp_DonationPledge_Manage ActionId 2: name ("First Last" and "Last First" order of the parts),
-- e-mail, pledged amount, message (the first 60 characters, the preview the grid shows) and the pledged-on moment (UTC as stored; the grid shows the browser time zone). The "-" the grids show for an empty role or message is not searched.
-- The wildcards of the typed text are escaped, so a typed %, _ or [ is an ordinary character. The page and the total count use the same predicate. Nothing else changes: the same parameters, result sets, sorting, paging
-- and every other ActionId as in scripts 118_Event_Donation_LegacyED.sql and 141_Event_DonationPledge_LegacyED.sql. The In-Kind Items grid (InKindItem ActionId 5) takes no search text (every item of the event, at most 200, is returned) and is unchanged.
-- Cost: a contains-match cannot use an index seek. Every list is bounded by one event (EventId, or ItemId of one event) first: donations and pledges can reach thousands per event, gifts are tens per item.
-- Depends on: 118_Event_Donation_LegacyED.sql, 141_Event_DonationPledge_LegacyED.sql, 530_Event_SearchAllColumns_SupportDataRoleUser.sql (Event.fn_SearchDateText). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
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
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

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
        WHERE d.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR d.Name LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(d.DonationDate AS datetime2(0)), 0) LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Event.SupportData AS pt WHERE pt.Id = d.PaymentTypeId AND pt.Name LIKE @SearchPattern)
               OR CONCAT(CONVERT(varchar(32), CAST(d.Amount AS money), 1), N' ', CAST(CAST(d.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern)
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
        WHERE d.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR d.Name LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(d.DonationDate AS datetime2(0)), 0) LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Event.SupportData AS pt WHERE pt.Id = d.PaymentTypeId AND pt.Name LIKE @SearchPattern)
               OR CONCAT(CONVERT(varchar(32), CAST(d.Amount AS money), 1), N' ', CAST(CAST(d.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern)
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
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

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
        WHERE g.ItemId = @ItemId AND @Allowed = 1 AND (@SearchPattern IS NULL OR g.DonorName LIKE @SearchPattern OR g.DonorRole LIKE @SearchPattern OR CONCAT(REPLACE(CONVERT(varchar(32), CAST(g.Quantity AS money), 1), '.00', ''), N' ', CAST(g.Quantity AS varchar(20))) LIKE @SearchPattern
               OR Event.fn_SearchDateText(CAST(g.GiftDate AS datetime2(0)), 0) LIKE @SearchPattern)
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
        WHERE g.ItemId = @ItemId AND @Allowed = 1 AND (@SearchPattern IS NULL OR g.DonorName LIKE @SearchPattern OR g.DonorRole LIKE @SearchPattern OR CONCAT(REPLACE(CONVERT(varchar(32), CAST(g.Quantity AS money), 1), '.00', ''), N' ', CAST(g.Quantity AS varchar(20))) LIKE @SearchPattern
               OR Event.fn_SearchDateText(CAST(g.GiftDate AS datetime2(0)), 0) LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_DonationPledge_Manage
    @ActionId        int,
    @ParishId        int            = NULL,
    @EventId         int            = NULL,
    @Id              int            = NULL,
    @FirstName       nvarchar(50)   = NULL,
    @LastName        nvarchar(50)   = NULL,
    @Email           nvarchar(255)  = NULL,
    @Amount          decimal(18, 2) = NULL,
    @Message         nvarchar(500)  = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0,
    @CooldownMinutes int            = 60,
    @MaxPerHour      int            = 100
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    DECLARE @Found bit = 0, @IsFundRaising bit, @DonationOn bit, @NewId int, @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize,
            @Since datetime2(3) = DATEADD(MINUTE, -@CooldownMinutes, SYSUTCDATETIME()), @HourAgo datetime2(3) = DATEADD(HOUR, -1, SYSUTCDATETIME());

    SET @FirstName = LTRIM(RTRIM(@FirstName));
    SET @LastName = LTRIM(RTRIM(@LastName));
    SET @Email = LOWER(LTRIM(RTRIM(@Email)));
    SET @Message = NULLIF(LTRIM(RTRIM(@Message)), N'');
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    -- An unknown or empty sort falls back to the date, newest first.
    IF @SortBy IS NULL OR @SortBy NOT IN (N'date', N'name', N'amount')
    BEGIN
        SET @SortBy = N'date';
        SET @SortDescending = 1;
    END

    IF @ActionId = 1        -- add a pledge (public)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Found = 1, @IsFundRaising = e.IsFundRaising, @DonationOn = CAST(ISNULL(st.DonationEnabled, 1) AS bit)
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id AND rs.IsRegistrationEnabled = 1
            LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
            WHERE e.Id = @EventId AND e.IsDeleted = 0;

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

            IF @DonationOn = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -9 AS Result;
                RETURN;
            END

            IF @IsFundRaising = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -11 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.DonationPledge WHERE EventId = @EventId AND Email = @Email AND CreatedAt > @Since)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -12 AS Result;
                RETURN;
            END

            IF (SELECT COUNT_BIG(*) FROM Event.DonationPledge WHERE EventId = @EventId AND CreatedAt > @HourAgo) >= @MaxPerHour
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -13 AS Result;
                RETURN;
            END

            INSERT INTO Event.DonationPledge (EventId, FirstName, LastName, Email, Amount, Message)
            VALUES (@EventId, @FirstName, @LastName, @Email, @Amount, @Message);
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
    ELSE IF @ActionId = 2   -- organiser list: the header with the total, one page, then the total count
    BEGIN
        SELECT @Allowed = 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;

        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.DonationEnabled, 1) AS bit) AS IsModuleEnabled, e.CurrencyCode,
               ISNULL(x.TotalAmount, 0) AS TotalAmount
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        OUTER APPLY (SELECT SUM(p.Amount) AS TotalAmount FROM Event.DonationPledge AS p WHERE p.EventId = e.Id) AS x
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT p.Id, p.FirstName, p.LastName, p.Email, p.Amount, p.Message, p.CreatedAt
        FROM Event.DonationPledge AS p
        WHERE p.EventId = @EventId AND @Allowed = 1
          AND (@SearchPattern IS NULL OR CONCAT(p.FirstName, N' ', p.LastName) LIKE @SearchPattern OR p.FirstName LIKE @SearchPattern OR p.LastName LIKE @SearchPattern OR p.Email LIKE @SearchPattern OR LEFT(p.Message, 60) LIKE @SearchPattern
               OR CONCAT(CONVERT(varchar(32), CAST(p.Amount AS money), 1), N' ', CAST(CAST(p.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(p.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern)
        ORDER BY
            CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN p.LastName END ASC,
            CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN p.FirstName END ASC,
            CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN p.LastName END DESC,
            CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN p.FirstName END DESC,
            CASE WHEN @SortBy = N'amount' AND @SortDescending = 0 THEN p.Amount END ASC,
            CASE WHEN @SortBy = N'amount' AND @SortDescending = 1 THEN p.Amount END DESC,
            CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN p.CreatedAt END ASC,
            CASE WHEN @SortBy = N'date' AND @SortDescending = 1 THEN p.CreatedAt END DESC,
            CASE WHEN @SortDescending = 0 THEN p.Id END ASC,
            CASE WHEN @SortDescending = 1 THEN p.Id END DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.DonationPledge AS p
        WHERE p.EventId = @EventId AND @Allowed = 1
          AND (@SearchPattern IS NULL OR CONCAT(p.FirstName, N' ', p.LastName) LIKE @SearchPattern OR p.FirstName LIKE @SearchPattern OR p.LastName LIKE @SearchPattern OR p.Email LIKE @SearchPattern OR LEFT(p.Message, 60) LIKE @SearchPattern
               OR CONCAT(CONVERT(varchar(32), CAST(p.Amount AS money), 1), N' ', CAST(CAST(p.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(p.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 3   -- organiser delete (hard)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Found = 1, @DonationOn = CAST(ISNULL(st.DonationEnabled, 1) AS bit)
            FROM dbo.Event AS e WITH (UPDLOCK)
            LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
            WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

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

            IF @DonationOn = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -9 AS Result;
                RETURN;
            END

            DELETE FROM Event.DonationPledge WHERE Id = @Id AND EventId = @EventId;
            SET @NewId = CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

