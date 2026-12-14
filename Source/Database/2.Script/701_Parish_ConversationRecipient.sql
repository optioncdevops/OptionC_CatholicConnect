-- Communication Center, Messages tab (owner request 2026-12-10): a new message can go to the parish office, the pastor, an associate pastor or an assistant pastor of the parish.
--
-- Parish.Conversation.RecipientUserId   NULL = the parish office (every user of the parish whose role is not member sees it, as before); a user id = a priest of the
--                                       parish (dbo.Parish.PastorId, or dbo.ParishClergy with role 6 Pastor, 11 Associate Pastor or 12 Assistant Pastor). Only the member and that
--                                       priest see such a conversation.
-- Parish.usp_Conversation_Manage (replaces the one of script 698; same ActionIds plus 6):
--   1 = start (One)         @RecipientUserId NULL or a priest of the parish, Pastor, Associate or Assistant Pastor (else Result -1); the priest gets a notification; Result the new Id
--   2 = reply (Two)         the member's reply also notifies the priest of the conversation; access as below
--   2, 3, 5                 access: the member, the priest (RecipientUserId), or the office when RecipientUserId is NULL
--   4 = list (Four)         as before, plus RecipientName (NULL = the parish office)
--   6 = recipients (Six)    the priests of the parish a member may write to: UserId, Name, RoleName (Pastor, then Associate Pastor, then Assistant Pastor, by name)
-- Depends on: 698_Parish_CommunicationCenter.sql, 013_dbo_Parish.sql, 004_dbo_Role.sql. Safe to run more than once. Run with sqlcmd -I.

IF COL_LENGTH(N'Parish.Conversation', N'RecipientUserId') IS NULL
BEGIN
    ALTER TABLE Parish.Conversation ADD RecipientUserId int NULL
        CONSTRAINT FK_Conversation_Recipient FOREIGN KEY REFERENCES dbo.UserDetails (Id);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Conversation_Recipient' AND object_id = OBJECT_ID(N'Parish.Conversation'))
    CREATE INDEX IX_Conversation_Recipient ON Parish.Conversation (RecipientUserId, ParishId, LastMessageAt DESC, Id DESC) INCLUDE (MemberUserId, Subject) WHERE RecipientUserId IS NOT NULL;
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
            END
            ELSE
                SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 2
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO Parish.ConversationMessage (ConversationId, FromUserId, Body, CreatedAt) VALUES (@Id, @UserId, @Body, @Now);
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
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.ConversationMessage SET ReadAt = @Now
        WHERE ConversationId = @Id AND ReadAt IS NULL AND FromUserId <> @UserId;
        SELECT @@ROWCOUNT AS Result;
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
        SELECT m.Id, m.Body, m.CreatedAt, m.ReadAt,
               LTRIM(u.FirstName + ISNULL(N' ' + u.LastName, N'')) AS FromName,
               CAST(CASE WHEN m.FromUserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsMine
        FROM Parish.ConversationMessage AS m
             JOIN dbo.UserDetails AS u ON u.Id = m.FromUserId
        WHERE m.ConversationId = @Id
        ORDER BY m.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM Parish.ConversationMessage WHERE ConversationId = @Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Conversation_Manage: unknown @ActionId.', 1;
END
GO
