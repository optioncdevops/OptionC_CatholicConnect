-- AIAssistant script 014: the token budget engine (called by the access check and by the usage record; no controller calls it).
-- usp_TokenBudget_Manage.
-- Depends on: 005.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ======================================================================================================================================================
-- usp_TokenBudget_Manage
-- ======================================================================================================================================================

-- AIAssistant.usp_TokenBudget_Manage: token budgets and the ledger (decisions 18 and 19). Safe to run more than once. Depends on 005 and 006.
-- A balance is changed only together with its ledger row, in one transaction, by one conditional UPDATE, so two chats can never both spend the same tokens.
-- @ActionId, in ascending order with no gaps: 1 = save a budget of a scope (DefaultNumber.One: insert or update by ScopeType + ScopeId; a new Monthly budget gets its
--   first allowance at once and NextResetOn = the first day of next month, UTC), 2 = add a ledger entry (Two): a grant (@EntryType 1, @Tokens > 0, counts toward the
--   period total), an adjustment (3, signed) or a refund (6, > 0); returns the new balance, 3 = RESERVED (Three; the ledger is append only: the action ends in THROW),
--   4 = get a budget by scope (Four), 5 = get the ledger of a budget (Five): one page, newest first, then the total count,
--   6 = record the usage of one model call (Six): debits every budget that applies (the key's budget; the parish and diocese budgets whose CountsKeySource matches the
--   key source) with one usage ledger row each; the balance may go below zero (the running call finishes), 7 = refresh the budgets that are due (Seven): a Monthly
--   budget past NextResetOn expires its remaining balance and receives the new allowance (a deficit is carried, there is no rollover of credit); a Prepaid budget past
--   ExpiresOn expires its remaining balance.
-- EntryType: 1 Grant, 2 Usage, 3 Adjustment, 4 Expire, 5 Reset, 6 Refund. ScopeType: 1 key, 2 parish, 3 diocese. CountsKeySource: 1 platform keys, 2 client keys, 3 all.
-- Indexes used: UX_TokenBudget_Scope, IX_TokenLedger_BudgetId. The ledger page reads one budget's rows through IX_TokenLedger_BudgetId (covering).

