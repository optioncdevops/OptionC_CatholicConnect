-- The parish half of the diocese's Notification page (menu feature 51, DioceseFeature.Notification; owner decision O4 of Doc/Migration/OptionCDioceseApi/03-implementation-plan.md:
-- "one notification page, two kinds of recipient"). The school half stays in the legacy system (LegacyDioceseController); this half is ours. A diocese user sends a notification
-- to parishes; every recipient user of those parishes gets one row in Parish.Notification, which the Parish portal's header bell already reads per user
-- (Parish.usp_Notification_Manage, script 081). The content is PLAIN TEXT: the bell shows text, never HTML.
-- Tables:
--   Diocese.ParishNotification        one notification sent by a diocese: Title (100), Content (2,000, plain text), who receives it (ToAdministrators: roles 1 Admin and 6 Pastor;
--                                     ToStaff: role 7 Staff; at least one of the two is chosen by the API validator), Scope (1 every parish of the diocese, 2 the parishes of one
--                                     vicariate, 3 chosen parishes), VicariateId (scope 2), RecipientCount (the Parish.Notification rows written), CancelledAt (NULL = live),
--                                     audit columns, soft delete (no action deletes a header today: a cancelled one stays in the list).
--   Diocese.ParishNotificationParish  the target parishes of a notification, one row per parish, written for every scope (scope 1 and 2 keep the parishes as they were when it was sent).
--   Parish.Notification               gains DioceseNotificationId (NULL for the Parish portal's own rows): the diocese notification a row was delivered for, so a cancel removes them.
-- Diocese.usp_ParishNotification_Manage: @DioceseId and the audit users always come from the token, never from the browser. @ActionId in ascending order with no gaps:
--   1 = insert and deliver (DefaultNumber.One)  @Title, @Content, @ToAdministrators, @ToStaff, @Scope, @VicariateId (scope 2), @ParishIds (scope 3: a JSON array of ints), @CreatedBy.
--                                     Targets: scope 1 every live parish of the diocese; 2 the live parishes of @VicariateId, which must be a live vicariate of the diocese (else -2);
--                                     3 the ids of @ParishIds, each a live parish of the diocese (else -3; an element that is not an int is -3 as well, a value that is not a JSON
--                                     array THROWs 50003). Recipients: dbo.UserDetails of a target parish, not deleted, active, with Parish-portal access, holding (as PrimaryRoleId or
--                                     in dbo.UserRole) role 1 or 6 when @ToAdministrators, role 7 when @ToStaff; each user once. No recipient: -4. Nothing is written for -2, -3 or -4.
--                                     Otherwise one transaction writes the header, the target parishes and one Parish.Notification per recipient (ParishId = the user's parish,
--                                     ToUserId, FromUserId = @CreatedBy, Title, Content, LinkPath NULL, DioceseNotificationId = the new id) and sets RecipientCount. Result: the new Id
--   2 = cancel (Two)                  @Id, @UpdatedBy. Result: 0 not a live notification of the diocese, -5 already cancelled, else CancelledAt/UpdatedBy/UpdatedAt are set and its
--                                     live Parish.Notification rows are soft-deleted (IsDeleted = 1, they leave the bell) in one transaction; 1
--   3 = list (Three)                  one page (search: prefix of the title; sort createdAt (the default when no sort is given: newest first) or title; Id is the tie-breaker):
--                                     Id, Title, Scope, VicariateName, ParishCount, RecipientCount, ToAdministrators, ToStaff, CreatedAt, CreatedByName, CancelledAt; then TotalCount
--   4 = get by id (Four)              @Id; the row (the list columns plus Content), then its target parishes (Id, Name) by name; both empty when not a live notification of the diocese
--   5 = options (Five)                the live vicariates of the diocese (Id, Name), then its live parishes (Id, Name, VicariateId), both by name (bounded lists of one diocese,
--                                     returned whole: the largest diocese of the development database has 387 parishes)
-- Depends on: 003_dbo_Diocese.sql, 005_dbo_UserDetails.sql, 013_dbo_Parish.sql (dbo.Vicariate, dbo.Parish), 081_Parish_NotificationRequest.sql (Parish.Notification). Safe to run
-- more than once. Run with sqlcmd -C -I -b (the filtered indexes need QUOTED_IDENTIFIER ON).
-- Indexes: IX_ParishNotification_DioceseId_CreatedAt (DioceseId, CreatedAt DESC, Id DESC) INCLUDE (Title, CancelledAt) WHERE IsDeleted = 0: the page of ids of the list in the
-- createdAt order (read forward for newest first, backward for oldest first, stopped after the page) and the count without search; IX_ParishNotification_DioceseId_Title (DioceseId,
-- Title, Id) INCLUDE (CreatedAt, CancelledAt) WHERE IsDeleted = 0: the title sort, the title prefix search and its count (a seek on the prefix range); the tie-breaker Id follows the
-- direction of the sort so both indexes are read in order with no sort; PK_ParishNotification: the columns of the page rows; PK_ParishNotificationParish: the parish count of a row and the target parishes; IX_ParishNotificationParish_ParishId: the foreign key to dbo.Parish;
-- IX_Notification_DioceseNotificationId (filtered on DioceseNotificationId IS NOT NULL): the rows a cancel soft-deletes and the foreign key. The recipients are found through the
-- existing IX_UserDetails_ParishUsers (ParishId) and PK_UserRole; the targets through IX_Parish_VicariateId, UX_Parish_DioceseId_Code and PK_Parish.
-- Plan check (2026-11-19, shared development database optionccom_parish, Source/Tests/Database/Diocese/phase-11-optionc-diocese-api/db-plan-146-parish-notification.sql: 100,000
-- notifications in diocese 21 (174 parishes), 2 target parishes and 1 bell row each, inserted in one transaction and rolled back; ms of one call after a warm-up, STATISTICS IO):
--   list page 1 default order 32 ms (page 3 reads + 60 for the 20 rows, count 1,035 reads); last page (5,000) 62 to 78 ms (1,026 reads); page 1 by title 31 to 47 ms (3 reads);
--   page 1 createdAt ascending 31 to 47 ms (4 reads); title search "Q" (3,800 rows) 31 ms steady (12 reads, count 44 reads; the first such call took 250 ms while SQL Server built the
--   statistics of Title after the bulk insert); get by id 0 ms (3 + 3 + 6 reads); options 0 to 16 ms (the parishes of the diocese: 603 reads, a scan of dbo.Parish's clustered index
--   chosen over a seek of UX_Parish_DioceseId_Code plus a key lookup per parish for VicariateId; 18,375 parishes in all, a bounded once-per-form read, no index added to dbo.Parish);
--   cancel 0 to 16 ms (an Index Seek of IX_Notification_DioceseNotificationId, 14 reads); insert and deliver scope 1 (173 recipients) 15 to 32 ms, scope 3 (two parishes) 0 to 16 ms.
--   No scan of PK_ParishNotification and no sort in the list; the counts return to zero after the rollback.

IF OBJECT_ID(N'Diocese.ParishNotification', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.ParishNotification
    (
        Id               int            IDENTITY (1, 1) NOT NULL,
        DioceseId        int            NOT NULL,
        Title            nvarchar(100)  NOT NULL,
        Content          nvarchar(2000) NOT NULL,
        ToAdministrators bit            NOT NULL,
        ToStaff          bit            NOT NULL,
        Scope            tinyint        NOT NULL,
        VicariateId      int            NULL,
        RecipientCount   int            NOT NULL CONSTRAINT DF_ParishNotification_RecipientCount DEFAULT (0),
        CancelledAt      datetime2(3)   NULL,
        CreatedBy        int            NULL,
        CreatedAt        datetime2(3)   NOT NULL CONSTRAINT DF_ParishNotification_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy        int            NULL,
        UpdatedAt        datetime2(3)   NULL,
        IsDeleted        bit            NOT NULL CONSTRAINT DF_ParishNotification_IsDeleted DEFAULT (0),
        CONSTRAINT PK_ParishNotification PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ParishNotification_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_ParishNotification_Vicariate FOREIGN KEY (VicariateId) REFERENCES dbo.Vicariate (Id),
        CONSTRAINT CK_ParishNotification_Scope CHECK (Scope IN (1, 2, 3))
    );
    CREATE INDEX IX_ParishNotification_DioceseId_CreatedAt ON Diocese.ParishNotification (DioceseId, CreatedAt DESC, Id DESC) INCLUDE (Title, CancelledAt) WHERE IsDeleted = 0;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Diocese.ParishNotification') AND name = N'IX_ParishNotification_DioceseId_Title')
    CREATE INDEX IX_ParishNotification_DioceseId_Title ON Diocese.ParishNotification (DioceseId, Title, Id) INCLUDE (CreatedAt, CancelledAt) WHERE IsDeleted = 0;
GO

IF OBJECT_ID(N'Diocese.ParishNotificationParish', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.ParishNotificationParish
    (
        ParishNotificationId int NOT NULL,
        ParishId             int NOT NULL,
        CONSTRAINT PK_ParishNotificationParish PRIMARY KEY CLUSTERED (ParishNotificationId, ParishId),
        CONSTRAINT FK_ParishNotificationParish_ParishNotification FOREIGN KEY (ParishNotificationId) REFERENCES Diocese.ParishNotification (Id),
        CONSTRAINT FK_ParishNotificationParish_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE INDEX IX_ParishNotificationParish_ParishId ON Diocese.ParishNotificationParish (ParishId);
END
GO

IF COL_LENGTH(N'Parish.Notification', N'DioceseNotificationId') IS NULL
    ALTER TABLE Parish.Notification ADD DioceseNotificationId int NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Notification_ParishNotification' AND parent_object_id = OBJECT_ID(N'Parish.Notification'))
    ALTER TABLE Parish.Notification ADD CONSTRAINT FK_Notification_ParishNotification FOREIGN KEY (DioceseNotificationId) REFERENCES Diocese.ParishNotification (Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.Notification') AND name = N'IX_Notification_DioceseNotificationId')
    CREATE INDEX IX_Notification_DioceseNotificationId ON Parish.Notification (DioceseNotificationId) INCLUDE (IsDeleted) WHERE DioceseNotificationId IS NOT NULL;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_ParishNotification_Manage
    @ActionId         int,
    @DioceseId        int,
    @Id               int            = NULL,
    @Title            nvarchar(100)  = NULL,
    @Content          nvarchar(2000) = NULL,
    @ToAdministrators bit            = 0,
    @ToStaff          bit            = 0,
    @Scope            tinyint        = NULL,
    @VicariateId      int            = NULL,
    @ParishIds        nvarchar(max)  = NULL,
    @CreatedBy        int            = NULL,
    @UpdatedBy        int            = NULL,
    @PageNumber       int            = 1,
    @PageSize         int            = 10,
    @Search           nvarchar(100)  = NULL,
    @SortBy           nvarchar(50)   = NULL,
    @SortDescending   bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 5
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @AdminRoleId int = 1, @PastorRoleId int = 6, @StaffRoleId int = 7;
    DECLARE @EveryParish tinyint = 1, @OneVicariate tinyint = 2, @ChosenParishes tinyint = 3;

    -- Insert and deliver (1).
    IF @ActionId = 1
    BEGIN
        IF @Scope IS NULL OR @Scope NOT IN (@EveryParish, @OneVicariate, @ChosenParishes)
            THROW 50002, 'Scope must be 1, 2 or 3.', 1;

        IF @Scope = @ChosenParishes AND (@ParishIds IS NULL OR ISJSON(@ParishIds) = 0 OR LEFT(LTRIM(@ParishIds), 1) <> N'[')
            THROW 50003, 'ParishIds is not a JSON array.', 1;

        DECLARE @Targets TABLE (ParishId int NOT NULL PRIMARY KEY);

        IF @Scope = @EveryParish
            INSERT INTO @Targets (ParishId)
            SELECT p.Id FROM dbo.Parish AS p WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0;
        ELSE IF @Scope = @OneVicariate
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.Vicariate AS v WHERE v.Id = @VicariateId AND v.DioceseId = @DioceseId AND v.IsDeleted = 0)
            BEGIN
                SELECT -2 AS Result;
                RETURN;
            END

            INSERT INTO @Targets (ParishId)
            SELECT p.Id FROM dbo.Parish AS p WHERE p.VicariateId = @VicariateId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0;
        END
        ELSE
        BEGIN
            -- Every element must be an int naming a live parish of the diocese; a duplicate is kept once.
            IF EXISTS (SELECT 1 FROM OPENJSON(@ParishIds) AS j WHERE j.type <> 2 OR TRY_CAST(j.value AS int) IS NULL)
               OR NOT EXISTS (SELECT 1 FROM OPENJSON(@ParishIds))
               OR EXISTS (SELECT 1
                          FROM OPENJSON(@ParishIds) AS j
                          WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = TRY_CAST(j.value AS int) AND p.DioceseId = @DioceseId AND p.IsDeleted = 0))
            BEGIN
                SELECT -3 AS Result;
                RETURN;
            END

            INSERT INTO @Targets (ParishId)
            SELECT DISTINCT CAST(j.value AS int) FROM OPENJSON(@ParishIds) AS j;
        END

        DECLARE @Recipients TABLE (UserId int NOT NULL PRIMARY KEY, ParishId int NOT NULL);
        INSERT INTO @Recipients (UserId, ParishId)
        SELECT u.Id, u.ParishId
        FROM @Targets AS t
        INNER JOIN dbo.UserDetails AS u ON u.ParishId = t.ParishId
        WHERE u.IsDeleted = 0 AND u.IsActive = 1 AND u.HasParishPortalAccess = 1
          AND ((@ToAdministrators = 1 AND (u.PrimaryRoleId IN (@AdminRoleId, @PastorRoleId)
                                           OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId IN (@AdminRoleId, @PastorRoleId))))
               OR (@ToStaff = 1 AND (u.PrimaryRoleId = @StaffRoleId
                                     OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @StaffRoleId))));

        DECLARE @RecipientCount int = (SELECT COUNT(1) FROM @Recipients);
        IF @RecipientCount = 0
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        SET @Title = LTRIM(RTRIM(@Title));

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Diocese.ParishNotification (DioceseId, Title, Content, ToAdministrators, ToStaff, Scope, VicariateId, RecipientCount, CreatedBy)
            VALUES (@DioceseId, @Title, @Content, @ToAdministrators, @ToStaff, @Scope, CASE WHEN @Scope = @OneVicariate THEN @VicariateId END, @RecipientCount, @CreatedBy);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Diocese.ParishNotificationParish (ParishNotificationId, ParishId)
            SELECT @Id, t.ParishId FROM @Targets AS t;

            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath, DioceseNotificationId)
            SELECT r.ParishId, r.UserId, @CreatedBy, @Title, @Content, NULL, @Id
            FROM @Recipients AS r;

            COMMIT TRANSACTION;
            SELECT @Id AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
        RETURN;
    END

    -- Cancel (2).
    IF @ActionId = 2
    BEGIN
        DECLARE @CancelledAt datetime2(3), @Found bit = 0;

        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Found = 1, @CancelledAt = n.CancelledAt
            FROM Diocese.ParishNotification AS n WITH (UPDLOCK)
            WHERE n.Id = @Id AND n.DioceseId = @DioceseId AND n.IsDeleted = 0;

            IF @Found = 0
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @CancelledAt IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            UPDATE Diocese.ParishNotification
            SET CancelledAt = SYSUTCDATETIME(), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            UPDATE Parish.Notification
            SET IsDeleted = 1
            WHERE DioceseNotificationId = @Id AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
        RETURN;
    END

    -- List (3): the page of ids from IX_ParishNotification_DioceseId_CreatedAt, then the columns of those rows only.
    IF @ActionId = 3
    BEGIN
        DECLARE @Like nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT n.Id
        FROM Diocese.ParishNotification AS n
        WHERE n.DioceseId = @DioceseId AND n.IsDeleted = 0
          AND (@Like IS NULL OR n.Title LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN n.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN n.Id END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN n.Title END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN n.Id END DESC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 0 THEN n.CreatedAt END ASC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 0 THEN n.Id END ASC,
                 n.CreatedAt DESC,
                 n.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT n.Id, n.Title, n.Scope, v.Name AS VicariateName,
               (SELECT COUNT(1) FROM Diocese.ParishNotificationParish AS pp WHERE pp.ParishNotificationId = n.Id) AS ParishCount,
               n.RecipientCount, n.ToAdministrators, n.ToStaff, n.CreatedAt,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS CreatedByName, n.CancelledAt
        FROM @Page AS pg
        INNER JOIN Diocese.ParishNotification AS n ON n.Id = pg.Id
        LEFT JOIN dbo.Vicariate AS v ON v.Id = n.VicariateId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = n.CreatedBy
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.ParishNotification AS n
        WHERE n.DioceseId = @DioceseId AND n.IsDeleted = 0
          AND (@Like IS NULL OR n.Title LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    -- Get by id (4).
    IF @ActionId = 4
    BEGIN
        DECLARE @OneId int = (SELECT n.Id FROM Diocese.ParishNotification AS n WHERE n.Id = @Id AND n.DioceseId = @DioceseId AND n.IsDeleted = 0);

        SELECT n.Id, n.Title, n.Scope, v.Name AS VicariateName,
               (SELECT COUNT(1) FROM Diocese.ParishNotificationParish AS pp WHERE pp.ParishNotificationId = n.Id) AS ParishCount,
               n.RecipientCount, n.ToAdministrators, n.ToStaff, n.CreatedAt,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS CreatedByName, n.CancelledAt, n.Content
        FROM Diocese.ParishNotification AS n
        LEFT JOIN dbo.Vicariate AS v ON v.Id = n.VicariateId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = n.CreatedBy
        WHERE n.Id = @OneId;

        SELECT p.Id, p.Name
        FROM Diocese.ParishNotificationParish AS pp
        INNER JOIN dbo.Parish AS p ON p.Id = pp.ParishId
        WHERE pp.ParishNotificationId = @OneId
        ORDER BY p.Name, p.Id;
        RETURN;
    END

    -- Options (5): bounded lists of one diocese, returned whole.
    SELECT v.Id, v.Name
    FROM dbo.Vicariate AS v
    WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0
    ORDER BY v.Name, v.Id;

    SELECT p.Id, p.Name, p.VicariateId
    FROM dbo.Parish AS p
    WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0
    ORDER BY p.Name, p.Id;
END
GO
