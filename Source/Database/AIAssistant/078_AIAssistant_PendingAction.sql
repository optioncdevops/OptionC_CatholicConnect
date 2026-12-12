-- AIAssistant, AI actions (phase 4, writes; owner request 2026-12-10): the changes the chat PROPOSES and the user approves. Safe to run more than once. Depends on 006 (Conversation) and 075 (fn_DataTool_Right).
-- Nothing is written to a portal from here: this table only holds the proposal (a frozen, canonical payload), who may decide it and how it ended. The service calls the real Diocese or Parish API with the user's OWN token
-- after the user's click; the token is never stored. The row is also the audit of the action: who, which action, which portal, when it was decided and the API's answer (a code, a message and the new id), never a secret.
--
-- AIAssistant.PendingAction     one row per proposal. PayloadJson is the frozen canonical values (the model cannot change them after this insert); PayloadHash is the SHA-256 of that text, compared again before the call.
--                               Status: 1 Pending, 2 Executing (claimed by one Approve), 3 Executed, 4 Failed, 5 Rejected, 6 Expired. The owner is always (AccountId, UserId) of the conversation.
-- AIAssistant.usp_PendingAction_Manage
-- @ActionId, in ascending order with no gaps:
--   1 = create (DefaultNumber.One): @AccountId, @UserId, @ConversationId, @MessageId, @PortalCode, @ActionCode, @Title, @PayloadJson, @PayloadHash, @Minutes (1 to 120). Works only in a conversation of that user and account (else
--       no row). Any other Pending proposal of the same conversation becomes Expired (one waiting change per conversation). One row.
--   2 = get one (Two): @Id, @UserId, @AccountId. A Pending row past ExpiresAt becomes Expired first. One row or none (not the owner's).
--   3 = approve claim (Three): @Id, @UserId, @AccountId, @PortalCode. ONE conditional UPDATE Pending -> Executing while not expired and of that user, account and portal: Changed = 1 for the single request that moved it (a second
--       click, a replay or another tab gets Changed = 0 and the stored state). One row or none.
--   4 = complete (Four): @Id, @UserId, @AccountId, @Status (3 Executed or 4 Failed), @HttpStatus, @ResultMessage (cut to 500), @ResultRef (cut to 100). Executing -> @Status only; Changed = 1 when it moved. One row or none.
--   5 = reject (Five): @Id, @UserId, @AccountId. Pending -> Rejected; Changed = 1 when it moved. One row or none.
--   6 = expire sweep (Six): every Pending row past ExpiresAt becomes Expired (any owner, housekeeping). One row: Count.
--   7 = list of a conversation (Seven): @ConversationId, @UserId, @AccountId. The latest 50 proposals, oldest first (expired first, as in 2). Rows of the conversation of that user and account only.
-- Every row result has: Id, ConversationId, MessageId, PortalCode, ActionCode, Title, PayloadJson, PayloadHash, Status, ExpiresAt, CreatedAt, DecidedAt, HttpStatus, ResultMessage, ResultRef, Changed.
-- AIAssistant.usp_Action_Rights: of the comma list @FeatureIds, the features on which the user's role holds the WRITE right (AccessRight 1 = Read/Write; Read Only is not enough), the same rule as the portals' own access check
--   (fn_DataTool_Right, fail closed). The service offers an action only when its feature is in the list; the portal API checks the right again on the call.
-- Indexes used: PK_PendingAction (Id), IX_PendingAction_Conversation (ConversationId, Id), IX_PendingAction_Pending (ExpiresAt, filtered Status = 1), IX_PendingAction_CreatedAt (retention, script 079), IX_PendingAction_UserId, IX_PendingAction_AccountId.
-- Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'AIAssistant.Conversation', N'U') IS NULL
    THROW 50010, N'Script 006 (Conversation) must be applied before script 078.', 1;
IF OBJECT_ID(N'AIAssistant.fn_DataTool_Right', N'FN') IS NULL
    THROW 50010, N'Script 075 (fn_DataTool_Right) must be applied before script 078.', 1;
GO

