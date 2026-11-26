-- dbo.usp_Newsletter_Manage version 2: the Newsletters grid (Diocese and Parish portals) is searched on every column it shows, not only the start of the title.
-- ActionId 5 (list): @Search now matches, anywhere in the text and in any case, the title, publication name, issue period, issue date as the grid shows it (MM/DD/YYYY), the word
-- Current (the Current column), status (Draft / Published / Archived) and featured (Yes / No). The wildcards of the typed text are escaped, so a typed % or _ or [ is an ordinary
-- character. The page and the count use the same predicate, so the total always matches the rows. The visible-set CTE (scope, role and publication rules) is unchanged and still
-- bounds the scan first; both CTE versions now also carry IssuePeriod. Nothing else changes: the same parameters, result sets, sorting, paging, filters and every other ActionId (and
-- dbo.usp_Newsletter_MigrateLegacy, which is not part of script 163's list) as in script 163.
-- Cost: a contains-match cannot use an index seek (the earlier prefix match on the title could). The list is limited to the caller's visible newsletters; check the plan on realistic
-- volume (backend-api-standards 0.28).
-- Depends on: 163_dbo_Newsletter.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Newsletter_Manage
    @ActionId         int,
    @DioceseId        int,
    @ParishId         int                = NULL,
    @CallerId         int,
    @CanManage        bit                = 0,
    @Id               int                = NULL,
    @PublicationId    int                = NULL,
    @Title            nvarchar(200)      = NULL,
    @IssuePeriod      nvarchar(100)      = NULL,
    @IssueDate        date               = NULL,
    @ShortDescription nvarchar(500)      = NULL,
    @SourceType       tinyint            = NULL,
    @ExternalUrl      nvarchar(500)      = NULL,
    @IsCurrent        bit                = NULL,
    @Status           tinyint            = NULL,
    @PublishAt        datetime2(0)       = NULL,
    @ExpiresAt        datetime2(0)       = NULL,
    @IsFeatured       bit                = NULL,
    @AllParishes      bit                = NULL,
    @ParishIds        dbo.NewsIdListType READONLY,
    @RoleIds          dbo.NewsIdListType READONLY,
    @NewsletterId     int                = NULL,
    @Kind             tinyint            = NULL,
    @OriginalName     nvarchar(255)      = NULL,
    @StoredName       nvarchar(100)      = NULL,
    @ContentType      nvarchar(100)      = NULL,
    @SizeBytes        int                = NULL,
    @Source           tinyint            = NULL,
    @Year             int                = NULL,
    @PageNumber       int                = 1,
    @PageSize         int                = 10,
    @Search           nvarchar(100)      = NULL,
    @SortBy           nvarchar(50)       = NULL,
    @SortDescending   bit                = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 11
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Published tinyint = 2, @GlobalRoleType tinyint = 0, @ParishRoleType tinyint = 2, @IssueFileKind tinyint = 2, @FileSource tinyint = 1;
    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @IsDiocesePortal bit = CASE WHEN @ParishId IS NULL THEN 1 ELSE 0 END;

    -- The roles the portal offers (actions 1, 2 and 6).
    DECLARE @OfferedRoles TABLE (Id int NOT NULL PRIMARY KEY, Name nvarchar(100) NOT NULL);
    IF @ActionId IN (1, 2, 6)
        INSERT INTO @OfferedRoles (Id, Name)
        SELECT r.Id, r.Name
        FROM dbo.Role AS r
        WHERE r.IsDeleted = 0
          AND ((r.RoleType = @GlobalRoleType AND r.DioceseId IS NULL AND r.ParishId IS NULL)
               OR (@IsDiocesePortal = 0 AND r.RoleType = @ParishRoleType AND r.ParishId = @ParishId));

    -- Options (6).
    IF @ActionId = 6
    BEGIN
        SELECT p.Id, p.Name, p.IsSystem
        FROM dbo.NewsletterPublication AS p
        WHERE p.IsDeleted = 0 AND (p.DioceseId IS NULL OR p.DioceseId = @DioceseId)
        ORDER BY p.Name, p.Id;

        SELECT o.Id, o.Name FROM @OfferedRoles AS o ORDER BY o.Name, o.Id;

        SELECT p.Id, p.Name
        FROM dbo.Parish AS p
        WHERE @IsDiocesePortal = 1 AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;
        RETURN;
    END

    -- The roles the caller holds (the role match of actions 4, 5 and 9).
    DECLARE @Held TABLE (RoleId int NOT NULL PRIMARY KEY);
    IF @ActionId IN (4, 5, 9)
        INSERT INTO @Held (RoleId)
        SELECT u.PrimaryRoleId FROM dbo.UserDetails AS u WHERE u.Id = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IS NOT NULL
        UNION
        SELECT ur.RoleId FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE ur.UserId = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0;

    -- Get by id (4) and file info (9): the one newsletter, when the caller may see it.
    IF @ActionId IN (4, 9)
    BEGIN
        DECLARE @VisibleId int = NULL, @Editable bit = 0;
        DECLARE @Target int = CASE WHEN @ActionId = 4 THEN @Id ELSE @NewsletterId END;

        SELECT @VisibleId = n.Id,
               @Editable = CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId) THEN 1 ELSE 0 END
        FROM dbo.Newsletter AS n
        WHERE n.Id = @Target AND n.DioceseId = @DioceseId AND n.IsDeleted = 0
          AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL
                AND (@CanManage = 1 OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now))))
               OR (@IsDiocesePortal = 0 AND n.ParishId = @ParishId
                   AND (@CanManage = 1
                        OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                            AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                                 OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id)))))
               OR (@IsDiocesePortal = 0 AND n.ParishId IS NULL
                   AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                   AND (n.AllParishes = 1 OR EXISTS (SELECT 1 FROM dbo.NewsletterParish AS np WHERE np.NewsletterId = n.Id AND np.ParishId = @ParishId))
                   AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                        OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))));

        IF @ActionId = 9
        BEGIN
            IF @Kind IS NULL
                SELECT n.CoverStoredName AS StoredName, n.CoverOriginalName AS OriginalName,
                       CASE WHEN n.CoverStoredName LIKE N'%.png' THEN N'image/png' ELSE N'image/jpeg' END AS ContentType
                FROM dbo.Newsletter AS n
                WHERE n.Id = @VisibleId AND n.CoverStoredName IS NOT NULL;
            ELSE
                SELECT f.StoredName, f.OriginalName, f.ContentType
                FROM dbo.NewsletterFile AS f
                WHERE f.NewsletterId = @VisibleId AND f.Kind = @Kind;
            RETURN;
        END

        SELECT n.Id, n.ParishId, n.PublicationId, p.Name AS PublicationName, n.Title, n.IssuePeriod, CONVERT(char(10), n.IssueDate, 23) AS IssueDate, n.ShortDescription,
               n.SourceType, n.ExternalUrl, n.CoverOriginalName, n.IsCurrent, n.Status, CONVERT(nvarchar(19), n.PublishAt, 126) + N'Z' AS PublishAt,
               CONVERT(nvarchar(19), n.ExpiresAt, 126) + N'Z' AS ExpiresAt, n.IsFeatured, n.AllParishes, CAST(CASE WHEN n.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               @Editable AS IsEditable, CAST(CASE WHEN n.CoverStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.NewsletterFile AS f WHERE f.NewsletterId = n.Id) THEN 1 ELSE 0 END AS bit) AS HasFile
        FROM dbo.Newsletter AS n
        INNER JOIN dbo.NewsletterPublication AS p ON p.Id = n.PublicationId
        WHERE n.Id = @VisibleId;

        SELECT p.Id, p.Name
        FROM dbo.NewsletterParish AS np
        INNER JOIN dbo.Parish AS p ON p.Id = np.ParishId
        WHERE np.NewsletterId = @VisibleId AND @IsDiocesePortal = 1
        ORDER BY p.Name, p.Id;

        SELECT r.Id, r.Name
        FROM dbo.NewsletterRole AS nr
        INNER JOIN dbo.Role AS r ON r.Id = nr.RoleId
        WHERE nr.NewsletterId = @VisibleId
        ORDER BY r.Name, r.Id;

        SELECT f.Id, f.Kind, f.OriginalName, f.ContentType, f.SizeBytes
        FROM dbo.NewsletterFile AS f
        WHERE f.NewsletterId = @VisibleId
        ORDER BY f.Kind, f.Id;
        RETURN;
    END

    -- List (5): the visible set as four branches (each a seek on its own index; the branches the caller's portal and @Source do not need are pruned by RECOMPILE), the page
    -- of ids first, then the columns of the page rows, then the count.
    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @Pattern nvarchar(302) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @SortKey nvarchar(20) = CASE WHEN @SortBy IN (N'title', N'status', N'publishAt', N'issueDate') THEN @SortBy ELSE N'issueDate' END;
        DECLARE @Descending bit = CASE WHEN @SortBy IN (N'title', N'status', N'publishAt', N'issueDate') THEN @SortDescending ELSE 1 END;
        DECLARE @YearFrom date = CASE WHEN @Year IS NULL THEN NULL ELSE DATEFROMPARTS(@Year, 1, 1) END;
        DECLARE @YearTo date = CASE WHEN @Year IS NULL THEN NULL ELSE DATEADD(YEAR, 1, DATEFROMPARTS(@Year, 1, 1)) END;

        WITH Visible AS
        (
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.PublishAt, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 1 AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.IsDeleted = 0
              AND (@CanManage = 1 OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)))
            UNION ALL
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.PublishAt, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 1) AND n.DioceseId = @DioceseId AND n.ParishId = @ParishId AND n.IsDeleted = 0
              AND (@CanManage = 1
                   OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                            OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))))
            UNION ALL
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.PublishAt, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 1 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))
            UNION ALL
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.PublishAt, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.NewsletterParish AS np
            INNER JOIN dbo.Newsletter AS n ON n.Id = np.NewsletterId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND np.ParishId = @ParishId
              AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 0 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))
        )
        INSERT INTO @Page (Id)
        SELECT v.Id
        FROM Visible AS v
        WHERE (@Pattern IS NULL
               OR v.Title LIKE @Pattern
               OR EXISTS (SELECT 1 FROM dbo.NewsletterPublication AS sp WHERE sp.Id = v.PublicationId AND sp.Name LIKE @Pattern)
               OR v.IssuePeriod LIKE @Pattern
               OR CONVERT(varchar(10), v.IssueDate, 101) LIKE @Pattern
               OR CASE WHEN v.IsCurrent = 1 THEN N'Current' END LIKE @Pattern
               OR CASE v.Status WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Archived' END LIKE @Pattern
               OR CASE WHEN v.IsFeatured = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern)
          AND (@PublicationId IS NULL OR v.PublicationId = @PublicationId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
          AND (@IsCurrent IS NULL OR v.IsCurrent = @IsCurrent)
          AND (@YearFrom IS NULL OR (v.IssueDate >= @YearFrom AND v.IssueDate < @YearTo))
        ORDER BY CASE WHEN @SortKey = N'title' AND @Descending = 0 THEN v.Title END ASC,
                 CASE WHEN @SortKey = N'title' AND @Descending = 1 THEN v.Title END DESC,
                 CASE WHEN @SortKey = N'publishAt' AND @Descending = 0 THEN v.PublishAt END ASC,
                 CASE WHEN @SortKey = N'publishAt' AND @Descending = 1 THEN v.PublishAt END DESC,
                 CASE WHEN @SortKey = N'status' AND @Descending = 0 THEN v.Status END ASC,
                 CASE WHEN @SortKey = N'status' AND @Descending = 1 THEN v.Status END DESC,
                 CASE WHEN @SortKey = N'issueDate' AND @Descending = 0 THEN v.IssueDate END ASC,
                 CASE WHEN @SortKey = N'issueDate' AND @Descending = 1 THEN v.IssueDate END DESC,
                 CASE WHEN @Descending = 0 THEN v.Id END ASC,
                 v.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT n.Id, n.Title, p.Name AS PublicationName, n.IssuePeriod, CONVERT(char(10), n.IssueDate, 23) AS IssueDate, n.SourceType, n.ExternalUrl,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.NewsletterFile AS f WHERE f.NewsletterId = n.Id) THEN 1 ELSE 0 END AS bit) AS HasFile,
               CAST(CASE WHEN n.CoverStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover, n.IsCurrent, n.Status,
               CONVERT(nvarchar(19), n.PublishAt, 126) + N'Z' AS PublishAt, n.IsFeatured,
               CAST(CASE WHEN n.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               CAST(CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId) THEN 1 ELSE 0 END AS bit) AS IsEditable
        FROM @Page AS pg
        INNER JOIN dbo.Newsletter AS n ON n.Id = pg.Id
        INNER JOIN dbo.NewsletterPublication AS p ON p.Id = n.PublicationId
        ORDER BY pg.RowNo;

        WITH Visible AS
        (
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 1 AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.IsDeleted = 0
              AND (@CanManage = 1 OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)))
            UNION ALL
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 1) AND n.DioceseId = @DioceseId AND n.ParishId = @ParishId AND n.IsDeleted = 0
              AND (@CanManage = 1
                   OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                            OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))))
            UNION ALL
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 1 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))
            UNION ALL
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.NewsletterParish AS np
            INNER JOIN dbo.Newsletter AS n ON n.Id = np.NewsletterId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND np.ParishId = @ParishId
              AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 0 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))
        )
        SELECT COUNT(1) AS TotalCount
        FROM Visible AS v
        WHERE (@Pattern IS NULL
               OR v.Title LIKE @Pattern
               OR EXISTS (SELECT 1 FROM dbo.NewsletterPublication AS sp WHERE sp.Id = v.PublicationId AND sp.Name LIKE @Pattern)
               OR v.IssuePeriod LIKE @Pattern
               OR CONVERT(varchar(10), v.IssueDate, 101) LIKE @Pattern
               OR CASE WHEN v.IsCurrent = 1 THEN N'Current' END LIKE @Pattern
               OR CASE v.Status WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Archived' END LIKE @Pattern
               OR CASE WHEN v.IsFeatured = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern)
          AND (@PublicationId IS NULL OR v.PublicationId = @PublicationId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
          AND (@IsCurrent IS NULL OR v.IsCurrent = @IsCurrent)
          AND (@YearFrom IS NULL OR (v.IssueDate >= @YearFrom AND v.IssueDate < @YearTo))
        OPTION (RECOMPILE);
        RETURN;
    END

    -- The actions that change an existing newsletter (2, 3, 7, 8, 10, 11): the newsletter must be a live newsletter of the caller's scope, and the caller must manage the feature.
    DECLARE @Item int = CASE WHEN @ActionId IN (2, 3, 11) THEN @Id ELSE @NewsletterId END;
    IF @ActionId IN (2, 3, 7, 8, 10, 11)
       AND (@CanManage = 0
            OR NOT EXISTS (SELECT 1 FROM dbo.Newsletter AS n
                           WHERE n.Id = @Item AND n.DioceseId = @DioceseId AND n.IsDeleted = 0
                             AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId)))
    BEGIN
        IF @ActionId = 8
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS StoredName;
        ELSE IF @ActionId IN (7, 10)
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
        ELSE
            SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE dbo.Newsletter SET IsDeleted = 1, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        DECLARE @NewFileId int;
        DECLARE @Replaced TABLE (StoredName nvarchar(100) NOT NULL);
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The newsletter row is locked so two uploads at once cannot both keep a file.
            UPDATE dbo.Newsletter SET UpdatedAt = UpdatedAt WHERE Id = @NewsletterId;

            DELETE FROM dbo.NewsletterFile OUTPUT deleted.StoredName INTO @Replaced (StoredName) WHERE NewsletterId = @NewsletterId AND Kind = @IssueFileKind;

            INSERT INTO dbo.NewsletterFile (NewsletterId, Kind, OriginalName, StoredName, ContentType, SizeBytes, CreatedBy)
            VALUES (@NewsletterId, @IssueFileKind, @OriginalName, @StoredName, @ContentType, @SizeBytes, @CallerId);
            SET @NewFileId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewFileId AS Result, (SELECT TOP (1) StoredName FROM @Replaced) AS PreviousStoredName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Newsletter WHERE Id = @NewsletterId AND Status = @Published AND SourceType = @FileSource)
        BEGIN
            SELECT -9 AS Result, CAST(NULL AS nvarchar(100)) AS StoredName;
            RETURN;
        END

        DECLARE @Removed TABLE (StoredName nvarchar(100) NOT NULL);
        DELETE FROM dbo.NewsletterFile OUTPUT deleted.StoredName INTO @Removed (StoredName) WHERE NewsletterId = @NewsletterId AND Kind = @IssueFileKind;
        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result, (SELECT TOP (1) StoredName FROM @Removed) AS StoredName;
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        DECLARE @Previous TABLE (PreviousStoredName nvarchar(100) NULL);
        IF @StoredName IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.Newsletter WHERE Id = @NewsletterId AND CoverStoredName IS NOT NULL)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
            RETURN;
        END

        UPDATE dbo.Newsletter
        SET CoverOriginalName = CASE WHEN @StoredName IS NULL THEN NULL ELSE @OriginalName END, CoverStoredName = @StoredName, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.CoverStoredName INTO @Previous (PreviousStoredName)
        WHERE Id = @NewsletterId;

        SELECT 1 AS Result, (SELECT TOP (1) PreviousStoredName FROM @Previous) AS PreviousStoredName;
        RETURN;
    END

    -- Set current (11): the other current issue of the same publication and owner (the caller's scope: the diocese, or the parish) is cleared in the same transaction.
    IF @ActionId = 11
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @CurrentPublicationId int = (SELECT PublicationId FROM dbo.Newsletter WITH (UPDLOCK) WHERE Id = @Id);
            IF ISNULL(@IsCurrent, 0) = 1
            BEGIN
                IF @IsDiocesePortal = 1
                    UPDATE dbo.Newsletter SET IsCurrent = 0, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
                    WHERE DioceseId = @DioceseId AND PublicationId = @CurrentPublicationId AND ParishId IS NULL AND IsCurrent = 1 AND IsDeleted = 0 AND Id <> @Id;
                ELSE
                    UPDATE dbo.Newsletter SET IsCurrent = 0, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
                    WHERE DioceseId = @DioceseId AND PublicationId = @CurrentPublicationId AND ParishId = @ParishId AND IsCurrent = 1 AND IsDeleted = 0 AND Id <> @Id;
            END

            UPDATE dbo.Newsletter SET IsCurrent = ISNULL(@IsCurrent, 0), UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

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

    -- Insert (1) and update (2): an insert needs the right too.
    IF @ActionId = 1 AND @CanManage = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.NewsletterPublication AS p WHERE p.Id = @PublicationId AND p.IsDeleted = 0 AND (p.DioceseId IS NULL OR p.DioceseId = @DioceseId))
    BEGIN
        SELECT -5 AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM @RoleIds AS x WHERE NOT EXISTS (SELECT 1 FROM @OfferedRoles AS o WHERE o.Id = x.Id))
    BEGIN
        SELECT -6 AS Result;
        RETURN;
    END

    DECLARE @StoreAllParishes bit = CASE WHEN @IsDiocesePortal = 1 THEN ISNULL(@AllParishes, 0) ELSE 0 END;
    IF @IsDiocesePortal = 1
       AND ((@StoreAllParishes = 0 AND NOT EXISTS (SELECT 1 FROM @ParishIds))
            OR EXISTS (SELECT 1 FROM @ParishIds AS x
                       WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = x.Id AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0)))
    BEGIN
        SELECT -7 AS Result;
        RETURN;
    END

    -- A Published File newsletter needs its file (never there on an insert).
    IF @Status = @Published AND @SourceType = @FileSource
       AND (@ActionId = 1 OR NOT EXISTS (SELECT 1 FROM dbo.NewsletterFile AS f WHERE f.NewsletterId = @Id AND f.Kind = @IssueFileKind))
    BEGIN
        SELECT -9 AS Result;
        RETURN;
    END

    -- The values a choice switches off are stored NULL (the form may still carry them).
    SET @Title = LTRIM(RTRIM(@Title));
    SET @IsCurrent = ISNULL(@IsCurrent, 0);
    IF @SourceType = @FileSource
        SET @ExternalUrl = NULL;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- At most one current issue per publication and owner: the other one is cleared first (UX_Newsletter_Current is the backstop).
        IF @IsCurrent = 1 AND @IsDiocesePortal = 1
            UPDATE dbo.Newsletter SET IsCurrent = 0, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
            WHERE DioceseId = @DioceseId AND PublicationId = @PublicationId AND ParishId IS NULL AND IsCurrent = 1 AND IsDeleted = 0 AND Id <> ISNULL(@Id, 0);
        ELSE IF @IsCurrent = 1
            UPDATE dbo.Newsletter SET IsCurrent = 0, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
            WHERE DioceseId = @DioceseId AND PublicationId = @PublicationId AND ParishId = @ParishId AND IsCurrent = 1 AND IsDeleted = 0 AND Id <> ISNULL(@Id, 0);

        IF @ActionId = 1
        BEGIN
            INSERT INTO dbo.Newsletter (DioceseId, ParishId, PublicationId, Title, IssuePeriod, IssueDate, ShortDescription, SourceType, ExternalUrl, IsCurrent, Status, PublishAt,
                                        ExpiresAt, IsFeatured, AllParishes, CreatedBy)
            VALUES (@DioceseId, @ParishId, @PublicationId, @Title, @IssuePeriod, @IssueDate, @ShortDescription, @SourceType, @ExternalUrl, @IsCurrent, @Status, @PublishAt,
                    @ExpiresAt, ISNULL(@IsFeatured, 0), @StoreAllParishes, @CallerId);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
        BEGIN
            UPDATE dbo.Newsletter
            SET PublicationId = @PublicationId, Title = @Title, IssuePeriod = @IssuePeriod, IssueDate = @IssueDate, ShortDescription = @ShortDescription, SourceType = @SourceType,
                ExternalUrl = @ExternalUrl, IsCurrent = @IsCurrent, Status = @Status, PublishAt = @PublishAt, ExpiresAt = @ExpiresAt, IsFeatured = ISNULL(@IsFeatured, 0),
                AllParishes = @StoreAllParishes, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            DELETE FROM dbo.NewsletterParish WHERE NewsletterId = @Id;
            DELETE FROM dbo.NewsletterRole WHERE NewsletterId = @Id;
        END

        IF @IsDiocesePortal = 1 AND @StoreAllParishes = 0
            INSERT INTO dbo.NewsletterParish (NewsletterId, ParishId) SELECT @Id, x.Id FROM @ParishIds AS x;

        INSERT INTO dbo.NewsletterRole (NewsletterId, RoleId) SELECT @Id, x.Id FROM @RoleIds AS x;

        COMMIT TRANSACTION;
        SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO
