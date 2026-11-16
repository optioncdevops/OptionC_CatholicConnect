-- Event phase 7 (Operations) on the legacy Event/Donor database optionccom_ed (owner decision 2026-11-16): the budgets with their expenses and attachments, the
-- checklist, the contact directory and the live streaming links. Run ONLY against optionccom_ed, after 104 to 112 (the tables of 105 and 107 to 112: dbo.Event,
-- Event.SupportData, Event.EventSetting, Event.fn_EventIsCompleted, Event.Booking for ActionId 6 of live streaming). The text of 098_Event_Budget.sql (Event.Budget,
-- Event.Expense, Event.usp_Budget_Manage), 099_Event_Checklist.sql (Event.ChecklistTask, Event.usp_Checklist_Manage), 100_Event_Contact.sql (Event.Contact,
-- Event.ContactUserFavourite, Event.usp_Contact_Manage) and 101_Event_LiveStream.sql (Event.LiveStream, Event.usp_LiveStream_Manage), with only these changes (read the
-- headers below for the rules, ActionIds and the original plan checks). The procedure names, parameters, ActionIds and result columns are those of 098 to 101, which
-- the Event API (BudgetRepository, ChecklistRepository, ContactRepository, LiveStreamRepository) already calls, so the C# is unchanged:
--   * the tenant column is OrgId, as in 105 and 107: every "event of the parish" check reads dbo.Event.OrgId, the categories (node 2) and task categories (node 7) are
--     read and seeded by Event.SupportData.OrgId / Event.SupportDataSeed.OrgId, Event.Contact and Event.ContactUserFavourite carry OrgId with a foreign key to the
--     legacy dbo.Organizations (OrganizationId) instead of dbo.Parish; their index names say OrgId (UX_Contact_OrgId_Email, IX_Contact_OrgId_Favourite_Name,
--     IX_Contact_OrgId_Favourite_Company, PK_ContactUserFavourite on (OrgId, UserId)). Every procedure keeps its parameter @ParishId, which carries the organisation id.
--   * the users of the organisation (decision EV9: the checklist assignee, the contact directory "users" tab and its favourites) are the legacy accounts dbo.UserDetails
--     (UserId, OrgId, IsDeleted 0 or NULL; the legacy table has no IsActive; IsEMSAccess is not tested, as the coordinator of 107 and the speakers of 108): the foreign keys
--     FK_ChecklistTask_UserDetails and FK_ContactUserFavourite_UserDetails reference dbo.UserDetails (UserId); the save checks (checklist ActionIds 1 and 2, contact
--     ActionId 8), the user lists (checklist ActionId 4, contact ActionId 6) and the name look-ups use UserId / OrgId; the name is built null-safe
--     (ISNULL(FirstName) + ISNULL(LastName)) and the e-mail of the users tab is ISNULL(Email, ''); the role name of the users tab is dbo.Roles.RoleName of
--     dbo.UserDetails.EMSRoleId (NULL when the account has none) instead of dbo.Role / PrimaryRoleId. The lists are ordered through IX_UserDetails_OrgId_LastName (107).
--   * the menu block of 101 (the MERGE of Event.ModuleFeature 39 Live Streaming, the order of the whole menu and the default Event.ModuleRight rows) is left out: script 106
--     already wrote the final menu on optionccom_ed (39 Live Streaming, 11 Checklist, 12 Budgets, 15 Contact Directory), script 109 placed the pages, and every active
--     page is Read/Write for the organiser (104, Event.usp_ModuleRight_GetAccess); there is no Event.ModuleRight table here.
--   * Event.usp_Contact_Manage ActionId 5 chooses the page first (a derived table with OFFSET / FETCH) and then reads the category name of its rows: the plan check below
--     found that joining Event.SupportData before the offset read it once per skipped row (100,000 reads on page 5,000). The rows and their order are unchanged.
--   * the database compatibility level is raised to 130 first when it is lower (as 110): Event.usp_Budget_Manage ActionId 3 and Event.usp_Checklist_Manage ActionId 8 use
--     OPENJSON. optionccom_ed is at 130 after 110.
-- Legacy objects found on optionccom_ed that overlap (read-only look at sys.tables / sys.columns, 2026-11-16) and are NOT touched, copied or altered (owner decision EV13:
-- new Event.* tables with the contract of the existing API, legacy data is not copied): EMS.Budget (41 rows), EMS.Payment (95), EMS.CheckList (87),
-- EMS.ContactDirectory (15), Volunteer.ZoomMeetingDetails (89), dbo.ZoomAPIKeys. The new tables are separate from them: no Event.Budget, Event.Expense, Event.ChecklistTask,
-- Event.Contact, Event.ContactUserFavourite or Event.LiveStream existed, and no procedure Event.usp_Budget_Manage, usp_Checklist_Manage, usp_Contact_Manage or
-- usp_LiveStream_Manage existed.
-- Files: an expense attachment is a file under the Event service's ApplicationFilePath:Doc_BasePath folder (backend rule 0.18); Event.Expense.AttachmentFile holds only the
-- relative server-chosen file name (nvarchar(260), no folder, no drive) and AttachmentName the name the user sees; nothing here reads or writes the file system.
-- ActionIds (every one as in the headers below, ascending with no gaps): Event.usp_Budget_Manage 1 to 12, Event.usp_Checklist_Manage 1 to 8, Event.usp_Contact_Manage 1 to 8,
-- Event.usp_LiveStream_Manage 1 to 6. Indexes: UX_Budget_EventId_Name, IX_Budget_CategoryId, IX_Expense_BudgetId_PaymentDate, IX_Expense_EventId_BudgetId,
-- UX_ChecklistTask_EventId_Title, IX_ChecklistTask_EventId_IsCompleted_SortOrder, IX_ChecklistTask_CategoryId, IX_ChecklistTask_AssignedUserId, UX_Contact_OrgId_Email,
-- IX_Contact_OrgId_Favourite_Name, IX_Contact_OrgId_Favourite_Company, IX_Contact_CategoryId, IX_ContactUserFavourite_UserId, IX_LiveStream_EventId_StartsAtUtc.
-- Dry run (2026-11-16, throw-away LocalDB database with stubs of dbo.Organizations, dbo.UserDetails, dbo.Roles and the real 002, 105 and 107): applied twice (exit 0 both
-- times); every ActionId of the four procedures hand-tested for its success and each result code (0, -1, -2, -3, -5, -6, -8 with 500 tasks / 50 streams inserted directly,
-- -9, -25, -26, -27 as the headers list them) and for the data of another organisation being "not found" (the procedures do their own ROLLBACK, so the tests ran outside
-- an outer transaction and the figures below inside one that held only successful paths).
-- Plan check (2026-11-16, LocalDB, SET STATISTICS IO ON, logical reads, inserted inside a transaction that was rolled back):
--   Budgets (100,000 budgets of one event, one of them with 100,000 expenses, 100 more with one expense each):
--     ActionId 5 header (four totals) Budget 832 + Expense 349; page 1 by name: Budget 3, page totals Expense 376 (30 when the big budget is not on the page), count 832;
--       page 5,000: Budget 419, totals 30; balance descending: Budget 1,142 + Expense 349 (one grouped pass, Top-N), totals 30; search "Budget 0999": Budget 3, count 5.
--     ActionId 10 (expenses of the budget with 100,000): page 1 Expense 38, page 5,000 Expense 1,117, amount sort 1,117 (Top-N), count 349.
--     ActionId 6 insert on that budget: the balance total 826 reads (it sums the 100,000 expenses of that one budget), the insert path 8 reads; ActionId 1 duplicate check 3.
--   Checklist (200 events of 500 tasks = 100,000 tasks, 100,000 users in the organisation): ActionId 5 ChecklistTask 12 + 8 (counts and the list in index order, 500 rows),
--     dbo.UserDetails 3,077 (1,000 primary-key seeks, the assigned and the creating user of each of the 500 rows: bounded by the 500-task limit); ActionId 4 ChecklistTask 3,
--     UserDetails 12; ActionId 2 and 6 ChecklistTask 3 + 8 reads plus the write; ActionId 8 (400 pending tasks): count 7 + 7, join 1,203, update 4,843 (four indexes).
--   Contacts (100,000 contacts of one organisation, 1% favourites): ActionId 5 page 1 by name: Contact 3 reads, SupportData 20, count 825; page 5,000: Contact 898, SupportData 20
--     (first run: 100,000 SupportData reads, fixed as the header says); company sort and e-mail descending: Contact 1,788 (index scan and Top-N sort: known limit, as 100);
--     search "First0001" (100 matches): page 33, count 1,789 (four prefixes with OR are a residual within the organisation: known limit, as 100); ActionId 1 duplicate check 3.
--     ActionId 6 (users tab, 100,000 users in the organisation, 1,000 favourites): UserDetails 1,114 for the page (the favourites-first order needs every user of the
--     organisation: bounded by the organisation, a few hundred accounts on optionccom_ed), count 653, favourites 4, roles 2; search "U0001": 953, count 653.
--   Live streams: bounded (50 per event), IX_LiveStream_EventId_StartsAtUtc read in order; no volume check beyond the hand tests.
-- Never run 098 to 101 on optionccom_ed, and never run this script on a database built from 001 to 103. Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