IF OBJECT_ID(N'AIAssistant.PendingAction', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.PendingAction
    (
        Id             bigint         IDENTITY(1, 1) NOT NULL,
        AccountId      int            NOT NULL,
        UserId         int            NOT NULL,
        ConversationId bigint         NOT NULL,
        MessageId      bigint         NULL,
        PortalCode     varchar(10)    NOT NULL,
        ActionCode     varchar(60)    NOT NULL,
        Title          nvarchar(200)  NOT NULL,
        PayloadJson    nvarchar(max)  NOT NULL,
        PayloadHash    binary(32)     NOT NULL,
        Status         tinyint        NOT NULL CONSTRAINT DF_PendingAction_Status DEFAULT (1),
        ExpiresAt      datetime2      NOT NULL,
        CreatedAt      datetime2      NOT NULL CONSTRAINT DF_PendingAction_CreatedAt DEFAULT SYSUTCDATETIME(),
        DecidedAt      datetime2      NULL,
        HttpStatus     int            NULL,
        ResultMessage  nvarchar(500)  NULL,
        ResultRef      nvarchar(100)  NULL,
        CONSTRAINT PK_PendingAction PRIMARY KEY (Id),
        CONSTRAINT FK_PendingAction_TenantAiAccount FOREIGN KEY (AccountId) REFERENCES AIAssistant.TenantAiAccount (Id),
        CONSTRAINT FK_PendingAction_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_PendingAction_Conversation FOREIGN KEY (ConversationId) REFERENCES AIAssistant.Conversation (Id),
        CONSTRAINT CK_PendingAction_Status CHECK (Status BETWEEN 1 AND 6),
        CONSTRAINT CK_PendingAction_Portal CHECK (PortalCode IN ('diocese', 'parish')),
        CONSTRAINT CK_PendingAction_PayloadJson CHECK (ISJSON(PayloadJson) = 1)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PendingAction_Conversation' AND object_id = OBJECT_ID(N'AIAssistant.PendingAction'))
    CREATE INDEX IX_PendingAction_Conversation ON AIAssistant.PendingAction (ConversationId, Id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PendingAction_Pending' AND object_id = OBJECT_ID(N'AIAssistant.PendingAction'))
    CREATE INDEX IX_PendingAction_Pending ON AIAssistant.PendingAction (ExpiresAt) WHERE Status = 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PendingAction_CreatedAt' AND object_id = OBJECT_ID(N'AIAssistant.PendingAction'))
    CREATE INDEX IX_PendingAction_CreatedAt ON AIAssistant.PendingAction (CreatedAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PendingAction_UserId' AND object_id = OBJECT_ID(N'AIAssistant.PendingAction'))
    CREATE INDEX IX_PendingAction_UserId ON AIAssistant.PendingAction (UserId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PendingAction_AccountId' AND object_id = OBJECT_ID(N'AIAssistant.PendingAction'))
    CREATE INDEX IX_PendingAction_AccountId ON AIAssistant.PendingAction (AccountId);
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_PendingAction_Manage
    @ActionId       int,
    @Id             bigint         = NULL,
    @AccountId      int            = NULL,
    @UserId         int            = NULL,
    @ConversationId bigint         = NULL,
    @MessageId      bigint         = NULL,
    @PortalCode     varchar(10)    = NULL,
    @ActionCode     varchar(60)    = NULL,
    @Title          nvarchar(200)  = NULL,
    @PayloadJson    nvarchar(max)  = NULL,
    @PayloadHash    binary(32)     = NULL,
    @Minutes        int            = 15,
    @Status         tinyint        = NULL,
    @HttpStatus     int            = NULL,
    @ResultMessage  nvarchar(500)  = NULL,
    @ResultRef      nvarchar(100)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2 = SYSUTCDATETIME();
    DECLARE @Changed bit = 0;

    IF @ActionId = 1        -- create
    BEGIN
        SET @Minutes = CASE WHEN @Minutes IS NULL OR @Minutes < 1 THEN 15 WHEN @Minutes > 120 THEN 120 ELSE @Minutes END;

        IF NOT EXISTS (SELECT 1 FROM AIAssistant.Conversation AS c WHERE c.Id = @ConversationId AND c.UserId = @UserId AND c.AccountId = @AccountId)
            RETURN;     -- not a conversation of this user: nothing is written

        BEGIN TRY
            BEGIN TRANSACTION;

            -- one waiting change per conversation: an older Pending proposal can no longer be approved
            UPDATE AIAssistant.PendingAction SET Status = 6, DecidedAt = @Now WHERE ConversationId = @ConversationId AND Status = 1;

            INSERT INTO AIAssistant.PendingAction (AccountId, UserId, ConversationId, MessageId, PortalCode, ActionCode, Title, PayloadJson, PayloadHash, Status, ExpiresAt, CreatedAt)
            VALUES (@AccountId, @UserId, @ConversationId, @MessageId, @PortalCode, @ActionCode, @Title, @PayloadJson, @PayloadHash, 1, DATEADD(MINUTE, @Minutes, @Now), @Now);
            SET @Id = CAST(SCOPE_IDENTITY() AS bigint);
            SET @Changed = 1;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH;
    END
    ELSE IF @ActionId = 2   -- get one
    BEGIN
        UPDATE AIAssistant.PendingAction SET Status = 6, DecidedAt = @Now WHERE Id = @Id AND UserId = @UserId AND AccountId = @AccountId AND Status = 1 AND ExpiresAt <= @Now;
    END
    ELSE IF @ActionId = 3   -- approve claim: the only path from Pending to Executing, one conditional UPDATE
    BEGIN
        UPDATE AIAssistant.PendingAction SET Status = 6, DecidedAt = @Now WHERE Id = @Id AND UserId = @UserId AND AccountId = @AccountId AND Status = 1 AND ExpiresAt <= @Now;

        UPDATE pa SET Status = 2, DecidedAt = @Now
        FROM AIAssistant.PendingAction AS pa
        WHERE pa.Id = @Id AND pa.UserId = @UserId AND pa.AccountId = @AccountId AND pa.PortalCode = @PortalCode AND pa.Status = 1 AND pa.ExpiresAt > @Now
          AND EXISTS (SELECT 1 FROM AIAssistant.Conversation AS c WHERE c.Id = pa.ConversationId AND c.UserId = @UserId AND c.AccountId = @AccountId);
        SET @Changed = CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END;
    END
    ELSE IF @ActionId = 4   -- complete
    BEGIN
        IF @Status IN (3, 4)
        BEGIN
            UPDATE AIAssistant.PendingAction
            SET Status = @Status, HttpStatus = @HttpStatus, ResultMessage = LEFT(@ResultMessage, 500), ResultRef = LEFT(@ResultRef, 100), DecidedAt = @Now
            WHERE Id = @Id AND UserId = @UserId AND AccountId = @AccountId AND Status = 2;
            SET @Changed = CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END;
        END;
    END
    ELSE IF @ActionId = 5   -- reject
    BEGIN
        UPDATE AIAssistant.PendingAction SET Status = 6, DecidedAt = @Now WHERE Id = @Id AND UserId = @UserId AND AccountId = @AccountId AND Status = 1 AND ExpiresAt <= @Now;

        UPDATE AIAssistant.PendingAction SET Status = 5, DecidedAt = @Now WHERE Id = @Id AND UserId = @UserId AND AccountId = @AccountId AND Status = 1;
        SET @Changed = CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END;
    END
    ELSE IF @ActionId = 6   -- expire sweep (housekeeping, any owner)
    BEGIN
        UPDATE AIAssistant.PendingAction SET Status = 6, DecidedAt = @Now WHERE Status = 1 AND ExpiresAt <= @Now;
        SELECT @@ROWCOUNT AS Count;
        RETURN;
    END
    ELSE IF @ActionId = 7   -- list of a conversation
    BEGIN
        UPDATE pa SET Status = 6, DecidedAt = @Now
        FROM AIAssistant.PendingAction AS pa
        WHERE pa.ConversationId = @ConversationId AND pa.UserId = @UserId AND pa.AccountId = @AccountId AND pa.Status = 1 AND pa.ExpiresAt <= @Now;

        SELECT x.Id, x.ConversationId, x.MessageId, x.PortalCode, x.ActionCode, x.Title, x.PayloadJson, x.PayloadHash, x.Status, x.ExpiresAt, x.CreatedAt, x.DecidedAt, x.HttpStatus, x.ResultMessage, x.ResultRef, CAST(0 AS bit) AS Changed
        FROM (SELECT TOP (50) pa.Id, pa.ConversationId, pa.MessageId, pa.PortalCode, pa.ActionCode, pa.Title, pa.PayloadJson, pa.PayloadHash, pa.Status, pa.ExpiresAt, pa.CreatedAt, pa.DecidedAt, pa.HttpStatus, pa.ResultMessage, pa.ResultRef
              FROM AIAssistant.PendingAction AS pa
              WHERE pa.ConversationId = @ConversationId AND pa.UserId = @UserId AND pa.AccountId = @AccountId
              ORDER BY pa.Id DESC) AS x
        ORDER BY x.Id;
        RETURN;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;

    -- actions 1 to 5: the row, only when it is the caller's (an id of another user or account gives no row; for the approve claim also another portal gives none)
    SELECT pa.Id, pa.ConversationId, pa.MessageId, pa.PortalCode, pa.ActionCode, pa.Title, pa.PayloadJson, pa.PayloadHash, pa.Status, pa.ExpiresAt, pa.CreatedAt, pa.DecidedAt, pa.HttpStatus, pa.ResultMessage, pa.ResultRef, @Changed AS Changed
    FROM AIAssistant.PendingAction AS pa
    WHERE pa.Id = @Id AND pa.UserId = @UserId AND pa.AccountId = @AccountId AND (@ActionId <> 3 OR pa.PortalCode = @PortalCode);
END
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_Action_Rights
    @PortalCode varchar(10),
    @DioceseId  int,
    @ParishId   int          = NULL,
    @UserId     int,
    @RoleId     int,
    @FeatureIds varchar(200)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT f.FeatureId
    FROM (SELECT DISTINCT TRY_CAST(LTRIM(RTRIM(s.value)) AS int) AS FeatureId FROM STRING_SPLIT(@FeatureIds, ',') AS s) AS f
    WHERE f.FeatureId IS NOT NULL
      AND AIAssistant.fn_DataTool_Right(@PortalCode, @DioceseId, ISNULL(@ParishId, 0), @UserId, @RoleId, f.FeatureId) = 1
    ORDER BY f.FeatureId;
END
GO
