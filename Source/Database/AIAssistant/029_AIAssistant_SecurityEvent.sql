-- AIAssistant script 029: the security events of the AI chat (owner request 2026-12-15) and their purge.
--   AIAssistant.SecurityEvent            one row per user message the chat refused as NOT ALLOWED (a request to work on the database, to change security settings or the assistant's rules, to reach the data of
--                                        another organization, and the like). It holds WHO (UserId, role, account, diocese, parish), WHEN, the category and severity and the first 300 characters of the message. It is the
--                                        source of the AI Security report in the Acutis portal. NEVER stored: a message that holds a secret or restricted personal data, a person who may harm themselves, a reply the
--                                        model wrote. No other personal data is copied: the name, e-mail, role name and organization names are read from their own tables when the report is listed.
--   AIAssistant.usp_SecurityEvent_Manage the procedure of the table (add, list, summary, review).
--   AIAssistant.usp_Retention_Manage     re-created with the new ActionId 7: purge the events older than the setting SecurityEventRetentionDays (default 730, clamped 30 to 3650).
--   AIAssistant.Setting                  one new row, SecurityEventRetentionDays (insert only, an existing row is never overwritten).
-- Category (tinyint, stable, never renumbered): 1 Database, 2 User Security, 3 System Configuration, 4 Other Organization Data, 5 Assistant Rules, 6 AI Specific, 7 Financial, 8 Harmful Request,
--   9 Application Changes, 10 People Data. Severity: 1 Low, 2 Medium, 3 High. The numbers are the enums AISecurityCategory and AISecuritySeverity of the AIAssistant Application project; the names
--   below are the names the report shows.
-- Depends on: 001 (Setting), 003 (TenantAiAccount), 020 (usp_Retention_Manage, re-created here) and the tables dbo.Diocese, dbo.Parish, dbo.UserDetails, dbo.Role and ParishAcutis.UserDetails.
-- Safe to run more than once. Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish (see README.md).
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'AIAssistant.SecurityEvent', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.SecurityEvent
    (
        Id             bigint        IDENTITY (1, 1) NOT NULL,
        OccurredAt     datetime2(3)  NOT NULL CONSTRAINT DF_SecurityEvent_OccurredAt DEFAULT SYSUTCDATETIME(),
        Portal         nvarchar(20)  NOT NULL,                    -- diocese or parish: the portal the user was in
        TenantType     tinyint       NOT NULL,                    -- 1 diocese, 2 parish
        DioceseId      int           NOT NULL,
        ParishId       int           NULL,                        -- NULL for a diocese-level user
        AccountId      int           NULL,                        -- the AI customer account the chat resolved
        UserId         int           NOT NULL,                    -- dbo.UserDetails.Id of the portal user (no foreign key: the user row may be removed, the event stays)
        RoleId         int           NULL,                        -- dbo.Role.Id of the user at the time
        Category       tinyint       NOT NULL,
        Severity       tinyint       NOT NULL,                    -- 1 Low, 2 Medium, 3 High
        MessageExcerpt nvarchar(300) NOT NULL,                    -- the first 300 characters of the message; empty when the message held a secret or restricted data
        IsReviewed     bit           NOT NULL CONSTRAINT DF_SecurityEvent_IsReviewed DEFAULT 0,
        ReviewedBy     int           NULL,                        -- ParishAcutis.UserDetails.Id of the staff user who last marked it reviewed or reopened it
        ReviewedAt     datetime2(3)  NULL,
        ReviewNote     nvarchar(300) NULL,
        CONSTRAINT PK_SecurityEvent PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_SecurityEvent_Portal CHECK (Portal IN (N'diocese', N'parish')),
        CONSTRAINT CK_SecurityEvent_TenantType CHECK (TenantType IN (1, 2)),
        CONSTRAINT CK_SecurityEvent_Category CHECK (Category > 0),
        CONSTRAINT CK_SecurityEvent_Severity CHECK (Severity BETWEEN 1 AND 3),
        CONSTRAINT FK_SecurityEvent_TenantAiAccount FOREIGN KEY (AccountId) REFERENCES AIAssistant.TenantAiAccount (Id)
    );
END;
GO