IF (SELECT compatibility_level FROM sys.databases WHERE database_id = DB_ID()) < 130
BEGIN
    DECLARE @Alter nvarchar(300) = N'ALTER DATABASE ' + QUOTENAME(DB_NAME()) + N' SET COMPATIBILITY_LEVEL = 130';
    EXEC sys.sp_executesql @Alter;
END
GO-- =====================================================================================================================================
-- From 098_Event_Budget.sql (text unchanged except for the optionccom_ed changes listed in the header of this script)
-- =====================================================================================================================================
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

-- =====================================================================================================================================
-- From 099_Event_Checklist.sql (text unchanged except for the optionccom_ed changes listed in the header of this script)
-- =====================================================================================================================================
-- Event phase 7 (Operations), part 2: the checklist (task list) of an event. Table Event.ChecklistTask, procedure Event.usp_Checklist_Manage. Replaces the legacy
-- procedures [EMS].[CheckListDetails] (ActionIds 1 list DataSet, 2 save, 3 delete, 5 by id, 6 priority, 7 / 8 completed) and [EMS].[SaveSortOrder], whose bodies
-- are not available: the rules are re-specified from the callers (EMS_CheckListController, Checklist.cshtml, checklist.js) and recorded as decisions P7-2, P7-7 and
-- P7-8 of .claude/phases/Event/phase-7-operations/PHASE.md. The volunteer availability check (legacy codes -1 / N / 0), the "Volunteers Required" field and the
-- donation request are dropped (decision EV9); the assignment is to an active user of the parish.
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data.
-- Result codes (a Result column): > 0 the new id, 1 done, 0 not found (event or task), -1 another task of the event has this title (any letter case), -2 the task
-- category is not a Task Category (node 7) of the parish, or the order does not list exactly the pending tasks of the event, -3 the assigned user is not an active
-- user of the parish, -5 the due date is after the event's last day, or before today when it is set or changed (the event's time zone), -6 the event is Completed,
-- -8 the event already has 500 tasks, -9 the Checklist module of the event is switched off.
-- Every write (ActionIds 1, 2, 3, 6, 7, 8) first locks the event row (UPDLOCK) and checks, in this order: event of the parish (0), Completed (-6), module on (-9).
-- Event.usp_Checklist_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)       Result = the new id, or 0 / -1 / -2 / -3 / -5 / -6 / -8 / -9; a new pending task goes last in the order
--   2 = update (Two)                     Result 1, or 0 / -1 / -2 / -3 / -5 / -6 / -9; a task reopened goes last in the order
--   3 = delete (Three)                   hard delete; Result 1, or 0 / -6 / -9
--   4 = by id (Four)                     four result sets: the header (EventName, IsCompleted, IsModuleEnabled, EventEndDate; no row = event not of the parish), the
--                                        task (no row when @Id = 0 or not of the event), the task categories (node 7, seeded once as script 080), the active users of the
--                                        parish (Id, Name; at most 500, by name)
--   5 = list (Five)                      two result sets: the header with PendingCount and CompletedCount, then every task of the event (at most 500: the pending ones
--                                        by SortOrder, then the completed ones newest first)
--   6 = set completed (Six)              @IsCompleted; Result 1, or 0 / -6 / -9 (stamps CompletedAt / CompletedBy, clears them when reopened)
--   7 = set important (Seven)            @IsImportant; Result 1, or 0 / -6 / -9
--   8 = save order (Eight)               @Ids = JSON array of the pending task ids in the new order; Result 1, or -2 (nothing changed) / 0 / -6 / -9
-- Indexes: UX_ChecklistTask_EventId_Title (the unique title), IX_ChecklistTask_EventId_IsCompleted_SortOrder (EventId, IsCompleted, SortOrder, Id) INCLUDE the list
-- columns (the list reads it in order, no key lookup), IX_ChecklistTask_CategoryId and IX_ChecklistTask_AssignedUserId (the foreign keys).
-- Writes: SET XACT_ABORT ON, one transaction, the event row locked first (so the 500-task limit and the order hold under concurrency); 2601 / 2627 answered -1.
-- Depends on: 005_dbo_UserDetails.sql, 080_Event_SupportData.sql, 082_dbo_Event.sql, 083_Event_Event.sql (Event.EventSetting.ChecklistEnabled,
-- Event.fn_EventIsCompleted). Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-14, scratch database, 500 tasks of one event, removed afterwards): ActionId 5 ChecklistTask 10 + 7 reads (the counts and the list in index
-- order), no read of dbo.UserDetails beyond the assigned and creating users (OUTER APPLY seeks; a LEFT JOIN had scanned the user table, 2,002 reads, fixed).


