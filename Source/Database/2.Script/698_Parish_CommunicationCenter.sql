-- The Communication Center of the Parish portal (owner request 2026-12-09; the page /communication-center opened by the bell): the alert preferences of a user
-- (SMS, email and in-app notification switches, quiet hours, and the switches per news category), prayer requests with the prayer wall, the conversations of a
-- user with the parish office, and the newsletter subscriptions. Every row belongs to the signed-in user (@UserId of the token) and the parish of the token.
--
-- Names (2026-12-10): the prayer objects are Parish.CommunityPrayer / CommunityPrayerPrayed / usp_CommunityPrayer_Manage, not PrayerRequest*: on Development
-- Parish.PrayerRequest, Parish.PrayerRequestPrayed and Parish.usp_PrayerRequest_Manage already belong to the admin Prayer Wall feature (other columns: Audience,
-- Status, ExpiresAt; used by Parish.usp_PrayerWall_Manage), and this script must never replace them.
--
-- Parish.CommunicationPreference    one row per user: SmsOn, EmailOn, NotificationOn (the master switch of each channel), QuietFrom / QuietUntil (local time,
--                                   both NULL when there are none; they apply to SMS once an SMS provider exists). No row = every channel on, no quiet hours.
-- Parish.NewsCategorySubscription   one row per user and dbo.NewsCategory: Sms, Email, Notification. No row = Notification on, Email and SMS off.
-- Parish.CommunityPrayer              one request of a user: PrayFor, Category, Intention, Visibility (1 all, 2 parish prayer wall, 3 prayer chain only, 4 clergy
--                                   only), ValidUntil (the request is shown until this day), IncludeAtMass, PriestContact, soft delete.
-- Parish.CommunityPrayerPrayed        who said "I prayed" for a request of the wall (one row per request and user).
-- Parish.Conversation               a conversation of one user (MemberUserId) with the parish office: Subject, LastMessageAt.
-- Parish.ConversationMessage        one message of a conversation: FromUserId, Body (plain text), ReadAt (when the other side read it).
-- Parish.NewsletterSubscription     one row per user and dbo.NewsletterPublication: IsSubscribed. No row = not subscribed.
--
-- Parish.usp_CommunicationPreference_Manage (@ActionId in ascending order with no gaps):
--   1 = get (One)       the preference row (defaults when none), then the news categories of the diocese of @ParishId with the user's switches
--   2 = save (Two)      upserts the preference row and replaces the category switches from @Categories (JSON [{CategoryId, Sms, Email, Notification}], only
--                       categories of the diocese are kept); Result 1
-- Parish.usp_CommunityPrayer_Manage:
--   1 = insert (One)        a request of @UserId; Result the new Id
--   2 = toggle prayed (Two) "I prayed" on or off for a live wall request (@Id) of the parish; Result 1 added, 2 removed, 0 not found
--   3 = wall (Three)        one page of the live wall requests (Visibility 1 or 2, ValidUntil today or later; newest first), the first name and the initial of the
--                           last name, the prayed count and whether the user prayed, then the count
--   4 = mine (Four)         one page of the user's requests (newest first), then the count
--   5 = clergy (Five)       one page of the requests the clergy see (Visibility 1 or 4, any ValidUntil, newest first), then the count; the service allows it only
--                           for a role other than member (10)
-- Parish.usp_Conversation_Manage:
--   1 = start (One)         a conversation of @UserId with @Subject and the first message @Body; Result the new Id
--   2 = reply (Two)         a message @Body in conversation @Id; the user must be its member, or a user of the parish whose role is not member (@RoleId);
--                           a reply of the office notifies the member (Parish.Notification); Result 1, 0 not found
--   3 = mark read (Three)   the unread messages of the other side in conversation @Id (same access); Result the rows marked
--   4 = list (Four)         one page of the conversations (the user's own; every conversation of the parish for a role other than member; search: prefix
--                           of the subject; newest message first) with the member's name, the last message and the unread count, then the count
--   5 = messages (Five)     one page of the messages of conversation @Id (same access; newest first), then the count
-- Parish.usp_NewsletterSubscription_Manage:
--   1 = list (One)          the publications of the diocese of @ParishId (and the system ones) with IsSubscribed
--   2 = save (Two)          sets IsSubscribed for @PublicationId; Result 1, 0 not found
--   3 = unsubscribe all (Three) turns every subscription of the user off; Result the rows changed
-- Parish.usp_NewsCategoryAlert_Send (called by the shared News service after a save, Diocese and Parish portals): for a published, live news item @NewsId,
--   inserts one Parish.Notification for every active user of the parishes it reaches (its parish, its NewsParish rows, or every parish of the diocese for
--   AllParishes; only the roles of NewsRole when it has rows) whose category switch Notification and master NotificationOn are on (defaults when no row), and
--   returns the users whose category switch Email and master EmailOn are on (Email, FirstName), for the service to send the mail. Nothing for a draft.
-- Depends on: 005_dbo_UserDetails.sql, 013_dbo_Parish.sql, 081_Parish_NotificationRequest.sql, 158_dbo_News.sql, 163_dbo_Newsletter.sql. Safe to run more than
-- once. Run with sqlcmd -I.

