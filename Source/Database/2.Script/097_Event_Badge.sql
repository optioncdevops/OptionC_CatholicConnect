-- Event phase 6 (Attendees, Check-in and Badges), part 2: the badge templates of an event and the people a badge is printed for. Table Event.BadgeTemplate and procedure
-- Event.usp_Badge_Manage. Replaces the legacy procedures [EMS].[GetEventBadgesDetails], [EMS].[SaveBadgesInfo], [EMS].[CustomizeTemplateBadges], [EMS].[PreviewBadges],
-- [EMS].[UpdatePreviewBadges], [EMS].[GenerateDynamicBadges], [EMS].[ViewTemplate], [EMS].[DeleteEventTemplate] and the file upload of the badge image, whose bodies are
-- not available: the rules are re-specified from the callers and recorded as decisions of .claude/phases/Event/phase-6-attendees-check-in-and-badges/PHASE.md
-- (P6-8 to P6-10, P6-12). A template is structured, never HTML (P6-8): a title, up to 500 characters of plain text with the placeholders [NAME], [EVENTNAME], [LOCATION]
-- and [USERROLE], a text colour (#rrggbb), a font size (12 to 48 pt), an alignment (1 left, 2 centre, 3 right) and an optional background image whose server-chosen file
-- name is stored here (the file lives under the service's Doc_BasePath, never in the database). Two system templates (ids 1 Classic and 2 Simple, EventId NULL, IsSystem 1,
-- plain and centred) belong to every event and cannot be deleted. A custom template belongs to one event (EventId). Badges are not locked by a Completed event: they are
-- printed during and after the event, so the procedure never answers -6.
-- Event.usp_Badge_Manage @ActionId, in ascending order with no gaps (DefaultNumber in the repository). Every action is limited to the events of @ParishId:
--   1 = people (One)            header (EventName, IsCompleted; no row when the event is not of the parish), one page of the people of the event, the total count. People are the
--                               attendees (Key A{id}, role 1 Participant, with the e-mail) and the speakers (Key S{id}, role 2 Speaker, no e-mail). @Role 0 or NULL all, 1 participants,
--                               2 speakers; @Search = prefix of the first or the last name; @SortBy name (default: last name, first name) or role
--   2 = templates (Two)         header, then the system templates and the event's own (Id, Title, IsSystem, BodyText, TextColor, FontSize, Alignment, HasBackground), system first then by
--                               title, at most 200 rows (a bounded list, not paged)
--   3 = template by id (Three)  one row (the columns of ActionId 2) for a system template or a template of the event, none otherwise
--   4 = add template (Four)     @Title, @BodyText, @TextColor, @FontSize, @Alignment, @FileName (the server-chosen name of the background image, or NULL), @UserId; one row: Result = the
--                               new id, or 0 the event is not found, -23 a template of the event or a system template already has the title (any letter case)
--   5 = delete template (Five)  @Id; one row: Result 1, or 0 not found (not of the event), -24 a system template cannot be deleted; FileName = the background file to remove
--   6 = print data (Six)        @Id the template, @Keys JSON ["A41","S3"] (at most 200, the order of the keys is kept): two result sets: the header row (EventName, Location,
--                               BodyText, TextColor, FontSize, Alignment, HasBackground; no row when the event or the template is not found) and the people (Key, Name, Role text) of the keys
--                               that belong to the event; a key of another event or an unknown key is skipped. @Keys '[]' gives the header only (the preview)
--   7 = background file (Seven) @Id; one row: Result 1 and FileName (NULL when the template has none), or Result 0 for a template that is not a system one nor of the event
-- Indexes: UX_BadgeTemplate_EventId_Title (EventId, Title): the title rule and the templates of an event (the system rows share EventId NULL; its leading column
-- EventId is also the index of the foreign key); the people read IX_Attendee_EventId_LastName / _FirstName (script 096) and IX_Speaker_EventId_LastName_FirstName (script 085).
-- Depends on: 082, 085, 092, 093 and 096. Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-14, scratch database CcEventScratch, one event with 100,000 attendees and 1 speaker inside a rolled-back transaction; SET STATISTICS IO ON, page plus count):
--   ActionId 1, page 1 (default order, all people): Attendee 263, Booking 347 (the ordered streams of IX_Attendee_EventId_LastName and the speakers merged, then TOP).
--   ActionId 1, page 2,500 (offset 24,990):        Attendee 1,988, Booking 624.
--   ActionId 1, search by last or first name prefix (Surname99): Speaker 12 reads and 0 attendees (seeks on IX_Attendee_EventId_LastName / _FirstName).
--   ActionIds 2 to 7 read at most 200 template rows and 200 keys (table scan of a table of a few rows; the template table is small by design).

IF OBJECT_ID(N'Event.BadgeTemplate', N'U') IS NULL
BEGIN
    CREATE TABLE Event.BadgeTemplate
    (
        Id             int           IDENTITY (1, 1) NOT NULL,
        EventId        int           NULL,
        Title          nvarchar(100) NOT NULL,
        BodyText       nvarchar(500) NOT NULL,
        TextColor      char(7)       NOT NULL,
        FontSize       tinyint       NOT NULL,
        Alignment      tinyint       NOT NULL,
        BackgroundFile nvarchar(260) NULL,
        IsSystem       bit           NOT NULL CONSTRAINT DF_BadgeTemplate_IsSystem DEFAULT (0),
        CreatedBy      int           NULL,
        CreatedAt      datetime2(3)  NOT NULL CONSTRAINT DF_BadgeTemplate_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt      datetime2(3)  NULL,
        CONSTRAINT PK_BadgeTemplate PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_BadgeTemplate_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_BadgeTemplate_FontSize CHECK (FontSize BETWEEN 12 AND 48),
        CONSTRAINT CK_BadgeTemplate_Alignment CHECK (Alignment BETWEEN 1 AND 3),
        CONSTRAINT CK_BadgeTemplate_System CHECK ((IsSystem = 1 AND EventId IS NULL) OR (IsSystem = 0 AND EventId IS NOT NULL))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.BadgeTemplate') AND name = N'UX_BadgeTemplate_EventId_Title')
    CREATE UNIQUE INDEX UX_BadgeTemplate_EventId_Title ON Event.BadgeTemplate (EventId, Title);
GO

-- The two system templates (ids 1 and 2), kept as they are when they exist.
IF NOT EXISTS (SELECT 1 FROM Event.BadgeTemplate WHERE Id = 1)
BEGIN
    SET IDENTITY_INSERT Event.BadgeTemplate ON;
    INSERT INTO Event.BadgeTemplate (Id, EventId, Title, BodyText, TextColor, FontSize, Alignment, BackgroundFile, IsSystem)
    VALUES (1, NULL, N'Classic', N'[NAME]' + NCHAR(10) + N'[USERROLE]', '#000000', 28, 2, NULL, 1);
    SET IDENTITY_INSERT Event.BadgeTemplate OFF;
END
IF NOT EXISTS (SELECT 1 FROM Event.BadgeTemplate WHERE Id = 2)
BEGIN
    SET IDENTITY_INSERT Event.BadgeTemplate ON;
    INSERT INTO Event.BadgeTemplate (Id, EventId, Title, BodyText, TextColor, FontSize, Alignment, BackgroundFile, IsSystem)
    VALUES (2, NULL, N'Simple', N'[NAME]' + NCHAR(10) + N'[EVENTNAME]' + NCHAR(10) + N'[LOCATION]', '#000000', 20, 2, NULL, 1);
    SET IDENTITY_INSERT Event.BadgeTemplate OFF;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Badge_Manage
    @ActionId       int,
    @ParishId       int            = NULL,
    @UserId         int            = NULL,
    @EventId        int            = NULL,
    @Id             int            = NULL,
    @Title          nvarchar(100)  = NULL,
    @BodyText       nvarchar(500)  = NULL,
    @TextColor      char(7)        = NULL,
    @FontSize       tinyint        = NULL,
    @Alignment      tinyint        = NULL,
    @FileName       nvarchar(260)  = NULL,
    @Role           int            = NULL,
    @Keys           nvarchar(max)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         varchar(30)    = NULL,
    @SortDescending bit            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Allowed bit = 0, @Completed bit = 0, @NewId int, @Result int = 0, @Stale nvarchar(260), @IsSystem bit,
            @SortKey varchar(12) = CASE WHEN @SortBy = 'role' THEN 'role' ELSE 'name' END, @Desc bit = ISNULL(@SortDescending, 0), @RoleFilter int = ISNULL(@Role, 0);

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    SELECT @Allowed = 1, @Completed = CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit)
    FROM dbo.Event AS e
    INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
    WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

    IF @ActionId = 1   -- people of the event: attendees and speakers
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        -- the people that match the search: seeks on the last and the first name, never an OR over the join
        DECLARE @AttendeeHits TABLE (Id int NOT NULL PRIMARY KEY);
        DECLARE @SpeakerHits TABLE (Id int NOT NULL PRIMARY KEY);
        IF @Search IS NOT NULL AND @Allowed = 1
        BEGIN
            INSERT INTO @AttendeeHits (Id)
            SELECT a.Id FROM Event.Attendee AS a WHERE a.EventId = @EventId AND a.LastName LIKE @Search + N'%'
            UNION
            SELECT a.Id FROM Event.Attendee AS a WHERE a.EventId = @EventId AND a.FirstName LIKE @Search + N'%';

            INSERT INTO @SpeakerHits (Id)
            SELECT s.Id FROM Event.Speaker AS s WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND s.LastName LIKE @Search + N'%'
            UNION
            SELECT s.Id FROM Event.Speaker AS s WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND s.FirstName LIKE @Search + N'%';
        END

        ;WITH People AS
        (
            SELECT CAST(a.Id AS bigint) AS RowId, CAST(1 AS tinyint) AS RoleId, a.FirstName, a.LastName, a.Email
            FROM Event.Attendee AS a
            WHERE a.EventId = @EventId AND @Allowed = 1 AND @RoleFilter IN (0, 1)
              AND (@Search IS NULL OR a.Id IN (SELECT h.Id FROM @AttendeeHits AS h))
              AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3)
            UNION ALL
            SELECT CAST(s.Id AS bigint), CAST(2 AS tinyint), s.FirstName, s.LastName, CAST(NULL AS nvarchar(255))
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND @RoleFilter IN (0, 2)
              AND (@Search IS NULL OR s.Id IN (SELECT h.Id FROM @SpeakerHits AS h))
        )
        SELECT CASE WHEN p.RoleId = 1 THEN 'A' ELSE 'S' END + CAST(p.RowId AS varchar(12)) AS [Key], CONCAT(p.FirstName, N' ', p.LastName) AS Name, p.Email,
               CASE WHEN p.RoleId = 1 THEN N'Participant' ELSE N'Speaker' END AS Role
        FROM People AS p
        ORDER BY CASE WHEN @SortKey = 'role' AND @Desc = 0 THEN p.RoleId END ASC,
                 CASE WHEN @SortKey = 'role' AND @Desc = 1 THEN p.RoleId END DESC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 0 THEN p.LastName END ASC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 0 THEN p.FirstName END ASC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 1 THEN p.LastName END DESC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 1 THEN p.FirstName END DESC,
                 p.RoleId, p.RowId
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT (SELECT COUNT_BIG(*) FROM Event.Attendee AS a
                WHERE a.EventId = @EventId AND @Allowed = 1 AND @RoleFilter IN (0, 1)
                  AND (@Search IS NULL OR a.Id IN (SELECT h.Id FROM @AttendeeHits AS h))
                  AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3))
             + (SELECT COUNT_BIG(*) FROM Event.Speaker AS s
                WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND @RoleFilter IN (0, 2)
                  AND (@Search IS NULL OR s.Id IN (SELECT h.Id FROM @SpeakerHits AS h))) AS TotalCount
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- the templates of the event: system first
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT TOP (200) t.Id, t.Title, t.IsSystem, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasBackground
        FROM Event.BadgeTemplate AS t
        WHERE @Allowed = 1 AND t.EventId IS NULL
        UNION ALL
        SELECT TOP (200) t.Id, t.Title, t.IsSystem, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit)
        FROM Event.BadgeTemplate AS t
        WHERE @Allowed = 1 AND t.EventId = @EventId
        ORDER BY IsSystem DESC, Title, Id;
    END
    ELSE IF @ActionId = 3   -- one template
    BEGIN
        SELECT t.Id, t.Title, t.IsSystem, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasBackground
        FROM Event.BadgeTemplate AS t
        WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId);
    END
    ELSE IF @ActionId = 4   -- add a template
    BEGIN
        IF @Allowed = 0
            SET @Result = 0;
        ELSE IF EXISTS (SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.EventId = @EventId AND t.Title = LTRIM(RTRIM(@Title))
                        UNION ALL
                        SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.EventId IS NULL AND t.Title = LTRIM(RTRIM(@Title)))
            SET @Result = -23;
        ELSE
        BEGIN
            INSERT INTO Event.BadgeTemplate (EventId, Title, BodyText, TextColor, FontSize, Alignment, BackgroundFile, IsSystem, CreatedBy)
            VALUES (@EventId, LTRIM(RTRIM(@Title)), @BodyText, @TextColor, @FontSize, @Alignment, @FileName, 0, @UserId);
            SET @Result = CAST(SCOPE_IDENTITY() AS int);
        END

        SELECT @Result AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
    END
    ELSE IF @ActionId = 5   -- delete a template
    BEGIN
        SELECT @NewId = t.Id, @IsSystem = t.IsSystem, @Stale = t.BackgroundFile
        FROM Event.BadgeTemplate AS t
        WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId);

        IF @NewId IS NULL
            SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        ELSE IF @IsSystem = 1
            SELECT -24 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        ELSE
        BEGIN
            DELETE FROM Event.BadgeTemplate WHERE Id = @Id AND EventId = @EventId AND IsSystem = 0;
            SELECT 1 AS Result, @Stale AS FileName;
        END
    END
    ELSE IF @ActionId = 6   -- print data: the header with the template, then the people of the keys
    BEGIN
        SELECT e.Name AS EventName, ISNULL(loc.Name, N'') AS Location, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasBackground
        FROM dbo.Event AS e
        INNER JOIN Event.BadgeTemplate AS t ON t.Id = @Id AND (t.EventId IS NULL OR t.EventId = e.Id)
        LEFT JOIN Event.SupportData AS loc ON loc.Id = e.LocationId
        WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT CASE WHEN x.Kind = 'A' THEN 'A' ELSE 'S' END + CAST(x.RowId AS varchar(12)) AS [Key],
               CASE WHEN x.Kind = 'A' THEN CONCAT(a.FirstName, N' ', a.LastName) ELSE CONCAT(s.FirstName, N' ', s.LastName) END AS Name,
               CASE WHEN x.Kind = 'A' THEN N'Participant' ELSE N'Speaker' END AS Role
        FROM (SELECT TOP (200) CAST(k.[key] AS int) AS Position, LEFT(k.value, 1) AS Kind, TRY_CAST(SUBSTRING(k.value, 2, 9) AS int) AS RowId
              FROM OPENJSON(@Keys) AS k
              ORDER BY CAST(k.[key] AS int)) AS x
        LEFT JOIN Event.Attendee AS a ON x.Kind = 'A' AND a.Id = x.RowId AND a.EventId = @EventId
        LEFT JOIN Event.Speaker AS s ON x.Kind = 'S' AND s.Id = x.RowId AND s.EventId = @EventId AND s.IsDeleted = 0
        WHERE @Allowed = 1 AND (a.Id IS NOT NULL OR s.Id IS NOT NULL)
          AND EXISTS (SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.Id = @Id AND (t.EventId IS NULL OR t.EventId = @EventId))
        ORDER BY x.Position;
    END
    ELSE IF @ActionId = 7   -- the background file of a template
    BEGIN
        SELECT CAST(1 AS int) AS Result, t.BackgroundFile AS FileName
        FROM Event.BadgeTemplate AS t
        WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId)
        UNION ALL
        SELECT 0, CAST(NULL AS nvarchar(260))
        WHERE NOT EXISTS (SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId));
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