IF OBJECT_ID(N'Event.ChecklistTask', N'U') IS NULL
BEGIN
    CREATE TABLE Event.ChecklistTask
    (
        Id             int           IDENTITY (1, 1) NOT NULL,
        EventId        int           NOT NULL,
        Title          nvarchar(200) NOT NULL,
        DueDate        date          NULL,
        CategoryId     int           NULL,
        AssignedUserId int           NULL,
        IsCompleted    bit           NOT NULL CONSTRAINT DF_ChecklistTask_IsCompleted DEFAULT (0),
        CompletedAt    datetime2(3)  NULL,
        CompletedBy    int           NULL,
        IsImportant    bit           NOT NULL CONSTRAINT DF_ChecklistTask_IsImportant DEFAULT (0),
        SortOrder      int           NOT NULL,
        CreatedBy      int           NULL,
        CreatedAt      datetime2(3)  NOT NULL CONSTRAINT DF_ChecklistTask_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int           NULL,
        UpdatedAt      datetime2(3)  NULL,
        CONSTRAINT PK_ChecklistTask PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ChecklistTask_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT FK_ChecklistTask_SupportData FOREIGN KEY (CategoryId) REFERENCES Event.SupportData (Id),
        CONSTRAINT FK_ChecklistTask_UserDetails FOREIGN KEY (AssignedUserId) REFERENCES dbo.UserDetails (UserId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.ChecklistTask') AND name = N'UX_ChecklistTask_EventId_Title')
    CREATE UNIQUE INDEX UX_ChecklistTask_EventId_Title ON Event.ChecklistTask (EventId, Title);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.ChecklistTask') AND name = N'IX_ChecklistTask_EventId_IsCompleted_SortOrder')
    CREATE INDEX IX_ChecklistTask_EventId_IsCompleted_SortOrder ON Event.ChecklistTask (EventId, IsCompleted, SortOrder, Id)
        INCLUDE (Title, DueDate, CategoryId, AssignedUserId, CompletedAt, IsImportant, CreatedBy, CreatedAt);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.ChecklistTask') AND name = N'IX_ChecklistTask_CategoryId')
    CREATE INDEX IX_ChecklistTask_CategoryId ON Event.ChecklistTask (CategoryId) WHERE CategoryId IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.ChecklistTask') AND name = N'IX_ChecklistTask_AssignedUserId')
    CREATE INDEX IX_ChecklistTask_AssignedUserId ON Event.ChecklistTask (AssignedUserId) WHERE AssignedUserId IS NOT NULL;
GO

CREATE OR ALTER PROCEDURE Event.usp_Checklist_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @EventId        int           = NULL,
    @Id             int           = NULL,
    @Title          nvarchar(200) = NULL,
    @DueDate        date          = NULL,
    @CategoryId     int           = NULL,
    @AssignedUserId int           = NULL,
    @IsCompleted    bit           = NULL,
    @IsImportant    bit           = NULL,
    @Ids            nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Today date, @EndDate date, @OldDueDate date, @WasCompleted bit, @NextOrder int, @Count int;

    SET @Title = LTRIM(RTRIM(@Title));

    -- The write guard: lock the event row, then the event of the parish (0), the Completed lock (-6) and the Checklist switch (-9). The transaction it opens is
    -- committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3, 6, 7, 8)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1,
               @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS date),
               @EndDate = CAST(CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS date)
        FROM dbo.Event AS e WITH (UPDLOCK)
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

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND ChecklistEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId IN (1, 2)  -- insert or update
    BEGIN
        BEGIN TRY
            IF @ActionId = 2
            BEGIN
                SELECT @NewId = Id, @OldDueDate = DueDate, @WasCompleted = IsCompleted FROM Event.ChecklistTask WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId;
                IF @NewId IS NULL
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END
            END
            ELSE IF (SELECT COUNT(1) FROM Event.ChecklistTask WHERE EventId = @EventId) >= 500
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.ChecklistTask WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND Title = @Title AND (@ActionId = 1 OR Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @CategoryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 7)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF @AssignedUserId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @AssignedUserId AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            -- The due date: never after the event's last day; not before today when it is new or changed (an unchanged past date of an existing task stays).
            IF @DueDate IS NOT NULL AND (@DueDate > @EndDate OR (@DueDate < @Today AND (@ActionId = 1 OR @OldDueDate IS NULL OR @OldDueDate <> @DueDate)))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            SET @NextOrder = ISNULL((SELECT MAX(SortOrder) FROM Event.ChecklistTask WHERE EventId = @EventId), 0) + 1;
            SET @IsCompleted = ISNULL(@IsCompleted, 0);

            IF @ActionId = 1
            BEGIN
                INSERT INTO Event.ChecklistTask (EventId, Title, DueDate, CategoryId, AssignedUserId, IsCompleted, CompletedAt, CompletedBy, SortOrder, CreatedBy)
                VALUES (@EventId, @Title, @DueDate, @CategoryId, @AssignedUserId, @IsCompleted, CASE WHEN @IsCompleted = 1 THEN SYSUTCDATETIME() END,
                        CASE WHEN @IsCompleted = 1 THEN @UserId END, @NextOrder, @UserId);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Event.ChecklistTask
                SET Title = @Title, DueDate = @DueDate, CategoryId = @CategoryId, AssignedUserId = @AssignedUserId, IsCompleted = @IsCompleted,
                    CompletedAt = CASE WHEN @IsCompleted = 0 THEN NULL WHEN @WasCompleted = 1 THEN CompletedAt ELSE SYSUTCDATETIME() END,
                    CompletedBy = CASE WHEN @IsCompleted = 0 THEN NULL WHEN @WasCompleted = 1 THEN CompletedBy ELSE @UserId END,
                    SortOrder = CASE WHEN @WasCompleted = 1 AND @IsCompleted = 0 THEN @NextOrder ELSE SortOrder END,
                    UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND EventId = @EventId;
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
    ELSE IF @ActionId = 3   -- delete (hard)
    BEGIN
        BEGIN TRY
            DELETE FROM Event.ChecklistTask WHERE Id = @Id AND EventId = @EventId;
            SET @Count = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @Count = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- by id (or the blank form for @Id = 0): header, task, task categories, users of the parish
    BEGIN
        IF @Allowed = 1 AND NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = 7)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 7)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, 7);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name)
                    SELECT @ParishId, 7, d.Name
                    FROM (VALUES (N'Planning'), (N'Logistics'), (N'Publicity'), (N'Finance')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 7 AND s.Name = d.Name);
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

        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.ChecklistEnabled, 1) AS bit) AS IsModuleEnabled,
               CAST(CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS date) AS EventEndDate
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT t.Id, t.Title, t.DueDate, t.CategoryId, c.Name AS CategoryName, t.AssignedUserId,
               au.Name AS AssignedUserName, t.IsCompleted, t.CompletedAt, t.IsImportant, t.SortOrder,
               cu.Name AS CreatedByName, t.CreatedAt
        FROM Event.ChecklistTask AS t
        LEFT JOIN Event.SupportData AS c ON c.Id = t.CategoryId
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))) AS Name FROM dbo.UserDetails AS u WHERE u.UserId = t.AssignedUserId) AS au
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))) AS Name FROM dbo.UserDetails AS u WHERE u.UserId = t.CreatedBy) AS cu
        WHERE t.Id = @Id AND t.EventId = @EventId AND @Allowed = 1;

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.OrgId = @ParishId AND s.NodeId = 7 AND @Allowed = 1
        ORDER BY s.Name, s.Id;

        SELECT TOP (500) u.UserId AS Id, LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))) AS Name
        FROM dbo.UserDetails AS u
        WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL) AND @Allowed = 1
        ORDER BY u.LastName, u.FirstName, u.UserId;
    END
    ELSE IF @ActionId = 5   -- list: the header with the counts, then every task of the event (bounded: at most 500)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.ChecklistEnabled, 1) AS bit) AS IsModuleEnabled,
               CAST(CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS date) AS EventEndDate,
               (SELECT COUNT(1) FROM Event.ChecklistTask AS t WHERE t.EventId = e.Id AND t.IsCompleted = 0) AS PendingCount,
               (SELECT COUNT(1) FROM Event.ChecklistTask AS t WHERE t.EventId = e.Id AND t.IsCompleted = 1) AS CompletedCount
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT TOP (500) t.Id, t.Title, t.DueDate, t.CategoryId, c.Name AS CategoryName, t.AssignedUserId,
               au.Name AS AssignedUserName, t.IsCompleted, t.CompletedAt, t.IsImportant, t.SortOrder,
               cu.Name AS CreatedByName, t.CreatedAt
        FROM Event.ChecklistTask AS t
        LEFT JOIN Event.SupportData AS c ON c.Id = t.CategoryId
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))) AS Name FROM dbo.UserDetails AS u WHERE u.UserId = t.AssignedUserId) AS au
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))) AS Name FROM dbo.UserDetails AS u WHERE u.UserId = t.CreatedBy) AS cu
        WHERE t.EventId = @EventId AND @Allowed = 1
        ORDER BY t.IsCompleted, CASE WHEN t.IsCompleted = 0 THEN t.SortOrder END, t.CompletedAt DESC, t.Id;
    END
    ELSE IF @ActionId IN (6, 7) -- set completed / set important
    BEGIN
        BEGIN TRY
            SELECT @NewId = Id, @WasCompleted = IsCompleted FROM Event.ChecklistTask WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @ActionId = 6
            BEGIN
                SET @NextOrder = ISNULL((SELECT MAX(SortOrder) FROM Event.ChecklistTask WHERE EventId = @EventId), 0) + 1;
                UPDATE Event.ChecklistTask
                SET IsCompleted = @IsCompleted,
                    CompletedAt = CASE WHEN @IsCompleted = 0 THEN NULL WHEN @WasCompleted = 1 THEN CompletedAt ELSE SYSUTCDATETIME() END,
                    CompletedBy = CASE WHEN @IsCompleted = 0 THEN NULL WHEN @WasCompleted = 1 THEN CompletedBy ELSE @UserId END,
                    SortOrder = CASE WHEN @WasCompleted = 1 AND @IsCompleted = 0 THEN @NextOrder ELSE SortOrder END,
                    UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND EventId = @EventId;
            END
            ELSE
                UPDATE Event.ChecklistTask SET IsImportant = @IsImportant, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- save order: the pending tasks in the new order (all of them, each once)
    BEGIN
        BEGIN TRY
            DECLARE @Order TABLE (Id int NOT NULL, Position int NOT NULL);
            INSERT INTO @Order (Id, Position)
            SELECT TRY_CAST(j.[value] AS int), CAST(j.[key] AS int) + 1 FROM OPENJSON(@Ids) AS j;

            SET @Count = (SELECT COUNT(1) FROM Event.ChecklistTask WITH (UPDLOCK) WHERE EventId = @EventId AND IsCompleted = 0);
            IF (SELECT COUNT(1) FROM @Order) <> @Count
               OR (SELECT COUNT(DISTINCT o.Id) FROM @Order AS o INNER JOIN Event.ChecklistTask AS t ON t.Id = o.Id AND t.EventId = @EventId AND t.IsCompleted = 0) <> @Count
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            UPDATE t SET SortOrder = o.Position, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            FROM Event.ChecklistTask AS t
            INNER JOIN @Order AS o ON o.Id = t.Id
            WHERE t.EventId = @EventId AND t.SortOrder <> o.Position;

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

