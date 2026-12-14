-- Communication Center, Messages tab (owner request 2026-12-11): files attached to a message (the paperclip beside the reply box).
--
-- Parish.ConversationAttachment          one row per file of a message. The file itself is kept under the Parish service file root (ApplicationFilePath:Doc_BasePath)
--                                        in Conversations/Attachments/{ParishId} as StoredFileName (a GUID chosen by the server with the extension of the type read from
--                                        the file's first bytes: PDF, PNG, JPEG or WebP); OriginalFileName is the client's name without any folder, for display only.
-- Parish.usp_Conversation_Manage (replaces the one of script 701; same parameters and ActionIds):
--   2 = reply (Two)         Result is now the Id of the new message (was 1), so the attachments can be added to it; 0 when not found, as before
--   3 = mark read (Three)   also marks read the caller's "New message: {subject}" notifications of the conversation (2026-12-11)
--   5 = messages (Five)     a third result set: the attachments of the messages of the page (Id, MessageId, OriginalFileName, ContentType, FileSize)
-- Parish.usp_ConversationAttachment_Manage (new):
--   1 = add (One)           @MessageId, @StoredFileName, @OriginalFileName, @ContentType, @FileSize: only the sender of the message, within 30 minutes of sending, in a
--                           conversation of the parish; at most 5 files per message. Result: the new Id; 0 not found (not the caller's message, another parish, too late);
--                           -1 the message already has 5 files
--   2 = get (Two)           @Id: StoredFileName, OriginalFileName, ContentType of one attachment of a conversation the caller may see (the access rule of
--                           usp_Conversation_Manage: the member, the priest of the conversation, or the office when it goes to the parish office); no row otherwise
-- Depends on: 698_Parish_CommunicationCenter.sql, 701_Parish_ConversationRecipient.sql. Safe to run more than once. Run with sqlcmd -I.

IF OBJECT_ID(N'Parish.ConversationAttachment', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ConversationAttachment
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        MessageId        int           NOT NULL,
        StoredFileName   nvarchar(60)  NOT NULL,
        OriginalFileName nvarchar(255) NOT NULL,
        ContentType      nvarchar(100) NOT NULL,
        FileSize         bigint        NOT NULL,
        CreatedBy        int           NOT NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_ConversationAttachment_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ConversationAttachment PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ConversationAttachment_Message FOREIGN KEY (MessageId) REFERENCES Parish.ConversationMessage (Id),
        CONSTRAINT FK_ConversationAttachment_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_ConversationAttachment_FileSize CHECK (FileSize > 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ConversationAttachment_Message' AND object_id = OBJECT_ID(N'Parish.ConversationAttachment'))
    CREATE INDEX IX_ConversationAttachment_Message ON Parish.ConversationAttachment (MessageId, Id) INCLUDE (OriginalFileName, ContentType, FileSize);
GO

CREATE OR ALTER PROCEDURE Parish.usp_Conversation_Manage
    @ActionId        int,
    @ParishId        int,
    @UserId          int,
    @RoleId          int            = NULL,
    @Id              int            = NULL,
    @Subject         nvarchar(150)  = NULL,
    @Body            nvarchar(2000) = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @RecipientUserId int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MemberRoleId int = 10, @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12, @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @IsOffice bit = CASE WHEN @RoleId IS NOT NULL AND @RoleId <> @MemberRoleId THEN 1 ELSE 0 END;

    -- The priests of the parish a member may write to.
    DECLARE @Priests TABLE (UserId int NOT NULL PRIMARY KEY, RoleId int NOT NULL);
    IF @ActionId IN (1, 6)
    BEGIN
        INSERT INTO @Priests (UserId, RoleId)
        SELECT p.PastorId, @PastorRoleId FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.PastorId IS NOT NULL;

        INSERT INTO @Priests (UserId, RoleId)
        SELECT pc.UserId, MIN(pc.RoleId)
        FROM dbo.ParishClergy AS pc
        WHERE pc.ParishId = @ParishId AND pc.RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
          AND NOT EXISTS (SELECT 1 FROM @Priests AS x WHERE x.UserId = pc.UserId)
        GROUP BY pc.UserId;

        DELETE x FROM @Priests AS x
        WHERE NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Id = x.UserId AND u.IsDeleted = 0 AND u.IsActive = 1);
    END

    IF @ActionId = 6
    BEGIN
        SELECT x.UserId, LTRIM(u.FirstName + ISNULL(N' ' + u.LastName, N'')) AS Name, r.Name AS RoleName
        FROM @Priests AS x
             JOIN dbo.UserDetails AS u ON u.Id = x.UserId
             JOIN dbo.Role AS r ON r.Id = x.RoleId
        WHERE x.UserId <> @UserId
        ORDER BY CASE x.RoleId WHEN @PastorRoleId THEN 0 WHEN @AssociatePastorRoleId THEN 1 ELSE 2 END, Name, x.UserId;
        RETURN;
    END

    IF @ActionId = 1
    BEGIN
        IF @RecipientUserId IS NOT NULL AND (@RecipientUserId = @UserId OR NOT EXISTS (SELECT 1 FROM @Priests WHERE UserId = @RecipientUserId))
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        DECLARE @NewId int;
        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO Parish.Conversation (ParishId, MemberUserId, RecipientUserId, Subject, CreatedAt, LastMessageAt) VALUES (@ParishId, @UserId, @RecipientUserId, @Subject, @Now, @Now);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            INSERT INTO Parish.ConversationMessage (ConversationId, FromUserId, Body, CreatedAt) VALUES (@NewId, @UserId, @Body, @Now);
            IF @RecipientUserId IS NOT NULL
                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                VALUES (@ParishId, @RecipientUserId, @UserId, LEFT(N'New message: ' + @Subject, 200), LEFT(@Body, 2000), N'/communication-center');
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        SELECT @NewId AS Result;
        RETURN;
    END

    DECLARE @MemberUserId int, @ConvRecipientId int, @ConvSubject nvarchar(150);
    IF @ActionId IN (2, 3, 5)
    BEGIN
        SELECT @MemberUserId = MemberUserId, @ConvRecipientId = RecipientUserId, @ConvSubject = Subject
        FROM Parish.Conversation
        WHERE Id = @Id AND ParishId = @ParishId
          AND (MemberUserId = @UserId OR RecipientUserId = @UserId OR (RecipientUserId IS NULL AND @IsOffice = 1));

        IF @MemberUserId IS NULL
        BEGIN
            IF @ActionId = 5
            BEGIN
                SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
                SELECT 0 AS TotalCount;
                SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
            END
            ELSE
                SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @MessageId int;
        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO Parish.ConversationMessage (ConversationId, FromUserId, Body, CreatedAt) VALUES (@Id, @UserId, @Body, @Now);
            SET @MessageId = CAST(SCOPE_IDENTITY() AS int);
            UPDATE Parish.Conversation SET LastMessageAt = @Now WHERE Id = @Id;
            IF @MemberUserId <> @UserId
                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                VALUES (@ParishId, @MemberUserId, @UserId, LEFT(N'New message: ' + @ConvSubject, 200), LEFT(@Body, 2000), N'/communication-center');
            ELSE IF @ConvRecipientId IS NOT NULL
                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                VALUES (@ParishId, @ConvRecipientId, @UserId, LEFT(N'New message: ' + @ConvSubject, 200), LEFT(@Body, 2000), N'/communication-center');
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        SELECT @MessageId AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DECLARE @Marked int;
        UPDATE Parish.ConversationMessage SET ReadAt = @Now
        WHERE ConversationId = @Id AND ReadAt IS NULL AND FromUserId <> @UserId;
        SET @Marked = @@ROWCOUNT;

        -- The "New message: {subject}" notifications of this conversation (written by ActionIds 1 and 2) are read once the conversation is opened.
        UPDATE n SET ReadAt = @Now
        FROM Parish.Notification AS n
        WHERE n.ToUserId = @UserId AND n.ParishId = @ParishId AND n.IsDeleted = 0 AND n.ReadAt IS NULL
          AND n.LinkPath = N'/communication-center' AND n.Title = LEFT(N'New message: ' + @ConvSubject, 200)
          AND n.FromUserId IN (SELECT m.FromUserId FROM Parish.ConversationMessage AS m WHERE m.ConversationId = @Id AND m.FromUserId <> @UserId);

        SELECT @Marked AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT c.Id, c.Subject, c.LastMessageAt,
               LTRIM(u.FirstName + ISNULL(N' ' + u.LastName, N'')) AS MemberName,
               CASE WHEN c.RecipientUserId IS NULL THEN NULL ELSE LTRIM(ru.FirstName + ISNULL(N' ' + ru.LastName, N'')) END AS RecipientName,
               CAST(CASE WHEN c.MemberUserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsMine,
               (SELECT TOP (1) LEFT(m.Body, 200) FROM Parish.ConversationMessage AS m WHERE m.ConversationId = c.Id ORDER BY m.Id DESC) AS LastMessage,
               (SELECT COUNT(1) FROM Parish.ConversationMessage AS m WHERE m.ConversationId = c.Id AND m.ReadAt IS NULL AND m.FromUserId <> @UserId) AS UnreadCount
        FROM Parish.Conversation AS c
             JOIN dbo.UserDetails AS u ON u.Id = c.MemberUserId
             LEFT JOIN dbo.UserDetails AS ru ON ru.Id = c.RecipientUserId
        WHERE c.ParishId = @ParishId
          AND (c.MemberUserId = @UserId OR c.RecipientUserId = @UserId OR (c.RecipientUserId IS NULL AND @IsOffice = 1))
          AND (@Search IS NULL OR c.Subject LIKE @Search + N'%')
        ORDER BY c.LastMessageAt DESC, c.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Conversation AS c
        WHERE c.ParishId = @ParishId
          AND (c.MemberUserId = @UserId OR c.RecipientUserId = @UserId OR (c.RecipientUserId IS NULL AND @IsOffice = 1))
          AND (@Search IS NULL OR c.Subject LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (Id int NOT NULL PRIMARY KEY);
        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM Parish.ConversationMessage AS m
        WHERE m.ConversationId = @Id
        ORDER BY m.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT m.Id, m.Body, m.CreatedAt, m.ReadAt,
               LTRIM(u.FirstName + ISNULL(N' ' + u.LastName, N'')) AS FromName,
               CAST(CASE WHEN m.FromUserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsMine
        FROM @Page AS p
             JOIN Parish.ConversationMessage AS m ON m.Id = p.Id
             JOIN dbo.UserDetails AS u ON u.Id = m.FromUserId
        ORDER BY m.Id DESC;

        SELECT COUNT(1) AS TotalCount FROM Parish.ConversationMessage WHERE ConversationId = @Id;

        SELECT a.Id, a.MessageId, a.OriginalFileName, a.ContentType, a.FileSize
        FROM @Page AS p
             JOIN Parish.ConversationAttachment AS a ON a.MessageId = p.Id
        ORDER BY a.MessageId DESC, a.Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Conversation_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_ConversationAttachment_Manage
    @ActionId         int,
    @ParishId         int,
    @UserId           int,
    @RoleId           int           = NULL,
    @Id               int           = NULL,
    @MessageId        int           = NULL,
    @StoredFileName   nvarchar(60)  = NULL,
    @OriginalFileName nvarchar(255) = NULL,
    @ContentType      nvarchar(100) = NULL,
    @FileSize         bigint        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MemberRoleId int = 10, @MaxFiles int = 5, @WindowMinutes int = 30, @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @IsOffice bit = CASE WHEN @RoleId IS NOT NULL AND @RoleId <> @MemberRoleId THEN 1 ELSE 0 END;

    IF @ActionId = 1
    BEGIN
        IF NOT EXISTS (
            SELECT 1
            FROM Parish.ConversationMessage AS m
                 JOIN Parish.Conversation AS c ON c.Id = m.ConversationId
            WHERE m.Id = @MessageId AND m.FromUserId = @UserId AND c.ParishId = @ParishId
              AND m.CreatedAt >= DATEADD(MINUTE, -@WindowMinutes, @Now))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        DECLARE @NewId int;
        BEGIN TRY
            BEGIN TRANSACTION;
            IF (SELECT COUNT(1) FROM Parish.ConversationAttachment WITH (UPDLOCK, HOLDLOCK) WHERE MessageId = @MessageId) >= @MaxFiles
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            INSERT INTO Parish.ConversationAttachment (MessageId, StoredFileName, OriginalFileName, ContentType, FileSize, CreatedBy, CreatedAt)
            VALUES (@MessageId, @StoredFileName, @OriginalFileName, @ContentType, @FileSize, @UserId, @Now);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        SELECT @NewId AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        SELECT a.StoredFileName, a.OriginalFileName, a.ContentType
        FROM Parish.ConversationAttachment AS a
             JOIN Parish.ConversationMessage AS m ON m.Id = a.MessageId
             JOIN Parish.Conversation AS c ON c.Id = m.ConversationId
        WHERE a.Id = @Id AND c.ParishId = @ParishId
          AND (c.MemberUserId = @UserId OR c.RecipientUserId = @UserId OR (c.RecipientUserId IS NULL AND @IsOffice = 1));
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_ConversationAttachment_Manage: unknown @ActionId.', 1;
END
GO
