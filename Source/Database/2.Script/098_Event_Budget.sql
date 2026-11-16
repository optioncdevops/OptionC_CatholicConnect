-- Event phase 7 (Operations), part 1: the budgets of an event and their expenses. Tables Event.Budget and Event.Expense, procedure Event.usp_Budget_Manage.
-- Replaces the legacy procedures [EMS].[BudgetDetails] (ActionIds 1 list, 2 save, 3 delete csv, 4 all budgets, 5 by id) and [EMS].[SavePayementDetails] (sic;
-- 1 list, 2 save, 3 delete, 5 by id), whose bodies are not available: the rules are re-specified from the callers (EMS_BudgetController, AddBudget.cshtml,
-- ViewBudgets.cshtml) and recorded as decisions P7-2 to P7-6 of .claude/phases/Event/phase-7-operations/PHASE.md. The legacy "payment" is called expense here.
-- A budget belongs to one event of the parish; an expense belongs to one budget (and carries its EventId for the scope). Money is decimal(18,2) in the event's
-- CurrencyCode. Computed here, never stored or sent by the client: ExpenseTotal (all expenses), PaidTotal (Status 2), ExpenseCount, BalanceAmount = FundAllotted -
-- ExpenseTotal, Status 1 In Progress / 2 Completed (PaidTotal >= EstimatedAmount and EstimatedAmount > 0).
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data.
-- Result codes (a Result column with a FileName column): > 0 the new id, 1 done, 0 not found (event, budget or expense), -1 the budget name is used in the event,
-- -2 the category is not a Category (node 2) of the parish, -5 a paid expense dated in the future (the event's time zone), -6 the event is Completed,
-- -9 the Budget module of the event is switched off, -25 the fund allotted is below the expenses of the budget, -26 the expense is more than the balance.
-- Every write (ActionIds 1, 2, 3, 6, 7, 8, 11) first locks the event row (UPDLOCK) and checks, in this order: event of the parish (0), Completed (-6), module on (-9).
-- Event.usp_Budget_Manage @ActionId, in ascending order with no gaps:
--   1  = insert budget (DefaultNumber.One)          Result = the new id, or 0 / -1 / -2 / -6 / -9
--   2  = update budget (Two)                        Result 1, or 0 / -1 / -2 / -6 / -9 / -25
--   3  = delete budgets (Three)                     @Ids = JSON array of budget ids; deletes the budgets of the event among them with their expenses; two result sets:
--                                                   (Result 1 or 0 when none is of the event), then the attachment FileName of every deleted expense (the service removes the files)
--   4  = budget by id (Four)                        three result sets: the header (EventName, IsCompleted, IsModuleEnabled, CurrencyCode; no row = event not of the parish),
--                                                   the budget (no row when @Id = 0 or not of the event), the categories of the parish (node 2, seeded once as script 080)
--   5  = list (Five)                                three result sets: the header with the four totals of the event, one page (prefix search on the name; sort name /
--                                                   estimated / allotted / balance), the total count
--   6  = insert expense (Six)                       @BudgetId; Result = the new id, or 0 / -5 / -6 / -9 / -26
--   7  = update expense (Seven)                     Result 1, or 0 / -5 / -6 / -9 / -26
--   8  = delete expense (Eight)                     Result 1 with FileName = its attachment (the service removes it), or 0 / -6 / -9
--   9  = expense by id (Nine)                       one row; none when not of the event
--   10 = expenses of a budget (Ten)                 two result sets: one page (no sort or an unknown one: payment date newest first, pending last; `date` ascending
--                                                   oldest first; `name`, `amount`), the total count; none when the budget is not of the event
--   11 = set attachment (Eleven)                    @FileName and @AttachmentName (both NULL remove it); Result 1 with FileName = the previous file, or 0 / -6 / -9
--   12 = attachment of an expense (Twelve)          one row: Result 1 with FileName and AttachmentName, or Result 0
-- Indexes: UX_Budget_EventId_Name (EventId, Name) INCLUDE (CategoryId, EstimatedAmount, FundAllotted): the unique name, the name sort and the list without key lookups;
-- IX_Budget_CategoryId (the foreign key); IX_Expense_BudgetId_PaymentDate (BudgetId, PaymentDate, Id) INCLUDE the list columns: the totals of a budget and the date
-- sort; IX_Expense_EventId_BudgetId (EventId, BudgetId) INCLUDE (Amount, Status): the event totals of the list header and the grouped pass of the balance sort.
-- Writes: SET XACT_ABORT ON, one transaction, the event row locked first, then the budget row (UPDLOCK) before the total checks, so two expenses saved together
-- cannot both pass the balance rule. The unique-index errors 2601 / 2627 are answered -1.
-- Depends on: 080_Event_SupportData.sql, 082_dbo_Event.sql, 083_Event_Event.sql (Event.EventSetting.BudgetEnabled, Event.fn_EventIsCompleted). Safe to run more
-- than once. Run with sqlcmd -I.
-- Plan check (2026-11-14, scratch database CcEventScratch, 100,000 budgets of one event, one of them with 100,000 expenses, removed afterwards; SET STATISTICS IO ON):
--   ActionId 5 header (four totals):          Budget 831 + Expense 349 reads (one pass over UX_Budget_EventId_Name and IX_Expense_EventId_BudgetId for the event)
--   ActionId 5 page 1, name:                  Budget 3 reads (UX_Budget_EventId_Name in order + Top), page totals Expense 30 reads (10 seeks; 376 when the budget
--                                             holding the 100,000 expenses is on the page); count 831
--   ActionId 5 page 5,000, name:              Budget 419 reads (the index read to the offset), totals 30
--   ActionId 5 balance descending:            Budget 1,142 + Expense 349 reads (one grouped pass, then a Top-N sort of the event's budgets), totals 376
--   ActionId 5 search "Budget 0999":          Budget 3 reads, count 5
--   ActionId 10 expenses page 1 / page 5,000: Expense 39 / 1,078 reads (IX_Expense_BudgetId_PaymentDate), count 349
--   ActionId 6 insert on that budget:         Expense 14 reads for the balance total, 798 for the clustered insert path
--   Found and fixed during the check: the page totals were computed for every budget before paging (306,449 reads); the page is now chosen first, and the
--   per-budget totals use WITH (FORCESEEK) because on skewed data the optimizer chose an index scan per page row (3,490 reads).

IF OBJECT_ID(N'Event.Budget', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Budget
    (
        Id              int            IDENTITY (1, 1) NOT NULL,
        EventId         int            NOT NULL,
        Name            nvarchar(100)  NOT NULL,
        CategoryId      int            NOT NULL,
        EstimatedAmount decimal(18, 2) NOT NULL,
        FundAllotted    decimal(18, 2) NOT NULL,
        Notes           nvarchar(500)  NULL,
        CreatedBy       int            NULL,
        CreatedAt       datetime2(3)   NOT NULL CONSTRAINT DF_Budget_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy       int            NULL,
        UpdatedAt       datetime2(3)   NULL,
        CONSTRAINT PK_Budget PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Budget_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT FK_Budget_SupportData FOREIGN KEY (CategoryId) REFERENCES Event.SupportData (Id),
        CONSTRAINT CK_Budget_EstimatedAmount CHECK (EstimatedAmount BETWEEN 0 AND 99999999.99),
        CONSTRAINT CK_Budget_FundAllotted CHECK (FundAllotted BETWEEN 0 AND 99999999.99)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Budget') AND name = N'UX_Budget_EventId_Name')
    CREATE UNIQUE INDEX UX_Budget_EventId_Name ON Event.Budget (EventId, Name) INCLUDE (CategoryId, EstimatedAmount, FundAllotted);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Budget') AND name = N'IX_Budget_CategoryId')
    CREATE INDEX IX_Budget_CategoryId ON Event.Budget (CategoryId);
GO

IF OBJECT_ID(N'Event.Expense', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Expense
    (
        Id             int            IDENTITY (1, 1) NOT NULL,
        BudgetId       int            NOT NULL,
        EventId        int            NOT NULL,
        Name           nvarchar(150)  NOT NULL,
        Amount         decimal(18, 2) NOT NULL,
        Status         tinyint        NOT NULL,
        PaymentDate    date           NULL,
        AttachmentFile nvarchar(260)  NULL,
        AttachmentName nvarchar(100)  NULL,
        CreatedBy      int            NULL,
        CreatedAt      datetime2(3)   NOT NULL CONSTRAINT DF_Expense_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int            NULL,
        UpdatedAt      datetime2(3)   NULL,
        CONSTRAINT PK_Expense PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Expense_Budget FOREIGN KEY (BudgetId) REFERENCES Event.Budget (Id),
        CONSTRAINT FK_Expense_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_Expense_Amount CHECK (Amount BETWEEN 0.01 AND 99999999.99),
        CONSTRAINT CK_Expense_Status CHECK (Status IN (1, 2)),
        CONSTRAINT CK_Expense_PaymentDate CHECK ((Status = 2 AND PaymentDate IS NOT NULL) OR (Status = 1 AND PaymentDate IS NULL))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Expense') AND name = N'IX_Expense_BudgetId_PaymentDate')
    CREATE INDEX IX_Expense_BudgetId_PaymentDate ON Event.Expense (BudgetId, PaymentDate, Id) INCLUDE (Name, Amount, Status, AttachmentName, CreatedAt);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Expense') AND name = N'IX_Expense_EventId_BudgetId')
    CREATE INDEX IX_Expense_EventId_BudgetId ON Event.Expense (EventId, BudgetId) INCLUDE (Amount, Status);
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

        SELECT @Found = 1, @TimeZoneId = TimeZoneId FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0;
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
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- insert budget
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND ParishId = @ParishId AND NodeId = 2)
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

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND ParishId = @ParishId AND NodeId = 2)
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
        IF @Allowed = 1 AND NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE ParishId = @ParishId AND NodeId = 2)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND NodeId = 2)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (ParishId, NodeId) VALUES (@ParishId, 2);

                    INSERT INTO Event.SupportData (ParishId, NodeId, Name)
                    SELECT @ParishId, 2, d.Name
                    FROM (VALUES (N'Fundraiser'), (N'Retreat'), (N'Festival'), (N'Conference')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.ParishId = @ParishId AND s.NodeId = 2 AND s.Name = d.Name);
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
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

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
        WHERE s.ParishId = @ParishId AND s.NodeId = 2 AND @Allowed = 1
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
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        DECLARE @Page TABLE (Id int NOT NULL PRIMARY KEY, RowNo int NOT NULL);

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
            WHERE b.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR b.Name LIKE @Search + N'%')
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
            WHERE b.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR b.Name LIKE @Search + N'%')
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
        WHERE b.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR b.Name LIKE @Search + N'%')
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

        SELECT x.Id, x.BudgetId, x.Name, x.Amount, x.Status, x.PaymentDate, CAST(CASE WHEN x.AttachmentFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasAttachment,
               x.AttachmentName, x.CreatedAt
        FROM Event.Expense AS x
        WHERE x.BudgetId = @BudgetId AND @Allowed = 1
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

        SELECT COUNT(1) AS TotalCount FROM Event.Expense AS x WHERE x.BudgetId = @BudgetId AND @Allowed = 1 OPTION (RECOMPILE);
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
