-- Event: the search box of the Budgets grid and of the Contacts grids matches every column the grid shows, anywhere in the text and in any case (script 168 is the model).
-- Event.usp_Budget_Manage ActionId 5: budget name, category, estimated cost, fund allotted, expenses, paid, number of payments, balance (each amount as "1,250.00" and "1250.00"; the currency code the grid appends is not searched)
-- and the status as shown (In Progress, Completed). Event.usp_Contact_Manage (list ActionIds, own contacts and user contacts): first name, last name, full name, company, e-mail and, where the grid shows them, the phone and the role.
-- The wildcards of the typed text are escaped, so a typed %, _ or [ is an ordinary character. The page and the total count use the same predicate. Nothing else changes: the same parameters, result sets, sorting, paging
-- and every other ActionId as in scripts 113_Event_Operations_LegacyED.sql (Budget) and 158_Event_EventContactLink_LegacyED.sql (Contact).
-- Cost: a contains-match cannot use an index seek. Budgets are bounded by one event (tens of rows; the expense totals are taken in one grouped pass over IX_Expense_EventId_BudgetId only when a search text is typed);
-- contacts are bounded by one organisation (OrgId first), hundreds to a few thousand rows.
-- Depends on: 113_Event_Operations_LegacyED.sql, 158_Event_EventContactLink_LegacyED.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Event.usp_Budget_Manage
    @ActionId        int,
    @ParishId        int            = NULL,
    @UserId          int            = NULL,
    @EventId         int            = NULL,
    @Id              int            = NULL,
    @BudgetId        int            = NULL,
    @Name            nvarchar(150)  = NULL,
    @CategoryId      int            = NULL,
    @EstimatedAmount decimal(18, 2) = NULL,
    @FundAllotted    decimal(18, 2) = NULL,
    @Notes           nvarchar(500)  = NULL,
    @Amount          decimal(18, 2) = NULL,
    @Status          tinyint        = NULL,
    @PaymentDate     date           = NULL,
    @Ids             nvarchar(max)  = NULL,
    @FileName        nvarchar(260)  = NULL,
    @AttachmentName  nvarchar(100)  = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Previous nvarchar(260), @Allowed bit = 0, @Rows int, @Total decimal(18, 2), @Allotted decimal(18, 2), @Today date,
            @TimeZoneId nvarchar(50), @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @Name = LTRIM(RTRIM(@Name));
    SET @Notes = NULLIF(LTRIM(RTRIM(@Notes)), N'');

    -- The write guard: lock the event row, then the event of the parish (0), the Completed lock (-6) and the Budget switch (-9). The transaction it opens is
    -- committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3, 6, 7, 8, 11)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1, @TimeZoneId = TimeZoneId FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND BudgetEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
            RETURN;
        END

        SET @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- insert budget
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 2)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Budget WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND Name = @Name)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            INSERT INTO Event.Budget (EventId, Name, CategoryId, EstimatedAmount, FundAllotted, Notes, CreatedBy)
            VALUES (@EventId, @Name, @CategoryId, @EstimatedAmount, @FundAllotted, @Notes, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update budget
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.Budget WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 2)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Budget WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND Name = @Name AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            SELECT @Total = ISNULL(SUM(x.Amount), 0) FROM Event.Expense AS x WHERE x.BudgetId = @Id;
            IF @FundAllotted < @Total
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -25 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            UPDATE Event.Budget
            SET Name = @Name, CategoryId = @CategoryId, EstimatedAmount = @EstimatedAmount, FundAllotted = @FundAllotted, Notes = @Notes,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete budgets (JSON id list) with their expenses; then the attachment files to remove
    BEGIN
        BEGIN TRY
            DECLARE @Deleted TABLE (Id int NOT NULL PRIMARY KEY);
            DECLARE @Files TABLE (FileName nvarchar(260) NULL);

            INSERT INTO @Deleted (Id)
            SELECT DISTINCT b.Id
            FROM OPENJSON(@Ids) WITH (Id int N'$') AS j
            INNER JOIN Event.Budget AS b WITH (UPDLOCK) ON b.Id = j.Id AND b.EventId = @EventId;

            IF NOT EXISTS (SELECT 1 FROM @Deleted)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                SELECT CAST(NULL AS nvarchar(260)) AS FileName WHERE 1 = 0;
                RETURN;
            END

            DELETE x
            OUTPUT deleted.AttachmentFile INTO @Files (FileName)
            FROM Event.Expense AS x
            INNER JOIN @Deleted AS d ON d.Id = x.BudgetId;

            DELETE b FROM Event.Budget AS b INNER JOIN @Deleted AS d ON d.Id = b.Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
            SELECT f.FileName FROM @Files AS f WHERE f.FileName IS NOT NULL;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- budget by id (or the blank form for @Id = 0): header, budget, categories
    BEGIN
        IF @Allowed = 1 AND NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = 2)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 2)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, 2);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name)
                    SELECT @ParishId, 2, d.Name
                    FROM (VALUES (N'Fundraiser'), (N'Retreat'), (N'Festival'), (N'Conference')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 2 AND s.Name = d.Name);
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

        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.BudgetEnabled, 1) AS bit) AS IsModuleEnabled, e.CurrencyCode
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT b.Id, b.Name, b.CategoryId, c.Name AS CategoryName, b.EstimatedAmount, b.FundAllotted, t.ExpenseTotal, t.PaidTotal,
               b.FundAllotted - t.ExpenseTotal AS BalanceAmount, t.ExpenseCount,
               CAST(CASE WHEN b.EstimatedAmount > 0 AND t.PaidTotal >= b.EstimatedAmount THEN 2 ELSE 1 END AS tinyint) AS Status, b.Notes
        FROM Event.Budget AS b
        INNER JOIN Event.SupportData AS c ON c.Id = b.CategoryId
        CROSS APPLY (SELECT ISNULL(SUM(x.Amount), 0) AS ExpenseTotal, ISNULL(SUM(CASE WHEN x.Status = 2 THEN x.Amount END), 0) AS PaidTotal, COUNT(x.Id) AS ExpenseCount
                     FROM Event.Expense AS x WITH (FORCESEEK) WHERE x.EventId = b.EventId AND x.BudgetId = b.Id) AS t
        WHERE b.Id = @Id AND b.EventId = @EventId AND @Allowed = 1
        OPTION (RECOMPILE);

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.OrgId = @ParishId AND s.NodeId = 2 AND @Allowed = 1
        ORDER BY s.Name, s.Id;
    END
    ELSE IF @ActionId = 5   -- list: the header with the totals of the event, one page, then the total count
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.BudgetEnabled, 1) AS bit) AS IsModuleEnabled, e.CurrencyCode,
               ISNULL(bt.TotalEstimated, 0) AS TotalEstimated, ISNULL(bt.TotalAllotted, 0) AS TotalAllotted,
               ISNULL(x.TotalExpenses, 0) AS TotalExpenses, ISNULL(x.TotalPaid, 0) AS TotalPaid
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        OUTER APPLY (SELECT SUM(b.EstimatedAmount) AS TotalEstimated, SUM(b.FundAllotted) AS TotalAllotted FROM Event.Budget AS b WHERE b.EventId = e.Id) AS bt
        OUTER APPLY (SELECT SUM(ex.Amount) AS TotalExpenses, SUM(CASE WHEN ex.Status = 2 THEN ex.Amount END) AS TotalPaid FROM Event.Expense AS ex WHERE ex.EventId = e.Id) AS x
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        DECLARE @Page TABLE (Id int NOT NULL PRIMARY KEY, RowNo int NOT NULL);

        -- The budgets that match the search on any column of the grid, taken once (the page and the total count both read it): name, category, the amounts as the grid shows them
        -- ("1,250.00" and "1250.00"), the number of payments and the status text. Only the budgets of this one event are read.
        DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @BudgetHits TABLE (Id int NOT NULL PRIMARY KEY);
        IF @SearchPattern IS NOT NULL AND @Allowed = 1
            INSERT INTO @BudgetHits (Id)
            SELECT b.Id
            FROM Event.Budget AS b
            INNER JOIN Event.SupportData AS c ON c.Id = b.CategoryId
            LEFT JOIN (SELECT x.BudgetId, SUM(x.Amount) AS ExpenseTotal, SUM(CASE WHEN x.Status = 2 THEN x.Amount END) AS PaidTotal, COUNT(x.Id) AS ExpenseCount
                       FROM Event.Expense AS x WHERE x.EventId = @EventId GROUP BY x.BudgetId) AS t ON t.BudgetId = b.Id
            WHERE b.EventId = @EventId
              AND (b.Name LIKE @SearchPattern OR c.Name LIKE @SearchPattern
                   OR CONCAT(CONVERT(varchar(32), CAST(b.EstimatedAmount AS money), 1), N' ', CAST(CAST(b.EstimatedAmount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern
                   OR CONCAT(CONVERT(varchar(32), CAST(b.FundAllotted AS money), 1), N' ', CAST(CAST(b.FundAllotted AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern
                   OR CONCAT(CONVERT(varchar(32), CAST(ISNULL(t.ExpenseTotal, 0) AS money), 1), N' ', CAST(CAST(ISNULL(t.ExpenseTotal, 0) AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern
                   OR CONCAT(CONVERT(varchar(32), CAST(ISNULL(t.PaidTotal, 0) AS money), 1), N' ', CAST(CAST(ISNULL(t.PaidTotal, 0) AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern
                   OR CAST(ISNULL(t.ExpenseCount, 0) AS nvarchar(20)) LIKE @SearchPattern
                   OR CONCAT(CONVERT(varchar(32), CAST(b.FundAllotted - ISNULL(t.ExpenseTotal, 0) AS money), 1), N' ', CAST(CAST(b.FundAllotted - ISNULL(t.ExpenseTotal, 0) AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern
                   OR CASE WHEN b.EstimatedAmount > 0 AND ISNULL(t.PaidTotal, 0) >= b.EstimatedAmount THEN N'Completed' ELSE N'In Progress' END LIKE @SearchPattern);

        -- The page is chosen first, the totals are then computed for its rows only. Name, estimated and allotted read the budgets alone (the name sort reads
        -- UX_Budget_EventId_Name in order); the balance sort needs the totals of every budget of the event, taken in one grouped pass over IX_Expense_EventId_BudgetId.
        -- The sort is a CASE whitelist folded by OPTION (RECOMPILE); an unknown sort falls back to the name.
        IF @SortBy = N'balance'
            INSERT INTO @Page (Id, RowNo)
            SELECT b.Id,
                   ROW_NUMBER() OVER (ORDER BY CASE WHEN @SortDescending = 0 THEN b.FundAllotted - ISNULL(t.ExpenseTotal, 0) END ASC,
                                               CASE WHEN @SortDescending = 1 THEN b.FundAllotted - ISNULL(t.ExpenseTotal, 0) END DESC, b.Id)
            FROM Event.Budget AS b
            LEFT JOIN (SELECT x.BudgetId, SUM(x.Amount) AS ExpenseTotal FROM Event.Expense AS x WHERE x.EventId = @EventId GROUP BY x.BudgetId) AS t ON t.BudgetId = b.Id
            WHERE b.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR b.Id IN (SELECT h.Id FROM @BudgetHits AS h))
            ORDER BY
                CASE WHEN @SortDescending = 0 THEN b.FundAllotted - ISNULL(t.ExpenseTotal, 0) END ASC,
                CASE WHEN @SortDescending = 1 THEN b.FundAllotted - ISNULL(t.ExpenseTotal, 0) END DESC,
                b.Id
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id, RowNo)
            SELECT b.Id,
                   ROW_NUMBER() OVER (ORDER BY CASE WHEN @SortBy = N'estimated' AND @SortDescending = 0 THEN b.EstimatedAmount END ASC,
                                               CASE WHEN @SortBy = N'estimated' AND @SortDescending = 1 THEN b.EstimatedAmount END DESC,
                                               CASE WHEN @SortBy = N'allotted' AND @SortDescending = 0 THEN b.FundAllotted END ASC,
                                               CASE WHEN @SortBy = N'allotted' AND @SortDescending = 1 THEN b.FundAllotted END DESC,
                                               CASE WHEN @SortDescending = 0 THEN b.Name END ASC,
                                               CASE WHEN @SortDescending = 1 THEN b.Name END DESC, b.Id)
            FROM Event.Budget AS b
            WHERE b.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR b.Id IN (SELECT h.Id FROM @BudgetHits AS h))
            ORDER BY
                CASE WHEN @SortBy = N'estimated' AND @SortDescending = 0 THEN b.EstimatedAmount END ASC,
                CASE WHEN @SortBy = N'estimated' AND @SortDescending = 1 THEN b.EstimatedAmount END DESC,
                CASE WHEN @SortBy = N'allotted' AND @SortDescending = 0 THEN b.FundAllotted END ASC,
                CASE WHEN @SortBy = N'allotted' AND @SortDescending = 1 THEN b.FundAllotted END DESC,
                CASE WHEN @SortDescending = 0 THEN b.Name END ASC,
                CASE WHEN @SortDescending = 1 THEN b.Name END DESC,
                b.Id
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        -- RowNo is the position in the requested order, so the page keeps it.
        SELECT b.Id, b.Name, b.CategoryId, c.Name AS CategoryName, b.EstimatedAmount, b.FundAllotted, t.ExpenseTotal, t.PaidTotal,
               b.FundAllotted - t.ExpenseTotal AS BalanceAmount, t.ExpenseCount,
               CAST(CASE WHEN b.EstimatedAmount > 0 AND t.PaidTotal >= b.EstimatedAmount THEN 2 ELSE 1 END AS tinyint) AS Status
        FROM @Page AS p
        INNER JOIN Event.Budget AS b ON b.Id = p.Id
        INNER JOIN Event.SupportData AS c ON c.Id = b.CategoryId
        CROSS APPLY (SELECT ISNULL(SUM(x.Amount), 0) AS ExpenseTotal, ISNULL(SUM(CASE WHEN x.Status = 2 THEN x.Amount END), 0) AS PaidTotal, COUNT(x.Id) AS ExpenseCount
                     FROM Event.Expense AS x WITH (FORCESEEK) WHERE x.EventId = b.EventId AND x.BudgetId = b.Id) AS t
        ORDER BY p.RowNo
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Budget AS b
        WHERE b.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR b.Id IN (SELECT h.Id FROM @BudgetHits AS h))
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- insert expense
    BEGIN
        BEGIN TRY
            SELECT @Allotted = FundAllotted FROM Event.Budget WITH (UPDLOCK) WHERE Id = @BudgetId AND EventId = @EventId;
            IF @Allotted IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            IF @Status = 2 AND @PaymentDate > @Today
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            SELECT @Total = ISNULL(SUM(x.Amount), 0) FROM Event.Expense AS x WHERE x.BudgetId = @BudgetId;
            IF @Total + @Amount > @Allotted
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -26 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            INSERT INTO Event.Expense (BudgetId, EventId, Name, Amount, Status, PaymentDate, CreatedBy)
            VALUES (@BudgetId, @EventId, @Name, @Amount, @Status, CASE WHEN @Status = 2 THEN @PaymentDate END, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- update expense
    BEGIN
        BEGIN TRY
            SELECT @BudgetId = BudgetId FROM Event.Expense WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId;
            IF @BudgetId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            SELECT @Allotted = FundAllotted FROM Event.Budget WITH (UPDLOCK) WHERE Id = @BudgetId;

            IF @Status = 2 AND @PaymentDate > @Today
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            SELECT @Total = ISNULL(SUM(x.Amount), 0) FROM Event.Expense AS x WHERE x.BudgetId = @BudgetId AND x.Id <> @Id;
            IF @Total + @Amount > @Allotted
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -26 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            UPDATE Event.Expense
            SET Name = @Name, Amount = @Amount, Status = @Status, PaymentDate = CASE WHEN @Status = 2 THEN @PaymentDate END,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- delete expense: returns its attachment so the service removes the file
    BEGIN
        BEGIN TRY
            SELECT @Previous = AttachmentFile, @NewId = Id FROM Event.Expense WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            DELETE FROM Event.Expense WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 9   -- expense by id
    BEGIN
        SELECT x.Id, x.BudgetId, x.Name, x.Amount, x.Status, x.PaymentDate, CAST(CASE WHEN x.AttachmentFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasAttachment,
               x.AttachmentName, x.CreatedAt
        FROM Event.Expense AS x
        WHERE x.Id = @Id AND x.EventId = @EventId AND @Allowed = 1;
    END
    ELSE IF @ActionId = 10  -- expenses of a budget: one page, then the total count
    BEGIN
        SET @Allowed = CASE WHEN @Allowed = 1 AND EXISTS (SELECT 1 FROM Event.Budget WHERE Id = @BudgetId AND EventId = @EventId) THEN 1 ELSE 0 END;

        -- The search box matches every column the Expenses grid shows, anywhere in the text: payment for, amount ("1,250.00" and "1250.00"), payment status (Pending, Paid), payment date (MM/DD/YYYY) and attachment name.
        DECLARE @ExpenseSearch nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        SELECT x.Id, x.BudgetId, x.Name, x.Amount, x.Status, x.PaymentDate, CAST(CASE WHEN x.AttachmentFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasAttachment,
               x.AttachmentName, x.CreatedAt
        FROM Event.Expense AS x
        WHERE x.BudgetId = @BudgetId AND @Allowed = 1 AND (@ExpenseSearch IS NULL OR x.Name LIKE @ExpenseSearch OR CONCAT(CONVERT(varchar(32), CAST(x.Amount AS money), 1), N' ', CAST(CAST(x.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @ExpenseSearch OR CASE WHEN x.Status = 2 THEN N'Paid' ELSE N'Pending' END LIKE @ExpenseSearch OR CONVERT(nvarchar(10), x.PaymentDate, 101) LIKE @ExpenseSearch OR x.AttachmentName LIKE @ExpenseSearch)
        ORDER BY
            CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN x.Name END ASC,
            CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN x.Name END DESC,
            CASE WHEN @SortBy = N'amount' AND @SortDescending = 0 THEN x.Amount END ASC,
            CASE WHEN @SortBy = N'amount' AND @SortDescending = 1 THEN x.Amount END DESC,
            CASE WHEN ISNULL(@SortBy, N'') = N'date' AND @SortDescending = 0 THEN x.PaymentDate END ASC,
            CASE WHEN ISNULL(@SortBy, N'') NOT IN (N'name', N'amount') AND NOT (ISNULL(@SortBy, N'') = N'date' AND @SortDescending = 0) THEN x.PaymentDate END DESC,
            CASE WHEN ISNULL(@SortBy, N'') = N'date' AND @SortDescending = 0 THEN x.Id END ASC,
            x.Id DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Event.Expense AS x WHERE x.BudgetId = @BudgetId AND @Allowed = 1 AND (@ExpenseSearch IS NULL OR x.Name LIKE @ExpenseSearch OR CONCAT(CONVERT(varchar(32), CAST(x.Amount AS money), 1), N' ', CAST(CAST(x.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @ExpenseSearch OR CASE WHEN x.Status = 2 THEN N'Paid' ELSE N'Pending' END LIKE @ExpenseSearch OR CONVERT(nvarchar(10), x.PaymentDate, 101) LIKE @ExpenseSearch OR x.AttachmentName LIKE @ExpenseSearch) OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 11  -- set the attachment (NULL removes it): returns the previous file
    BEGIN
        BEGIN TRY
            SELECT @Previous = AttachmentFile, @NewId = Id FROM Event.Expense WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            UPDATE Event.Expense
            SET AttachmentFile = @FileName, AttachmentName = CASE WHEN @FileName IS NULL THEN NULL ELSE @AttachmentName END,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 12  -- the attachment of an expense (for the download)
    BEGIN
        SELECT @Previous = x.AttachmentFile, @AttachmentName = x.AttachmentName
        FROM Event.Expense AS x
        WHERE x.Id = @Id AND x.EventId = @EventId AND @Allowed = 1;

        SELECT CAST(CASE WHEN @Previous IS NULL THEN 0 ELSE 1 END AS int) AS Result, @Previous AS FileName, @AttachmentName AS AttachmentName;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Contact_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @ContactUserId  int           = NULL,
    @FirstName      nvarchar(50)  = NULL,
    @LastName       nvarchar(50)  = NULL,
    @CategoryId     int           = NULL,
    @Company        nvarchar(50)  = NULL,
    @JobTitle       nvarchar(50)  = NULL,
    @Email          nvarchar(255) = NULL,
    @Phone          nvarchar(20)  = NULL,
    @Notes          nvarchar(500) = NULL,
    @IsFavourite    bit           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0,
    @EventId        int           = NULL,
    @ContactIds     nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NewId int, @Count int, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    SET @FirstName = LTRIM(RTRIM(@FirstName));
    SET @LastName = NULLIF(LTRIM(RTRIM(@LastName)), N'');
    SET @Company = LTRIM(RTRIM(@Company));
    SET @JobTitle = LTRIM(RTRIM(@JobTitle));
    SET @Email = LTRIM(RTRIM(@Email));
    SET @Phone = LTRIM(RTRIM(@Phone));
    SET @Notes = NULLIF(LTRIM(RTRIM(@Notes)), N'');

    IF @ActionId IN (1, 2)  -- insert or update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Event.Contact WITH (UPDLOCK) WHERE Id = @Id AND OrgId = @ParishId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END


            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 2)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Contact WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND Email = @Email AND (@ActionId = 1 OR Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO Event.Contact (OrgId, FirstName, LastName, CategoryId, Company, JobTitle, Email, Phone, Notes, CreatedBy)
                VALUES (@ParishId, @FirstName, @LastName, @CategoryId, @Company, @JobTitle, @Email, @Phone, @Notes, @UserId);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Event.Contact
                SET FirstName = @FirstName, LastName = @LastName, CategoryId = @CategoryId, Company = @Company, JobTitle = @JobTitle, Email = @Email, Phone = @Phone,
                    Notes = @Notes, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND OrgId = @ParishId;
                SET @NewId = 1;
            END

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
    ELSE IF @ActionId = 3   -- delete (hard; the link rows of the events go with it)
    BEGIN
        BEGIN TRANSACTION;

        DELETE FROM Event.EventContact WHERE ContactId = @Id AND OrgId = @ParishId;
        DELETE FROM Event.Contact WHERE Id = @Id AND OrgId = @ParishId;
        SET @Count = @@ROWCOUNT;

        COMMIT TRANSACTION;
        SELECT CASE WHEN @Count = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 4   -- by id (or the form options for @Id = 0): the contact, the categories
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = 2)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 2)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, 2);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name)
                    SELECT @ParishId, 2, d.Name
                    FROM (VALUES (N'Fundraiser'), (N'Retreat'), (N'Festival'), (N'Conference')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 2 AND s.Name = d.Name);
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

        SELECT c.Id, c.FirstName, c.LastName, c.CategoryId, s.Name AS CategoryName, c.Company, c.JobTitle, c.Email, c.Phone, c.IsFavourite, c.Notes
        FROM Event.Contact AS c
        INNER JOIN Event.SupportData AS s ON s.Id = c.CategoryId
        WHERE c.Id = @Id AND c.OrgId = @ParishId;

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.OrgId = @ParishId AND s.NodeId = 2
        ORDER BY s.Name, s.Id;
    END
    ELSE IF @ActionId = 5   -- contacts: one page (favourites first), then the total count
    BEGIN
        -- One statement; the sort is a CASE whitelist folded by OPTION (RECOMPILE), so the default (favourites first, then the name) reads
        -- IX_Contact_OrgId_Favourite_Name backwards on IsFavourite and forwards on the name. An unknown sort falls back to the name.
        -- The page is chosen first (the derived table), then the category name of its rows is read by primary key: a join before the offset read SupportData once per
        -- skipped row (100,000 reads on page 5,000 in the plan check).
        SELECT p.Id, p.FirstName, p.LastName, p.CategoryId, s.Name AS CategoryName, p.Company, p.JobTitle, p.Email, p.Phone, p.IsFavourite
        FROM (SELECT c.Id, c.FirstName, c.LastName, c.CategoryId, c.Company, c.JobTitle, c.Email, c.Phone, c.IsFavourite
              FROM Event.Contact AS c
              WHERE c.OrgId = @ParishId
                AND (@SearchPattern IS NULL OR CONCAT(c.FirstName, N' ', c.LastName) LIKE @SearchPattern OR c.FirstName LIKE @SearchPattern OR c.LastName LIKE @SearchPattern OR c.Company LIKE @SearchPattern OR c.JobTitle LIKE @SearchPattern OR c.Email LIKE @SearchPattern OR c.Phone LIKE @SearchPattern OR (c.IsFavourite = 1 AND N'Favourite' LIKE @SearchPattern)
                       OR EXISTS (SELECT 1 FROM Event.SupportData AS sd WHERE sd.Id = c.CategoryId AND sd.Name LIKE @SearchPattern))
              ORDER BY
                  c.IsFavourite DESC,
                  CASE WHEN @SortBy = N'company' AND @SortDescending = 0 THEN c.Company END ASC,
                  CASE WHEN @SortBy = N'company' AND @SortDescending = 1 THEN c.Company END DESC,
                  CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN c.Email END ASC,
                  CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN c.Email END DESC,
                  CASE WHEN @SortDescending = 0 THEN c.FirstName END ASC,
                  CASE WHEN @SortDescending = 1 THEN c.FirstName END DESC,
                  CASE WHEN @SortDescending = 0 THEN c.LastName END ASC,
                  CASE WHEN @SortDescending = 1 THEN c.LastName END DESC,
                  c.Id
              OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
        INNER JOIN Event.SupportData AS s ON s.Id = p.CategoryId
        ORDER BY
            p.IsFavourite DESC,
            CASE WHEN @SortBy = N'company' AND @SortDescending = 0 THEN p.Company END ASC,
            CASE WHEN @SortBy = N'company' AND @SortDescending = 1 THEN p.Company END DESC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN p.Email END ASC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN p.Email END DESC,
            CASE WHEN @SortDescending = 0 THEN p.FirstName END ASC,
            CASE WHEN @SortDescending = 1 THEN p.FirstName END DESC,
            CASE WHEN @SortDescending = 0 THEN p.LastName END ASC,
            CASE WHEN @SortDescending = 1 THEN p.LastName END DESC,
            p.Id
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Contact AS c
        WHERE c.OrgId = @ParishId
          AND (@SearchPattern IS NULL OR CONCAT(c.FirstName, N' ', c.LastName) LIKE @SearchPattern OR c.FirstName LIKE @SearchPattern OR c.LastName LIKE @SearchPattern OR c.Company LIKE @SearchPattern OR c.JobTitle LIKE @SearchPattern OR c.Email LIKE @SearchPattern OR c.Phone LIKE @SearchPattern OR (c.IsFavourite = 1 AND N'Favourite' LIKE @SearchPattern)
                       OR EXISTS (SELECT 1 FROM Event.SupportData AS sd WHERE sd.Id = c.CategoryId AND sd.Name LIKE @SearchPattern))
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- parish users: one page (favourites first), then the total count
    BEGIN
        SELECT u.UserId, LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))) AS Name, ISNULL(u.Email, N'') AS Email, CAST(CASE WHEN u.EMSRoleId = 2 THEN N'Event Manager' ELSE r.RoleName END AS nvarchar(50)) AS RoleName,
               CAST(CASE WHEN f.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsFavourite
        FROM dbo.UserDetails AS u
        LEFT JOIN dbo.Roles AS r ON r.RoleId = u.EMSRoleId
        LEFT JOIN Event.ContactUserFavourite AS f ON f.OrgId = @ParishId AND f.UserId = u.UserId
        WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND (@SearchPattern IS NULL OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @SearchPattern OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR u.Email LIKE @SearchPattern
                       OR CASE WHEN u.EMSRoleId = 2 THEN N'Event Manager' ELSE (SELECT r.RoleName FROM dbo.Roles AS r WHERE r.RoleId = u.EMSRoleId) END LIKE @SearchPattern)
        ORDER BY
            CASE WHEN f.UserId IS NULL THEN 1 ELSE 0 END,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN u.Email END ASC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN u.Email END DESC,
            CASE WHEN @SortDescending = 0 THEN u.LastName END ASC,
            CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
            CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC,
            CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
            u.UserId
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND (@SearchPattern IS NULL OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @SearchPattern OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR u.Email LIKE @SearchPattern
                       OR CASE WHEN u.EMSRoleId = 2 THEN N'Event Manager' ELSE (SELECT r.RoleName FROM dbo.Roles AS r WHERE r.RoleId = u.EMSRoleId) END LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- set the favourite flag of a contact
    BEGIN
        UPDATE Event.Contact SET IsFavourite = @IsFavourite, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND OrgId = @ParishId;
        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 8   -- set the favourite flag of a user of the parish
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @ContactUserId AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL))
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END

            IF @IsFavourite = 1
                INSERT INTO Event.ContactUserFavourite (OrgId, UserId, CreatedBy)
                SELECT @ParishId, @ContactUserId, @UserId
                WHERE NOT EXISTS (SELECT 1 FROM Event.ContactUserFavourite WHERE OrgId = @ParishId AND UserId = @ContactUserId);
            ELSE
                DELETE FROM Event.ContactUserFavourite WHERE OrgId = @ParishId AND UserId = @ContactUserId;

            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            -- Two requests marking the same user at once: the primary key keeps one row, the second is already done.
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT 1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 9   -- public list (anonymous): is the event public, then its contacts
    BEGIN
        SELECT e.Id AS EventId
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS ps ON ps.Id = e.StatusId
        WHERE e.Id = @EventId AND e.IsDeleted = 0 AND e.EndsAtUtc > SYSUTCDATETIME() AND ISNULL(ps.SystemKey, 0) <> 1;

        SELECT c.FirstName, c.LastName, c.JobTitle, c.Company, c.Email, c.Phone
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS ps ON ps.Id = e.StatusId
        INNER JOIN Event.EventContact AS ec ON ec.EventId = e.Id AND ec.OrgId = e.OrgId
        INNER JOIN Event.Contact AS c ON c.Id = ec.ContactId AND c.OrgId = ec.OrgId
        WHERE e.Id = @EventId AND e.IsDeleted = 0 AND e.EndsAtUtc > SYSUTCDATETIME() AND ISNULL(ps.SystemKey, 0) <> 1
        ORDER BY c.FirstName, c.LastName, c.Id;
    END
    ELSE IF @ActionId = 10  -- the contacts picked for an event (staff)
    BEGIN
        SELECT c.Id, c.FirstName, c.LastName, c.JobTitle, c.Company, c.Email, c.Phone
        FROM dbo.Event AS e
        INNER JOIN Event.EventContact AS ec ON ec.EventId = e.Id AND ec.OrgId = e.OrgId
        INNER JOIN Event.Contact AS c ON c.Id = ec.ContactId AND c.OrgId = ec.OrgId
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0
        ORDER BY c.FirstName, c.LastName, c.Id;
    END
    ELSE IF @ActionId = 11  -- replace the contacts picked for an event
    BEGIN
        BEGIN TRY
            DECLARE @Ids TABLE (ContactId int NOT NULL PRIMARY KEY);

            IF @ContactIds IS NOT NULL AND LTRIM(RTRIM(@ContactIds)) <> N''
                INSERT INTO @Ids (ContactId)
                SELECT DISTINCT CAST(LTRIM(RTRIM(value)) AS int) FROM STRING_SPLIT(@ContactIds, N',') WHERE LTRIM(RTRIM(value)) <> N'';

            IF (SELECT COUNT(1) FROM @Ids) > 50
            BEGIN
                SELECT -5 AS Result;
                RETURN;
            END

            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM @Ids AS i WHERE NOT EXISTS (SELECT 1 FROM Event.Contact AS c WHERE c.Id = i.ContactId AND c.OrgId = @ParishId))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -4 AS Result;
                RETURN;
            END

            DELETE ec FROM Event.EventContact AS ec
            WHERE ec.EventId = @EventId AND ec.OrgId = @ParishId AND NOT EXISTS (SELECT 1 FROM @Ids AS i WHERE i.ContactId = ec.ContactId);

            INSERT INTO Event.EventContact (OrgId, EventId, ContactId, CreatedBy)
            SELECT @ParishId, @EventId, i.ContactId, @UserId
            FROM @Ids AS i
            WHERE NOT EXISTS (SELECT 1 FROM Event.EventContact AS ec WHERE ec.EventId = @EventId AND ec.ContactId = i.ContactId);

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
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
