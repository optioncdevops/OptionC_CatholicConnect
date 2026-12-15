-- Communication Center, New Message (owner request 2026-12-14): the To list no longer offers the Parish Office; it lists every active user of the parish with a
-- staff role, as "Name (Role)": Admin 1, Pastor 6, Staff 7, Associate Pastor 11, Assistant Pastor 12 (dbo.UserDetails.ParishId and PrimaryRoleId), together with the
-- pastor of dbo.Parish.PastorId and the clergy of dbo.ParishClergy as before. Members (10) are not listed. The caller is never listed.
-- Parish.usp_Conversation_Manage (replaces the one of script 879, which it restates unchanged except for the list below; same parameters and ActionIds):
--   1 = start (One)          @RecipientUserId must be one of the users of ActionId 6 or a person of Parish.fn_DirectoryMessageUser (879), not the sender (else Result -1);
--                            NULL (the parish office) is still accepted for older clients
--   6 = recipients (Six)     UserId, Name, RoleName of those users, ordered Pastor, Associate Pastor, Assistant Pastor, Admin, Staff, then by name
-- No new list paging (the staff of one parish is a short list), no new index: the lookups use PK_UserDetails and the ParishId filter of dbo.UserDetails.
-- Depends on: 879_Parish_Conversation_DirectoryAndAttachments.sql. Safe to run more than once. Run with sqlcmd -C -I -b. Run 882 again after every run of 860, 865 or 879.
SET NOCOUNT ON;
SET XACT_ABORT ON;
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

    DECLARE @MemberRoleId int = 10, @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12, @AdminRoleId int = 1, @StaffRoleId int = 7, @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @IsOffice bit = CASE WHEN @RoleId IS NOT NULL AND @RoleId <> @MemberRoleId THEN 1 ELSE 0 END;

    -- The users of the parish a message may go to: the priests (as before) and, from script 882, every user of the parish with a staff role.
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

        INSERT INTO @Priests (UserId, RoleId)
        SELECT u.Id, u.PrimaryRoleId
        FROM dbo.UserDetails AS u
        WHERE u.ParishId = @ParishId
          AND u.PrimaryRoleId IN (@AdminRoleId, @PastorRoleId, @StaffRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
          AND NOT EXISTS (SELECT 1 FROM @Priests AS x WHERE x.UserId = u.Id);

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
        ORDER BY CASE x.RoleId WHEN @PastorRoleId THEN 0 WHEN @AssociatePastorRoleId THEN 1 WHEN @AssistantPastorRoleId THEN 2 WHEN @AdminRoleId THEN 3 ELSE 4 END, Name, x.UserId;
        RETURN;
    END

    IF @ActionId = 1
    BEGIN
        -- Script 879 (from 865): a priest of the parish, or any person of the Community Directory with an active account (Parish.fn_DirectoryMessageUser).
        IF @RecipientUserId IS NOT NULL AND (@RecipientUserId = @UserId
                                             OR (NOT EXISTS (SELECT 1 FROM @Priests WHERE UserId = @RecipientUserId)
                                                 AND NOT EXISTS (SELECT 1 FROM Parish.fn_DirectoryMessageUser(@ParishId) AS d WHERE d.UserId = @RecipientUserId)))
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
