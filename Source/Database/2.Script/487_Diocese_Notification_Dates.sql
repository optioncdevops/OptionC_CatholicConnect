-- Start Date and End Date of a parish notification (review feedback 2026-11-25 on the Diocese portal, Communication > Notification: "Notification Details: Start Date & End
-- Date need to be included for parish"). The school notifications of the legacy system already carry both dates (dbo.Notifications.StartDate / EndDate); the parish half
-- (script 146) now carries them too.
-- Table Diocese.ParishNotification gains:
--   StartDate date NULL   the first day the notification is meant for (required by the API validator and by ActionId 1 for every new notification)
--   EndDate   date NULL   the last day the notification is meant for, never before StartDate (CK_ParishNotification_DateRange)
--   Both stay NULL for the notifications sent before this script (no date was asked then; nothing is invented for them).
-- Diocese.usp_ParishNotification_Manage is re-created from script 146 with:
--   1 = insert and deliver (DefaultNumber.One)  new parameters @StartDate and @EndDate (date); either missing THROWs 50004, @EndDate before @StartDate THROWs 50005 (the API
--                                     validator refuses both first); both are stored on the header. The delivery to the Parish portal's bell (Parish.Notification) is unchanged:
--                                     the bell rows are written at once, as before (the bell procedure Parish.usp_Notification_Manage does not read the dates).
--   2 = cancel (Two)                  unchanged
--   3 = list (Three)                  the row also returns StartDate and EndDate (after CancelledAt); paging, search, sort and the count unchanged
--   4 = get by id (Four)              the row also returns StartDate and EndDate (after CancelledAt, before Content); the parishes unchanged
--   5 = options (Five)                unchanged
-- No index changes: the dates are read only for the 20 rows of a page (PK_ParishNotification) and for one row by id; no list filters or sorts by them, so the plans of
-- script 146 (header of 146) stay as they are.
-- Depends on: 146_Diocese_ParishNotification.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF COL_LENGTH(N'Diocese.ParishNotification', N'StartDate') IS NULL
    ALTER TABLE Diocese.ParishNotification ADD StartDate date NULL;
GO

IF COL_LENGTH(N'Diocese.ParishNotification', N'EndDate') IS NULL
    ALTER TABLE Diocese.ParishNotification ADD EndDate date NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ParishNotification_DateRange' AND parent_object_id = OBJECT_ID(N'Diocese.ParishNotification'))
    ALTER TABLE Diocese.ParishNotification ADD CONSTRAINT CK_ParishNotification_DateRange CHECK (StartDate IS NULL OR EndDate IS NULL OR EndDate >= StartDate);
GO

CREATE OR ALTER PROCEDURE Diocese.usp_ParishNotification_Manage
    @ActionId         int,
    @DioceseId        int,
    @Id               int            = NULL,
    @Title            nvarchar(100)  = NULL,
    @Content          nvarchar(2000) = NULL,
    @StartDate        date           = NULL,
    @EndDate          date           = NULL,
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

        IF @StartDate IS NULL OR @EndDate IS NULL
            THROW 50004, 'StartDate and EndDate are required.', 1;

        IF @EndDate < @StartDate
            THROW 50005, 'EndDate cannot be before StartDate.', 1;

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

            INSERT INTO Diocese.ParishNotification (DioceseId, Title, Content, ToAdministrators, ToStaff, Scope, VicariateId, RecipientCount, StartDate, EndDate, CreatedBy)
            VALUES (@DioceseId, @Title, @Content, @ToAdministrators, @ToStaff, @Scope, CASE WHEN @Scope = @OneVicariate THEN @VicariateId END, @RecipientCount, @StartDate, @EndDate, @CreatedBy);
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
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS CreatedByName, n.CancelledAt, n.StartDate, n.EndDate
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
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS CreatedByName, n.CancelledAt, n.StartDate, n.EndDate, n.Content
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
