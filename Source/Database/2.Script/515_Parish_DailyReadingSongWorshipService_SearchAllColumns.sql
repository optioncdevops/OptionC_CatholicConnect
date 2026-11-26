-- Parish worship and liturgy lists: the search box matches every column the grid shows, not only the start of the title.
-- Procedures (ActionId 5, list): usp_DailyReading_Manage, usp_Song_Manage, usp_WorshipService_Manage (the service list and the template list).
-- @Search now matches, anywhere in the text and in any case (same method as script 168, wildcards of the typed text escaped):
--   Daily reading: reading title, reading date (MM/DD/YYYY), book name, bible verse, reference (the earlier search covered the start of the title and the book name only).
--   Song: song name, song link, category name.
--   Worship service list (@IsTemplate not 1): service title, date of service, time as the grid prints it ("07:00 - 08:30"), place, template flag text (Yes / No).
--   Template list (@IsTemplate = 1, the grid shows only name, date and created-at): template title, date of service, template created-at (MM/DD/YYYY h:mm AM; the stored UTC value,
--   the grid shows it in the browser time zone, so a search of that column near midnight can differ from what the grid shows).
-- The page and the count use the same predicate. Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in scripts 088 and 091.
-- The parish scope, the IsDeleted filter, the category filter and the templates-only filter stay first, so the scan stays bounded to one parish.
-- Cost: a contains-match cannot use an index seek; the song list of a parish is some hundreds of rows, the daily readings some hundreds per year, so the cost is small. Check the plan on realistic volume.
-- The worship planner cards (rehearsals, service items, teams, team members, roles) have no search box and are not changed.
-- Depends on: 088_Parish_DailyReadingSong.sql, 091_Parish_WorshipPlanner.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_DailyReading_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int           = NULL,
    @Title          nvarchar(50)  = NULL,
    @ReadingDate    date          = NULL,
    @BookName       nvarchar(50)  = NULL,
    @BibleVerse     nvarchar(15)  = NULL,
    @Reference      nvarchar(50)  = NULL,
    @Content        nvarchar(max) = NULL,
    @CreatedBy      int           = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.DailyReading WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Title = @Title AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        INSERT INTO Parish.DailyReading (ParishId, Title, ReadingDate, BookName, BibleVerse, Reference, Content, CreatedBy)
        VALUES (@ParishId, @Title, @ReadingDate, @BookName, @BibleVerse, @Reference, @Content, @CreatedBy);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.DailyReading WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.DailyReading WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Title = @Title AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        UPDATE Parish.DailyReading
        SET Title = @Title, ReadingDate = @ReadingDate, BookName = @BookName, BibleVerse = @BibleVerse, Reference = @Reference, Content = @Content,
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.DailyReading SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT r.Id, r.Title, r.ReadingDate, r.BookName, r.BibleVerse, r.Reference, r.Content
        FROM Parish.DailyReading AS r
        WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM Parish.DailyReading AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@SearchPattern IS NULL OR r.Title LIKE @SearchPattern OR CONVERT(varchar(10), r.ReadingDate, 101) LIKE @SearchPattern OR r.BookName LIKE @SearchPattern OR r.BibleVerse LIKE @SearchPattern OR r.Reference LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN r.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN r.Title END DESC,
                 CASE WHEN @SortBy = N'bookName' AND @SortDescending = 0 THEN r.BookName END ASC,
                 CASE WHEN @SortBy = N'bookName' AND @SortDescending = 1 THEN r.BookName END DESC,
                 CASE WHEN @SortBy = N'readingDate' AND @SortDescending = 0 THEN r.ReadingDate END ASC,
                 r.ReadingDate DESC,
                 r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, r.Title, r.ReadingDate, r.BookName, r.BibleVerse, r.Reference
        FROM @Page AS pg
             INNER JOIN Parish.DailyReading AS r ON r.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.DailyReading AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@SearchPattern IS NULL OR r.Title LIKE @SearchPattern OR CONVERT(varchar(10), r.ReadingDate, 101) LIKE @SearchPattern OR r.BookName LIKE @SearchPattern OR r.BibleVerse LIKE @SearchPattern OR r.Reference LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_DailyReading_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Song_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int            = NULL,
    @CategoryId     int            = NULL,
    @Title          nvarchar(50)   = NULL,
    @Link           nvarchar(1000) = NULL,
    @Lyrics         nvarchar(max)  = NULL,
    @Name           nvarchar(100)  = NULL,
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
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    IF @ActionId IN (1, 2)
    BEGIN
        IF @ActionId = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Song WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Parish.SongCategory WHERE Id = @CategoryId AND ParishId = @ParishId)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Song WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Title = @Title AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF @ActionId = 1
        BEGIN
            INSERT INTO Parish.Song (ParishId, CategoryId, Title, Link, Lyrics, CreatedBy)
            VALUES (@ParishId, @CategoryId, @Title, @Link, @Lyrics, @CreatedBy);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END
        ELSE
        BEGIN
            UPDATE Parish.Song
            SET CategoryId = @CategoryId, Title = @Title, Link = @Link, Lyrics = @Lyrics, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            SELECT 1 AS Result;
        END
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Song WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1
                   FROM Parish.WorshipServiceItemSong AS s
                        INNER JOIN Parish.WorshipServiceItem AS i ON i.Id = s.ItemId
                        INNER JOIN Parish.WorshipService AS ws ON ws.Id = i.ServiceId
                   WHERE s.SongId = @Id AND i.IsDeleted = 0 AND ws.IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE Parish.Song SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT s.Id, s.CategoryId, c.Name AS CategoryName, s.Title, s.Link, s.Lyrics
        FROM Parish.Song AS s
             INNER JOIN Parish.SongCategory AS c ON c.Id = s.CategoryId
        WHERE s.Id = @Id AND s.ParishId = @ParishId AND s.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT s.Id
        FROM Parish.Song AS s
             INNER JOIN Parish.SongCategory AS c ON c.Id = s.CategoryId
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0
          AND (@CategoryId IS NULL OR s.CategoryId = @CategoryId)
          AND (@SearchPattern IS NULL OR s.Title LIKE @SearchPattern OR s.Link LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.SongCategory AS sc WHERE sc.Id = s.CategoryId AND sc.Name LIKE @SearchPattern))
        ORDER BY CASE WHEN @SortBy = N'category' AND @SortDescending = 0 THEN c.Name END ASC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 1 THEN c.Name END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN s.Title END DESC,
                 s.Title ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT s.Id, s.CategoryId, c.Name AS CategoryName, s.Title, s.Link
        FROM @Page AS pg
             INNER JOIN Parish.Song AS s ON s.Id = pg.Id
             INNER JOIN Parish.SongCategory AS c ON c.Id = s.CategoryId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Song AS s
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0
          AND (@CategoryId IS NULL OR s.CategoryId = @CategoryId)
          AND (@SearchPattern IS NULL OR s.Title LIKE @SearchPattern OR s.Link LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.SongCategory AS sc WHERE sc.Id = s.CategoryId AND sc.Name LIKE @SearchPattern))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT c.Id, c.Name FROM Parish.SongCategory AS c WHERE c.ParishId = @ParishId ORDER BY c.Name;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        IF EXISTS (SELECT 1 FROM Parish.SongCategory WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        INSERT INTO Parish.SongCategory (ParishId, Name, CreatedBy) VALUES (@ParishId, @Name, @CreatedBy);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Song_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_WorshipService_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int           = NULL,
    @Title          nvarchar(50)  = NULL,
    @ServiceDate    date          = NULL,
    @StartsAt       time(0)       = NULL,
    @EndsAt         time(0)       = NULL,
    @Place          nvarchar(50)  = NULL,
    @ScheduleMemo   nvarchar(max) = NULL,
    @IsTemplate     bit           = NULL,
    @CreatedBy      int           = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @SourceDate date;

    IF @ActionId IN (2, 3, 6, 7)
    BEGIN
        SELECT @SourceDate = ws.ServiceDate
        FROM Parish.WorshipService AS ws
        WHERE ws.Id = @Id AND ws.ParishId = @ParishId AND ws.IsDeleted = 0 AND (@ActionId <> 7 OR ws.IsTemplate = 1);

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ActionId IN (1, 2, 6)
    BEGIN
        IF @ActionId = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.WorshipService WITH (UPDLOCK, HOLDLOCK)
                   WHERE ParishId = @ParishId AND Title = @Title AND IsDeleted = 0 AND (@ActionId <> 2 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.WorshipService WITH (UPDLOCK, HOLDLOCK)
                   WHERE ParishId = @ParishId AND ServiceDate = @ServiceDate AND StartsAt = @StartsAt AND IsDeleted = 0 AND (@ActionId <> 2 OR Id <> @Id))
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END

        IF @ActionId = 1
        BEGIN
            INSERT INTO Parish.WorshipService (ParishId, Title, ServiceDate, StartsAt, EndsAt, Place, ScheduleMemo, CreatedBy)
            VALUES (@ParishId, @Title, @ServiceDate, @StartsAt, @EndsAt, @Place, @ScheduleMemo, @CreatedBy);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
            RETURN;
        END

        IF @ActionId = 2
        BEGIN
            UPDATE Parish.WorshipService
            SET Title = @Title, ServiceDate = @ServiceDate, StartsAt = @StartsAt, EndsAt = @EndsAt, Place = @Place, ScheduleMemo = @ScheduleMemo,
                TemplatedAt = CASE WHEN ISNULL(@IsTemplate, 0) = 0 THEN NULL WHEN IsTemplate = 1 THEN TemplatedAt ELSE SYSUTCDATETIME() END,
                IsTemplate = ISNULL(@IsTemplate, 0), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            SELECT 1 AS Result;
            RETURN;
        END

        DECLARE @NewId int;
        DECLARE @TeamMap TABLE (OldId int PRIMARY KEY, NewId int NOT NULL);
        DECLARE @ItemMap TABLE (OldId int PRIMARY KEY, NewId int NOT NULL);

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Parish.WorshipService (ParishId, Title, ServiceDate, StartsAt, EndsAt, Place, ScheduleMemo, CreatedBy)
            VALUES (@ParishId, @Title, @ServiceDate, @StartsAt, @EndsAt, @Place, @ScheduleMemo, @CreatedBy);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            MERGE Parish.WorshipTeam AS target
            USING (SELECT t.Id, t.Name, t.Description FROM Parish.WorshipTeam AS t WHERE t.ServiceId = @Id AND t.IsDeleted = 0) AS source
            ON 1 = 0
            WHEN NOT MATCHED THEN INSERT (ParishId, ServiceId, Name, Description, CreatedBy) VALUES (@ParishId, @NewId, source.Name, source.Description, @CreatedBy)
            OUTPUT source.Id, inserted.Id INTO @TeamMap (OldId, NewId);

            INSERT INTO Parish.WorshipTeamMember (TeamId, UserId, RoleId, IsActive)
            SELECT tm.NewId, m.UserId, m.RoleId, m.IsActive
            FROM Parish.WorshipTeamMember AS m
                 INNER JOIN @TeamMap AS tm ON tm.OldId = m.TeamId;

            MERGE Parish.WorshipServiceItem AS target
            USING (SELECT i.Id, i.Title, i.Duration, i.OrderNo, tm.NewId AS TeamId, i.LedBy
                   FROM Parish.WorshipServiceItem AS i
                        INNER JOIN @TeamMap AS tm ON tm.OldId = i.TeamId
                   WHERE i.ServiceId = @Id AND i.IsDeleted = 0) AS source
            ON 1 = 0
            WHEN NOT MATCHED THEN INSERT (ServiceId, Title, Duration, OrderNo, TeamId, LedBy, StatusId, CreatedBy)
                                  VALUES (@NewId, source.Title, source.Duration, source.OrderNo, source.TeamId, source.LedBy, 1, @CreatedBy)
            OUTPUT source.Id, inserted.Id INTO @ItemMap (OldId, NewId);

            INSERT INTO Parish.WorshipServiceItemSong (ItemId, SongId)
            SELECT im.NewId, s.SongId
            FROM Parish.WorshipServiceItemSong AS s
                 INNER JOIN @ItemMap AS im ON im.OldId = s.ItemId
                 INNER JOIN Parish.Song AS song ON song.Id = s.SongId
            WHERE song.IsDeleted = 0;

            INSERT INTO Parish.Rehearsal (ServiceId, ItemId, Title, RehearsalDate, StartsAt, EndsAt, StatusId, Description, CreatedBy)
            SELECT @NewId, im.NewId, r.Title, DATEADD(DAY, DATEDIFF(DAY, @SourceDate, @ServiceDate), r.RehearsalDate), r.StartsAt, r.EndsAt, 1, r.Description, @CreatedBy
            FROM Parish.Rehearsal AS r
                 INNER JOIN @ItemMap AS im ON im.OldId = r.ItemId
            WHERE r.ServiceId = @Id AND r.IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.WorshipService SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT ws.Id, ws.Title, ws.ServiceDate, ws.StartsAt, ws.EndsAt, ws.Place, ws.ScheduleMemo, ws.IsTemplate, ws.TemplatedAt
        FROM Parish.WorshipService AS ws
        WHERE ws.Id = @Id AND ws.ParishId = @ParishId AND ws.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @TemplatesOnly bit = ISNULL(@IsTemplate, 0);

        INSERT INTO @Page (Id)
        SELECT ws.Id
        FROM Parish.WorshipService AS ws
        WHERE ws.ParishId = @ParishId AND ws.IsDeleted = 0
          AND (@TemplatesOnly = 0 OR ws.IsTemplate = 1)
          AND (@SearchPattern IS NULL OR ws.Title LIKE @SearchPattern OR CONVERT(varchar(10), ws.ServiceDate, 101) LIKE @SearchPattern OR (@TemplatesOnly = 0 AND (CONVERT(varchar(5), ws.StartsAt, 108) + N' - ' + CONVERT(varchar(5), ws.EndsAt, 108) LIKE @SearchPattern OR ws.Place LIKE @SearchPattern
               OR CASE WHEN ws.IsTemplate = 1 THEN N'Yes' ELSE N'No' END LIKE @SearchPattern)) OR (@TemplatesOnly = 1 AND CONVERT(varchar(10), ws.TemplatedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, ws.TemplatedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, ws.TemplatedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, ws.TemplatedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, ws.TemplatedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern))
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN ws.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN ws.Title END DESC,
                 CASE WHEN @SortBy = N'templatedAt' AND @SortDescending = 0 THEN ws.TemplatedAt END ASC,
                 CASE WHEN @SortBy = N'templatedAt' AND @SortDescending = 1 THEN ws.TemplatedAt END DESC,
                 CASE WHEN @SortBy = N'serviceDate' AND @SortDescending = 0 THEN ws.ServiceDate END ASC,
                 CASE WHEN @SortBy = N'serviceDate' AND @SortDescending = 0 THEN ws.Id END ASC,
                 ws.ServiceDate DESC, ws.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT ws.Id, ws.Title, ws.ServiceDate, ws.StartsAt, ws.EndsAt, ws.Place, ws.IsTemplate, ws.TemplatedAt
        FROM @Page AS pg
             INNER JOIN Parish.WorshipService AS ws ON ws.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.WorshipService AS ws
        WHERE ws.ParishId = @ParishId AND ws.IsDeleted = 0
          AND (@TemplatesOnly = 0 OR ws.IsTemplate = 1)
          AND (@SearchPattern IS NULL OR ws.Title LIKE @SearchPattern OR CONVERT(varchar(10), ws.ServiceDate, 101) LIKE @SearchPattern OR (@TemplatesOnly = 0 AND (CONVERT(varchar(5), ws.StartsAt, 108) + N' - ' + CONVERT(varchar(5), ws.EndsAt, 108) LIKE @SearchPattern OR ws.Place LIKE @SearchPattern
               OR CASE WHEN ws.IsTemplate = 1 THEN N'Yes' ELSE N'No' END LIKE @SearchPattern)) OR (@TemplatesOnly = 1 AND CONVERT(varchar(10), ws.TemplatedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, ws.TemplatedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, ws.TemplatedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, ws.TemplatedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, ws.TemplatedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        UPDATE Parish.WorshipService SET IsTemplate = 0, TemplatedAt = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_WorshipService_Manage: unknown @ActionId.', 1;
END
GO