-- AIAssistant service, step 54: NO TOKEN BUDGET PRODUCT, A KEY WITH NO LIMIT NEVER BLOCKS, THE PORTAL DECIDES THE ACCOUNT (owner decisions 2026-12-09). Safe to run more than once. Depends on 005, 010, 011, 026, 044, 047, 048, 049, 053.
-- Scripts 010, 026 and 049 created these procedures; this script re-creates them (CREATE OR ALTER) so no applied script is edited. Every column of both result sets of the access check, the user and language checks, the
-- model and key resolution and the one-round-trip shape are unchanged. What changes:
--   1. ReasonCode 7 (NoBudget) is RETIRED and never returned again (the number is never reused): a key, own or platform, with no ACTIVE token limit has NO limit and never blocks. The old refusal "a platform key with no budget" is gone.
--   2. Only ScopeType 1 budgets (the token limit of the KEY that serves the resolved model, script 053) count in the access check (@Budget, ReasonCode 6 LimitReached = a limit with HardStop whose balance is under
--      MinReserveTokens; IsWarning = the used percent reached WarnAtPercent) and in usp_TokenBudget_Manage ActionId 6 (the usage debit). Budgets of ScopeType 2 (parish) and 3 (diocese) that exist from earlier work are IGNORED:
--      nobody creates them any more, the Acutis screen no longer shows them, and they no longer block or debit. The rows stay (history). ActionIds 1, 2, 4, 5 and 7 of usp_TokenBudget_Manage are unchanged (7 still refreshes every due budget).
--   3. PORTAL AND ACCOUNT (usp_Access_Resolve only; the arguments come from the verified token, never from the request): ISNULL(@ParishId, 0) > 0 = the PARISH portal: the account is the TenantType 2 account of that parish ONLY,
--      with NO fallback to the diocese account; otherwise the DIOCESE portal: the account is the TenantType 1 account of @DioceseId with no parish ONLY. TenantAiAccount.ApplyToChildParishes is never read (the owner does not want
--      the option; existing rows are ignored). A user with no account of his own portal gets ReasonCode 1.
-- usp_Access_Resolve (@DioceseId, @ParishId, @UserId, @RequestedModelId) ReasonCode: 0 Ok, 1 NoAccount, 2 Disabled, 3 UserNotAllowed, 4 NoKey, 5 KeyInvalid, 6 LimitReached, 7 RETIRED (never returned), 8 NoModel. usp_Access_ResolveAccount(@AccountId)
-- is the same chain for one account with no user check (a staff test message; reason 3 never happens).
-- usp_TokenBudget_Manage @ActionId, in ascending order with no gaps (unchanged except 6): 1 save a budget (One), 2 ledger entry (Two), 3 RESERVED (Three), 4 get by scope (Four), 5 ledger page (Five), 6 record usage (Six: CHANGED, the key's
-- budget only), 7 refresh due budgets (Seven).
-- Indexes used: UX_TokenBudget_Scope, IX_ApiCredential_AccountId, PK_TenantAiAccountKey, PK_ApiCredential, PK_Provider, IX_Model_ProviderId, PK_ApiCredentialModel, PK_TenantAiAccountModel, UX_TenantAiAccount_Parish, UX_TenantAiAccount_Diocese.
GO
CREATE OR ALTER PROCEDURE AIAssistant.usp_TokenBudget_Manage
    @ActionId         int,
    @BudgetId         int           = NULL,
    @ScopeType        tinyint       = NULL,
    @ScopeId          int           = NULL,
    @CountsKeySource  tinyint       = NULL,
    @PeriodType       tinyint       = NULL,
    @MonthlyAllowance bigint        = NULL,
    @WarnAtPercent    tinyint       = NULL,
    @HardStop         bit           = NULL,
    @IsActive         bit           = NULL,
    @ExpiresOn        datetime2     = NULL,
    @EntryType        tinyint       = NULL,
    @Tokens           bigint        = NULL,
    @Reference        nvarchar(200) = NULL,
    @Reason           nvarchar(500) = NULL,
    @DioceseId        int           = NULL,
    @ParishId         int           = NULL,
    @CredentialId     int           = NULL,
    @KeySource        tinyint       = NULL,
    @WeightedTokens   bigint        = NULL,
    @RequestId        bigint        = NULL,
    @CreatedBy        int           = NULL,
    @UpdatedBy        int           = NULL,
    @PageNumber       int           = 1,
    @PageSize         int           = 10,
    @SortBy           nvarchar(50)  = NULL,
    @SortDescending   bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2 = SYSUTCDATETIME();
    DECLARE @NextMonth datetime2 = DATEADD(MONTH, 1, DATEFROMPARTS(YEAR(@Now), MONTH(@Now), 1));

    IF @ActionId = 1        -- save a budget
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            -- the scope must exist
            IF NOT ((@ScopeType = 1 AND EXISTS (SELECT 1 FROM AIAssistant.ApiCredential WHERE Id = @ScopeId))
                 OR (@ScopeType = 2 AND EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ScopeId))
                 OR (@ScopeType = 3 AND EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @ScopeId)))
            BEGIN
                COMMIT TRANSACTION;
                SELECT CAST(NULL AS int) AS Id;
                RETURN;
            END;

            DECLARE @Id int = (SELECT Id FROM AIAssistant.TokenBudget WHERE ScopeType = @ScopeType AND ScopeId = @ScopeId);
            DECLARE @Before nvarchar(max), @After nvarchar(max), @Action nvarchar(20);

            IF @Id IS NULL
            BEGIN
                INSERT INTO AIAssistant.TokenBudget (ScopeType, ScopeId, CountsKeySource, PeriodType, MonthlyAllowance, WarnAtPercent, HardStop, IsActive, ExpiresOn, NextResetOn, CreatedBy)
                VALUES (@ScopeType, @ScopeId, ISNULL(@CountsKeySource, 1), ISNULL(@PeriodType, 1), CASE WHEN @PeriodType = 2 THEN @MonthlyAllowance END, ISNULL(@WarnAtPercent, 80),
                        ISNULL(@HardStop, 1), ISNULL(@IsActive, 1), @ExpiresOn, CASE WHEN @PeriodType = 2 THEN @NextMonth END, @CreatedBy);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
                SET @Action = N'Insert';

                IF @PeriodType = 2
                BEGIN
                    UPDATE AIAssistant.TokenBudget SET BalanceTokens = @MonthlyAllowance, PeriodGrantedTokens = @MonthlyAllowance WHERE Id = @Id;
                    INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, Reason, CreatedBy)
                    VALUES (@Id, 5, @MonthlyAllowance, @MonthlyAllowance, N'First monthly allowance.', @CreatedBy);
                END;
            END
            ELSE
            BEGIN
                SELECT @Before = (SELECT b.* FROM AIAssistant.TokenBudget AS b WHERE b.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                UPDATE AIAssistant.TokenBudget
                SET CountsKeySource  = ISNULL(@CountsKeySource, CountsKeySource),
                    PeriodType       = ISNULL(@PeriodType, PeriodType),
                    MonthlyAllowance = CASE WHEN ISNULL(@PeriodType, PeriodType) = 2 THEN ISNULL(@MonthlyAllowance, MonthlyAllowance) END,
                    NextResetOn      = CASE WHEN ISNULL(@PeriodType, PeriodType) = 2 THEN ISNULL(NextResetOn, @NextMonth) END,
                    WarnAtPercent    = ISNULL(@WarnAtPercent, WarnAtPercent),
                    HardStop         = ISNULL(@HardStop, HardStop),
                    IsActive         = ISNULL(@IsActive, IsActive),
                    ExpiresOn        = @ExpiresOn,
                    UpdatedBy        = @UpdatedBy,
                    UpdatedAt        = @Now
                WHERE Id = @Id;
                SET @Action = N'Update';
            END;

            SELECT @After = (SELECT b.* FROM AIAssistant.TokenBudget AS b WHERE b.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'TokenBudget', CAST(@Id AS nvarchar(50)), @Action, @Before, @After, ISNULL(@UpdatedBy, @CreatedBy));
            UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = @Now WHERE Id = 1;

            COMMIT TRANSACTION;
            SELECT @Id AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- add a ledger entry (grant, adjustment, refund)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @NewBalance bigint, @LedgerId bigint;

            UPDATE AIAssistant.TokenBudget
            SET @NewBalance = BalanceTokens = BalanceTokens + @Tokens,
                PeriodGrantedTokens = PeriodGrantedTokens + CASE WHEN @EntryType = 1 AND @Tokens > 0 THEN @Tokens ELSE 0 END,
                UpdatedBy = @CreatedBy, UpdatedAt = @Now
            WHERE Id = @BudgetId;

            IF @@ROWCOUNT = 1
            BEGIN
                INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, Reference, Reason, CreatedBy)
                VALUES (@BudgetId, @EntryType, @Tokens, @NewBalance, @Reference, @Reason, @CreatedBy);
                SET @LedgerId = CAST(SCOPE_IDENTITY() AS bigint);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'TokenLedger', CAST(@LedgerId AS nvarchar(50)), N'Insert', NULL,
                        (SELECT @BudgetId AS BudgetId, @EntryType AS EntryType, @Tokens AS Tokens, @NewBalance AS BalanceAfter, @Reference AS Reference FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), @CreatedBy);
                UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = @Now WHERE Id = 1;
            END;
            COMMIT TRANSACTION;
            SELECT @LedgerId AS LedgerId, @NewBalance AS BalanceTokens;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- reserved: the ledger is append only
        THROW 50003, 'The ledger is append only; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- get a budget by scope
        SELECT b.Id, b.ScopeType, b.ScopeId, b.CountsKeySource, b.PeriodType, b.MonthlyAllowance, b.WarnAtPercent, b.HardStop, b.IsActive, b.BalanceTokens,
               b.PeriodGrantedTokens, b.ExpiresOn, b.NextResetOn,
               CASE WHEN b.PeriodGrantedTokens > 0 THEN CAST((b.PeriodGrantedTokens - b.BalanceTokens) * 100.0 / b.PeriodGrantedTokens AS decimal(9, 2)) END AS UsedPercent
        FROM AIAssistant.TokenBudget AS b
        WHERE b.ScopeType = @ScopeType AND b.ScopeId = @ScopeId;
    ELSE IF @ActionId = 5   -- ledger of one budget: one page, then the total count
    BEGIN
        SELECT l.Id, l.EntryType, l.Tokens, l.BalanceAfter, l.Reference, l.Reason, l.RequestId, l.CreatedBy, l.CreatedAt
        FROM AIAssistant.TokenLedger AS l
        WHERE l.BudgetId = @BudgetId
        ORDER BY CASE WHEN @SortBy = N'Tokens' AND @SortDescending = 1 THEN l.Tokens END DESC,
                 CASE WHEN @SortBy = N'Tokens' AND @SortDescending = 0 THEN l.Tokens END ASC,
                 CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 0 THEN l.CreatedAt END ASC,
                 CASE WHEN ISNULL(@SortBy, N'CreatedAt') = N'CreatedAt' AND @SortDescending = 1 THEN l.CreatedAt END DESC,
                 l.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM AIAssistant.TokenLedger WHERE BudgetId = @BudgetId;
    END
    ELSE IF @ActionId = 6   -- record the usage of one model call
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Debited TABLE (BudgetId int NOT NULL, BalanceTokens bigint NOT NULL);

            UPDATE b SET BalanceTokens = b.BalanceTokens - @WeightedTokens, UpdatedAt = @Now
            OUTPUT inserted.Id, inserted.BalanceTokens INTO @Debited (BudgetId, BalanceTokens)
            FROM AIAssistant.TokenBudget AS b
            WHERE b.IsActive = 1 AND b.ScopeType = 1 AND b.ScopeId = @CredentialId;   -- ONLY the token limit of the key that served the call is debited (script 054); parish and diocese budgets are ignored

            INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, RequestId)
            SELECT BudgetId, 2, -@WeightedTokens, BalanceTokens, @RequestId FROM @Debited;
            COMMIT TRANSACTION;

            SELECT d.BudgetId, b.ScopeType, d.BalanceTokens, b.PeriodGrantedTokens, b.WarnAtPercent
            FROM @Debited AS d INNER JOIN AIAssistant.TokenBudget AS b ON b.Id = d.BudgetId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- refresh the budgets that are due
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Monthly TABLE (BudgetId int NOT NULL, OldBalance bigint NOT NULL, NewBalance bigint NOT NULL, Allowance bigint NOT NULL);
            DECLARE @Expired TABLE (BudgetId int NOT NULL, OldBalance bigint NOT NULL);

            UPDATE b SET BalanceTokens = CASE WHEN b.BalanceTokens < 0 THEN b.BalanceTokens ELSE 0 END + b.MonthlyAllowance,
                         PeriodGrantedTokens = b.MonthlyAllowance, NextResetOn = @NextMonth, UpdatedAt = @Now
            OUTPUT inserted.Id, deleted.BalanceTokens, inserted.BalanceTokens, inserted.MonthlyAllowance INTO @Monthly (BudgetId, OldBalance, NewBalance, Allowance)
            FROM AIAssistant.TokenBudget AS b
            WHERE b.IsActive = 1 AND b.PeriodType = 2 AND b.NextResetOn <= @Now;

            INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, Reason)
            SELECT BudgetId, 4, -OldBalance, 0, N'Monthly allowance expired.' FROM @Monthly WHERE OldBalance > 0;
            INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, Reason)
            SELECT BudgetId, 5, Allowance, NewBalance, N'Monthly allowance.' FROM @Monthly;

            UPDATE b SET BalanceTokens = 0, UpdatedAt = @Now
            OUTPUT inserted.Id, deleted.BalanceTokens INTO @Expired (BudgetId, OldBalance)
            FROM AIAssistant.TokenBudget AS b
            WHERE b.IsActive = 1 AND b.PeriodType = 1 AND b.ExpiresOn <= @Now AND b.BalanceTokens > 0;
            INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, Reason)
            SELECT BudgetId, 4, -OldBalance, 0, N'Prepaid tokens expired.' FROM @Expired;

            COMMIT TRANSACTION;
            SELECT (SELECT COUNT(1) FROM @Monthly) + (SELECT COUNT(1) FROM @Expired) AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
