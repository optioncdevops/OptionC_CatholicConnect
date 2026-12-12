-- Diocese.usp_Announcement_Manage: the text parameter @Content is nvarchar(max) instead of nvarchar(4000), so a rich-text announcement (the Diocese form uses the shared rich-text editor
-- since 2026-12-11; the Parish portal already allows 20,000 characters of HTML) is no longer held to 4,000 characters of markup. dbo.Announcement.Content is already nvarchar(max), so no
-- column changes; the API (AnnouncementLimits.ContentMaxLength) and the form hold the text to 20,000 characters, the limit of the Parish announcement. The body of the procedure is the one
-- of script 100, unchanged: ActionId 1 to 6, the same results, the same rules (script 100 is not edited, it is applied; this script replaces the procedure with CREATE OR ALTER).
-- Depends on: 100_dbo_Announcement.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE Diocese.usp_Announcement_Manage
    @ActionId       int,
    @DioceseId      int,
    @CallerId       int,
    @Id             int            = NULL,
    @Title          nvarchar(200)  = NULL,
    @Content        nvarchar(max)  = NULL,
    @DateFrom       date           = NULL,
    @DateTo         date           = NULL,
    @Audiences      nvarchar(max)  = NULL,
    @FromDate       date           = NULL,
    @ToDate         date           = NULL,
    @CreatedBy      int            = NULL,
    @UpdatedBy      int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 6
        THROW 50001, 'Unknown ActionId.', 1;

    IF @Audiences IS NOT NULL AND (ISJSON(@Audiences) = 0 OR LEFT(LTRIM(@Audiences), 1) <> N'[')
        THROW 50003, 'Audiences is not a JSON array.', 1;

    DECLARE @AdminRoleId int = 1, @BishopRoleId int = 4, @AssociateRoleId int = 11, @AssistantRoleId int = 12;
    DECLARE @AllCode int = -1, @ParishCode int = -3, @DioceseMinistriesHeadCode int = -5, @ParishMinistriesHeadCode int = -6;
    DECLARE @DirectorId int = 1, @PresidentId int = 2, @VicePresidentId int = 3;

    -- The audiences the diocese can address (actions 1, 2 and 6).
    DECLARE @Offered TABLE (Id int NOT NULL PRIMARY KEY, Name nvarchar(50) NOT NULL, SortOrder int NOT NULL);
    IF @ActionId IN (1, 2, 6)
    BEGIN
        INSERT INTO @Offered (Id, Name, SortOrder)
        VALUES (@AllCode, N'All', 1), (@ParishCode, N'Parish', 2), (@DioceseMinistriesHeadCode, N'Diocese Ministries Head', 3), (@ParishMinistriesHeadCode, N'Parish Ministries Head', 4);

        INSERT INTO @Offered (Id, Name, SortOrder)
        SELECT r.Id, r.Name, 5
        FROM dbo.Role AS r
        WHERE r.IsDeleted = 0 AND r.ParishId IS NULL AND r.Id NOT IN (@AdminRoleId, @BishopRoleId, @AssociateRoleId, @AssistantRoleId)
          AND ((r.RoleType IN (0, 1) AND r.DioceseId IS NULL) OR (r.RoleType = 1 AND r.DioceseId = @DioceseId));
    END

    IF @ActionId = 6
    BEGIN
        SELECT o.Id, o.Name FROM @Offered AS o ORDER BY o.SortOrder, o.Name, o.Id;
        RETURN;
    END

    -- Get and list: what the caller may see.
    IF @ActionId IN (4, 5)
    BEGIN
        DECLARE @Held TABLE (RoleId int NOT NULL PRIMARY KEY);
        INSERT INTO @Held (RoleId)
        SELECT u.PrimaryRoleId FROM dbo.UserDetails AS u WHERE u.Id = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
        UNION
        SELECT ur.RoleId FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE ur.UserId = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0;

        DECLARE @SeesAll bit = CASE WHEN EXISTS (SELECT 1 FROM @Held WHERE RoleId IN (@AdminRoleId, @BishopRoleId)) THEN 1 ELSE 0 END;
        DECLARE @IsHead bit = CASE WHEN EXISTS (SELECT 1
                                                FROM Diocese.MinistryMember AS mm
                                                INNER JOIN Diocese.Ministry AS m ON m.Id = mm.MinistryId
                                                WHERE mm.UserId = @CallerId AND mm.IsDeleted = 0 AND mm.Status = 1 AND mm.ManagementRoleId IN (@DirectorId, @PresidentId, @VicePresidentId)
                                                  AND m.DioceseId = @DioceseId AND m.IsDeleted = 0 AND m.IsActive = 1) THEN 1 ELSE 0 END;

        DECLARE @Mine TABLE (AudienceId int NOT NULL PRIMARY KEY);
        INSERT INTO @Mine (AudienceId) VALUES (@AllCode);
        INSERT INTO @Mine (AudienceId) SELECT RoleId FROM @Held;
        IF @IsHead = 1
            INSERT INTO @Mine (AudienceId) VALUES (@DioceseMinistriesHeadCode);

        -- Get by id (4): the one row, when the caller may see it (no date rule: a past announcement can be opened).
        IF @ActionId = 4
        BEGIN
            DECLARE @OneId int;

            SELECT @OneId = a.Id
            FROM dbo.Announcement AS a
            WHERE a.Id = @Id AND a.DioceseId = @DioceseId AND a.ParishId IS NULL AND a.IsDeleted = 0
              AND (@SeesAll = 1 OR a.CreatedBy = @CallerId
                   OR EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS aa INNER JOIN @Mine AS m ON m.AudienceId = aa.AudienceId WHERE aa.AnnouncementId = a.Id));

            SELECT a.Id, a.Title, a.Content, a.DateFrom, a.DateTo, CAST(CASE WHEN a.CreatedBy = @CallerId THEN 1 ELSE 0 END AS bit) AS IsAuthor
            FROM dbo.Announcement AS a
            WHERE a.Id = @OneId;

            SELECT aa.AudienceId AS Id, COALESCE(r.Name, codes.Name) AS Name
            FROM dbo.AnnouncementAudience AS aa
            LEFT JOIN dbo.Role AS r ON r.Id = aa.AudienceId
            LEFT JOIN (VALUES (-1, N'All'), (-2, N'Diocese'), (-3, N'Parish'), (-4, N'Family Head'), (-5, N'Diocese Ministries Head'), (-6, N'Parish Ministries Head'))
                      AS codes (Id, Name) ON codes.Id = aa.AudienceId
            WHERE aa.AnnouncementId = @OneId
            ORDER BY CASE WHEN aa.AudienceId > 0 THEN 5 ELSE 1 END, CASE aa.AudienceId WHEN -1 THEN 1 WHEN -3 THEN 2 WHEN -5 THEN 3 WHEN -6 THEN 4 ELSE 5 END, COALESCE(r.Name, codes.Name), aa.AudienceId;
            RETURN;
        END

        -- List (5). The date rule as plain bounds, so the statements below carry no per-mode OR: with no @FromDate a start anywhere and an end empty or today or later; with the range a
        -- start inside it and an end empty or not after @ToDate.
        DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
        DECLARE @StartMin date = ISNULL(@FromDate, CONVERT(date, '0001-01-01')), @StartMax date = ISNULL(@ToDate, CONVERT(date, '9999-12-31'));
        DECLARE @EndMin date = CASE WHEN @FromDate IS NULL THEN @Today ELSE CONVERT(date, '0001-01-01') END, @EndMax date = ISNULL(@ToDate, CONVERT(date, '9999-12-31'));
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        -- The page of ids straight from the table: no table holds the whole visible set. IX_Announcement_Diocese_List covers every column the predicate and the sort read, so a
        -- page of the default order stops after its rows and the count is one pass over the diocese's range.
        INSERT INTO @Page (Id)
        SELECT a.Id
        FROM dbo.Announcement AS a
        WHERE a.DioceseId = @DioceseId AND a.ParishId IS NULL AND a.IsDeleted = 0
          AND (@SeesAll = 1 OR a.CreatedBy = @CallerId
               OR EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS aa INNER JOIN @Mine AS m ON m.AudienceId = aa.AudienceId WHERE aa.AnnouncementId = a.Id))
          AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
          AND a.DateFrom >= @StartMin AND a.DateFrom <= @StartMax AND (a.DateTo IS NULL OR (a.DateTo >= @EndMin AND a.DateTo <= @EndMax))
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN a.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN a.Title END DESC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN a.DateFrom END ASC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 1 THEN a.DateFrom END DESC,
                 CASE WHEN @SortBy = N'dateTo' AND @SortDescending = 0 THEN a.DateTo END ASC,
                 CASE WHEN @SortBy = N'dateTo' AND @SortDescending = 1 THEN a.DateTo END DESC,
                 CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'title', N'dateFrom', N'dateTo') THEN a.DateFrom END DESC,
                 a.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT a.Id, a.Title, a.DateFrom, a.DateTo, CAST(CASE WHEN a.CreatedBy = @CallerId THEN 1 ELSE 0 END AS bit) AS IsAuthor,
               (SELECT STRING_AGG(COALESCE(r.Name, codes.Name), N', ') WITHIN GROUP (ORDER BY CASE WHEN aa.AudienceId > 0 THEN 5 ELSE 1 END,
                                                                                                CASE aa.AudienceId WHEN -1 THEN 1 WHEN -3 THEN 2 WHEN -5 THEN 3 WHEN -6 THEN 4 ELSE 5 END,
                                                                                                COALESCE(r.Name, codes.Name))
                FROM dbo.AnnouncementAudience AS aa
                LEFT JOIN dbo.Role AS r ON r.Id = aa.AudienceId
                LEFT JOIN (VALUES (-1, N'All'), (-2, N'Diocese'), (-3, N'Parish'), (-4, N'Family Head'), (-5, N'Diocese Ministries Head'), (-6, N'Parish Ministries Head'))
                          AS codes (Id, Name) ON codes.Id = aa.AudienceId
                WHERE aa.AnnouncementId = a.Id) AS PostTo
        FROM @Page AS pg
        INNER JOIN dbo.Announcement AS a ON a.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Announcement AS a
        WHERE a.DioceseId = @DioceseId AND a.ParishId IS NULL AND a.IsDeleted = 0
          AND (@SeesAll = 1 OR a.CreatedBy = @CallerId
               OR EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS aa INNER JOIN @Mine AS m ON m.AudienceId = aa.AudienceId WHERE aa.AnnouncementId = a.Id))
          AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
          AND a.DateFrom >= @StartMin AND a.DateFrom <= @StartMax AND (a.DateTo IS NULL OR (a.DateTo >= @EndMin AND a.DateTo <= @EndMax))
        OPTION (RECOMPILE);
        RETURN;
    END

    -- Delete (3) and update (2): the row must be a live diocese announcement of the diocese, and the caller its author.
    IF @ActionId IN (2, 3)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Announcement WHERE Id = @Id AND DioceseId = @DioceseId AND ParishId IS NULL AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.Announcement WHERE Id = @Id AND CreatedBy = @CallerId)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 3
    BEGIN
        UPDATE dbo.Announcement SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId AND ParishId IS NULL AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    -- Insert (1) and update (2): the audience must be a non-empty set of offered codes, listed once each.
    DECLARE @A TABLE (AudienceId int NOT NULL PRIMARY KEY);
    INSERT INTO @A (AudienceId)
    SELECT DISTINCT TRY_CAST(j.value AS int) FROM OPENJSON(ISNULL(@Audiences, N'[]')) AS j WHERE TRY_CAST(j.value AS int) IS NOT NULL;

    IF NOT EXISTS (SELECT 1 FROM @A)
       OR (SELECT COUNT(1) FROM OPENJSON(ISNULL(@Audiences, N'[]'))) <> (SELECT COUNT(1) FROM @A)
       OR EXISTS (SELECT 1 FROM @A AS x WHERE NOT EXISTS (SELECT 1 FROM @Offered AS o WHERE o.Id = x.AudienceId))
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    SET @Title = LTRIM(RTRIM(@Title));

    IF EXISTS (SELECT 1 FROM dbo.Announcement WHERE DioceseId = @DioceseId AND ParishId IS NULL AND Title = @Title AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
    BEGIN
        SELECT -99 AS Result;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 1
        BEGIN
            INSERT INTO dbo.Announcement (DioceseId, ParishId, Title, Content, DateFrom, DateTo, CreatedBy)
            VALUES (@DioceseId, NULL, @Title, @Content, @DateFrom, @DateTo, @CreatedBy);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
        BEGIN
            UPDATE dbo.Announcement
            SET Title = @Title, Content = @Content, DateFrom = @DateFrom, DateTo = @DateTo, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND DioceseId = @DioceseId AND ParishId IS NULL AND IsDeleted = 0;

            DELETE FROM dbo.AnnouncementAudience WHERE AnnouncementId = @Id AND AudienceId NOT IN (SELECT AudienceId FROM @A);
        END

        INSERT INTO dbo.AnnouncementAudience (AnnouncementId, AudienceId)
        SELECT @Id, x.AudienceId FROM @A AS x WHERE NOT EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS e WHERE e.AnnouncementId = @Id AND e.AudienceId = x.AudienceId);

        COMMIT TRANSACTION;
        SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        -- A unique index refused a row that appeared after the check (a parallel writer): report it, nothing is saved.
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END;

        THROW;
    END CATCH
END
GO