IF OBJECT_ID(N'Parish.CommunicationPreference', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.CommunicationPreference
    (
        UserId         int          NOT NULL,
        SmsOn          bit          NOT NULL CONSTRAINT DF_CommunicationPreference_SmsOn DEFAULT (1),
        EmailOn        bit          NOT NULL CONSTRAINT DF_CommunicationPreference_EmailOn DEFAULT (1),
        NotificationOn bit          NOT NULL CONSTRAINT DF_CommunicationPreference_NotificationOn DEFAULT (1),
        QuietFrom      time(0)      NULL,
        QuietUntil     time(0)      NULL,
        UpdatedAt      datetime2(3) NOT NULL CONSTRAINT DF_CommunicationPreference_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_CommunicationPreference PRIMARY KEY CLUSTERED (UserId),
        CONSTRAINT FK_CommunicationPreference_User FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_CommunicationPreference_Quiet CHECK ((QuietFrom IS NULL AND QuietUntil IS NULL) OR (QuietFrom IS NOT NULL AND QuietUntil IS NOT NULL))
    );
END
GO

IF OBJECT_ID(N'Parish.NewsCategorySubscription', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.NewsCategorySubscription
    (
        UserId       int          NOT NULL,
        CategoryId   int          NOT NULL,
        Sms          bit          NOT NULL,
        Email        bit          NOT NULL,
        Notification bit          NOT NULL,
        UpdatedAt    datetime2(3) NOT NULL CONSTRAINT DF_NewsCategorySubscription_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_NewsCategorySubscription PRIMARY KEY CLUSTERED (UserId, CategoryId),
        CONSTRAINT FK_NewsCategorySubscription_User FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_NewsCategorySubscription_Category FOREIGN KEY (CategoryId) REFERENCES dbo.NewsCategory (Id)
    );
    CREATE INDEX IX_NewsCategorySubscription_CategoryId ON Parish.NewsCategorySubscription (CategoryId) INCLUDE (UserId, Email, Notification);
END
GO

IF OBJECT_ID(N'Parish.CommunityPrayer', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.CommunityPrayer
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        ParishId      int           NOT NULL,
        UserId        int           NOT NULL,
        PrayFor       nvarchar(100) NULL,
        Category      nvarchar(50)  NOT NULL,
        Intention     nvarchar(400) NOT NULL,
        Visibility    tinyint       NOT NULL,
        ValidUntil    date          NOT NULL,
        IncludeAtMass bit           NOT NULL CONSTRAINT DF_CommunityPrayer_IncludeAtMass DEFAULT (0),
        PriestContact bit           NOT NULL CONSTRAINT DF_CommunityPrayer_PriestContact DEFAULT (0),
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_CommunityPrayer_CreatedAt DEFAULT (SYSUTCDATETIME()),
        IsDeleted     bit           NOT NULL CONSTRAINT DF_CommunityPrayer_IsDeleted DEFAULT (0),
        CONSTRAINT PK_CommunityPrayer PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CommunityPrayer_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_CommunityPrayer_User FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_CommunityPrayer_Visibility CHECK (Visibility BETWEEN 1 AND 4)
    );
    CREATE INDEX IX_CommunityPrayer_Parish ON Parish.CommunityPrayer (ParishId, Visibility, CreatedAt DESC, Id DESC) INCLUDE (ValidUntil, UserId) WHERE IsDeleted = 0;
    CREATE INDEX IX_CommunityPrayer_User ON Parish.CommunityPrayer (UserId, ParishId, CreatedAt DESC, Id DESC) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.CommunityPrayerPrayed', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.CommunityPrayerPrayed
    (
        PrayerRequestId int          NOT NULL,
        UserId          int          NOT NULL,
        CreatedAt       datetime2(3) NOT NULL CONSTRAINT DF_CommunityPrayerPrayed_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_CommunityPrayerPrayed PRIMARY KEY CLUSTERED (PrayerRequestId, UserId),
        CONSTRAINT FK_CommunityPrayerPrayed_Request FOREIGN KEY (PrayerRequestId) REFERENCES Parish.CommunityPrayer (Id),
        CONSTRAINT FK_CommunityPrayerPrayed_User FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id)
    );
END
GO

IF OBJECT_ID(N'Parish.Conversation', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Conversation
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        ParishId      int           NOT NULL,
        MemberUserId  int           NOT NULL,
        Subject       nvarchar(150) NOT NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_Conversation_CreatedAt DEFAULT (SYSUTCDATETIME()),
        LastMessageAt datetime2(3)  NOT NULL CONSTRAINT DF_Conversation_LastMessageAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Conversation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Conversation_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Conversation_Member FOREIGN KEY (MemberUserId) REFERENCES dbo.UserDetails (Id)
    );
    CREATE INDEX IX_Conversation_Parish ON Parish.Conversation (ParishId, LastMessageAt DESC, Id DESC) INCLUDE (MemberUserId, Subject);
    CREATE INDEX IX_Conversation_Member ON Parish.Conversation (MemberUserId, ParishId, LastMessageAt DESC, Id DESC) INCLUDE (Subject);
END
GO

IF OBJECT_ID(N'Parish.ConversationMessage', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ConversationMessage
    (
        Id             int            IDENTITY (1, 1) NOT NULL,
        ConversationId int            NOT NULL,
        FromUserId     int            NOT NULL,
        Body           nvarchar(2000) NOT NULL,
        CreatedAt      datetime2(3)   NOT NULL CONSTRAINT DF_ConversationMessage_CreatedAt DEFAULT (SYSUTCDATETIME()),
        ReadAt         datetime2(3)   NULL,
        CONSTRAINT PK_ConversationMessage PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ConversationMessage_Conversation FOREIGN KEY (ConversationId) REFERENCES Parish.Conversation (Id),
        CONSTRAINT FK_ConversationMessage_From FOREIGN KEY (FromUserId) REFERENCES dbo.UserDetails (Id)
    );
    CREATE INDEX IX_ConversationMessage_Conversation ON Parish.ConversationMessage (ConversationId, Id DESC) INCLUDE (FromUserId, ReadAt);
END
GO

IF OBJECT_ID(N'Parish.NewsletterSubscription', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.NewsletterSubscription
    (
        UserId        int          NOT NULL,
        PublicationId int          NOT NULL,
        IsSubscribed  bit          NOT NULL,
        UpdatedAt     datetime2(3) NOT NULL CONSTRAINT DF_NewsletterSubscription_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_NewsletterSubscription PRIMARY KEY CLUSTERED (UserId, PublicationId),
        CONSTRAINT FK_NewsletterSubscription_User FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_NewsletterSubscription_Publication FOREIGN KEY (PublicationId) REFERENCES dbo.NewsletterPublication (Id)
    );
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_CommunicationPreference_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @SmsOn          bit           = NULL,
    @EmailOn        bit           = NULL,
    @NotificationOn bit           = NULL,
    @QuietFrom      time(0)       = NULL,
    @QuietUntil     time(0)       = NULL,
    @Categories     nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DioceseId int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @ParishId);

    IF @ActionId = 1
    BEGIN
        SELECT ISNULL(p.SmsOn, 1) AS SmsOn, ISNULL(p.EmailOn, 1) AS EmailOn, ISNULL(p.NotificationOn, 1) AS NotificationOn,
               CONVERT(char(5), p.QuietFrom, 108) AS QuietFrom, CONVERT(char(5), p.QuietUntil, 108) AS QuietUntil
        FROM (SELECT 1 AS One) AS d
             LEFT JOIN Parish.CommunicationPreference AS p ON p.UserId = @UserId;

        SELECT c.Id AS CategoryId, c.Name, ISNULL(s.Sms, 0) AS Sms, ISNULL(s.Email, 0) AS Email, ISNULL(s.Notification, 1) AS Notification
        FROM dbo.NewsCategory AS c
             LEFT JOIN Parish.NewsCategorySubscription AS s ON s.CategoryId = c.Id AND s.UserId = @UserId
        WHERE c.IsDeleted = 0 AND (c.IsSystem = 1 OR c.DioceseId = @DioceseId)
        ORDER BY c.Name, c.Id;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            MERGE Parish.CommunicationPreference AS t
            USING (SELECT @UserId AS UserId) AS s ON t.UserId = s.UserId
            WHEN MATCHED THEN UPDATE SET SmsOn = @SmsOn, EmailOn = @EmailOn, NotificationOn = @NotificationOn, QuietFrom = @QuietFrom, QuietUntil = @QuietUntil, UpdatedAt = SYSUTCDATETIME()
            WHEN NOT MATCHED THEN INSERT (UserId, SmsOn, EmailOn, NotificationOn, QuietFrom, QuietUntil) VALUES (@UserId, @SmsOn, @EmailOn, @NotificationOn, @QuietFrom, @QuietUntil);

            MERGE Parish.NewsCategorySubscription AS t
            USING (
                SELECT j.CategoryId, j.Sms, j.Email, j.Notification
                FROM OPENJSON(@Categories) WITH (CategoryId int, Sms bit, Email bit, Notification bit) AS j
                     JOIN dbo.NewsCategory AS c ON c.Id = j.CategoryId AND c.IsDeleted = 0 AND (c.IsSystem = 1 OR c.DioceseId = @DioceseId)
            ) AS s ON t.UserId = @UserId AND t.CategoryId = s.CategoryId
            WHEN MATCHED THEN UPDATE SET Sms = s.Sms, Email = s.Email, Notification = s.Notification, UpdatedAt = SYSUTCDATETIME()
            WHEN NOT MATCHED THEN INSERT (UserId, CategoryId, Sms, Email, Notification) VALUES (@UserId, s.CategoryId, s.Sms, s.Email, s.Notification);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_CommunicationPreference_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_CommunityPrayer_Manage
    @ActionId      int,
    @ParishId      int,
    @UserId        int,
    @Id            int           = NULL,
    @PrayFor       nvarchar(100) = NULL,
    @Category      nvarchar(50)  = NULL,
    @Intention     nvarchar(400) = NULL,
    @Visibility    tinyint       = NULL,
    @ValidUntil    date          = NULL,
    @IncludeAtMass bit           = 0,
    @PriestContact bit           = 0,
    @PageNumber    int           = 1,
    @PageSize      int           = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @All tinyint = 1, @Wall tinyint = 2, @Clergy tinyint = 4;

    IF @ActionId = 1
    BEGIN
        INSERT INTO Parish.CommunityPrayer (ParishId, UserId, PrayFor, Category, Intention, Visibility, ValidUntil, IncludeAtMass, PriestContact)
        VALUES (@ParishId, @UserId, NULLIF(LTRIM(RTRIM(@PrayFor)), N''), @Category, @Intention, @Visibility, @ValidUntil, @IncludeAtMass, @PriestContact);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.CommunityPrayer WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0 AND Visibility IN (@All, @Wall) AND ValidUntil >= @Today)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        DELETE FROM Parish.CommunityPrayerPrayed WHERE PrayerRequestId = @Id AND UserId = @UserId;
        IF @@ROWCOUNT > 0
        BEGIN
            SELECT 2 AS Result;
            RETURN;
        END

        INSERT INTO Parish.CommunityPrayerPrayed (PrayerRequestId, UserId) VALUES (@Id, @UserId);
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId IN (3, 4, 5)
    BEGIN
        SELECT r.Id, r.PrayFor, r.Category, r.Intention, r.Visibility, r.ValidUntil, r.IncludeAtMass, r.PriestContact, r.CreatedAt,
               LTRIM(u.FirstName + ISNULL(N' ' + LEFT(u.LastName, 1) + N'.', N'')) AS RequestedBy,
               (SELECT COUNT(1) FROM Parish.CommunityPrayerPrayed AS p WHERE p.PrayerRequestId = r.Id) AS PrayedCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.CommunityPrayerPrayed AS p WHERE p.PrayerRequestId = r.Id AND p.UserId = @UserId) THEN 1 ELSE 0 END AS bit) AS PrayedByMe
        FROM Parish.CommunityPrayer AS r
             JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND ((@ActionId = 3 AND r.Visibility IN (@All, @Wall) AND r.ValidUntil >= @Today)
            OR (@ActionId = 4 AND r.UserId = @UserId)
            OR (@ActionId = 5 AND r.Visibility IN (@All, @Clergy)))
        ORDER BY r.CreatedAt DESC, r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.CommunityPrayer AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND ((@ActionId = 3 AND r.Visibility IN (@All, @Wall) AND r.ValidUntil >= @Today)
            OR (@ActionId = 4 AND r.UserId = @UserId)
            OR (@ActionId = 5 AND r.Visibility IN (@All, @Clergy)))
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_CommunityPrayer_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Conversation_Manage
    @ActionId   int,
    @ParishId   int,
    @UserId     int,
    @RoleId     int            = NULL,
    @Id         int            = NULL,
    @Subject    nvarchar(150)  = NULL,
    @Body       nvarchar(2000) = NULL,
    @PageNumber int            = 1,
    @PageSize   int            = 10,
    @Search     nvarchar(100)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MemberRoleId int = 10, @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @IsOffice bit = CASE WHEN @RoleId IS NOT NULL AND @RoleId <> @MemberRoleId THEN 1 ELSE 0 END;

    IF @ActionId = 1
    BEGIN
        DECLARE @NewId int;
        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO Parish.Conversation (ParishId, MemberUserId, Subject, CreatedAt, LastMessageAt) VALUES (@ParishId, @UserId, @Subject, @Now, @Now);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            INSERT INTO Parish.ConversationMessage (ConversationId, FromUserId, Body, CreatedAt) VALUES (@NewId, @UserId, @Body, @Now);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        SELECT @NewId AS Result;
        RETURN;
    END

    DECLARE @MemberUserId int, @ConvSubject nvarchar(150);
    IF @ActionId IN (2, 3, 5)
    BEGIN
        SELECT @MemberUserId = MemberUserId, @ConvSubject = Subject
        FROM Parish.Conversation
        WHERE Id = @Id AND ParishId = @ParishId AND (MemberUserId = @UserId OR @IsOffice = 1);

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
               CAST(CASE WHEN c.MemberUserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsMine,
               (SELECT TOP (1) LEFT(m.Body, 200) FROM Parish.ConversationMessage AS m WHERE m.ConversationId = c.Id ORDER BY m.Id DESC) AS LastMessage,
               (SELECT COUNT(1) FROM Parish.ConversationMessage AS m WHERE m.ConversationId = c.Id AND m.ReadAt IS NULL AND m.FromUserId <> @UserId) AS UnreadCount
        FROM Parish.Conversation AS c
             JOIN dbo.UserDetails AS u ON u.Id = c.MemberUserId
        WHERE c.ParishId = @ParishId AND (c.MemberUserId = @UserId OR @IsOffice = 1)
          AND (@Search IS NULL OR c.Subject LIKE @Search + N'%')
        ORDER BY c.LastMessageAt DESC, c.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Conversation AS c
        WHERE c.ParishId = @ParishId AND (c.MemberUserId = @UserId OR @IsOffice = 1)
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

CREATE OR ALTER PROCEDURE Parish.usp_NewsletterSubscription_Manage
    @ActionId      int,
    @ParishId      int,
    @UserId        int,
    @PublicationId int = NULL,
    @IsSubscribed  bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DioceseId int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @ParishId);

    IF @ActionId = 1
    BEGIN
        SELECT p.Id AS PublicationId, p.Name, ISNULL(s.IsSubscribed, 0) AS IsSubscribed
        FROM dbo.NewsletterPublication AS p
             LEFT JOIN Parish.NewsletterSubscription AS s ON s.PublicationId = p.Id AND s.UserId = @UserId
        WHERE p.IsDeleted = 0 AND (p.IsSystem = 1 OR p.DioceseId = @DioceseId)
        ORDER BY p.Name, p.Id;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.NewsletterPublication WHERE Id = @PublicationId AND IsDeleted = 0 AND (IsSystem = 1 OR DioceseId = @DioceseId))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        MERGE Parish.NewsletterSubscription AS t
        USING (SELECT @UserId AS UserId, @PublicationId AS PublicationId) AS s ON t.UserId = s.UserId AND t.PublicationId = s.PublicationId
        WHEN MATCHED THEN UPDATE SET IsSubscribed = @IsSubscribed, UpdatedAt = SYSUTCDATETIME()
        WHEN NOT MATCHED THEN INSERT (UserId, PublicationId, IsSubscribed) VALUES (@UserId, @PublicationId, @IsSubscribed);
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.NewsletterSubscription SET IsSubscribed = 0, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @UserId AND IsSubscribed = 1;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_NewsletterSubscription_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_NewsCategoryAlert_Send
    @NewsId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Published tinyint = 2, @Now datetime2(0) = SYSUTCDATETIME();
    DECLARE @DioceseId int, @ParishId int, @AllParishes bit, @CategoryId int, @Title nvarchar(200), @Summary nvarchar(500);

    SELECT @DioceseId = DioceseId, @ParishId = ParishId, @AllParishes = AllParishes, @CategoryId = CategoryId, @Title = Title, @Summary = ShortDescription
    FROM dbo.News
    WHERE Id = @NewsId AND IsDeleted = 0 AND Status = @Published AND PublishAt <= @Now AND (ExpiresAt IS NULL OR ExpiresAt > @Now);

    IF @CategoryId IS NULL
    BEGIN
        SELECT CAST(NULL AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(100)) AS FirstName WHERE 1 = 0;
        RETURN;
    END

    DECLARE @HasRoles bit = CASE WHEN EXISTS (SELECT 1 FROM dbo.NewsRole WHERE NewsId = @NewsId) THEN 1 ELSE 0 END;
    DECLARE @Recipient TABLE (UserId int PRIMARY KEY, ParishId int NOT NULL, Email nvarchar(255) NOT NULL, FirstName nvarchar(100) NOT NULL, ByNotification bit NOT NULL, ByEmail bit NOT NULL);

    INSERT INTO @Recipient (UserId, ParishId, Email, FirstName, ByNotification, ByEmail)
    SELECT u.Id, u.ParishId, u.Email, u.FirstName,
           CAST(CASE WHEN ISNULL(s.Notification, 1) = 1 AND ISNULL(p.NotificationOn, 1) = 1 THEN 1 ELSE 0 END AS bit),
           CAST(CASE WHEN ISNULL(s.Email, 0) = 1 AND ISNULL(p.EmailOn, 1) = 1 THEN 1 ELSE 0 END AS bit)
    FROM dbo.UserDetails AS u
         LEFT JOIN Parish.NewsCategorySubscription AS s ON s.UserId = u.Id AND s.CategoryId = @CategoryId
         LEFT JOIN Parish.CommunicationPreference AS p ON p.UserId = u.Id
    WHERE u.IsDeleted = 0 AND u.IsActive = 1 AND u.ParishId IS NOT NULL
      AND (u.ParishId = @ParishId
        OR (@ParishId IS NULL AND @AllParishes = 1 AND u.ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId))
        OR (@ParishId IS NULL AND u.ParishId IN (SELECT ParishId FROM dbo.NewsParish WHERE NewsId = @NewsId)))
      AND (@HasRoles = 0 OR u.PrimaryRoleId IN (SELECT RoleId FROM dbo.NewsRole WHERE NewsId = @NewsId));

    INSERT INTO Parish.Notification (ParishId, ToUserId, Title, Content, LinkPath)
    SELECT r.ParishId, r.UserId, LEFT(N'News: ' + @Title, 200), @Summary, N'/news'
    FROM @Recipient AS r
    WHERE r.ByNotification = 1;

    SELECT r.Email, r.FirstName FROM @Recipient AS r WHERE r.ByEmail = 1;
END
GO