-- =====================================================================================================================================
-- From 100_Event_Contact.sql (text unchanged except for the optionccom_ed changes listed in the header of this script)
-- =====================================================================================================================================
-- Event phase 7 (Operations), part 3: the contact directory of a parish. Tables Event.Contact and Event.ContactUserFavourite, procedure Event.usp_Contact_Manage.
-- Replaces the legacy procedure [EMS].[ContactDirectoryDetails] (ActionIds 1 list DataSet, 2 save, 3 delete, 5 by id, 6 priority of a contact or a volunteer) and
-- the category read of [EMS].[SaveCategory], whose bodies are not available: the rules are re-specified from the callers (EMS_ContactDirectoryController,
-- ContactDirectory.cshtml, AddContactDirectory.cshtml) and recorded as decision P7-9 of .claude/phases/Event/phase-7-operations/PHASE.md.
-- A contact belongs to the parish (the legacy OrgId), not to an event. The legacy grid merged contacts and volunteers; volunteers are replaced by the active users of
-- the parish (decision EV9), shown in their own read-only list with a per-parish favourite flag (Event.ContactUserFavourite).
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; a contact of another parish is "not found" (0), never data.
-- Result codes (a Result column): > 0 the new id, 1 done, 0 not found (contact, or the user is not an active user of the parish), -1 another contact of the parish
-- has this e-mail (any letter case), -2 the category is not a Category (node 2) of the parish.
-- Event.usp_Contact_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)          Result = the new id, or -1 / -2
--   2 = update (Two)                        Result 1, or 0 / -1 / -2 (the favourite flag is kept)
--   3 = delete (Three)                      hard delete; Result 1 or 0
--   4 = by id (Four)                        two result sets: the contact (no row when @Id = 0 or not of the parish), the categories of the parish (node 2, seeded once
--                                           as script 080)
--   5 = contacts (Five)                     two result sets: one page (favourites first, then the sort: name (default) / company / email; prefix search on the first
--                                           name, last name, company or e-mail), the total count
--   6 = parish users (Six)                  two result sets: one page of the active users of the parish (UserId, Name, Email, RoleName, IsFavourite; favourites first,
--                                           then name or e-mail; prefix search on the first name, last name or e-mail), the total count
--   7 = set contact favourite (Seven)       @IsFavourite; Result 1 or 0
--   8 = set user favourite (Eight)          @ContactUserId, @IsFavourite; Result 1 or 0 (not an active user of the parish)
-- Indexes: UX_Contact_OrgId_Email (the unique e-mail), IX_Contact_OrgId_Favourite_Name (ParishId, IsFavourite DESC, FirstName, LastName, Id) INCLUDE the list
-- columns (the default page reads it in order), IX_Contact_OrgId_Favourite_Company (ParishId, IsFavourite DESC, Company, Id) (the company sort),
-- IX_Contact_CategoryId (the foreign key); PK_ContactUserFavourite
-- (OrgId, UserId). The users page uses IX_UserDetails_ParishUsers as Event.usp_Speaker_Manage 6.
-- Writes: SET XACT_ABORT ON, one transaction, UPDLOCK + HOLDLOCK on the duplicate check, 2601 / 2627 answered -1.
-- Depends on: 005_dbo_UserDetails.sql, the dbo.Parish and dbo.Role scripts, 080_Event_SupportData.sql. Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-14, scratch database, 100,000 contacts of one parish, removed afterwards; SET STATISTICS IO ON):
--   ActionId 5 page 1, default sort:     Contact 5 reads (IX_Contact_OrgId_Favourite_Name in order + Top; 1,783 and a sort before the index was made IsFavourite DESC)
--   ActionId 5 page 5,000:               Contact 1,783 reads (the index read to the offset); count 487
--   ActionId 5 company sort:             Contact 1,783 reads + Top-N sort (the optimizer prefers the covering index over 10 key lookups); about 150 ms
--   ActionId 5 search (prefix on four columns, OR): 1,783 reads for the page and the count (the prefixes are a residual within the parish; known limit, as speakers)
--   ActionId 1 duplicate e-mail check:   Contact 3 reads (UX_Contact_OrgId_Email)