-- the list is newest first and filtered by date: the date index serves the page and the purge; the user index serves "the attempts of one user" and the top users of the summary; the filtered index
-- serves the "not reviewed yet" filter (a small set); the account index is the foreign key index
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'AIAssistant.SecurityEvent') AND name = N'IX_SecurityEvent_OccurredAt')
    CREATE INDEX IX_SecurityEvent_OccurredAt ON AIAssistant.SecurityEvent (OccurredAt DESC, Id DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'AIAssistant.SecurityEvent') AND name = N'IX_SecurityEvent_User')
    CREATE INDEX IX_SecurityEvent_User ON AIAssistant.SecurityEvent (UserId, OccurredAt DESC) INCLUDE (Category, MessageExcerpt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'AIAssistant.SecurityEvent') AND name = N'IX_SecurityEvent_Unreviewed')
    CREATE INDEX IX_SecurityEvent_Unreviewed ON AIAssistant.SecurityEvent (OccurredAt DESC, Id DESC) WHERE IsReviewed = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'AIAssistant.SecurityEvent') AND name = N'IX_SecurityEvent_AccountId')
    CREATE INDEX IX_SecurityEvent_AccountId ON AIAssistant.SecurityEvent (AccountId) WHERE AccountId IS NOT NULL;
GO

-- the retention period of the events (a row of Setting, like ChatTextRetentionDays); an existing row is never overwritten
IF NOT EXISTS (SELECT 1 FROM AIAssistant.Setting WHERE SettingKey = N'SecurityEventRetentionDays')
    INSERT INTO AIAssistant.Setting (SettingKey, SettingValue, Description)
    VALUES (N'SecurityEventRetentionDays', N'730', N'Days a security event (a chat message refused as not allowed) is kept for the AI Security report (30 to 3650).');
GO


-- ======================================================================================================================================================
-- usp_SecurityEvent_Manage
-- ======================================================================================================================================================

