-- The activities of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md row 7.9, phase 7 step C; decisions P43 and P44): the church activities, the activities of
-- a council, association, community, base community or program, and the calendar of all of them. Replaces the legacy dbo.Activties with [dbo].[GetActivties],
-- [GetActivitiesForCalendarView], [SaveActivties] (a cursor over comma-joined organiser tokens), [DeleteActivties] (any row whose DioceseId is 0, AC-3) and
-- [GetActivtiesSupportData]: the organisers were a comma list of ids matched with LIKE over the whole user table (AC-2), the start time was text (AC-6), the church
-- list joined the communities on the wrong column (AC-1) and the institution lookups joined a table to itself (AC-5).
--
-- Tables
--   Parish.Activity           one activity of a parish: the parent (ParentKind 0 church with no ParentId, 1 association, 2 council, 4 community (Parish.Ministry of
--                             that kind), 5 base community, 6 program), the title, the start (datetime2(0)), the status (1 Planned, 2 Pending, 3 In Progress,
--                             4 Completed, 5 Postponed, 6 Cancelled, or NULL "Yet To Start"), the scope, the sponsor, the participants (men, women, children), the
--                             expenses, the results; one live activity per parent, title and day.
--   Parish.ActivityOrganizer  who heads an activity, one row each: a ministry (MinistryId) for a church or program activity, an active member row of the ministry
--                             (MinistryMemberId) for a ministry activity, a member of one of its families (MemberId) for a base community activity.
--
-- Parish.usp_Activity_Manage, @ActionId in ascending order with no gaps; @ParentKind is the controller's, every action is scoped to the parish and the parent kind:
--   1 = insert (DefaultNumber.One)   Result: the new Id, or 0 the parent is not a live one of the parish, -7 the parent is inactive (its activities are read only),
--                                    -4 the start is before the parent's establishment date, -10 no organiser, -2 an organiser does not belong to the parent,
--                                    -99 the parent has an activity with the title on that day
--   2 = update (Two)                 Result: 1, 0 (the row is not of the parish and kind), -7, -4, -10, -2, -99 (the row itself excluded); the parent is the row's;
--                                    the organisers are replaced in the transaction
--   3 = delete (Three)               soft delete; Result: 1, 0, -7
--   4 = get by id (Four)             two result sets: the activity with the parent's name; its organisers (Id, Name)
--   5 = list (Five)                  one page of the activities of one parent (the church: ParentId NULL) (search: prefix of the title; sort startsAt (default, latest
--                                    first) / title / status) with the organiser names, then the count
--   6 = options (Six)                two result sets: the parent (Name, EstablishedOn, IsActive; for the church the parish name and no date); the Headed By choices
--                                    (Id, Name) of the parent
--   7 = calendar (Seven)             the activities of every kind of the parish whose start falls in [@FromDate, @ToDate] (the API limits the span), with the parent
--                                    kind, the parent's name and the status; activities of a deleted parent are left out
-- Depends on: 064_Parish_People.sql, 083_Parish_Ministry.sql, 084_Parish_BaseCommunityProgram.sql (and 058 / 059 for Parish.IdType). Safe to run more than once. Run
-- with sqlcmd -I.
-- Indexes: UX_Activity_Title (the duplicate rule), IX_Activity_Parent (the list and the count), IX_Activity_Calendar (the month), IX_ActivityOrganizer_ActivityId.
-- Plan check (2026-11-13, one parish with 100,000 church activities headed by a council and 100,000 activities of that council over ten years, inserted and rolled
-- back): the church page 1 (latest first) 3 reads plus 30 + 20 for the organiser names and 708 for the count (923 ms with the first compile), a prefix search
-- 858 + 708 (323 ms), the council's page 5,000 by title 2,643 + 707 (312 ms), one month of the calendar 20 reads for about 1,600 activities (215 ms).