IF OBJECT_ID(N'Event.Contact', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Contact
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        OrgId    int           NOT NULL,
        FirstName   nvarchar(50)  NOT NULL,
        LastName    nvarchar(50)  NULL,
        CategoryId  int           NOT NULL,
        Company     nvarchar(50)  NOT NULL,
        JobTitle    nvarchar(50)  NOT NULL,
        Email       nvarchar(255) NOT NULL,
        Phone       nvarchar(20)  NOT NULL,
        Notes       nvarchar(500) NULL,
        IsFavourite bit           NOT NULL CONSTRAINT DF_Contact_IsFavourite DEFAULT (0),
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_Contact_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_Contact PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Contact_Organizations FOREIGN KEY (OrgId) REFERENCES dbo.Organizations (OrganizationId),
        CONSTRAINT FK_Contact_SupportData FOREIGN KEY (CategoryId) REFERENCES Event.SupportData (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name = N'UX_Contact_OrgId_Email')
    CREATE UNIQUE INDEX UX_Contact_OrgId_Email ON Event.Contact (OrgId, Email);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name = N'IX_Contact_OrgId_Favourite_Name')
    CREATE INDEX IX_Contact_OrgId_Favourite_Name ON Event.Contact (OrgId, IsFavourite DESC, FirstName, LastName, Id) INCLUDE (CategoryId, Company, JobTitle, Email, Phone);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name = N'IX_Contact_OrgId_Favourite_Company')
    CREATE INDEX IX_Contact_OrgId_Favourite_Company ON Event.Contact (OrgId, IsFavourite DESC, Company, Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name = N'IX_Contact_CategoryId')
    CREATE INDEX IX_Contact_CategoryId ON Event.Contact (CategoryId);
