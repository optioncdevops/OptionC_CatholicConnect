-- dbo.usp_Circular_Manage version 3: the Circulars grid, the acknowledgment report and the supersede picker are searched on every column they show, not only the start of the number or title.
-- Review: the list (ActionId 5) also searches the Acknowledgment text the grid shows (Diocese portal: n / m; Parish portal: Acknowledged / Pending / Overdue), the Superseded badge, and the status only where the grid shows it (Withdrawn, or an editable row).
-- ActionId 5 (list): @Search now matches, anywhere in the text and in any case, the circular number, title, category name, issued-by name, issue date as the grid shows it (MM/DD/YYYY)
-- and the status (Draft / Published / Withdrawn). The Acknowledgment column (n / m parishes, a per-row count) and the Superseded badge are not searched.
-- ActionId 12 (acknowledgment report): @Search matches the parish name, status (Acknowledged / Pending / Overdue), acknowledged-by name, acknowledged date (its UTC day, MM/DD/YYYY) and Late.
-- ActionId 13 (supersede options): @Search matches the number, title and issue date. The wildcards of the typed text are escaped, so a typed % or _ or [ is an ordinary character. The
-- page and the count of each list use the same predicate (the count of 12 now joins dbo.UserDetails like the page). Nothing else changes: the same parameters, result sets, sorting,
-- paging, visibility rules and every other ActionId as in script 167.
-- Cost: a contains-match cannot use an index seek (the earlier prefix match could). The lists stay bounded by the visible-set CTE (one diocese or parish scope) and by the targets of one
-- circular (report); check the plan on realistic volume (backend-api-standards 0.28).
-- Depends on: 167_dbo_Circular_Security.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Circular_Manage
    @ActionId                 int,
    @DioceseId                int,
    @ParishId                 int                = NULL,
    @CallerId                 int,
    @CanManage                bit                = 0,
    @Id                       int                = NULL,
    @CircularNumber           nvarchar(50)       = NULL,
    @Title                    nvarchar(200)      = NULL,
    @IssueDate                date               = NULL,
    @IssuedById               int                = NULL,
    @CategoryId               int                = NULL,
    @LanguageId               int                = NULL,
    @ShortDescription         nvarchar(500)      = NULL,
    @Content                  nvarchar(max)      = NULL,
    @EffectiveDate            date               = NULL,
    @ReadOutInstruction       nvarchar(300)      = NULL,
    @IsAcknowledgmentRequired bit                = NULL,
    @AcknowledgmentDueDate    date               = NULL,
    @SupersedesId             int                = NULL,
    @Status                   tinyint            = NULL,
    @PublishAt                datetime2(0)       = NULL,
    @ExpiresAt                datetime2(0)       = NULL,
    @IsFeatured               bit                = NULL,
    @AllParishes              bit                = NULL,
    @ParishIds                dbo.NewsIdListType READONLY,
    @RoleIds                  dbo.NewsIdListType READONLY,
    @CircularId               int                = NULL,
    @FileId                   int                = NULL,
    @Kind                     tinyint            = NULL,
    @OriginalName             nvarchar(255)      = NULL,
    @StoredName               nvarchar(100)      = NULL,
    @ContentType              nvarchar(100)      = NULL,
    @SizeBytes                int                = NULL,
    @Source                   tinyint            = NULL,
    @Year                     int                = NULL,
    @PendingAcknowledgment    bit                = NULL,
    @ExcludeId                int                = NULL,
    @PageNumber               int                = 1,
    @PageSize                 int                = 10,
    @Search                   nvarchar(100)      = NULL,
    @SortBy                   nvarchar(50)       = NULL,
    @SortDescending           bit                = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 13
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Draft tinyint = 1, @Published tinyint = 2, @Withdrawn tinyint = 3, @GlobalRoleType tinyint = 0, @ParishRoleType tinyint = 2;
    DECLARE @AttachmentKind tinyint = 1, @CircularFileKind tinyint = 2, @MaxAttachments int = 10, @MaxOptions int = 20;
    DECLARE @AcknowledgedStatus tinyint = 1, @PendingStatus tinyint = 2, @OverdueStatus tinyint = 3;
    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @Today date = CAST(@Now AS date);
    DECLARE @IsDiocesePortal bit = CASE WHEN @ParishId IS NULL THEN 1 ELSE 0 END;
    DECLARE @Pattern nvarchar(302) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    -- The longest supersede chain any walk follows (167): a walk stops there, so even a stored cycle can never raise the MAXRECURSION error; a save whose chain reaches it is
    -- refused (-4).
    DECLARE @MaxChainDepth int = 100;

    -- Acknowledgment is a matter of the main parishes (167): a sub-parish (dbo.Parish.MainParishId set) sees an all-parish diocese circular as it sees News, but it is not
    -- a target of the acknowledgment (the report and AcknowledgedCount count the main parishes), so it cannot acknowledge (11: -12) and its rows show none (4 and 5).
    DECLARE @ParishAcknowledges bit = 0;
    IF @IsDiocesePortal = 0 AND @ActionId IN (4, 5, 11)
       AND EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.MainParishId IS NULL)
        SET @ParishAcknowledges = 1;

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
        SELECT c.Id, c.Name, c.IsSystem
        FROM dbo.CircularCategory AS c
        WHERE c.IsDeleted = 0 AND (c.DioceseId IS NULL OR c.DioceseId = @DioceseId)
        ORDER BY c.Name, c.Id;

        SELECT i.Id, i.Name, i.IsSystem
        FROM dbo.CircularIssuer AS i
        WHERE i.IsDeleted = 0 AND (i.DioceseId IS NULL OR i.DioceseId = @DioceseId)
        ORDER BY i.Name, i.Id;

        SELECT l.Id, l.Name FROM dbo.Language AS l WHERE l.IsActive = 1 ORDER BY l.Name, l.Id;

        SELECT o.Id, o.Name FROM @OfferedRoles AS o ORDER BY o.Name, o.Id;

        SELECT p.Id, p.Name
        FROM dbo.Parish AS p
        WHERE @IsDiocesePortal = 1 AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;
        RETURN;
    END

    -- Supersede options (13): the circulars of the caller's owner that can be superseded by @ExcludeId (or by a new circular).
    IF @ActionId = 13
    BEGIN
        DECLARE @Above TABLE (Id int NOT NULL PRIMARY KEY);
        IF @ExcludeId IS NOT NULL AND @CanManage = 1
        BEGIN
            WITH Chain AS
            (
                SELECT s.Id, 1 AS Depth FROM dbo.Circular AS s WHERE s.SupersedesId = @ExcludeId AND s.IsDeleted = 0
                UNION ALL
                SELECT s.Id, ch.Depth + 1 FROM dbo.Circular AS s INNER JOIN Chain AS ch ON s.SupersedesId = ch.Id
                WHERE s.IsDeleted = 0 AND s.Id <> @ExcludeId AND ch.Depth < @MaxChainDepth
            )
            INSERT INTO @Above (Id) SELECT DISTINCT ch.Id FROM Chain AS ch OPTION (MAXRECURSION 1000);
        END

        SELECT TOP (@MaxOptions) c.Id, c.CircularNumber, c.Title, CONVERT(char(10), c.IssueDate, 23) AS IssueDate
        FROM dbo.Circular AS c
        WHERE @CanManage = 1 AND c.DioceseId = @DioceseId AND c.IsDeleted = 0
          AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL) OR (@IsDiocesePortal = 0 AND c.ParishId = @ParishId))
          AND (@ExcludeId IS NULL OR c.Id <> @ExcludeId)
          AND (@Pattern IS NULL OR c.CircularNumber LIKE @Pattern OR c.Title LIKE @Pattern OR CONVERT(varchar(10), c.IssueDate, 101) LIKE @Pattern)
          AND NOT EXISTS (SELECT 1 FROM dbo.Circular AS s WHERE s.SupersedesId = c.Id AND s.IsDeleted = 0 AND (@ExcludeId IS NULL OR s.Id <> @ExcludeId))
          AND NOT EXISTS (SELECT 1 FROM @Above AS a WHERE a.Id = c.Id)
        ORDER BY c.IssueDate DESC, c.Id DESC
        OPTION (RECOMPILE);
        RETURN;
    END

    -- The roles the caller holds (the role match of actions 4, 5, 9 and 11).
    DECLARE @Held TABLE (RoleId int NOT NULL PRIMARY KEY);
    IF @ActionId IN (4, 5, 9, 11)
        INSERT INTO @Held (RoleId)
        SELECT u.PrimaryRoleId FROM dbo.UserDetails AS u WHERE u.Id = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IS NOT NULL
        UNION
        SELECT ur.RoleId FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE ur.UserId = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0;

    -- The target parishes of a diocese circular with their acknowledgment (the summary of action 4 and the report of action 12, Diocese portal managers only).
    DECLARE @Targets TABLE (ParishId int NOT NULL PRIMARY KEY, ParishName nvarchar(250) NOT NULL, Status tinyint NOT NULL, AcknowledgedAt datetime2(0) NULL, AcknowledgedBy int NULL, IsLate bit NOT NULL);
    DECLARE @ReportId int = NULL, @ReportAll bit = 0, @ReportDue date = NULL;

    -- Get by id (4), file info (9) and acknowledge (11): the one circular, when the caller may see it.
    IF @ActionId IN (4, 9, 11)
    BEGIN
        DECLARE @VisibleId int = NULL, @Editable bit = 0;
        DECLARE @Target int = CASE WHEN @ActionId = 4 THEN @Id ELSE @CircularId END;

        SELECT @VisibleId = c.Id,
               @Editable = CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL) OR c.ParishId = @ParishId) THEN 1 ELSE 0 END
        FROM dbo.Circular AS c
        WHERE c.Id = @Target AND c.DioceseId = @DioceseId AND c.IsDeleted = 0
          AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL
                AND (@CanManage = 1 OR (c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now))))
               OR (@IsDiocesePortal = 0 AND c.ParishId = @ParishId
                   AND (@CanManage = 1
                        OR (c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
                            AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                                 OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id)))))
               OR (@IsDiocesePortal = 0 AND c.ParishId IS NULL
                   AND c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
                   AND (c.AllParishes = 1 OR EXISTS (SELECT 1 FROM dbo.CircularParish AS cp WHERE cp.CircularId = c.Id AND cp.ParishId = @ParishId))
                   AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                        OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id))));

        IF @ActionId = 9
        BEGIN
            SELECT f.StoredName, f.OriginalName, f.ContentType
            FROM dbo.CircularFile AS f
            WHERE f.CircularId = @VisibleId
              AND ((ISNULL(@Kind, @AttachmentKind) = @CircularFileKind AND f.Kind = @CircularFileKind)
                   OR (ISNULL(@Kind, @AttachmentKind) = @AttachmentKind AND f.Kind = @AttachmentKind AND f.Id = @FileId));
            RETURN;
        END

        IF @ActionId = 11
        BEGIN
            IF @IsDiocesePortal = 1 OR @CanManage = 0 OR @VisibleId IS NULL
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END

            IF @ParishAcknowledges = 0
               OR NOT EXISTS (SELECT 1 FROM dbo.Circular WHERE Id = @VisibleId AND ParishId IS NULL AND IsAcknowledgmentRequired = 1 AND Status = @Published)
            BEGIN
                SELECT -12 AS Result;
                RETURN;
            END

            BEGIN TRY
                INSERT INTO dbo.CircularAcknowledgment (CircularId, ParishId, AcknowledgedBy, AcknowledgedAt)
                SELECT @VisibleId, @ParishId, @CallerId, @Now
                WHERE NOT EXISTS (SELECT 1 FROM dbo.CircularAcknowledgment WITH (UPDLOCK, HOLDLOCK) WHERE CircularId = @VisibleId AND ParishId = @ParishId);
                SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -11 END AS Result;
            END TRY
            BEGIN CATCH
                IF ERROR_NUMBER() IN (2601, 2627)
                BEGIN
                    SELECT -11 AS Result;
                    RETURN;
                END;

                THROW;
            END CATCH
            RETURN;
        END

        SELECT @ReportId = c.Id, @ReportAll = c.AllParishes, @ReportDue = c.AcknowledgmentDueDate
        FROM dbo.Circular AS c
        WHERE c.Id = @VisibleId AND @IsDiocesePortal = 1 AND @CanManage = 1 AND c.ParishId IS NULL AND c.IsAcknowledgmentRequired = 1;
    END

    -- Acknowledgment report (12): a live diocese circular of the diocese that requires acknowledgment, for a Diocese portal manager.
    IF @ActionId = 12
        SELECT @ReportId = c.Id, @ReportAll = c.AllParishes, @ReportDue = c.AcknowledgmentDueDate
        FROM dbo.Circular AS c
        WHERE c.Id = @CircularId AND c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.IsDeleted = 0 AND c.IsAcknowledgmentRequired = 1
          AND @IsDiocesePortal = 1 AND @CanManage = 1;

    IF @ReportId IS NOT NULL
        INSERT INTO @Targets (ParishId, ParishName, Status, AcknowledgedAt, AcknowledgedBy, IsLate)
        SELECT t.Id, t.Name,
               CASE WHEN a.CircularId IS NOT NULL THEN @AcknowledgedStatus WHEN @ReportDue < @Today THEN @OverdueStatus ELSE @PendingStatus END,
               a.AcknowledgedAt, a.AcknowledgedBy,
               CAST(CASE WHEN a.CircularId IS NOT NULL AND CAST(a.AcknowledgedAt AS date) > @ReportDue THEN 1 ELSE 0 END AS bit)
        FROM (SELECT p.Id, p.Name FROM dbo.Parish AS p WHERE @ReportAll = 1 AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
              UNION ALL
              SELECT p.Id, p.Name FROM dbo.CircularParish AS cp INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId WHERE @ReportAll = 0 AND cp.CircularId = @ReportId AND p.IsDeleted = 0) AS t
        LEFT JOIN dbo.CircularAcknowledgment AS a ON a.CircularId = @ReportId AND a.ParishId = t.Id;

    IF @ActionId = 4
    BEGIN
        SELECT c.Id, c.ParishId, c.CircularNumber, c.Title, CONVERT(char(10), c.IssueDate, 23) AS IssueDate, c.IssuedById, i.Name AS IssuedByName, c.CategoryId,
               g.Name AS CategoryName, c.LanguageId, l.Name AS LanguageName, c.ShortDescription, c.Content, CONVERT(char(10), c.EffectiveDate, 23) AS EffectiveDate,
               c.ReadOutInstruction,
               CAST(CASE WHEN @IsDiocesePortal = 0 AND @ParishAcknowledges = 0 THEN 0 ELSE c.IsAcknowledgmentRequired END AS bit) AS IsAcknowledgmentRequired,
               CASE WHEN @IsDiocesePortal = 0 AND @ParishAcknowledges = 0 THEN NULL ELSE CONVERT(char(10), c.AcknowledgmentDueDate, 23) END AS AcknowledgmentDueDate, c.SupersedesId,
               sp.CircularNumber AS SupersedesNumber, sb.Id AS SupersededById, sb.CircularNumber AS SupersededByNumber,
               CAST(CASE WHEN sb.Id IS NULL THEN 0 ELSE 1 END AS bit) AS IsSuperseded, c.Status, CONVERT(nvarchar(19), c.PublishAt, 126) + N'Z' AS PublishAt,
               CONVERT(nvarchar(19), c.ExpiresAt, 126) + N'Z' AS ExpiresAt, c.IsFeatured, c.AllParishes, CAST(CASE WHEN c.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               @Editable AS IsEditable,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.CircularFile AS f WHERE f.CircularId = c.Id AND f.Kind = @CircularFileKind) THEN 1 ELSE 0 END AS bit) AS HasFile
        FROM dbo.Circular AS c
        INNER JOIN dbo.CircularIssuer AS i ON i.Id = c.IssuedById
        INNER JOIN dbo.CircularCategory AS g ON g.Id = c.CategoryId
        LEFT JOIN dbo.Language AS l ON l.Id = c.LanguageId
        LEFT JOIN dbo.Circular AS sp ON sp.Id = c.SupersedesId AND sp.IsDeleted = 0
        -- The superseding circular only when the caller may open it (167): a manager of the owner sees its own Published one, a reader one that is live for it (the
        -- publish window, the parish targeting, the role match), exactly as the visibility of the circular itself.
        OUTER APPLY (SELECT s.Id, s.CircularNumber FROM dbo.Circular AS s
                     WHERE s.SupersedesId = c.Id AND s.DioceseId = @DioceseId AND s.IsDeleted = 0 AND s.Status = @Published AND s.PublishAt <= @Now
                       AND ((@CanManage = 1 AND ((@IsDiocesePortal = 1 AND s.ParishId IS NULL) OR (@IsDiocesePortal = 0 AND s.ParishId = @ParishId)))
                            OR ((s.ExpiresAt IS NULL OR s.ExpiresAt > @Now)
                                AND ((@IsDiocesePortal = 1 AND s.ParishId IS NULL)
                                     OR (@IsDiocesePortal = 0
                                         AND (s.ParishId = @ParishId
                                              OR (s.ParishId IS NULL
                                                  AND (s.AllParishes = 1 OR EXISTS (SELECT 1 FROM dbo.CircularParish AS sx WHERE sx.CircularId = s.Id AND sx.ParishId = @ParishId))))
                                         AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS sr WHERE sr.CircularId = s.Id)
                                              OR EXISTS (SELECT 1 FROM dbo.CircularRole AS sr INNER JOIN @Held AS h ON h.RoleId = sr.RoleId WHERE sr.CircularId = s.Id))))))) AS sb
        WHERE c.Id = @VisibleId;

        SELECT p.Id, p.Name
        FROM dbo.CircularParish AS cp
        INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId
        WHERE cp.CircularId = @VisibleId AND @IsDiocesePortal = 1
        ORDER BY p.Name, p.Id;

        SELECT r.Id, r.Name
        FROM dbo.CircularRole AS cr
        INNER JOIN dbo.Role AS r ON r.Id = cr.RoleId
        WHERE cr.CircularId = @VisibleId
        ORDER BY r.Name, r.Id;

        SELECT f.Id, f.Kind, f.OriginalName, f.ContentType, f.SizeBytes
        FROM dbo.CircularFile AS f
        WHERE f.CircularId = @VisibleId
        ORDER BY f.Kind DESC, f.Id;

        SELECT CONVERT(nvarchar(19), a.AcknowledgedAt, 126) + N'Z' AS AcknowledgedAt,
               CASE WHEN u.Id IS NULL THEN NULL ELSE LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) END AS AcknowledgedByName
        FROM dbo.CircularAcknowledgment AS a
        LEFT JOIN dbo.UserDetails AS u ON u.Id = a.AcknowledgedBy
        WHERE a.CircularId = @VisibleId AND @IsDiocesePortal = 0 AND @ParishAcknowledges = 1 AND a.ParishId = @ParishId;

        SELECT COUNT(1) AS Total, ISNULL(SUM(CASE WHEN t.Status = @AcknowledgedStatus THEN 1 ELSE 0 END), 0) AS Acknowledged,
               ISNULL(SUM(CASE WHEN t.Status = @PendingStatus THEN 1 ELSE 0 END), 0) AS Pending, ISNULL(SUM(CASE WHEN t.Status = @OverdueStatus THEN 1 ELSE 0 END), 0) AS Overdue
        FROM @Targets AS t
        HAVING @ReportId IS NOT NULL;
        RETURN;
    END

    IF @ActionId = 12
    BEGIN
        DECLARE @ReportSort nvarchar(20) = CASE WHEN @SortBy = N'acknowledgedAt' THEN N'acknowledgedAt' ELSE N'parishName' END;

        SELECT COUNT(1) AS Total, ISNULL(SUM(CASE WHEN t.Status = @AcknowledgedStatus THEN 1 ELSE 0 END), 0) AS Acknowledged,
               ISNULL(SUM(CASE WHEN t.Status = @PendingStatus THEN 1 ELSE 0 END), 0) AS Pending, ISNULL(SUM(CASE WHEN t.Status = @OverdueStatus THEN 1 ELSE 0 END), 0) AS Overdue
        FROM @Targets AS t
        HAVING @ReportId IS NOT NULL;

        SELECT t.ParishId, t.ParishName, t.Status,
               CASE WHEN u.Id IS NULL THEN NULL ELSE LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) END AS AcknowledgedByName,
               CONVERT(nvarchar(19), t.AcknowledgedAt, 126) + N'Z' AS AcknowledgedAt, t.IsLate
        FROM @Targets AS t
        LEFT JOIN dbo.UserDetails AS u ON u.Id = t.AcknowledgedBy
        WHERE (@Pattern IS NULL
               OR t.ParishName LIKE @Pattern
               OR CASE t.Status WHEN 1 THEN N'Acknowledged' WHEN 2 THEN N'Pending' WHEN 3 THEN N'Overdue' END LIKE @Pattern
               OR LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) LIKE @Pattern
               OR CONVERT(varchar(10), t.AcknowledgedAt, 101) LIKE @Pattern
               OR CASE WHEN t.IsLate = 1 THEN N'Late' END LIKE @Pattern) AND (@Status IS NULL OR t.Status = @Status)
        ORDER BY CASE WHEN @ReportSort = N'parishName' AND @SortDescending = 0 THEN t.ParishName END ASC,
                 CASE WHEN @ReportSort = N'parishName' AND @SortDescending = 1 THEN t.ParishName END DESC,
                 CASE WHEN @ReportSort = N'acknowledgedAt' AND @SortDescending = 0 THEN t.AcknowledgedAt END ASC,
                 CASE WHEN @ReportSort = N'acknowledgedAt' AND @SortDescending = 1 THEN t.AcknowledgedAt END DESC,
                 t.ParishId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount
        FROM @Targets AS t
        LEFT JOIN dbo.UserDetails AS u ON u.Id = t.AcknowledgedBy
        WHERE (@Pattern IS NULL
               OR t.ParishName LIKE @Pattern
               OR CASE t.Status WHEN 1 THEN N'Acknowledged' WHEN 2 THEN N'Pending' WHEN 3 THEN N'Overdue' END LIKE @Pattern
               OR LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) LIKE @Pattern
               OR CONVERT(varchar(10), t.AcknowledgedAt, 101) LIKE @Pattern
               OR CASE WHEN t.IsLate = 1 THEN N'Late' END LIKE @Pattern) AND (@Status IS NULL OR t.Status = @Status);
        RETURN;
    END

    -- List (5): the visible set as four branches (each a seek on its own index; the branches the caller's portal and @Source do not need are pruned by RECOMPILE), the page
    -- of ids first, then the columns of the page rows, then the count.
    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @SortKey nvarchar(20) = CASE WHEN @SortBy IN (N'number', N'title', N'status', N'publishAt', N'issueDate') THEN @SortBy ELSE N'issueDate' END;
        DECLARE @Descending bit = CASE WHEN @SortBy IN (N'number', N'title', N'status', N'publishAt', N'issueDate') THEN @SortDescending ELSE 1 END;
        DECLARE @YearFrom date = CASE WHEN @Year IS NULL THEN NULL ELSE DATEFROMPARTS(@Year, 1, 1) END;
        DECLARE @YearTo date = CASE WHEN @Year IS NULL THEN NULL ELSE DATEADD(YEAR, 1, DATEFROMPARTS(@Year, 1, 1)) END;
        DECLARE @Pending bit = CASE WHEN @IsDiocesePortal = 0 AND @PendingAcknowledgment = 1 THEN 1 ELSE 0 END;
        DECLARE @LiveParishes int = CASE WHEN @IsDiocesePortal = 1
                                         THEN (SELECT COUNT(1) FROM dbo.Parish AS p WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0) END;

        WITH Visible AS
        (
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.PublishAt, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured, c.ParishId, c.AllParishes, c.IsAcknowledgmentRequired, c.AcknowledgmentDueDate
            FROM dbo.Circular AS c
            WHERE @IsDiocesePortal = 1 AND c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.IsDeleted = 0
              AND (@CanManage = 1 OR (c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)))
            UNION ALL
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.PublishAt, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured, c.ParishId, c.AllParishes, c.IsAcknowledgmentRequired, c.AcknowledgmentDueDate
            FROM dbo.Circular AS c
            WHERE @IsDiocesePortal = 0 AND @Pending = 0 AND ISNULL(@Source, 0) IN (0, 1) AND c.DioceseId = @DioceseId AND c.ParishId = @ParishId AND c.IsDeleted = 0
              AND (@CanManage = 1
                   OR (c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                            OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id))))
            UNION ALL
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.PublishAt, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured, c.ParishId, c.AllParishes, c.IsAcknowledgmentRequired, c.AcknowledgmentDueDate
            FROM dbo.Circular AS c
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.AllParishes = 1 AND c.IsDeleted = 0
              AND c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
              AND (@Pending = 0 OR (@ParishAcknowledges = 1 AND c.IsAcknowledgmentRequired = 1 AND c.Status = @Published
                                    AND NOT EXISTS (SELECT 1 FROM dbo.CircularAcknowledgment AS a WHERE a.CircularId = c.Id AND a.ParishId = @ParishId)))
              AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                   OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id))
            UNION ALL
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.PublishAt, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured, c.ParishId, c.AllParishes, c.IsAcknowledgmentRequired, c.AcknowledgmentDueDate
            FROM dbo.CircularParish AS cp
            INNER JOIN dbo.Circular AS c ON c.Id = cp.CircularId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND cp.ParishId = @ParishId
              AND c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.AllParishes = 0 AND c.IsDeleted = 0
              AND c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
              AND (@Pending = 0 OR (@ParishAcknowledges = 1 AND c.IsAcknowledgmentRequired = 1 AND c.Status = @Published
                                    AND NOT EXISTS (SELECT 1 FROM dbo.CircularAcknowledgment AS a WHERE a.CircularId = c.Id AND a.ParishId = @ParishId)))
              AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                   OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id))
        )
        INSERT INTO @Page (Id)
        SELECT v.Id
        FROM Visible AS v
        CROSS APPLY (SELECT CAST(CASE WHEN @IsDiocesePortal = 1 THEN
                                         CASE WHEN v.IsAcknowledgmentRequired = 1
                                              THEN CONCAT((SELECT COUNT(1) FROM dbo.CircularAcknowledgment AS a INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId
                                                           WHERE a.CircularId = v.Id AND p.IsDeleted = 0
                                                             AND ((v.AllParishes = 1 AND p.MainParishId IS NULL) OR EXISTS (SELECT 1 FROM dbo.CircularParish AS cp WHERE cp.CircularId = v.Id AND cp.ParishId = p.Id))),
                                                           N' / ',
                                                           CASE WHEN v.AllParishes = 1 THEN @LiveParishes
                                                                ELSE (SELECT COUNT(1) FROM dbo.CircularParish AS cp INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId WHERE cp.CircularId = v.Id AND p.IsDeleted = 0) END) END
                                         WHEN @ParishAcknowledges = 0 OR v.ParishId IS NOT NULL OR v.IsAcknowledgmentRequired = 0 THEN NULL
                                         WHEN EXISTS (SELECT 1 FROM dbo.CircularAcknowledgment AS a WHERE a.CircularId = v.Id AND a.ParishId = @ParishId) THEN N'Acknowledged'
                                         WHEN v.Status <> @Published THEN NULL
                                         WHEN v.AcknowledgmentDueDate < @Today THEN N'Overdue'
                                         ELSE N'Pending' END AS nvarchar(40)) AS AckText,
                                    CASE WHEN EXISTS (SELECT 1 FROM dbo.Circular AS s
                                                      WHERE s.SupersedesId = v.Id AND s.DioceseId = @DioceseId AND s.IsDeleted = 0 AND s.Status = @Published AND s.PublishAt <= @Now
                                                        AND ((@CanManage = 1 AND ((@IsDiocesePortal = 1 AND s.ParishId IS NULL) OR (@IsDiocesePortal = 0 AND s.ParishId = @ParishId)))
                                                             OR ((s.ExpiresAt IS NULL OR s.ExpiresAt > @Now)
                                                                 AND ((@IsDiocesePortal = 1 AND s.ParishId IS NULL)
                                                                      OR (@IsDiocesePortal = 0
                                                                          AND (s.ParishId = @ParishId
                                                                               OR (s.ParishId IS NULL
                                                                                   AND (s.AllParishes = 1
                                                                                        OR EXISTS (SELECT 1 FROM dbo.CircularParish AS sx WHERE sx.CircularId = s.Id AND sx.ParishId = @ParishId))))
                                                                          AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS sr WHERE sr.CircularId = s.Id)
                                                                               OR EXISTS (SELECT 1 FROM dbo.CircularRole AS sr INNER JOIN @Held AS h ON h.RoleId = sr.RoleId WHERE sr.CircularId = s.Id))))))) THEN N'Superseded' END AS SupText) AS d
        WHERE (@Pattern IS NULL
               OR v.CircularNumber LIKE @Pattern
               OR v.Title LIKE @Pattern
               OR EXISTS (SELECT 1 FROM dbo.CircularCategory AS sg WHERE sg.Id = v.CategoryId AND sg.Name LIKE @Pattern)
               OR EXISTS (SELECT 1 FROM dbo.CircularIssuer AS si WHERE si.Id = v.IssuedById AND si.Name LIKE @Pattern)
               OR CONVERT(varchar(10), v.IssueDate, 101) LIKE @Pattern
               OR (CASE v.Status WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Withdrawn' END LIKE @Pattern
                   AND (v.Status = 3 OR (@CanManage = 1 AND ((@IsDiocesePortal = 1 AND v.ParishId IS NULL) OR v.ParishId = @ParishId))))
               OR d.SupText LIKE @Pattern
               OR d.AckText LIKE @Pattern)
          AND (@CategoryId IS NULL OR v.CategoryId = @CategoryId)
          AND (@IssuedById IS NULL OR v.IssuedById = @IssuedById)
          AND (@LanguageId IS NULL OR v.LanguageId = @LanguageId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
          AND (@YearFrom IS NULL OR (v.IssueDate >= @YearFrom AND v.IssueDate < @YearTo))
        ORDER BY CASE WHEN @SortKey = N'number' AND @Descending = 0 THEN v.CircularNumber END ASC,
                 CASE WHEN @SortKey = N'number' AND @Descending = 1 THEN v.CircularNumber END DESC,
                 CASE WHEN @SortKey = N'title' AND @Descending = 0 THEN v.Title END ASC,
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

        SELECT c.Id, c.CircularNumber, c.Title, g.Name AS CategoryName, i.Name AS IssuedByName, l.Name AS LanguageName, CONVERT(char(10), c.IssueDate, 23) AS IssueDate,
               CONVERT(char(10), c.EffectiveDate, 23) AS EffectiveDate, c.Status, CONVERT(nvarchar(19), c.PublishAt, 126) + N'Z' AS PublishAt, c.IsFeatured,
               CAST(CASE WHEN c.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               CAST(CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL) OR c.ParishId = @ParishId) THEN 1 ELSE 0 END AS bit) AS IsEditable,
               -- Superseded only by a circular the caller may open (167; the rule of action 4).
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Circular AS s
                                      WHERE s.SupersedesId = c.Id AND s.DioceseId = @DioceseId AND s.IsDeleted = 0 AND s.Status = @Published AND s.PublishAt <= @Now
                                        AND ((@CanManage = 1 AND ((@IsDiocesePortal = 1 AND s.ParishId IS NULL) OR (@IsDiocesePortal = 0 AND s.ParishId = @ParishId)))
                                             OR ((s.ExpiresAt IS NULL OR s.ExpiresAt > @Now)
                                                 AND ((@IsDiocesePortal = 1 AND s.ParishId IS NULL)
                                                      OR (@IsDiocesePortal = 0
                                                          AND (s.ParishId = @ParishId
                                                               OR (s.ParishId IS NULL
                                                                   AND (s.AllParishes = 1
                                                                        OR EXISTS (SELECT 1 FROM dbo.CircularParish AS sx WHERE sx.CircularId = s.Id AND sx.ParishId = @ParishId))))
                                                          AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS sr WHERE sr.CircularId = s.Id)
                                                               OR EXISTS (SELECT 1 FROM dbo.CircularRole AS sr INNER JOIN @Held AS h ON h.RoleId = sr.RoleId WHERE sr.CircularId = s.Id)))))))
                         THEN 1 ELSE 0 END AS bit) AS IsSuperseded,
               CAST(CASE WHEN @IsDiocesePortal = 0 AND @ParishAcknowledges = 0 THEN 0 ELSE c.IsAcknowledgmentRequired END AS bit) AS IsAcknowledgmentRequired,
               CASE WHEN @IsDiocesePortal = 0 AND @ParishAcknowledges = 0 THEN NULL ELSE CONVERT(char(10), c.AcknowledgmentDueDate, 23) END AS AcknowledgmentDueDate,
               pa.AcknowledgedAt,
               CAST(CASE WHEN @IsDiocesePortal = 1 OR @ParishAcknowledges = 0 OR c.ParishId IS NOT NULL OR c.IsAcknowledgmentRequired = 0 THEN 0
                         WHEN pa.AcknowledgedAt IS NOT NULL THEN @AcknowledgedStatus
                         WHEN c.Status <> @Published THEN 0
                         WHEN c.AcknowledgmentDueDate < @Today THEN @OverdueStatus
                         ELSE @PendingStatus END AS tinyint) AS AcknowledgmentStatus,
               CASE WHEN @IsDiocesePortal = 1 AND c.IsAcknowledgmentRequired = 1
                    THEN (SELECT COUNT(1) FROM dbo.CircularAcknowledgment AS a INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId
                          WHERE a.CircularId = c.Id AND p.IsDeleted = 0
                            AND ((c.AllParishes = 1 AND p.MainParishId IS NULL) OR EXISTS (SELECT 1 FROM dbo.CircularParish AS cp WHERE cp.CircularId = c.Id AND cp.ParishId = p.Id))) END AS AcknowledgedCount,
               CASE WHEN @IsDiocesePortal = 1 AND c.IsAcknowledgmentRequired = 1
                    THEN CASE WHEN c.AllParishes = 1 THEN @LiveParishes
                              ELSE (SELECT COUNT(1) FROM dbo.CircularParish AS cp INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId WHERE cp.CircularId = c.Id AND p.IsDeleted = 0) END END AS TargetCount
        FROM @Page AS pg
        INNER JOIN dbo.Circular AS c ON c.Id = pg.Id
        INNER JOIN dbo.CircularIssuer AS i ON i.Id = c.IssuedById
        INNER JOIN dbo.CircularCategory AS g ON g.Id = c.CategoryId
        LEFT JOIN dbo.Language AS l ON l.Id = c.LanguageId
        OUTER APPLY (SELECT CONVERT(nvarchar(19), a.AcknowledgedAt, 126) + N'Z' AS AcknowledgedAt FROM dbo.CircularAcknowledgment AS a
                     WHERE @IsDiocesePortal = 0 AND @ParishAcknowledges = 1 AND a.CircularId = c.Id AND a.ParishId = @ParishId) AS pa
        ORDER BY pg.RowNo;

        WITH Visible AS
        (
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured, c.ParishId, c.AllParishes, c.IsAcknowledgmentRequired, c.AcknowledgmentDueDate
            FROM dbo.Circular AS c
            WHERE @IsDiocesePortal = 1 AND c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.IsDeleted = 0
              AND (@CanManage = 1 OR (c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)))
            UNION ALL
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured, c.ParishId, c.AllParishes, c.IsAcknowledgmentRequired, c.AcknowledgmentDueDate
            FROM dbo.Circular AS c
            WHERE @IsDiocesePortal = 0 AND @Pending = 0 AND ISNULL(@Source, 0) IN (0, 1) AND c.DioceseId = @DioceseId AND c.ParishId = @ParishId AND c.IsDeleted = 0
              AND (@CanManage = 1
                   OR (c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                            OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id))))
            UNION ALL
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured, c.ParishId, c.AllParishes, c.IsAcknowledgmentRequired, c.AcknowledgmentDueDate
            FROM dbo.Circular AS c
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.AllParishes = 1 AND c.IsDeleted = 0
              AND c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
              AND (@Pending = 0 OR (@ParishAcknowledges = 1 AND c.IsAcknowledgmentRequired = 1 AND c.Status = @Published
                                    AND NOT EXISTS (SELECT 1 FROM dbo.CircularAcknowledgment AS a WHERE a.CircularId = c.Id AND a.ParishId = @ParishId)))
              AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                   OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id))
            UNION ALL
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured, c.ParishId, c.AllParishes, c.IsAcknowledgmentRequired, c.AcknowledgmentDueDate
            FROM dbo.CircularParish AS cp
            INNER JOIN dbo.Circular AS c ON c.Id = cp.CircularId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND cp.ParishId = @ParishId
              AND c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.AllParishes = 0 AND c.IsDeleted = 0
              AND c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
              AND (@Pending = 0 OR (@ParishAcknowledges = 1 AND c.IsAcknowledgmentRequired = 1 AND c.Status = @Published
                                    AND NOT EXISTS (SELECT 1 FROM dbo.CircularAcknowledgment AS a WHERE a.CircularId = c.Id AND a.ParishId = @ParishId)))
              AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                   OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id))
        )
        SELECT COUNT(1) AS TotalCount
        FROM Visible AS v
        CROSS APPLY (SELECT CAST(CASE WHEN @IsDiocesePortal = 1 THEN
                                         CASE WHEN v.IsAcknowledgmentRequired = 1
                                              THEN CONCAT((SELECT COUNT(1) FROM dbo.CircularAcknowledgment AS a INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId
                                                           WHERE a.CircularId = v.Id AND p.IsDeleted = 0
                                                             AND ((v.AllParishes = 1 AND p.MainParishId IS NULL) OR EXISTS (SELECT 1 FROM dbo.CircularParish AS cp WHERE cp.CircularId = v.Id AND cp.ParishId = p.Id))),
                                                           N' / ',
                                                           CASE WHEN v.AllParishes = 1 THEN @LiveParishes
                                                                ELSE (SELECT COUNT(1) FROM dbo.CircularParish AS cp INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId WHERE cp.CircularId = v.Id AND p.IsDeleted = 0) END) END
                                         WHEN @ParishAcknowledges = 0 OR v.ParishId IS NOT NULL OR v.IsAcknowledgmentRequired = 0 THEN NULL
                                         WHEN EXISTS (SELECT 1 FROM dbo.CircularAcknowledgment AS a WHERE a.CircularId = v.Id AND a.ParishId = @ParishId) THEN N'Acknowledged'
                                         WHEN v.Status <> @Published THEN NULL
                                         WHEN v.AcknowledgmentDueDate < @Today THEN N'Overdue'
                                         ELSE N'Pending' END AS nvarchar(40)) AS AckText,
                                    CASE WHEN EXISTS (SELECT 1 FROM dbo.Circular AS s
                                                      WHERE s.SupersedesId = v.Id AND s.DioceseId = @DioceseId AND s.IsDeleted = 0 AND s.Status = @Published AND s.PublishAt <= @Now
                                                        AND ((@CanManage = 1 AND ((@IsDiocesePortal = 1 AND s.ParishId IS NULL) OR (@IsDiocesePortal = 0 AND s.ParishId = @ParishId)))
                                                             OR ((s.ExpiresAt IS NULL OR s.ExpiresAt > @Now)
                                                                 AND ((@IsDiocesePortal = 1 AND s.ParishId IS NULL)
                                                                      OR (@IsDiocesePortal = 0
                                                                          AND (s.ParishId = @ParishId
                                                                               OR (s.ParishId IS NULL
                                                                                   AND (s.AllParishes = 1
                                                                                        OR EXISTS (SELECT 1 FROM dbo.CircularParish AS sx WHERE sx.CircularId = s.Id AND sx.ParishId = @ParishId))))
                                                                          AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS sr WHERE sr.CircularId = s.Id)
                                                                               OR EXISTS (SELECT 1 FROM dbo.CircularRole AS sr INNER JOIN @Held AS h ON h.RoleId = sr.RoleId WHERE sr.CircularId = s.Id))))))) THEN N'Superseded' END AS SupText) AS d
        WHERE (@Pattern IS NULL
               OR v.CircularNumber LIKE @Pattern
               OR v.Title LIKE @Pattern
               OR EXISTS (SELECT 1 FROM dbo.CircularCategory AS sg WHERE sg.Id = v.CategoryId AND sg.Name LIKE @Pattern)
               OR EXISTS (SELECT 1 FROM dbo.CircularIssuer AS si WHERE si.Id = v.IssuedById AND si.Name LIKE @Pattern)
               OR CONVERT(varchar(10), v.IssueDate, 101) LIKE @Pattern
               OR (CASE v.Status WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Withdrawn' END LIKE @Pattern
                   AND (v.Status = 3 OR (@CanManage = 1 AND ((@IsDiocesePortal = 1 AND v.ParishId IS NULL) OR v.ParishId = @ParishId))))
               OR d.SupText LIKE @Pattern
               OR d.AckText LIKE @Pattern)
          AND (@CategoryId IS NULL OR v.CategoryId = @CategoryId)
          AND (@IssuedById IS NULL OR v.IssuedById = @IssuedById)
          AND (@LanguageId IS NULL OR v.LanguageId = @LanguageId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
          AND (@YearFrom IS NULL OR (v.IssueDate >= @YearFrom AND v.IssueDate < @YearTo))
        OPTION (RECOMPILE);
        RETURN;
    END

    -- The actions that change an existing circular (2, 3, 7, 8, 10): the circular must be a live circular of the caller's scope, and the caller must manage the feature.
    DECLARE @Item int = CASE WHEN @ActionId IN (2, 3, 10) THEN @Id ELSE @CircularId END;
    IF @ActionId IN (2, 3, 7, 8, 10)
       AND (@CanManage = 0
            OR NOT EXISTS (SELECT 1 FROM dbo.Circular AS c
                           WHERE c.Id = @Item AND c.DioceseId = @DioceseId AND c.IsDeleted = 0
                             AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL) OR c.ParishId = @ParishId)))
    BEGIN
        IF @ActionId = 8
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS StoredName;
        ELSE IF @ActionId = 7
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
        ELSE
            SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE dbo.Circular SET IsDeleted = 1, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        DECLARE @NewFileId int;
        DECLARE @Replaced TABLE (StoredName nvarchar(100) NOT NULL);
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The circular row is locked so two uploads at once cannot both pass the count or both keep a circular file.
            UPDATE dbo.Circular SET UpdatedAt = UpdatedAt WHERE Id = @CircularId;

            IF @Kind = @AttachmentKind AND (SELECT COUNT(1) FROM dbo.CircularFile WHERE CircularId = @CircularId AND Kind = @AttachmentKind) >= @MaxAttachments
            BEGIN
                COMMIT TRANSACTION;   -- nothing was changed; a COMMIT (not a ROLLBACK) keeps the procedure usable inside a caller's transaction
                SELECT -8 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
                RETURN;
            END

            IF @Kind = @CircularFileKind
                DELETE FROM dbo.CircularFile OUTPUT deleted.StoredName INTO @Replaced (StoredName) WHERE CircularId = @CircularId AND Kind = @CircularFileKind;

            INSERT INTO dbo.CircularFile (CircularId, Kind, OriginalName, StoredName, ContentType, SizeBytes, CreatedBy)
            VALUES (@CircularId, @Kind, @OriginalName, @StoredName, @ContentType, @SizeBytes, @CallerId);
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
        IF ISNULL(@Kind, @AttachmentKind) = @CircularFileKind AND EXISTS (SELECT 1 FROM dbo.Circular WHERE Id = @CircularId AND Status IN (@Published, @Withdrawn))
        BEGIN
            SELECT -9 AS Result, CAST(NULL AS nvarchar(100)) AS StoredName;
            RETURN;
        END

        DECLARE @Removed TABLE (StoredName nvarchar(100) NOT NULL);
        DELETE FROM dbo.CircularFile
        OUTPUT deleted.StoredName INTO @Removed (StoredName)
        WHERE CircularId = @CircularId
          AND ((ISNULL(@Kind, @AttachmentKind) = @CircularFileKind AND Kind = @CircularFileKind)
               OR (ISNULL(@Kind, @AttachmentKind) = @AttachmentKind AND Kind = @AttachmentKind AND Id = @FileId));
        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result, (SELECT TOP (1) StoredName FROM @Removed) AS StoredName;
        RETURN;
    END

    -- Set status (10): withdraw a Published circular, or republish a Withdrawn one (with its circular file).
    IF @ActionId = 10
    BEGIN
        DECLARE @CurrentStatus tinyint = (SELECT Status FROM dbo.Circular WHERE Id = @Id);
        IF NOT ((@Status = @Withdrawn AND @CurrentStatus = @Published) OR (@Status = @Published AND @CurrentStatus = @Withdrawn))
        BEGIN
            SELECT -13 AS Result;
            RETURN;
        END

        IF @Status = @Published AND NOT EXISTS (SELECT 1 FROM dbo.CircularFile AS f WHERE f.CircularId = @Id AND f.Kind = @CircularFileKind)
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END

        UPDATE dbo.Circular SET Status = @Status, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND Status = @CurrentStatus;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    -- Insert (1) and update (2): an insert needs the right too.
    IF @ActionId = 1 AND @CanManage = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.CircularIssuer AS i WHERE i.Id = @IssuedById AND i.IsDeleted = 0 AND (i.DioceseId IS NULL OR i.DioceseId = @DioceseId))
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @LanguageId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Language AS l WHERE l.Id = @LanguageId AND l.IsActive = 1)
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.CircularCategory AS g WHERE g.Id = @CategoryId AND g.IsDeleted = 0 AND (g.DioceseId IS NULL OR g.DioceseId = @DioceseId))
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

    -- The values a choice switches off are stored NULL (the form may still carry them); an empty number is assigned (insert) or kept (update).
    SET @Title = LTRIM(RTRIM(@Title));
    SET @CircularNumber = NULLIF(LTRIM(RTRIM(@CircularNumber)), N'');
    SET @IsAcknowledgmentRequired = CASE WHEN @IsDiocesePortal = 1 THEN ISNULL(@IsAcknowledgmentRequired, 0) ELSE 0 END;
    IF @IsAcknowledgmentRequired = 0
        SET @AcknowledgmentDueDate = NULL;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- The circular to supersede (167: checked inside the transaction): a live circular of the same owner, not this one, not superseded by another live circular, and
        -- not one this circular already precedes (the chain of its predecessors must not reach this circular: no cycle). The application lock of the owner (its diocese
        -- and parish; a chain never leaves its owner) is held to the end of the transaction, so two saves of the same owner that set a supersede run one after the other
        -- and the second sees the first one's row: two concurrent saves can no longer store A -> B and B -> A. The unique index UX_Circular_SupersedesId stays the
        -- backstop of "superseded once".
        IF @SupersedesId IS NOT NULL
        BEGIN
            DECLARE @LockResource nvarchar(255) = CONCAT(N'dbo.Circular.Supersede:', @DioceseId, N':', ISNULL(@ParishId, 0));
            DECLARE @LockResult int;
            EXEC @LockResult = sys.sp_getapplock @Resource = @LockResource, @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
            IF @LockResult < 0
                THROW 50002, 'The supersede lock of the circular owner could not be taken.', 1;

            DECLARE @SupersedeValid bit = 0;
            IF EXISTS (SELECT 1 FROM dbo.Circular AS c
                       WHERE c.Id = @SupersedesId AND c.DioceseId = @DioceseId AND c.IsDeleted = 0 AND c.Id <> ISNULL(@Id, 0)
                         AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL) OR (@IsDiocesePortal = 0 AND c.ParishId = @ParishId)))
               AND NOT EXISTS (SELECT 1 FROM dbo.Circular AS s WHERE s.SupersedesId = @SupersedesId AND s.IsDeleted = 0 AND s.Id <> ISNULL(@Id, 0))
                SET @SupersedeValid = 1;

            -- The walk down the chain stops at @MaxChainDepth: a chain that long (or a stored cycle that does not pass through this circular) is refused, never an error.
            IF @SupersedeValid = 1 AND @Id IS NOT NULL
            BEGIN
                DECLARE @Below TABLE (Id int NOT NULL PRIMARY KEY, Depth int NOT NULL);
                WITH Chain AS
                (
                    SELECT c.SupersedesId AS Id, 1 AS Depth FROM dbo.Circular AS c WHERE c.Id = @SupersedesId AND c.SupersedesId IS NOT NULL
                    UNION ALL
                    SELECT c.SupersedesId, ch.Depth + 1 FROM dbo.Circular AS c INNER JOIN Chain AS ch ON c.Id = ch.Id
                    WHERE c.SupersedesId IS NOT NULL AND c.Id <> @Id AND ch.Depth < @MaxChainDepth
                )
                INSERT INTO @Below (Id, Depth) SELECT ch.Id, MAX(ch.Depth) FROM Chain AS ch GROUP BY ch.Id OPTION (MAXRECURSION 1000);
                IF EXISTS (SELECT 1 FROM @Below WHERE Id = @Id OR Depth >= @MaxChainDepth)
                    SET @SupersedeValid = 0;
            END

            IF @SupersedeValid = 0
            BEGIN
                COMMIT TRANSACTION;   -- nothing was changed; a COMMIT (not a ROLLBACK) keeps the procedure usable inside a caller's transaction
                SELECT -4 AS Result;
                RETURN;
            END
        END

        -- A Published circular needs its circular file (never there on an insert).
        IF @Status = @Published
           AND (@ActionId = 1 OR NOT EXISTS (SELECT 1 FROM dbo.CircularFile AS f WHERE f.CircularId = @Id AND f.Kind = @CircularFileKind))
        BEGIN
            COMMIT TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END

        IF @CircularNumber IS NOT NULL
           AND EXISTS (SELECT 1 FROM dbo.Circular AS c
                       WHERE c.DioceseId = @DioceseId AND c.CircularNumber = @CircularNumber AND c.IsDeleted = 0 AND c.Id <> ISNULL(@Id, 0)
                         AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL) OR (@IsDiocesePortal = 0 AND c.ParishId = @ParishId)))
        BEGIN
            COMMIT TRANSACTION;
            SELECT -10 AS Result;
            RETURN;
        END

        IF @ActionId = 1
        BEGIN
            DECLARE @NumberSeq int = NULL;
            IF @CircularNumber IS NULL
            BEGIN
                DECLARE @NumberYearFrom date = DATEFROMPARTS(YEAR(@IssueDate), 1, 1);
                DECLARE @NumberYearTo date = DATEADD(YEAR, 1, DATEFROMPARTS(YEAR(@IssueDate), 1, 1));

                -- The next sequence of the owner and year; the range lock keeps two inserts of the same owner and year from taking the same one.
                IF @IsDiocesePortal = 1
                    SELECT @NumberSeq = ISNULL(MAX(c.NumberSeq), 0) + 1
                    FROM dbo.Circular AS c WITH (UPDLOCK, HOLDLOCK)
                    WHERE c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.IsDeleted IN (0, 1) AND c.IssueDate >= @NumberYearFrom AND c.IssueDate < @NumberYearTo;
                ELSE
                    SELECT @NumberSeq = ISNULL(MAX(c.NumberSeq), 0) + 1
                    FROM dbo.Circular AS c WITH (UPDLOCK, HOLDLOCK)
                    WHERE c.DioceseId = @DioceseId AND c.ParishId = @ParishId AND c.IsDeleted IN (0, 1) AND c.IssueDate >= @NumberYearFrom AND c.IssueDate < @NumberYearTo;

                SET @CircularNumber = CONCAT(YEAR(@IssueDate), N'/', CASE WHEN @NumberSeq < 1000 THEN RIGHT(CONCAT(N'00', @NumberSeq), 3) ELSE CAST(@NumberSeq AS nvarchar(10)) END);

                -- A number typed by a user may already hold the next value: skip it.
                WHILE EXISTS (SELECT 1 FROM dbo.Circular AS c
                              WHERE c.DioceseId = @DioceseId AND c.CircularNumber = @CircularNumber AND c.IsDeleted = 0
                                AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL) OR (@IsDiocesePortal = 0 AND c.ParishId = @ParishId)))
                BEGIN
                    SET @NumberSeq += 1;
                    SET @CircularNumber = CONCAT(YEAR(@IssueDate), N'/', CASE WHEN @NumberSeq < 1000 THEN RIGHT(CONCAT(N'00', @NumberSeq), 3) ELSE CAST(@NumberSeq AS nvarchar(10)) END);
                END
            END

            INSERT INTO dbo.Circular (DioceseId, ParishId, CircularNumber, NumberSeq, Title, IssueDate, IssuedById, CategoryId, LanguageId, ShortDescription, Content, EffectiveDate,
                                      ReadOutInstruction, IsAcknowledgmentRequired, AcknowledgmentDueDate, SupersedesId, Status, PublishAt, ExpiresAt, IsFeatured, AllParishes, CreatedBy)
            VALUES (@DioceseId, @ParishId, @CircularNumber, @NumberSeq, @Title, @IssueDate, @IssuedById, @CategoryId, @LanguageId, @ShortDescription, @Content, @EffectiveDate,
                    @ReadOutInstruction, @IsAcknowledgmentRequired, @AcknowledgmentDueDate, @SupersedesId, @Status, @PublishAt, @ExpiresAt, ISNULL(@IsFeatured, 0),
                    @StoreAllParishes, @CallerId);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
        BEGIN
            UPDATE dbo.Circular
            SET NumberSeq = CASE WHEN @CircularNumber IS NULL OR @CircularNumber = CircularNumber THEN NumberSeq ELSE NULL END,
                CircularNumber = ISNULL(@CircularNumber, CircularNumber), Title = @Title, IssueDate = @IssueDate, IssuedById = @IssuedById, CategoryId = @CategoryId,
                LanguageId = @LanguageId, ShortDescription = @ShortDescription, Content = @Content, EffectiveDate = @EffectiveDate, ReadOutInstruction = @ReadOutInstruction,
                IsAcknowledgmentRequired = @IsAcknowledgmentRequired, AcknowledgmentDueDate = @AcknowledgmentDueDate, SupersedesId = @SupersedesId, Status = @Status,
                PublishAt = @PublishAt, ExpiresAt = @ExpiresAt, IsFeatured = ISNULL(@IsFeatured, 0), AllParishes = @StoreAllParishes, UpdatedBy = @CallerId,
                UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            DELETE FROM dbo.CircularParish WHERE CircularId = @Id;
            DELETE FROM dbo.CircularRole WHERE CircularId = @Id;
        END

        IF @IsDiocesePortal = 1 AND @StoreAllParishes = 0
            INSERT INTO dbo.CircularParish (CircularId, ParishId) SELECT @Id, x.Id FROM @ParishIds AS x;

        INSERT INTO dbo.CircularRole (CircularId, RoleId) SELECT @Id, x.Id FROM @RoleIds AS x;

        COMMIT TRANSACTION;
        SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        -- The unique indexes are the backstop of the checks above when two saves run at once.
        IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Circular_Number%'
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END;

        IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Circular_SupersedesId%'
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END;

        THROW;
    END CATCH
END
GO
