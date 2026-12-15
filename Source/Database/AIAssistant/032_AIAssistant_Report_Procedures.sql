-- AIAssistant script 032: the procedures of the two new Acutis reports (owner request 2026-12-15) and the index they need.
--   AIAssistant.usp_CustomerReport_Manage  the AI Customer Report: every AI customer account (a diocese or a parish) with its switch, its users, its usage and its tokens in a date range, also the ones with NO usage.
--   AIAssistant.usp_Feedback_Manage        the AI Feedback report: the summary of the thumbs, the list of the ratings and the list of the questions the thumbs touched (the learning view).
--   Index IX_MessageFeedback_CreatedAt     the ratings of a date range (the list, the summary and the customer report read them by CreatedAt).
-- Neither procedure returns chat text: the Feedback list holds the user's own typed reason (Comment, plain text, removed with the message by the retention job) and never the question or the answer of the chat; the
-- Questions list returns the screened, tenant-agnostic sample of the question statistic (which the retention job clears after ChatTextRetentionDays).
-- Depends on: 003, 005, 006, 009, 010, 031 (and dbo.Diocese, dbo.Parish, dbo.UserDetails). Safe to run more than once. Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish (see README.md).
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- the ratings of a date range, with what the list shows without a lookup (the user, the rating, the reason, the message): a thumb is a rare event, so the index is small
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MessageFeedback_CreatedAt' AND object_id = OBJECT_ID(N'AIAssistant.MessageFeedback'))
    CREATE INDEX IX_MessageFeedback_CreatedAt ON AIAssistant.MessageFeedback (CreatedAt DESC, Id DESC) INCLUDE (MessageId, UserId, Rating, Comment);
GO

-- ======================================================================================================================================================
-- usp_CustomerReport_Manage
-- ======================================================================================================================================================

-- AIAssistant.usp_CustomerReport_Manage: the AI Customer Report of the Acutis portal (menu id 30). Safe to run more than once. Depends on 003, 006, 010, 031.
-- Unlike usp_Usage_Manage ActionId 6 (which lists only the accounts that made calls) it lists EVERY AI customer account (AIAssistant.TenantAiAccount with its diocese or parish), also those with no usage in the range.
-- @ActionId, in ascending order with no gaps:
--   1 = the report (DefaultNumber.One): @DateFrom (inclusive) and @DateTo (EXCLUSIVE, the service passes the day after the last day) are required. Filters: @TenantType (1 diocese, 2 parish), @IsEnabled, @UsageFilter
--       (1 = with usage in the range, 2 = no usage in the range), @Search (a PREFIX of the customer name: the parish name, or the diocese name of a diocese account). @SortBy is CustomerName, IsEnabled, Requests,
--       WeightedTokens (the default, highest first) or LastUsedAt with @SortDescending; any other value is the default; ties by the account id. Three result sets, one round trip:
--       1) the page: AccountId, TenantType, CustomerName, DioceseName (the parish's diocese, or the diocese itself), IsEnabled, AllowAllUsers, AllowedUserCount (users with IsAllowed = 1), ActiveUserCount (distinct users
--          with requests in the range), Requests, WeightedTokens, InputTokens, OutputTokens, FaqAnswerCount, SavedTokens (all in the range; a request is a model call or an answer from the FAQ), ThumbsUp, ThumbsDown (the
--          ratings CREATED in the range on answers of that account's conversations), HasKey (the account has a usable key: an active own key or a linked active platform key, fn_AccountKey_Usable), TokenLimit,
--          LimitPeriod (1 Total, 2 Monthly), TokensUsed, TokensRemaining (the limit of the key that serves the account's default model: the same columns the keys list shows, fn_ApiCredential_LimitInfo; NULL
--          limit and remaining = no limit; no key = no limit and 0 used), LastUsedAt (the latest request, all time; NULL when never);
--       2) TotalCount (the accounts that match every filter);
--       3) one totals row over EVERY matching account, not only the page: CustomerCount, EnabledCount, DisabledCount, WithUsageCount, Requests, WeightedTokens, InputTokens, OutputTokens, FaqAnswerCount, SavedTokens.
-- Any other @ActionId ends in THROW. The usage of the range is read ONCE for all accounts from IX_AssistantRequest_CreatedAt (a covering index range scan); the thumbs once from IX_MessageFeedback_CreatedAt; the
-- columns that need a lookup per account (users, key, limit, last use) are read for the rows of the PAGE only. The last use of EVERY account is read (one scan of IX_AssistantRequest_Account_CreatedAt) only
-- when the report is sorted by LastUsedAt.
-- Indexes used: IX_AssistantRequest_CreatedAt, IX_AssistantRequest_Account_CreatedAt, IX_AssistantRequest_Account, IX_MessageFeedback_CreatedAt, PK_ConversationMessage, PK_Conversation, UX_TenantAiUserAccess_Account_User,
-- IX_ApiCredential_AccountId, PK_TenantAiAccountKey, UX_TokenBudget_Scope, the primary keys of dbo.Diocese and dbo.Parish.
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_CustomerReport_Manage
    @ActionId       int,
    @DateFrom       datetime2     = NULL,
    @DateTo         datetime2     = NULL,
    @TenantType     tinyint       = NULL,
    @IsEnabled      bit           = NULL,
    @UsageFilter    tinyint       = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 20,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- the report
    BEGIN
        IF @DateFrom IS NULL OR @DateTo IS NULL OR @DateFrom >= @DateTo
            THROW 50002, 'The report needs a date range: @DateFrom before @DateTo.', 1;

        DECLARE @Pattern nvarchar(220) = CASE WHEN @Search IS NULL OR LEN(@Search) = 0 THEN NULL
                                              ELSE REPLACE(REPLACE(REPLACE(REPLACE(@Search, N'\', N'\\'), N'%', N'\%'), N'_', N'\_'), N'[', N'\[') + N'%' END;
        DECLARE @Sort nvarchar(50) = CASE WHEN @SortBy IN (N'CustomerName', N'IsEnabled', N'Requests', N'WeightedTokens', N'LastUsedAt') THEN @SortBy ELSE N'WeightedTokens' END;
        DECLARE @Desc bit = CASE WHEN @SortBy IN (N'CustomerName', N'IsEnabled', N'Requests', N'WeightedTokens', N'LastUsedAt') THEN ISNULL(@SortDescending, 0) ELSE 1 END;

        -- 1. the usage of the range, once for every account that made a request (a range scan of the covering index IX_AssistantRequest_CreatedAt)
        DECLARE @Usage TABLE (AccountId int NOT NULL PRIMARY KEY, Requests bigint NOT NULL, WeightedTokens bigint NOT NULL, InputTokens bigint NOT NULL, OutputTokens bigint NOT NULL,
                              FaqAnswerCount bigint NOT NULL, SavedTokens bigint NOT NULL);
        INSERT INTO @Usage (AccountId, Requests, WeightedTokens, InputTokens, OutputTokens, FaqAnswerCount, SavedTokens)
        SELECT r.AccountId, COUNT_BIG(1), SUM(r.WeightedTokens), SUM(r.InputTokens), SUM(r.OutputTokens), SUM(CASE WHEN r.Source = 2 THEN CAST(1 AS bigint) ELSE CAST(0 AS bigint) END), SUM(r.SavedTokens)
        FROM AIAssistant.AssistantRequest AS r
        WHERE r.CreatedAt >= @DateFrom AND r.CreatedAt < @DateTo
        GROUP BY r.AccountId
        OPTION (RECOMPILE);

        -- 2. the ratings created in the range, per account of the conversation
        DECLARE @Thumbs TABLE (AccountId int NOT NULL PRIMARY KEY, ThumbsUp bigint NOT NULL, ThumbsDown bigint NOT NULL);
        INSERT INTO @Thumbs (AccountId, ThumbsUp, ThumbsDown)
        SELECT c.AccountId, SUM(CASE WHEN fb.Rating = 1 THEN CAST(1 AS bigint) ELSE CAST(0 AS bigint) END), SUM(CASE WHEN fb.Rating = 2 THEN CAST(1 AS bigint) ELSE CAST(0 AS bigint) END)
        FROM AIAssistant.MessageFeedback AS fb
        INNER JOIN AIAssistant.ConversationMessage AS m ON m.Id = fb.MessageId
        INNER JOIN AIAssistant.Conversation AS c ON c.Id = m.ConversationId
        WHERE fb.CreatedAt >= @DateFrom AND fb.CreatedAt < @DateTo
        GROUP BY c.AccountId
        OPTION (RECOMPILE);

        -- 3. the last use of every account, only when the report is sorted by it (otherwise it is read for the page rows)
        DECLARE @Last TABLE (AccountId int NOT NULL PRIMARY KEY, LastUsedAt datetime2 NOT NULL);
        IF @Sort = N'LastUsedAt'
            INSERT INTO @Last (AccountId, LastUsedAt)
            SELECT r.AccountId, MAX(r.CreatedAt) FROM AIAssistant.AssistantRequest AS r GROUP BY r.AccountId;

        -- 4. every account that matches the filters, with its usage (zero when it made no request)
        DECLARE @Rows TABLE (AccountId int NOT NULL PRIMARY KEY, CustomerName nvarchar(500) NULL, IsEnabled bit NOT NULL, Requests bigint NOT NULL, WeightedTokens bigint NOT NULL, InputTokens bigint NOT NULL,
                             OutputTokens bigint NOT NULL, FaqAnswerCount bigint NOT NULL, SavedTokens bigint NOT NULL, LastUsedAt datetime2 NULL);
        INSERT INTO @Rows (AccountId, CustomerName, IsEnabled, Requests, WeightedTokens, InputTokens, OutputTokens, FaqAnswerCount, SavedTokens, LastUsedAt)
        SELECT a.Id, ISNULL(p.Name, d.Name), a.IsEnabled, ISNULL(u.Requests, 0), ISNULL(u.WeightedTokens, 0), ISNULL(u.InputTokens, 0), ISNULL(u.OutputTokens, 0), ISNULL(u.FaqAnswerCount, 0), ISNULL(u.SavedTokens, 0), l.LastUsedAt
        FROM AIAssistant.TenantAiAccount AS a
        INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS p ON p.Id = a.ParishId
        LEFT JOIN @Usage AS u ON u.AccountId = a.Id
        LEFT JOIN @Last AS l ON l.AccountId = a.Id
        WHERE (@TenantType IS NULL OR a.TenantType = @TenantType)
          AND (@IsEnabled IS NULL OR a.IsEnabled = @IsEnabled)
          AND (@UsageFilter IS NULL OR (@UsageFilter = 1 AND u.AccountId IS NOT NULL) OR (@UsageFilter = 2 AND u.AccountId IS NULL))
          AND (@Pattern IS NULL OR ISNULL(p.Name, d.Name) LIKE @Pattern ESCAPE N'\')
        OPTION (RECOMPILE);

        -- 5. the page of ids in the requested order (the account id is the unique tie-breaker)
        DECLARE @PageIds TABLE (Ord int IDENTITY(1, 1) NOT NULL PRIMARY KEY, AccountId int NOT NULL);
        INSERT INTO @PageIds (AccountId)
        SELECT m.AccountId
        FROM @Rows AS m
        ORDER BY CASE WHEN @Sort = N'CustomerName' AND @Desc = 1 THEN m.CustomerName END DESC,
                 CASE WHEN @Sort = N'CustomerName' AND @Desc = 0 THEN m.CustomerName END ASC,
                 CASE WHEN @Sort = N'IsEnabled' AND @Desc = 1 THEN m.IsEnabled END DESC,
                 CASE WHEN @Sort = N'IsEnabled' AND @Desc = 0 THEN m.IsEnabled END ASC,
                 CASE WHEN @Sort = N'Requests' AND @Desc = 1 THEN m.Requests END DESC,
                 CASE WHEN @Sort = N'Requests' AND @Desc = 0 THEN m.Requests END ASC,
                 CASE WHEN @Sort = N'WeightedTokens' AND @Desc = 1 THEN m.WeightedTokens END DESC,
                 CASE WHEN @Sort = N'WeightedTokens' AND @Desc = 0 THEN m.WeightedTokens END ASC,
                 CASE WHEN @Sort = N'LastUsedAt' AND @Desc = 1 THEN m.LastUsedAt END DESC,
                 CASE WHEN @Sort = N'LastUsedAt' AND @Desc = 0 THEN m.LastUsedAt END ASC,
                 m.AccountId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        -- 6. the page rows, with the columns that need a lookup per account (a handful of index seeks each, for the rows of the page only)
        SELECT m.AccountId, a.TenantType, m.CustomerName, d.Name AS DioceseName, m.IsEnabled, a.AllowAllUsers,
               (SELECT COUNT(1) FROM AIAssistant.TenantAiUserAccess AS ua WHERE ua.AccountId = m.AccountId AND ua.IsAllowed = 1) AS AllowedUserCount,
               (SELECT COUNT(DISTINCT r.UserId) FROM AIAssistant.AssistantRequest AS r WHERE r.AccountId = m.AccountId AND r.CreatedAt >= @DateFrom AND r.CreatedAt < @DateTo) AS ActiveUserCount,
               m.Requests, m.WeightedTokens, m.InputTokens, m.OutputTokens, m.FaqAnswerCount, m.SavedTokens,
               ISNULL(t.ThumbsUp, 0) AS ThumbsUp, ISNULL(t.ThumbsDown, 0) AS ThumbsDown,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM AIAssistant.fn_AccountKey_Usable(m.AccountId)) THEN 1 ELSE 0 END AS bit) AS HasKey,
               li.TokenLimit, li.LimitPeriod, li.TokensUsed, li.TokensRemaining,
               (SELECT MAX(r.CreatedAt) FROM AIAssistant.AssistantRequest AS r WHERE r.AccountId = m.AccountId) AS LastUsedAt
        FROM @PageIds AS pg
        INNER JOIN @Rows AS m ON m.AccountId = pg.AccountId
        INNER JOIN AIAssistant.TenantAiAccount AS a ON a.Id = m.AccountId
        INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
        LEFT JOIN @Thumbs AS t ON t.AccountId = m.AccountId
        OUTER APPLY (SELECT MAX(CASE WHEN dm.IsDefault = 1 THEN dm.CredentialId END) AS DefaultKeyId FROM AIAssistant.fn_AccountModel_AllowedAll(m.AccountId) AS dm) AS dk
        OUTER APPLY AIAssistant.fn_ApiCredential_LimitInfo(dk.DefaultKeyId) AS li
        ORDER BY pg.Ord
        OPTION (FORCE ORDER, LOOP JOIN, RECOMPILE);

        -- 7. the total count, 8. the totals of every matching account
        SELECT COUNT(1) AS TotalCount FROM @Rows;

        SELECT COUNT(1) AS CustomerCount,
               ISNULL(SUM(CASE WHEN m.IsEnabled = 1 THEN 1 ELSE 0 END), 0) AS EnabledCount,
               ISNULL(SUM(CASE WHEN m.IsEnabled = 0 THEN 1 ELSE 0 END), 0) AS DisabledCount,
               ISNULL(SUM(CASE WHEN m.Requests > 0 THEN 1 ELSE 0 END), 0) AS WithUsageCount,
               ISNULL(SUM(m.Requests), 0) AS Requests, ISNULL(SUM(m.WeightedTokens), 0) AS WeightedTokens, ISNULL(SUM(m.InputTokens), 0) AS InputTokens, ISNULL(SUM(m.OutputTokens), 0) AS OutputTokens,
               ISNULL(SUM(m.FaqAnswerCount), 0) AS FaqAnswerCount, ISNULL(SUM(m.SavedTokens), 0) AS SavedTokens
        FROM @Rows AS m;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- ======================================================================================================================================================
-- usp_Feedback_Manage
-- ======================================================================================================================================================

-- AIAssistant.usp_Feedback_Manage: the AI Feedback report of the Acutis portal (menu id 31). Safe to run more than once. Depends on 003, 006, 009, 031, 032 (IX_MessageFeedback_CreatedAt).
-- A rating belongs to the DAY IT WAS FIRST GIVEN (MessageFeedback.CreatedAt; a changed rating keeps its first day and shows its current value). The portal of a rating is the portal of the account of the conversation
-- (a diocese account = the diocese portal, a parish account = the parish portal), so @TenantType and @PortalCode are two ways to say the same filter (both given and different = nothing matches).
-- @DateFrom (inclusive) and @DateTo (EXCLUSIVE, the service passes the day after the last day) are required by ActionIds 1 and 2.
-- @ActionId, in ascending order with no gaps:
--   1 = summary (DefaultNumber.One): @DateFrom, @DateTo, @TenantType, @PortalCode. Two result sets: one row (TotalRatings, ThumbsUp, ThumbsDown, HelpfulRatio = ThumbsUp / TotalRatings to 4 decimals or NULL
--       when there is no rating, WithCommentCount, LearnedFromFeedbackCount = the question statistics already promoted to a FAQ entry that hold at least one thumbs up, FlaggedFaqCount = the FAQ entries a thumbs down
--       moved to Needs Review and that are still in Needs Review; the last two are the CURRENT state, not limited by the date range, and follow the portal filter), then the portals that have ratings
--       (Portal, ThumbsUp, ThumbsDown).
--   2 = the ratings (Two): @Rating (1 up, 2 down), @TenantType, @PortalCode, @WithComment (1 only the ratings with a typed reason, 0 only those without), @Search (a PREFIX of the customer name). @SortBy is
--       CreatedAt (the default, newest first), CustomerName or Rating with @SortDescending; ties by the rating id. Two result sets: the page (Id, CreatedAt, Rating, Comment, Portal, RoutePath, TenantType,
--       CustomerName, UserName, AnswerSource (1 model, 2 FAQ), FaqEntryId), then TotalCount. NEVER the chat text: no question, no answer.
--   3 = the questions the thumbs touched (Three): @PortalCode (the portal of the question statistic), @Status (1 Learned = a FAQ entry was made from it, 2 Blocked = not learned and more thumbs down than up, 3 Waiting =
--       the others), @Search (a PREFIX of the sample question). @SortBy is LastAskedAt (the default, newest first), ThumbsDownCount, ThumbsUpCount or AskCount with @SortDescending; ties by the row id. Only rows with
--       at least one thumb. Two result sets: the page (Id, Portal, RoutePath, Language, SampleQuestion, SampleAnswer, AskCount, ThumbsUpCount, ThumbsDownCount, Status, PromotedFaqId, LastAskedAt; the samples
--       are the screened, tenant-agnostic texts of the question statistic and are NULL once the retention job cleared them), then TotalCount.
-- Any other @ActionId ends in THROW.
-- Indexes used: IX_MessageFeedback_CreatedAt, PK_ConversationMessage, PK_Conversation, PK_TenantAiAccount, IX_QuestionStat_ThumbsUp, IX_QuestionStat_Feedback, IX_FaqEntry_FeedbackFlagged and the primary keys of dbo.Diocese,
-- dbo.Parish and dbo.UserDetails.
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_Feedback_Manage
    @ActionId       int,
    @DateFrom       datetime2     = NULL,
    @DateTo         datetime2     = NULL,
    @Rating         tinyint       = NULL,
    @TenantType     tinyint       = NULL,
    @PortalCode     varchar(20)   = NULL,
    @WithComment    bit           = NULL,
    @Status         tinyint       = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 20,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- the portal of a rating is the portal of its account: 1 = diocese, 2 = parish; both filters given and different = no match
    DECLARE @PortalType tinyint = CASE @PortalCode WHEN 'diocese' THEN 1 WHEN 'parish' THEN 2 END;
    DECLARE @NoMatch bit = CASE WHEN @TenantType IS NOT NULL AND @PortalType IS NOT NULL AND @TenantType <> @PortalType THEN 1 ELSE 0 END;
    DECLARE @EffectiveType tinyint = ISNULL(@TenantType, @PortalType);

    IF @ActionId = 1        -- summary
    BEGIN
        IF @DateFrom IS NULL OR @DateTo IS NULL OR @DateFrom >= @DateTo
            THROW 50002, 'The summary needs a date range: @DateFrom before @DateTo.', 1;

        DECLARE @EffectivePortal varchar(20) = CASE @EffectiveType WHEN 1 THEN 'diocese' WHEN 2 THEN 'parish' END;
        DECLARE @Rated TABLE (TenantType tinyint NOT NULL, Rating tinyint NOT NULL, HasComment bit NOT NULL);
        INSERT INTO @Rated (TenantType, Rating, HasComment)
        SELECT a.TenantType, fb.Rating, CASE WHEN fb.Comment IS NOT NULL THEN 1 ELSE 0 END
        FROM AIAssistant.MessageFeedback AS fb
        INNER JOIN AIAssistant.ConversationMessage AS m ON m.Id = fb.MessageId
        INNER JOIN AIAssistant.Conversation AS c ON c.Id = m.ConversationId
        INNER JOIN AIAssistant.TenantAiAccount AS a ON a.Id = c.AccountId
        WHERE fb.CreatedAt >= @DateFrom AND fb.CreatedAt < @DateTo AND @NoMatch = 0 AND (@EffectiveType IS NULL OR a.TenantType = @EffectiveType)
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalRatings,
               ISNULL(SUM(CASE WHEN r.Rating = 1 THEN 1 ELSE 0 END), 0) AS ThumbsUp,
               ISNULL(SUM(CASE WHEN r.Rating = 2 THEN 1 ELSE 0 END), 0) AS ThumbsDown,
               CAST(CASE WHEN COUNT(1) = 0 THEN NULL ELSE ROUND(CAST(SUM(CASE WHEN r.Rating = 1 THEN 1 ELSE 0 END) AS decimal(18, 4)) / COUNT(1), 4) END AS decimal(9, 4)) AS HelpfulRatio,
               ISNULL(SUM(CASE WHEN r.HasComment = 1 THEN 1 ELSE 0 END), 0) AS WithCommentCount,
               CASE WHEN @NoMatch = 1 THEN 0 ELSE (SELECT COUNT(1) FROM AIAssistant.QuestionStat AS s WHERE s.ThumbsUpCount > 0 AND s.PromotedFaqId IS NOT NULL AND (@EffectivePortal IS NULL OR s.PortalCode = @EffectivePortal)) END AS LearnedFromFeedbackCount,
               CASE WHEN @NoMatch = 1 THEN 0 ELSE (SELECT COUNT(1) FROM AIAssistant.FaqEntry AS e WHERE e.FeedbackFlaggedAt IS NOT NULL AND e.Status = 3 AND (@EffectivePortal IS NULL OR e.PortalCode = @EffectivePortal)) END AS FlaggedFaqCount
        FROM @Rated AS r
        OPTION (RECOMPILE);

        SELECT CASE r.TenantType WHEN 1 THEN 'diocese' ELSE 'parish' END AS Portal,
               SUM(CASE WHEN r.Rating = 1 THEN 1 ELSE 0 END) AS ThumbsUp,
               SUM(CASE WHEN r.Rating = 2 THEN 1 ELSE 0 END) AS ThumbsDown
        FROM @Rated AS r
        GROUP BY r.TenantType
        ORDER BY r.TenantType;
    END
    ELSE IF @ActionId = 2   -- the ratings
    BEGIN
        IF @DateFrom IS NULL OR @DateTo IS NULL OR @DateFrom >= @DateTo
            THROW 50002, 'The list needs a date range: @DateFrom before @DateTo.', 1;

        DECLARE @Pattern nvarchar(220) = CASE WHEN @Search IS NULL OR LEN(@Search) = 0 THEN NULL
                                              ELSE REPLACE(REPLACE(REPLACE(REPLACE(@Search, N'\', N'\\'), N'%', N'\%'), N'_', N'\_'), N'[', N'\[') + N'%' END;
        DECLARE @Sort nvarchar(50) = CASE WHEN @SortBy IN (N'CreatedAt', N'CustomerName', N'Rating') THEN @SortBy ELSE N'CreatedAt' END;
        DECLARE @Desc bit = CASE WHEN @SortBy IN (N'CreatedAt', N'CustomerName', N'Rating') THEN ISNULL(@SortDescending, 0) ELSE 1 END;

        -- page the keys first (narrow rows to sort), then read the columns of the page rows only
        DECLARE @PageRows TABLE (Ord int IDENTITY(1, 1) NOT NULL PRIMARY KEY, RatingId bigint NOT NULL);
        INSERT INTO @PageRows (RatingId)
        SELECT fb.Id
        FROM AIAssistant.MessageFeedback AS fb
        INNER JOIN AIAssistant.ConversationMessage AS m ON m.Id = fb.MessageId
        INNER JOIN AIAssistant.Conversation AS c ON c.Id = m.ConversationId
        INNER JOIN AIAssistant.TenantAiAccount AS a ON a.Id = c.AccountId
        INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS p ON p.Id = a.ParishId
        CROSS APPLY (SELECT ISNULL(p.Name, d.Name) AS CustomerName) AS x
        WHERE fb.CreatedAt >= @DateFrom AND fb.CreatedAt < @DateTo AND @NoMatch = 0
          AND (@Rating IS NULL OR fb.Rating = @Rating)
          AND (@EffectiveType IS NULL OR a.TenantType = @EffectiveType)
          AND (@WithComment IS NULL OR (@WithComment = 1 AND fb.Comment IS NOT NULL) OR (@WithComment = 0 AND fb.Comment IS NULL))
          AND (@Pattern IS NULL OR x.CustomerName LIKE @Pattern ESCAPE N'\')
        ORDER BY CASE WHEN @Sort = N'CustomerName' AND @Desc = 1 THEN x.CustomerName END DESC,
                 CASE WHEN @Sort = N'CustomerName' AND @Desc = 0 THEN x.CustomerName END ASC,
                 CASE WHEN @Sort = N'Rating' AND @Desc = 1 THEN fb.Rating END DESC,
                 CASE WHEN @Sort = N'Rating' AND @Desc = 0 THEN fb.Rating END ASC,
                 CASE WHEN @Sort = N'CreatedAt' AND @Desc = 1 THEN fb.CreatedAt END DESC,
                 CASE WHEN @Sort = N'CreatedAt' AND @Desc = 0 THEN fb.CreatedAt END ASC,
                 fb.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT fb.Id, fb.CreatedAt, fb.Rating, fb.Comment, x.Portal, m.RoutePath, a.TenantType, x.CustomerName, x.UserName,
               CAST(CASE WHEN m.FaqEntryId IS NULL THEN 1 ELSE 2 END AS int) AS AnswerSource, m.FaqEntryId
        FROM @PageRows AS pg
        INNER JOIN AIAssistant.MessageFeedback AS fb ON fb.Id = pg.RatingId
        INNER JOIN AIAssistant.ConversationMessage AS m ON m.Id = fb.MessageId
        INNER JOIN AIAssistant.Conversation AS c ON c.Id = m.ConversationId
        INNER JOIN AIAssistant.TenantAiAccount AS a ON a.Id = c.AccountId
        INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS p ON p.Id = a.ParishId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = fb.UserId
        CROSS APPLY (SELECT ISNULL(p.Name, d.Name) AS CustomerName, CASE a.TenantType WHEN 1 THEN 'diocese' ELSE 'parish' END AS Portal,
                            NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N'') AS UserName) AS x
        ORDER BY pg.Ord
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM AIAssistant.MessageFeedback AS fb
        INNER JOIN AIAssistant.ConversationMessage AS m ON m.Id = fb.MessageId
        INNER JOIN AIAssistant.Conversation AS c ON c.Id = m.ConversationId
        INNER JOIN AIAssistant.TenantAiAccount AS a ON a.Id = c.AccountId
        INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS p ON p.Id = a.ParishId
        WHERE fb.CreatedAt >= @DateFrom AND fb.CreatedAt < @DateTo AND @NoMatch = 0
          AND (@Rating IS NULL OR fb.Rating = @Rating)
          AND (@EffectiveType IS NULL OR a.TenantType = @EffectiveType)
          AND (@WithComment IS NULL OR (@WithComment = 1 AND fb.Comment IS NOT NULL) OR (@WithComment = 0 AND fb.Comment IS NULL))
          AND (@Pattern IS NULL OR ISNULL(p.Name, d.Name) LIKE @Pattern ESCAPE N'\')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 3   -- the questions the thumbs touched
    BEGIN
        DECLARE @QSearch nvarchar(220) = CASE WHEN @Search IS NULL OR LEN(@Search) = 0 THEN NULL
                                              ELSE REPLACE(REPLACE(REPLACE(REPLACE(@Search, N'\', N'\\'), N'%', N'\%'), N'_', N'\_'), N'[', N'\[') + N'%' END;
        DECLARE @QSort nvarchar(50) = CASE WHEN @SortBy IN (N'LastAskedAt', N'ThumbsDownCount', N'ThumbsUpCount', N'AskCount') THEN @SortBy ELSE N'LastAskedAt' END;
        DECLARE @QDesc bit = CASE WHEN @SortBy IN (N'LastAskedAt', N'ThumbsDownCount', N'ThumbsUpCount', N'AskCount') THEN ISNULL(@SortDescending, 0) ELSE 1 END;

        -- page the keys first (the filtered index IX_QuestionStat_Feedback holds only the rows with a thumb), then read the sample columns of the page rows only
        ;WITH Page AS
        (
            SELECT s.Id, s.LastAskedAt, s.AskCount, s.ThumbsUpCount, s.ThumbsDownCount
            FROM AIAssistant.QuestionStat AS s
            WHERE s.HasFeedback = 1
              AND (@PortalCode IS NULL OR s.PortalCode = @PortalCode)
              AND (@Status IS NULL OR (@Status = 1 AND s.PromotedFaqId IS NOT NULL) OR (@Status = 2 AND s.PromotedFaqId IS NULL AND s.ThumbsDownCount > s.ThumbsUpCount)
                                   OR (@Status = 3 AND s.PromotedFaqId IS NULL AND s.ThumbsDownCount <= s.ThumbsUpCount))
              AND (@QSearch IS NULL OR s.SampleQuestion LIKE @QSearch ESCAPE N'\')
            ORDER BY CASE WHEN @QSort = N'LastAskedAt' AND @QDesc = 1 THEN s.LastAskedAt END DESC,
                     CASE WHEN @QSort = N'LastAskedAt' AND @QDesc = 0 THEN s.LastAskedAt END ASC,
                     CASE WHEN @QSort = N'ThumbsDownCount' AND @QDesc = 1 THEN s.ThumbsDownCount END DESC,
                     CASE WHEN @QSort = N'ThumbsDownCount' AND @QDesc = 0 THEN s.ThumbsDownCount END ASC,
                     CASE WHEN @QSort = N'ThumbsUpCount' AND @QDesc = 1 THEN s.ThumbsUpCount END DESC,
                     CASE WHEN @QSort = N'ThumbsUpCount' AND @QDesc = 0 THEN s.ThumbsUpCount END ASC,
                     CASE WHEN @QSort = N'AskCount' AND @QDesc = 1 THEN s.AskCount END DESC,
                     CASE WHEN @QSort = N'AskCount' AND @QDesc = 0 THEN s.AskCount END ASC,
                     s.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT s.Id, s.PortalCode AS Portal, s.RoutePath, s.Language, s.SampleQuestion, s.SampleAnswer, s.AskCount, s.ThumbsUpCount, s.ThumbsDownCount,
               CAST(CASE WHEN s.PromotedFaqId IS NOT NULL THEN 1 WHEN s.ThumbsDownCount > s.ThumbsUpCount THEN 2 ELSE 3 END AS int) AS Status, s.PromotedFaqId, s.LastAskedAt
        FROM Page AS pg
        INNER JOIN AIAssistant.QuestionStat AS s ON s.Id = pg.Id
        ORDER BY CASE WHEN @QSort = N'LastAskedAt' AND @QDesc = 1 THEN pg.LastAskedAt END DESC,
                 CASE WHEN @QSort = N'LastAskedAt' AND @QDesc = 0 THEN pg.LastAskedAt END ASC,
                 CASE WHEN @QSort = N'ThumbsDownCount' AND @QDesc = 1 THEN pg.ThumbsDownCount END DESC,
                 CASE WHEN @QSort = N'ThumbsDownCount' AND @QDesc = 0 THEN pg.ThumbsDownCount END ASC,
                 CASE WHEN @QSort = N'ThumbsUpCount' AND @QDesc = 1 THEN pg.ThumbsUpCount END DESC,
                 CASE WHEN @QSort = N'ThumbsUpCount' AND @QDesc = 0 THEN pg.ThumbsUpCount END ASC,
                 CASE WHEN @QSort = N'AskCount' AND @QDesc = 1 THEN pg.AskCount END DESC,
                 CASE WHEN @QSort = N'AskCount' AND @QDesc = 0 THEN pg.AskCount END ASC,
                 pg.Id DESC
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM AIAssistant.QuestionStat AS s
        WHERE s.HasFeedback = 1
          AND (@PortalCode IS NULL OR s.PortalCode = @PortalCode)
          AND (@Status IS NULL OR (@Status = 1 AND s.PromotedFaqId IS NOT NULL) OR (@Status = 2 AND s.PromotedFaqId IS NULL AND s.ThumbsDownCount > s.ThumbsUpCount)
                               OR (@Status = 3 AND s.PromotedFaqId IS NULL AND s.ThumbsDownCount <= s.ThumbsUpCount))
          AND (@QSearch IS NULL OR s.SampleQuestion LIKE @QSearch ESCAPE N'\')
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