IF OBJECT_ID(N'Parish.Activity', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Activity
    (
        Id                 int            IDENTITY (1, 1) NOT NULL,
        ParishId           int            NOT NULL,
        ParentKind         tinyint        NOT NULL,
        ParentId           int            NULL,
        Title              nvarchar(100)  NOT NULL,
        StartsAt           datetime2(0)   NOT NULL,
        StartDate          AS CAST(StartsAt AS date) PERSISTED,
        Status             tinyint        NULL,
        Scope              nvarchar(2000) NULL,
        SponsoredBy        nvarchar(50)   NULL,
        ParticipantsMen    smallint       NULL,
        ParticipantsWomen  smallint       NULL,
        ParticipantsChildren smallint     NULL,
        Expenses           decimal(16, 2) NULL,
        Results            nvarchar(2000) NULL,
        IsDeleted          bit            NOT NULL CONSTRAINT DF_Activity_IsDeleted DEFAULT (0),
        CreatedBy          int            NULL,
        CreatedAt          datetime2(3)   NOT NULL CONSTRAINT DF_Activity_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy          int            NULL,
        UpdatedAt          datetime2(3)   NULL,
        CONSTRAINT PK_Activity PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Activity_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_Activity_Parent CHECK ((ParentKind = 0 AND ParentId IS NULL) OR (ParentKind IN (1, 2, 4, 5, 6) AND ParentId IS NOT NULL)),
        CONSTRAINT CK_Activity_Status CHECK (Status IS NULL OR Status BETWEEN 1 AND 6),
        CONSTRAINT CK_Activity_Participants CHECK ((ParticipantsMen IS NULL OR ParticipantsMen BETWEEN 0 AND 9999)
                                                   AND (ParticipantsWomen IS NULL OR ParticipantsWomen BETWEEN 0 AND 9999)
                                                   AND (ParticipantsChildren IS NULL OR ParticipantsChildren BETWEEN 0 AND 9999)),
        CONSTRAINT CK_Activity_Expenses CHECK (Expenses IS NULL OR Expenses >= 0)
    );
    CREATE UNIQUE INDEX UX_Activity_Title ON Parish.Activity (ParishId, ParentKind, ParentId, StartDate, Title) WHERE IsDeleted = 0;
    CREATE INDEX IX_Activity_Parent ON Parish.Activity (ParishId, ParentKind, ParentId, StartsAt DESC) INCLUDE (Title, Status) WHERE IsDeleted = 0;
    CREATE INDEX IX_Activity_Calendar ON Parish.Activity (ParishId, StartsAt) INCLUDE (ParentKind, ParentId, Title, Status) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.ActivityOrganizer', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ActivityOrganizer
    (
        Id               int IDENTITY (1, 1) NOT NULL,
        ActivityId       int NOT NULL,
        MinistryId       int NULL,
        MinistryMemberId int NULL,
        MemberId         int NULL,
        CONSTRAINT PK_ActivityOrganizer PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ActivityOrganizer_Activity FOREIGN KEY (ActivityId) REFERENCES Parish.Activity (Id),
        CONSTRAINT FK_ActivityOrganizer_Ministry FOREIGN KEY (MinistryId) REFERENCES Parish.Ministry (Id),
        CONSTRAINT FK_ActivityOrganizer_MinistryMember FOREIGN KEY (MinistryMemberId) REFERENCES Parish.MinistryMember (Id),
        CONSTRAINT FK_ActivityOrganizer_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT CK_ActivityOrganizer_One CHECK ((MinistryId IS NOT NULL AND MinistryMemberId IS NULL AND MemberId IS NULL)
                                                   OR (MinistryId IS NULL AND MinistryMemberId IS NOT NULL AND MemberId IS NULL)
                                                   OR (MinistryId IS NULL AND MinistryMemberId IS NULL AND MemberId IS NOT NULL))
    );
    CREATE INDEX IX_ActivityOrganizer_ActivityId ON Parish.ActivityOrganizer (ActivityId) INCLUDE (MinistryId, MinistryMemberId, MemberId);
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Activity_Manage
    @ActionId             int,
    @ParishId             int,
    @ParentKind           tinyint,
    @ParentId             int             = NULL,
    @Id                   int             = NULL,
    @Title                nvarchar(100)   = NULL,
    @StartsAt             datetime2(0)    = NULL,
    @Status               tinyint         = NULL,
    @Scope                nvarchar(2000)  = NULL,
    @SponsoredBy          nvarchar(50)    = NULL,
    @ParticipantsMen      smallint        = NULL,
    @ParticipantsWomen    smallint        = NULL,
    @ParticipantsChildren smallint        = NULL,
    @Expenses             decimal(16, 2)  = NULL,
    @Results              nvarchar(2000)  = NULL,
    @Organizers           Parish.IdType   READONLY,
    @FromDate             date            = NULL,
    @ToDate               date            = NULL,
    @CreatedBy            int             = NULL,
    @UpdatedBy            int             = NULL,
    @PageNumber           int             = 1,
    @PageSize             int             = 10,
    @Search               nvarchar(100)   = NULL,
    @SortBy               nvarchar(50)    = NULL,
    @SortDescending       bit             = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Church tinyint = 0, @BaseCommunityKind tinyint = 5, @ProgramKind tinyint = 6, @ActiveMember tinyint = 1;

    IF @ActionId = 7
    BEGIN
        SELECT a.Id, a.ParentKind, a.ParentId,
               CASE a.ParentKind WHEN 0 THEN p.Name WHEN 5 THEN b.Name WHEN 6 THEN g.Name ELSE m.Name END AS ParentName,
               a.Title, a.StartsAt, a.Status
        FROM Parish.Activity AS a
             INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId
             LEFT JOIN Parish.Ministry AS m ON a.ParentKind IN (1, 2, 4) AND m.Id = a.ParentId AND m.IsDeleted = 0
             LEFT JOIN Parish.BaseCommunity AS b ON a.ParentKind = 5 AND b.Id = a.ParentId AND b.IsDeleted = 0
             LEFT JOIN Parish.ParishProgram AS g ON a.ParentKind = 6 AND g.Id = a.ParentId AND g.IsDeleted = 0
        WHERE a.ParishId = @ParishId AND a.IsDeleted = 0
          AND a.StartsAt >= CAST(@FromDate AS datetime2(0)) AND a.StartsAt < DATEADD(DAY, 1, CAST(@ToDate AS datetime2(0)))
          AND (a.ParentKind = 0 OR m.Id IS NOT NULL OR b.Id IS NOT NULL OR g.Id IS NOT NULL)
        ORDER BY a.StartsAt, a.Id;
        RETURN;
    END

    -- The row's parent for an update, a delete and a get (never the request's).
    IF @ActionId IN (2, 3, 4)
    BEGIN
        SELECT @ParentId = ParentId FROM Parish.Activity WHERE Id = @Id AND ParishId = @ParishId AND ParentKind = @ParentKind AND IsDeleted = 0;
        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId <> 4
                SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ParentKind = @Church
        SET @ParentId = NULL;

    -- The parent: its name, establishment date and status; NULL name when it is not a live one of the parish and kind.
    DECLARE @ParentName nvarchar(200), @ParentEstablishedOn date, @ParentActive bit;
    IF @ParentKind = @Church
        SELECT @ParentName = Name, @ParentEstablishedOn = NULL, @ParentActive = 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0;
    ELSE IF @ParentKind = @BaseCommunityKind
        SELECT @ParentName = Name, @ParentEstablishedOn = EstablishedOn, @ParentActive = IsActive FROM Parish.BaseCommunity WHERE Id = @ParentId AND ParishId = @ParishId AND IsDeleted = 0;
    ELSE IF @ParentKind = @ProgramKind
        SELECT @ParentName = Name, @ParentEstablishedOn = EstablishedOn, @ParentActive = 1 FROM Parish.ParishProgram WHERE Id = @ParentId AND ParishId = @ParishId AND IsDeleted = 0;
    ELSE
        SELECT @ParentName = Name, @ParentEstablishedOn = EstablishedOn, @ParentActive = IsActive FROM Parish.Ministry WHERE Id = @ParentId AND ParishId = @ParishId AND Kind = @ParentKind AND IsDeleted = 0;

    IF @ActionId IN (1, 2, 3)
    BEGIN
        IF @ParentName IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ParentActive = 0
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @ParentEstablishedOn IS NOT NULL AND CAST(@StartsAt AS date) < @ParentEstablishedOn
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Organizers)
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        -- Every organiser belongs to the parent: active ministries of the parish (church, program), active member rows of the ministry, members of its families.
        IF EXISTS (SELECT 1
                   FROM @Organizers AS o
                   WHERE NOT ((@ParentKind IN (0, 6) AND EXISTS (SELECT 1 FROM Parish.Ministry AS m WHERE m.Id = o.Id AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1))
                              OR (@ParentKind IN (1, 2, 4) AND EXISTS (SELECT 1 FROM Parish.MinistryMember AS mm WHERE mm.Id = o.Id AND mm.MinistryId = @ParentId AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember))
                              OR (@ParentKind = 5 AND EXISTS (SELECT 1 FROM Parish.Member AS pm INNER JOIN Parish.Family AS f ON f.Id = pm.FamilyId
                                                              WHERE pm.Id = o.Id AND pm.IsDeleted = 0 AND pm.IsArchived = 0 AND f.BaseCommunityId = @ParentId AND f.IsDeleted = 0))))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Activity
                   WHERE ParishId = @ParishId AND ParentKind = @ParentKind AND (ParentId = @ParentId OR (ParentId IS NULL AND @ParentId IS NULL))
                     AND StartDate = CAST(@StartsAt AS date) AND Title = @Title AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                INSERT INTO Parish.Activity (ParishId, ParentKind, ParentId, Title, StartsAt, Status, Scope, SponsoredBy, ParticipantsMen, ParticipantsWomen, ParticipantsChildren,
                                             Expenses, Results, CreatedBy)
                VALUES (@ParishId, @ParentKind, @ParentId, @Title, @StartsAt, @Status, @Scope, @SponsoredBy, @ParticipantsMen, @ParticipantsWomen, @ParticipantsChildren,
                        @Expenses, @Results, @CreatedBy);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.Activity
                SET Title = @Title, StartsAt = @StartsAt, Status = @Status, Scope = @Scope, SponsoredBy = @SponsoredBy, ParticipantsMen = @ParticipantsMen,
                    ParticipantsWomen = @ParticipantsWomen, ParticipantsChildren = @ParticipantsChildren, Expenses = @Expenses, Results = @Results,
                    UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                DELETE FROM Parish.ActivityOrganizer WHERE ActivityId = @Id;
            END

            INSERT INTO Parish.ActivityOrganizer (ActivityId, MinistryId, MinistryMemberId, MemberId)
            SELECT @Id,
                   CASE WHEN @ParentKind IN (0, 6) THEN o.Id END,
                   CASE WHEN @ParentKind IN (1, 2, 4) THEN o.Id END,
                   CASE WHEN @ParentKind = 5 THEN o.Id END
            FROM @Organizers AS o;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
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
        UPDATE Parish.Activity
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND ParentKind = @ParentKind AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        IF @ParentName IS NULL
            RETURN;

        SELECT a.Id, a.ParentKind, a.ParentId, @ParentName AS ParentName, @ParentActive AS ParentIsActive, a.Title, a.StartsAt, a.Status, a.Scope, a.SponsoredBy,
               a.ParticipantsMen, a.ParticipantsWomen, a.ParticipantsChildren, a.Expenses, a.Results
        FROM Parish.Activity AS a
        WHERE a.Id = @Id;

        SELECT o.Id AS RowId,
               COALESCE(o.MinistryId, o.MinistryMemberId, o.MemberId) AS Id,
               COALESCE(m.Name, mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName, pm.LastName + N', ' + pm.FirstName) AS Name
        FROM Parish.ActivityOrganizer AS o
             LEFT JOIN Parish.Ministry AS m ON m.Id = o.MinistryId
             LEFT JOIN Parish.MinistryMember AS mm ON mm.Id = o.MinistryMemberId
             LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
             LEFT JOIN Parish.Member AS pm ON pm.Id = o.MemberId
        WHERE o.ActivityId = @Id
        ORDER BY o.Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        IF @ParentName IS NULL
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(100)) AS Title, CAST(NULL AS datetime2(0)) AS StartsAt, CAST(NULL AS tinyint) AS Status,
                   CAST(NULL AS nvarchar(max)) AS HeadedBy;
            SELECT 0 AS TotalCount;
            RETURN;
        END

        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT a.Id
        FROM Parish.Activity AS a
        WHERE a.ParishId = @ParishId AND a.ParentKind = @ParentKind AND (a.ParentId = @ParentId OR (a.ParentId IS NULL AND @ParentId IS NULL)) AND a.IsDeleted = 0
          AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN a.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN a.Title END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN a.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN a.Status END DESC,
                 CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN a.StartsAt END ASC,
                 a.StartsAt DESC,
                 a.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT a.Id, a.Title, a.StartsAt, a.Status,
               (SELECT STRING_AGG(COALESCE(m.Name, mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName,
                                           pm.LastName + N', ' + pm.FirstName), N'; ')
                FROM Parish.ActivityOrganizer AS o
                     LEFT JOIN Parish.Ministry AS m ON m.Id = o.MinistryId
                     LEFT JOIN Parish.MinistryMember AS mm ON mm.Id = o.MinistryMemberId
                     LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
                     LEFT JOIN Parish.Member AS pm ON pm.Id = o.MemberId
                WHERE o.ActivityId = a.Id) AS HeadedBy
        FROM @Page AS pg
             INNER JOIN Parish.Activity AS a ON a.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Activity AS a
        WHERE a.ParishId = @ParishId AND a.ParentKind = @ParentKind AND (a.ParentId = @ParentId OR (a.ParentId IS NULL AND @ParentId IS NULL)) AND a.IsDeleted = 0
          AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT @ParentName AS Name, @ParentEstablishedOn AS EstablishedOn, @ParentActive AS IsActive WHERE @ParentName IS NOT NULL;

        IF @ParentName IS NULL
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(210)) AS Name;
        ELSE IF @ParentKind IN (0, 6)
            SELECT m.Id, m.Name FROM Parish.Ministry AS m WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 ORDER BY m.Name, m.Id;
        ELSE IF @ParentKind = 5
            SELECT pm.Id, pm.LastName + N', ' + pm.FirstName AS Name
            FROM Parish.Family AS f
                 INNER JOIN Parish.Member AS pm ON pm.FamilyId = f.Id
            WHERE f.BaseCommunityId = @ParentId AND f.IsDeleted = 0 AND pm.IsDeleted = 0 AND pm.IsArchived = 0
            ORDER BY pm.LastName, pm.FirstName, pm.Id;
        ELSE
            SELECT mm.Id, COALESCE(mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) + N' (' + r.Name + N')' AS Name
            FROM Parish.MinistryMember AS mm
                 INNER JOIN dbo.ManagementRole AS r ON r.Id = mm.ManagementRoleId
                 LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
                 LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
            WHERE mm.MinistryId = @ParentId AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember
            ORDER BY r.SortOrder, Name, mm.Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Activity_Manage: unknown @ActionId.', 1;
END
GO