GO

IF OBJECT_ID(N'Event.ContactUserFavourite', N'U') IS NULL
BEGIN
    CREATE TABLE Event.ContactUserFavourite
    (
        OrgId  int          NOT NULL,
        UserId    int          NOT NULL,
        CreatedBy int          NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_ContactUserFavourite_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ContactUserFavourite PRIMARY KEY CLUSTERED (OrgId, UserId),
        CONSTRAINT FK_ContactUserFavourite_Organizations FOREIGN KEY (OrgId) REFERENCES dbo.Organizations (OrganizationId),
        CONSTRAINT FK_ContactUserFavourite_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (UserId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.ContactUserFavourite') AND name = N'IX_ContactUserFavourite_UserId')
    CREATE INDEX IX_ContactUserFavourite_UserId ON Event.ContactUserFavourite (UserId);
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
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NewId int, @Count int, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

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
    ELSE IF @ActionId = 3   -- delete (hard: nothing refers to a contact)
    BEGIN
        DELETE FROM Event.Contact WHERE Id = @Id AND OrgId = @ParishId;
        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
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
                AND (@Search IS NULL OR c.FirstName LIKE @Search + N'%' OR c.LastName LIKE @Search + N'%' OR c.Company LIKE @Search + N'%' OR c.Email LIKE @Search + N'%')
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
          AND (@Search IS NULL OR c.FirstName LIKE @Search + N'%' OR c.LastName LIKE @Search + N'%' OR c.Company LIKE @Search + N'%' OR c.Email LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- parish users: one page (favourites first), then the total count
    BEGIN
        SELECT u.UserId, LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))) AS Name, ISNULL(u.Email, N'') AS Email, r.RoleName,
               CAST(CASE WHEN f.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsFavourite
        FROM dbo.UserDetails AS u
        LEFT JOIN dbo.Roles AS r ON r.RoleId = u.EMSRoleId
        LEFT JOIN Event.ContactUserFavourite AS f ON f.OrgId = @ParishId AND f.UserId = u.UserId
        WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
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
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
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
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- =====================================================================================================================================
-- From 101_Event_LiveStream.sql (text unchanged except for the optionccom_ed changes listed in the header of this script)
-- =====================================================================================================================================
-- Event phase 7 (Operations), part 4: the live streams of an event (link-only, decision EV7). Table Event.LiveStream, the menu feature 39 Live Streaming with its
-- default rights, procedure Event.usp_LiveStream_Manage. Replaces the legacy procedure [EMS].[ZoomDetails_CRUD] (ActionIds 1 list, 2 save, 3 by id, 4 delete) and the
-- Zoom API calls of EMS_ZoomController, which are not reproduced: no Zoom API, no API key or secret, no SDK signature (legacy defect 3); a row stores the join link,
-- the meeting id, the passcode and the times (decisions P7-10 to P7-12 of .claude/phases/Event/phase-7-operations/PHASE.md).
-- Times are passed and returned local to the event (@StartsAt / @EndsAt, the event's TimeZoneId) and stored UTC (datetime2(0)), as dbo.Event.
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data. ActionId 6 is the participant
-- read: @UserId is the participant of the token and @Id the booking.
-- Result codes (a Result column): > 0 the new id, 1 done, 0 not found (event or live stream), -5 the end is not after the start, or the stream is not within the event's
-- start and end, -6 the event is Completed, -8 the event already has 50 live streams, -27 the event is not online (dbo.Event.ModeOfEvent = 0).
-- Every write (ActionIds 1, 2, 3) first locks the event row (UPDLOCK) and checks, in this order: event of the parish (0), Completed (-6).
-- Event.usp_LiveStream_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)       Result = the new id, or 0 / -5 / -6 / -8 / -27
--   2 = update (Two)                     Result 1, or 0 / -5 / -6 / -27
--   3 = delete (Three)                   hard delete; Result 1, or 0 / -6
--   4 = by id (Four)                     one row (local times); none when not of the event
--   5 = list (Five)                      two result sets: the header (EventName, IsCompleted, IsOnline, TimeZoneId, EventStart, EventEnd; no row = event not of the
--                                        parish), every live stream of the event (at most 50, by start)
--   6 = participant streams (Six)        two result sets: the header (EventName, TimeZoneId; no row unless @Id is a Confirmed booking (Status 2) of the participant
--                                        @UserId), the live streams of its event
-- Indexes: IX_LiveStream_EventId_StartsAtUtc (EventId, StartsAtUtc, Id) INCLUDE the row columns (the list reads it in order). The menu rows of Event.ModuleFeature and
-- the default rights of Event.ModuleRight (ParishId NULL; roles 1, 6, 7, 11, 12 Read/Write, as script 078).
-- Depends on: 078_Event_ModuleFeature.sql, 082_dbo_Event.sql, 083_Event_Event.sql (Event.fn_EventIsCompleted), 093_Event_Booking.sql (ActionId 6),
-- 096_Event_Attendee_Staff.sql (the menu order it restates). Safe to run more than once. Run with sqlcmd -I.
-- Plan check: the list is bounded (50 per event) and reads IX_LiveStream_EventId_StartsAtUtc in order; no volume check needed beyond the hand tests.


IF OBJECT_ID(N'Event.LiveStream', N'U') IS NULL
BEGIN
    CREATE TABLE Event.LiveStream
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        EventId     int           NOT NULL,
        Title       nvarchar(100) NOT NULL,
        Description nvarchar(500) NULL,
        JoinUrl     nvarchar(500) NOT NULL,
        MeetingId   nvarchar(50)  NULL,
        Passcode    nvarchar(50)  NULL,
        StartsAtUtc datetime2(0)  NOT NULL,
        EndsAtUtc   datetime2(0)  NOT NULL,
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_LiveStream_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_LiveStream PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_LiveStream_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_LiveStream_Times CHECK (EndsAtUtc > StartsAtUtc)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.LiveStream') AND name = N'IX_LiveStream_EventId_StartsAtUtc')
    CREATE INDEX IX_LiveStream_EventId_StartsAtUtc ON Event.LiveStream (EventId, StartsAtUtc, Id) INCLUDE (Title, Description, JoinUrl, MeetingId, Passcode, EndsAtUtc, CreatedAt);
GO

CREATE OR ALTER PROCEDURE Event.usp_LiveStream_Manage
    @ActionId    int,
    @ParishId    int           = NULL,
    @UserId      int           = NULL,
    @EventId     int           = NULL,
    @Id          int           = NULL,
    @Title       nvarchar(100) = NULL,
    @Description nvarchar(500) = NULL,
    @JoinUrl     nvarchar(500) = NULL,
    @MeetingId   nvarchar(50)  = NULL,
    @Passcode    nvarchar(50)  = NULL,
    @StartsAt    datetime2(0)  = NULL,
    @EndsAt      datetime2(0)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Count int, @TimeZoneId nvarchar(50), @Mode tinyint, @EventStart datetime2(0), @EventEnd datetime2(0),
            @StartUtc datetime2(0), @EndUtc datetime2(0);

    SET @Title = LTRIM(RTRIM(@Title));
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    SET @JoinUrl = LTRIM(RTRIM(@JoinUrl));
    SET @MeetingId = NULLIF(LTRIM(RTRIM(@MeetingId)), N'');
    SET @Passcode = NULLIF(LTRIM(RTRIM(@Passcode)), N'');

    -- The write guard: lock the event row, then the event of the parish (0) and the Completed lock (-6). The transaction it opens is committed or rolled back by
    -- the branch of the action.
    IF @ActionId IN (1, 2, 3)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1, @TimeZoneId = e.TimeZoneId, @Mode = e.ModeOfEvent, @EventStart = e.StartsAtUtc, @EventEnd = e.EndsAtUtc
        FROM dbo.Event AS e WITH (UPDLOCK)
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
    END
    ELSE IF @ActionId <> 6
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId IN (1, 2)  -- insert or update
    BEGIN
        BEGIN TRY
            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Event.LiveStream WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @Mode <> 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -27 AS Result;
                RETURN;
            END

            IF @ActionId = 1 AND (SELECT COUNT(1) FROM Event.LiveStream WHERE EventId = @EventId) >= 50
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result;
                RETURN;
            END

            -- Local to UTC in the event's time zone; an ambiguous or missing local time is resolved by AT TIME ZONE as SQL Server documents.
            SET @StartUtc = CAST(@StartsAt AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            SET @EndUtc = CAST(@EndsAt AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            IF @StartUtc IS NULL OR @EndUtc IS NULL OR @EndUtc <= @StartUtc OR @StartUtc < @EventStart OR @EndUtc > @EventEnd
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO Event.LiveStream (EventId, Title, Description, JoinUrl, MeetingId, Passcode, StartsAtUtc, EndsAtUtc, CreatedBy)
                VALUES (@EventId, @Title, @Description, @JoinUrl, @MeetingId, @Passcode, @StartUtc, @EndUtc, @UserId);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Event.LiveStream
                SET Title = @Title, Description = @Description, JoinUrl = @JoinUrl, MeetingId = @MeetingId, Passcode = @Passcode, StartsAtUtc = @StartUtc,
                    EndsAtUtc = @EndUtc, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND EventId = @EventId;
                SET @NewId = 1;
            END

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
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
            DELETE FROM Event.LiveStream WHERE Id = @Id AND EventId = @EventId;
            SET @Count = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @Count = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- by id (local times)
    BEGIN
        SELECT s.Id, s.Title, s.Description, s.JoinUrl, s.MeetingId, s.Passcode,
               CAST(s.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS StartsAt,
               CAST(s.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EndsAt, s.CreatedAt
        FROM Event.LiveStream AS s
        INNER JOIN dbo.Event AS e ON e.Id = s.EventId
        WHERE s.Id = @Id AND s.EventId = @EventId AND @Allowed = 1;
    END
    ELSE IF @ActionId = 5   -- list: the header, then every live stream of the event (bounded: at most 50)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(CASE WHEN e.ModeOfEvent = 1 THEN 1 ELSE 0 END AS bit) AS IsOnline, e.TimeZoneId,
               CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EventStart,
               CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EventEnd
        FROM dbo.Event AS e
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT TOP (50) s.Id, s.Title, s.Description, s.JoinUrl, s.MeetingId, s.Passcode,
               CAST(s.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS StartsAt,
               CAST(s.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EndsAt, s.CreatedAt
        FROM Event.LiveStream AS s
        INNER JOIN dbo.Event AS e ON e.Id = s.EventId
        WHERE s.EventId = @EventId AND @Allowed = 1
        ORDER BY s.StartsAtUtc, s.Id;
    END
    ELSE IF @ActionId = 6   -- the live streams of the event of a participant's Confirmed booking
    BEGIN
        SELECT @EventId = b.EventId
        FROM Event.Booking AS b
        INNER JOIN dbo.Event AS e ON e.Id = b.EventId AND e.IsDeleted = 0
        WHERE b.Id = @Id AND b.ParticipantId = @UserId AND b.Status = 2;

        SET @Allowed = CASE WHEN @EventId IS NULL THEN 0 ELSE 1 END;

        SELECT e.Name AS EventName, e.TimeZoneId
        FROM dbo.Event AS e
        WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT TOP (50) s.Id, s.Title, s.Description, s.JoinUrl, s.MeetingId, s.Passcode,
               CAST(s.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS StartsAt,
               CAST(s.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EndsAt, s.CreatedAt
        FROM Event.LiveStream AS s
        INNER JOIN dbo.Event AS e ON e.Id = s.EventId
        WHERE s.EventId = @EventId AND @Allowed = 1
        ORDER BY s.StartsAtUtc, s.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