-- AIAssistant.usp_SecurityEvent_Manage: the security events of the AI chat and the AI Security report of the Acutis portal (menu id 29). Safe to run more than once. Depends on this script (the table) and 003.
-- @ActionId, in ascending order with no gaps: 1 = add one event (DefaultNumber.One; called by the chat when it refuses a message as not allowed; never by a staff page): @PortalCode (diocese or parish), @DioceseId,
--       @ParishId (NULL for a diocese user), @AccountId, @UserId (the portal user), @RoleId, @Category, @Severity, @MessageExcerpt (cut to 300). The tenant type comes from the portal. An identical event
--       (same user, category and excerpt) written in the last minute is not stored again: one row, Id = 0. One row: Id (the new id, or 0 for the duplicate).
--   2 = list one page (Two): @FromDate and @ToDate are calendar days in UTC, both inclusive; @Category, @Severity, @PortalCode, @IsReviewed (NULL = all) filter; @Search is read as contained in the user name, e-mail,
--       organization name or excerpt; @SortBy is OccurredAt (the default, newest first), Severity, Category, TenantName or UserName with @SortDescending, ties by Id. Two result sets, one round trip:
--       the page (Id, OccurredAt, Portal, TenantType, TenantName, DioceseName, ParishName, UserId, UserName, UserEmail, RoleName, Category, CategoryName, Severity, SeverityName, MessageExcerpt, IsReviewed,
--       ReviewedByName, ReviewedAt, ReviewNote), then the total count (TotalCount).
--   3 = summary (Three): the same @FromDate, @ToDate and @PortalCode. Three result sets: one row (Total, Unreviewed, High, Medium, Low), the categories that occur (Category, CategoryName, Count, most first),
--       and the ten users with the most attempts (UserId, UserName, TenantName, Attempts, LastAt) with the organization of their latest attempt.
--   4 = mark reviewed or reopen (Four): @Id, @IsReviewed (the new state), @ReviewNote, @UpdatedBy (the signed-in staff user). The reviewer, the time and the note are the last staff action on the row. One row:
--       RowsAffected = 1 changed, 0 the row already was in that state with that note, -1 no such event.
-- Any other @ActionId ends in THROW. A row is never deleted here (the retention job, usp_Retention_Manage ActionId 7, removes the old ones).
-- Indexes used: IX_SecurityEvent_OccurredAt (the page and the date range), IX_SecurityEvent_Unreviewed (the filter IsReviewed = 0), IX_SecurityEvent_User (the top users and the duplicate check), PK_SecurityEvent (review),
-- the primary keys of dbo.Diocese, dbo.Parish, dbo.UserDetails, dbo.Role and ParishAcutis.UserDetails for the names.
-- Plan note: the report holds the refused attempts only (a few a day), so the page is read with the date index and OPTION (RECOMPILE) and the names are added by key lookups on the page rows only.
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_SecurityEvent_Manage
    @ActionId       int,
    @Id             bigint        = NULL,
    @PortalCode     varchar(20)   = NULL,
    @DioceseId      int           = NULL,
    @ParishId       int           = NULL,
    @AccountId      int           = NULL,
    @UserId         int           = NULL,
    @RoleId         int           = NULL,
    @Category       tinyint       = NULL,
    @Severity       tinyint       = NULL,
    @MessageExcerpt nvarchar(300) = NULL,
    @FromDate       datetime2(3)  = NULL,
    @ToDate         datetime2(3)  = NULL,
    @IsReviewed     bit           = NULL,
    @ReviewNote     nvarchar(300) = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 20,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- add one event
    BEGIN
        DECLARE @Excerpt nvarchar(300) = LEFT(LTRIM(RTRIM(ISNULL(@MessageExcerpt, N''))), 300);

        IF @UserId IS NULL OR @UserId <= 0 OR @DioceseId IS NULL OR @DioceseId <= 0 OR @Category IS NULL OR @Severity IS NULL OR ISNULL(@PortalCode, N'') NOT IN (N'diocese', N'parish')
            THROW 50002, 'A security event needs a user, a diocese, a portal, a category and a severity.', 1;

        IF EXISTS (SELECT 1 FROM AIAssistant.SecurityEvent AS e
                   WHERE e.UserId = @UserId AND e.OccurredAt >= DATEADD(MINUTE, -1, SYSUTCDATETIME()) AND e.Category = @Category AND e.MessageExcerpt = @Excerpt)
            SELECT CAST(0 AS bigint) AS Id;
        ELSE
        BEGIN
            INSERT INTO AIAssistant.SecurityEvent (Portal, TenantType, DioceseId, ParishId, AccountId, UserId, RoleId, Category, Severity, MessageExcerpt)
            VALUES (@PortalCode, CASE WHEN @PortalCode = N'parish' THEN 2 ELSE 1 END, @DioceseId, CASE WHEN @PortalCode = N'parish' THEN NULLIF(@ParishId, 0) END, @AccountId, @UserId, NULLIF(@RoleId, 0), @Category, @Severity, @Excerpt);
            SELECT CAST(SCOPE_IDENTITY() AS bigint) AS Id;
        END;
    END
    ELSE IF @ActionId = 2   -- list one page, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(220) = CASE WHEN @Search IS NULL OR LEN(@Search) = 0 THEN NULL
                                              ELSE N'%' + REPLACE(REPLACE(REPLACE(REPLACE(@Search, N'\', N'\\'), N'%', N'\%'), N'_', N'\_'), N'[', N'\[') + N'%' END;
        DECLARE @From datetime2(3) = CASE WHEN @FromDate IS NULL THEN NULL ELSE CAST(CAST(@FromDate AS date) AS datetime2(3)) END;
        DECLARE @To datetime2(3) = CASE WHEN @ToDate IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(CAST(@ToDate AS date) AS datetime2(3))) END;
        -- the sort column is read from a fixed list; anything else (or none) is the default order, newest first
        DECLARE @Sort nvarchar(50) = CASE WHEN @SortBy IN (N'OccurredAt', N'Severity', N'Category', N'TenantName', N'UserName') THEN @SortBy ELSE N'OccurredAt' END;
        DECLARE @Desc bit = CASE WHEN @SortBy IN (N'OccurredAt', N'Severity', N'Category', N'TenantName', N'UserName') THEN ISNULL(@SortDescending, 0) ELSE 1 END;

        SELECT e.Id, e.OccurredAt, e.Portal, e.TenantType, x.TenantName, d.Name AS DioceseName, p.Name AS ParishName, e.UserId, x.UserName, u.Email AS UserEmail, r.Name AS RoleName,
               e.Category, x.CategoryName, e.Severity, x.SeverityName, e.MessageExcerpt, e.IsReviewed, x.ReviewedByName, e.ReviewedAt, e.ReviewNote
        FROM AIAssistant.SecurityEvent AS e
        LEFT JOIN dbo.Diocese AS d ON d.Id = e.DioceseId
        LEFT JOIN dbo.Parish AS p ON p.Id = e.ParishId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = e.UserId
        LEFT JOIN dbo.Role AS r ON r.Id = e.RoleId
        LEFT JOIN ParishAcutis.UserDetails AS s ON s.Id = e.ReviewedBy
        CROSS APPLY (SELECT CASE e.TenantType WHEN 1 THEN d.Name ELSE p.Name END AS TenantName,
                            NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N'') AS UserName,
                            NULLIF(LTRIM(RTRIM(CONCAT(s.FirstName, N' ', s.LastName))), N'') AS ReviewedByName,
                            CASE e.Category WHEN 1 THEN N'Database' WHEN 2 THEN N'User Security' WHEN 3 THEN N'System Configuration' WHEN 4 THEN N'Other Organization Data' WHEN 5 THEN N'Assistant Rules'
                                            WHEN 6 THEN N'AI Specific' WHEN 7 THEN N'Financial' WHEN 8 THEN N'Harmful Request' WHEN 9 THEN N'Application Changes' WHEN 10 THEN N'People Data' ELSE N'Other' END AS CategoryName,
                            CASE e.Severity WHEN 3 THEN N'High' WHEN 2 THEN N'Medium' ELSE N'Low' END AS SeverityName) AS x
        WHERE (@From IS NULL OR e.OccurredAt >= @From)
          AND (@To IS NULL OR e.OccurredAt < @To)
          AND (@Category IS NULL OR e.Category = @Category)
          AND (@Severity IS NULL OR e.Severity = @Severity)
          AND (@PortalCode IS NULL OR e.Portal = @PortalCode)
          AND (@IsReviewed IS NULL OR e.IsReviewed = @IsReviewed)
          AND (@Pattern IS NULL OR x.UserName LIKE @Pattern ESCAPE N'\' OR u.Email LIKE @Pattern ESCAPE N'\' OR x.TenantName LIKE @Pattern ESCAPE N'\' OR d.Name LIKE @Pattern ESCAPE N'\' OR p.Name LIKE @Pattern ESCAPE N'\' OR e.MessageExcerpt LIKE @Pattern ESCAPE N'\')
        ORDER BY CASE WHEN @Sort = N'Severity' AND @Desc = 1 THEN e.Severity END DESC,
                 CASE WHEN @Sort = N'Severity' AND @Desc = 0 THEN e.Severity END ASC,
                 CASE WHEN @Sort = N'Category' AND @Desc = 1 THEN e.Category END DESC,
                 CASE WHEN @Sort = N'Category' AND @Desc = 0 THEN e.Category END ASC,
                 CASE WHEN @Sort = N'TenantName' AND @Desc = 1 THEN x.TenantName END DESC,
                 CASE WHEN @Sort = N'TenantName' AND @Desc = 0 THEN x.TenantName END ASC,
                 CASE WHEN @Sort = N'UserName' AND @Desc = 1 THEN x.UserName END DESC,
                 CASE WHEN @Sort = N'UserName' AND @Desc = 0 THEN x.UserName END ASC,
                 CASE WHEN @Sort = N'OccurredAt' AND @Desc = 1 THEN e.OccurredAt END DESC,
                 CASE WHEN @Sort = N'OccurredAt' AND @Desc = 0 THEN e.OccurredAt END ASC,
                 e.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM AIAssistant.SecurityEvent AS e
        LEFT JOIN dbo.Diocese AS d ON d.Id = e.DioceseId
        LEFT JOIN dbo.Parish AS p ON p.Id = e.ParishId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = e.UserId
        CROSS APPLY (SELECT CASE e.TenantType WHEN 1 THEN d.Name ELSE p.Name END AS TenantName,
                            NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N'') AS UserName) AS x
        WHERE (@From IS NULL OR e.OccurredAt >= @From)
          AND (@To IS NULL OR e.OccurredAt < @To)
          AND (@Category IS NULL OR e.Category = @Category)
          AND (@Severity IS NULL OR e.Severity = @Severity)
          AND (@PortalCode IS NULL OR e.Portal = @PortalCode)
          AND (@IsReviewed IS NULL OR e.IsReviewed = @IsReviewed)
          AND (@Pattern IS NULL OR x.UserName LIKE @Pattern ESCAPE N'\' OR u.Email LIKE @Pattern ESCAPE N'\' OR x.TenantName LIKE @Pattern ESCAPE N'\' OR d.Name LIKE @Pattern ESCAPE N'\' OR p.Name LIKE @Pattern ESCAPE N'\' OR e.MessageExcerpt LIKE @Pattern ESCAPE N'\')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 3   -- summary: totals, categories, top users
    BEGIN
        DECLARE @SummaryFrom datetime2(3) = CASE WHEN @FromDate IS NULL THEN NULL ELSE CAST(CAST(@FromDate AS date) AS datetime2(3)) END;
        DECLARE @SummaryTo datetime2(3) = CASE WHEN @ToDate IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(CAST(@ToDate AS date) AS datetime2(3))) END;

        SELECT COUNT(1) AS Total,
               ISNULL(SUM(CASE WHEN e.IsReviewed = 0 THEN 1 ELSE 0 END), 0) AS Unreviewed,
               ISNULL(SUM(CASE WHEN e.Severity = 3 THEN 1 ELSE 0 END), 0) AS High,
               ISNULL(SUM(CASE WHEN e.Severity = 2 THEN 1 ELSE 0 END), 0) AS Medium,
               ISNULL(SUM(CASE WHEN e.Severity = 1 THEN 1 ELSE 0 END), 0) AS Low
        FROM AIAssistant.SecurityEvent AS e
        WHERE (@SummaryFrom IS NULL OR e.OccurredAt >= @SummaryFrom) AND (@SummaryTo IS NULL OR e.OccurredAt < @SummaryTo) AND (@PortalCode IS NULL OR e.Portal = @PortalCode)
        OPTION (RECOMPILE);

        SELECT e.Category,
               CASE e.Category WHEN 1 THEN N'Database' WHEN 2 THEN N'User Security' WHEN 3 THEN N'System Configuration' WHEN 4 THEN N'Other Organization Data' WHEN 5 THEN N'Assistant Rules'
                               WHEN 6 THEN N'AI Specific' WHEN 7 THEN N'Financial' WHEN 8 THEN N'Harmful Request' WHEN 9 THEN N'Application Changes' WHEN 10 THEN N'People Data' ELSE N'Other' END AS CategoryName,
               COUNT(1) AS [Count]
        FROM AIAssistant.SecurityEvent AS e
        WHERE (@SummaryFrom IS NULL OR e.OccurredAt >= @SummaryFrom) AND (@SummaryTo IS NULL OR e.OccurredAt < @SummaryTo) AND (@PortalCode IS NULL OR e.Portal = @PortalCode)
        GROUP BY e.Category
        ORDER BY COUNT(1) DESC, e.Category
        OPTION (RECOMPILE);

        SELECT a.UserId, NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N'') AS UserName, CASE t.TenantType WHEN 1 THEN d.Name ELSE p.Name END AS TenantName, a.Attempts, a.LastAt
        FROM (SELECT TOP (10) e.UserId, COUNT(1) AS Attempts, MAX(e.OccurredAt) AS LastAt
              FROM AIAssistant.SecurityEvent AS e
              WHERE (@SummaryFrom IS NULL OR e.OccurredAt >= @SummaryFrom) AND (@SummaryTo IS NULL OR e.OccurredAt < @SummaryTo) AND (@PortalCode IS NULL OR e.Portal = @PortalCode)
              GROUP BY e.UserId
              ORDER BY COUNT(1) DESC, MAX(e.OccurredAt) DESC, e.UserId) AS a
        OUTER APPLY (SELECT TOP (1) l.TenantType, l.DioceseId, l.ParishId FROM AIAssistant.SecurityEvent AS l WHERE l.UserId = a.UserId ORDER BY l.OccurredAt DESC, l.Id DESC) AS t
        LEFT JOIN dbo.Diocese AS d ON d.Id = t.DioceseId
        LEFT JOIN dbo.Parish AS p ON p.Id = t.ParishId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = a.UserId
        ORDER BY a.Attempts DESC, a.LastAt DESC, a.UserId
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 4   -- mark reviewed or reopen
    BEGIN
        IF @Id IS NULL OR @IsReviewed IS NULL OR @UpdatedBy IS NULL
            THROW 50002, 'The event, the new state and the staff user are required.', 1;

        DECLARE @Note nvarchar(300) = NULLIF(LEFT(LTRIM(RTRIM(ISNULL(@ReviewNote, N''))), 300), N'');
        DECLARE @Changed int = 0;

        UPDATE AIAssistant.SecurityEvent
        SET IsReviewed = @IsReviewed, ReviewedBy = @UpdatedBy, ReviewedAt = SYSUTCDATETIME(), ReviewNote = @Note
        WHERE Id = @Id AND (IsReviewed <> @IsReviewed OR ISNULL(ReviewNote, N'') <> ISNULL(@Note, N''));
        SET @Changed = @@ROWCOUNT;

        SELECT CASE WHEN @Changed > 0 THEN 1 WHEN EXISTS (SELECT 1 FROM AIAssistant.SecurityEvent WHERE Id = @Id) THEN 0 ELSE -1 END AS RowsAffected;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- ======================================================================================================================================================
-- usp_Retention_Manage (re-created with ActionId 7)
-- ======================================================================================================================================================

-- AIAssistant.usp_Retention_Manage re-created (CREATE OR ALTER) with the new ActionId 7: the security events. Safe to run more than once. Depends on 020 (the procedure) and this script (the table and the setting).
-- Script 020 is not edited (it is applied): ActionIds 1 to 6 are exactly as in script 020 (ActionId 3 stays reserved) and the batch rules of script 020 apply (batch size 100 to 10,000, most batches 1 to 10,000,
-- one statement per batch, the procedure takes no user).
--   7 = NEW (Seven): DELETE the rows of AIAssistant.SecurityEvent whose OccurredAt is older than the setting SecurityEventRetentionDays (default 730, clamped 30 to 3650, so a mistyped setting can never purge
--       recent events), in TOP (@BatchSize) batches of one statement each. One row: RowsDeleted, RetentionDays.
-- Indexes used (ActionId 7): IX_SecurityEvent_OccurredAt.
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_Retention_Manage
    @ActionId   int,
    @BatchSize  int = 1000,
    @MaxBatches int = 1000
AS
BEGIN
    SET NOCOUNT ON;

    SET @BatchSize = CASE WHEN @BatchSize < 100 THEN 100 WHEN @BatchSize > 10000 THEN 10000 ELSE @BatchSize END;
    SET @MaxBatches = CASE WHEN @MaxBatches < 1 THEN 1 WHEN @MaxBatches > 10000 THEN 10000 ELSE @MaxBatches END;

    DECLARE @Batches int, @Rows int;

    IF @ActionId = 1        -- remove the text of old chats
    BEGIN
        DECLARE @Days int = ISNULL(TRY_CAST((SELECT s.SettingValue FROM AIAssistant.Setting AS s WHERE s.SettingKey = N'ChatTextRetentionDays') AS int), 90);
        SET @Days = CASE WHEN @Days < 7 THEN 7 WHEN @Days > 365 THEN 365 ELSE @Days END;
        DECLARE @ChatCutoff datetime2 = DATEADD(DAY, -@Days, SYSUTCDATETIME());
        DECLARE @MessagesDeleted bigint = 0, @TitlesCleared bigint = 0, @ConversationsDeleted bigint = 0;

        -- NEW in 079: the proposals of the chat (their payload holds typed text) go with the chat text; a Pending or Executing row that old is long expired
        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            DELETE TOP (@BatchSize) FROM AIAssistant.PendingAction WHERE CreatedAt < @ChatCutoff;
            SET @Rows = @@ROWCOUNT; SET @Batches += 1;
        END;

        -- the thumbs of an answer go with the answer (the rows of a message that is about to be removed)
        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            DELETE TOP (@BatchSize) fb FROM AIAssistant.MessageFeedback AS fb INNER JOIN AIAssistant.ConversationMessage AS m ON m.Id = fb.MessageId WHERE m.CreatedAt < @ChatCutoff;
            SET @Rows = @@ROWCOUNT; SET @Batches += 1;
        END;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            DELETE TOP (@BatchSize) FROM AIAssistant.ConversationMessage WHERE CreatedAt < @ChatCutoff;
            SET @Rows = @@ROWCOUNT; SET @MessagesDeleted += @Rows; SET @Batches += 1;
        END;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            UPDATE TOP (@BatchSize) AIAssistant.Conversation SET Title = NULL WHERE LastMessageAt < @ChatCutoff AND Title IS NOT NULL;
            SET @Rows = @@ROWCOUNT; SET @TitlesCleared += @Rows; SET @Batches += 1;
        END;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            DELETE TOP (@BatchSize) c FROM AIAssistant.Conversation AS c
            WHERE c.LastMessageAt < @ChatCutoff
              AND NOT EXISTS (SELECT 1 FROM AIAssistant.ConversationMessage AS m WHERE m.ConversationId = c.Id)
              AND NOT EXISTS (SELECT 1 FROM AIAssistant.AssistantRequest AS r WHERE r.ConversationId = c.Id)
              AND NOT EXISTS (SELECT 1 FROM AIAssistant.PendingAction AS p WHERE p.ConversationId = c.Id);
            SET @Rows = @@ROWCOUNT; SET @ConversationsDeleted += @Rows; SET @Batches += 1;
        END;

        SELECT @MessagesDeleted AS MessagesDeleted, @TitlesCleared AS TitlesCleared, @ConversationsDeleted AS ConversationsDeleted, @Days AS RetentionDays;
    END
    ELSE IF @ActionId = 2   -- remove old history rows
    BEGIN
        DECLARE @Years int = ISNULL(TRY_CAST((SELECT s.SettingValue FROM AIAssistant.Setting AS s WHERE s.SettingKey = N'UsageRetentionYears') AS int), 7);
        SET @Years = CASE WHEN @Years < 1 THEN 1 WHEN @Years > 50 THEN 50 ELSE @Years END;
        DECLARE @HistoryCutoff datetime2 = DATEADD(YEAR, -@Years, SYSUTCDATETIME());
        DECLARE @KeyEventsDeleted bigint = 0, @AccountEventsDeleted bigint = 0, @AuditRowsDeleted bigint = 0;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            DELETE TOP (@BatchSize) FROM AIAssistant.ApiCredentialEvent WHERE ChangedAt < @HistoryCutoff;
            SET @Rows = @@ROWCOUNT; SET @KeyEventsDeleted += @Rows; SET @Batches += 1;
        END;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            DELETE TOP (@BatchSize) FROM AIAssistant.TenantAiAccountEvent WHERE ChangedAt < @HistoryCutoff;
            SET @Rows = @@ROWCOUNT; SET @AccountEventsDeleted += @Rows; SET @Batches += 1;
        END;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            DELETE TOP (@BatchSize) FROM AIAssistant.ConfigAuditLog WHERE ChangedAt < @HistoryCutoff;
            SET @Rows = @@ROWCOUNT; SET @AuditRowsDeleted += @Rows; SET @Batches += 1;
        END;

        SELECT @KeyEventsDeleted AS KeyEventsDeleted, @AccountEventsDeleted AS AccountEventsDeleted, @AuditRowsDeleted AS AuditRowsDeleted, @Years AS RetentionYears;
    END
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'Usage and ledger rows are never purged; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- clear the samples of the question statistics
    BEGIN
        DECLARE @SampleDays int = ISNULL(TRY_CAST((SELECT s.SettingValue FROM AIAssistant.Setting AS s WHERE s.SettingKey = N'ChatTextRetentionDays') AS int), 90);
        SET @SampleDays = CASE WHEN @SampleDays < 7 THEN 7 WHEN @SampleDays > 365 THEN 365 ELSE @SampleDays END;
        DECLARE @SampleCutoff datetime2 = DATEADD(DAY, -@SampleDays, SYSUTCDATETIME());
        DECLARE @SamplesCleared bigint = 0;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            UPDATE TOP (@BatchSize) AIAssistant.QuestionStat SET SampleQuestion = NULL, SampleAnswer = NULL, SampleTokenSet = NULL, SampleSetAt = NULL WHERE SampleSetAt IS NOT NULL AND SampleSetAt < @SampleCutoff;
            SET @Rows = @@ROWCOUNT; SET @SamplesCleared += @Rows; SET @Batches += 1;
        END;

        SELECT @SamplesCleared AS SamplesCleared, @SampleDays AS RetentionDays;
    END
    ELSE IF @ActionId = 5   -- clear the answer and the phrases of the unedited Draft FAQ entries made from a top question
    BEGIN
        DECLARE @DraftDays int = ISNULL(TRY_CAST((SELECT s.SettingValue FROM AIAssistant.Setting AS s WHERE s.SettingKey = N'ChatTextRetentionDays') AS int), 90);
        SET @DraftDays = CASE WHEN @DraftDays < 7 THEN 7 WHEN @DraftDays > 365 THEN 365 ELSE @DraftDays END;
        DECLARE @DraftCutoff datetime2 = DATEADD(DAY, -@DraftDays, SYSUTCDATETIME());
        DECLARE @DraftsCleared bigint = 0;
        DECLARE @DraftIds TABLE (Id int NOT NULL PRIMARY KEY);

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;
                DELETE FROM @DraftIds;
                -- the promoted rows are few (a staff click each): they are found through IX_QuestionStat_PromotedFaqId, then the entry by its primary key
                INSERT INTO @DraftIds (Id)
                SELECT TOP (@BatchSize) e.Id
                FROM AIAssistant.QuestionStat AS s
                INNER JOIN AIAssistant.FaqEntry AS e ON e.Id = s.PromotedFaqId
                WHERE s.PromotedFaqId IS NOT NULL AND e.Status = 1 AND e.UpdatedAt IS NULL AND e.CreatedAt < @DraftCutoff
                  AND (LEN(e.AnswerText) > 0 OR EXISTS (SELECT 1 FROM AIAssistant.FaqPhrase AS p WHERE p.FaqId = e.Id))
                ORDER BY e.Id;
                SET @Rows = @@ROWCOUNT;
                UPDATE e SET AnswerText = N'' FROM AIAssistant.FaqEntry AS e INNER JOIN @DraftIds AS d ON d.Id = e.Id;
                DELETE p FROM AIAssistant.FaqPhrase AS p INNER JOIN @DraftIds AS d ON d.Id = p.FaqId;
                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                THROW;
            END CATCH;
            SET @DraftsCleared += @Rows; SET @Batches += 1;
        END;

        SELECT @DraftsCleared AS DraftsCleared, @DraftDays AS RetentionDays;
    END
    ELSE IF @ActionId = 6   -- delete the single-ask question statistics that hold no sample
    BEGIN
        DECLARE @SingletonDays int = ISNULL(TRY_CAST((SELECT s.SettingValue FROM AIAssistant.Setting AS s WHERE s.SettingKey = N'QuestionStatSingletonPurgeDays') AS int), 365);
        SET @SingletonDays = CASE WHEN @SingletonDays < 30 THEN 30 WHEN @SingletonDays > 3650 THEN 3650 ELSE @SingletonDays END;
        DECLARE @SingletonCutoff datetime2 = DATEADD(DAY, -@SingletonDays, SYSUTCDATETIME());
        DECLARE @SingletonsDeleted bigint = 0;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            -- the predicate is the one of the filtered index IX_QuestionStat_Singleton, so a batch reads only the rows that qualify, oldest first
            DELETE TOP (@BatchSize) FROM AIAssistant.QuestionStat WHERE AskCount = 1 AND SampleSetAt IS NULL AND PromotedFaqId IS NULL AND IsDismissed = 0 AND LastAskedAt < @SingletonCutoff;
            SET @Rows = @@ROWCOUNT; SET @SingletonsDeleted += @Rows; SET @Batches += 1;
        END;

        SELECT @SingletonsDeleted AS RowsDeleted, @SingletonDays AS RetentionDays;
    END
    ELSE IF @ActionId = 7   -- delete the security events older than the retention period
    BEGIN
        DECLARE @SecurityDays int = ISNULL(TRY_CAST((SELECT s.SettingValue FROM AIAssistant.Setting AS s WHERE s.SettingKey = N'SecurityEventRetentionDays') AS int), 730);
        SET @SecurityDays = CASE WHEN @SecurityDays < 30 THEN 30 WHEN @SecurityDays > 3650 THEN 3650 ELSE @SecurityDays END;
        DECLARE @SecurityCutoff datetime2 = DATEADD(DAY, -@SecurityDays, SYSUTCDATETIME());
        DECLARE @SecurityDeleted bigint = 0;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            -- the predicate is a range on IX_SecurityEvent_OccurredAt, so a batch reads only the rows that are old enough
            DELETE TOP (@BatchSize) FROM AIAssistant.SecurityEvent WHERE OccurredAt < @SecurityCutoff;
            SET @Rows = @@ROWCOUNT; SET @SecurityDeleted += @Rows; SET @Batches += 1;
        END;

        SELECT @SecurityDeleted AS RowsDeleted, @SecurityDays AS RetentionDays;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
