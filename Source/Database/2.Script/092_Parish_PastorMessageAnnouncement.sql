-- The pastor message and the announcements of a parish (Doc/Migration/ParishPortal/MAPPING.md rows 9.8 and 9.7, phase 9 step A, decisions P54 and P56).
-- Replaces [Parish].[GetPastorMessageDetails], [SavePastorMessageDetails] (a smallint key, a duplicate-text check on a one-row table) and [Diocese].[GetAnnouncementDetails],
-- [SaveAnnouncementDetails], [DeleteAnnouncementDetails], [Parish].[GetAnnouncementSupportData] (an anonymous controller; the role and the user taken from the
-- request body; the audience kept as a CSV and again in dbo.AnnouncementsXref; dates sorted as MM/dd/yyyy text; future announcements shown at once; the author
-- overwritten by the last editor; two result sets after an update).
--
-- Tables
--   Parish.PastorMessage          the one current message of a parish (plain text, P56).
--   dbo.Announcement              an announcement of a diocese (ParishId NULL, written by the Diocese service) or of one parish (P54): the title (unique in its scope
--                                 among the live rows), the plain-text content, DateFrom and DateTo (optional, not before DateFrom); soft delete, audit; the author is
--                                 CreatedBy and never changes.
--   dbo.AnnouncementAudience      the audience of an announcement: a dbo.Role id, or a legacy code -1 All, -2 Diocese, -3 Parish, -4 Family Head, -5 Diocese
--                                 Ministries Head, -6 Ministries Head.
--   dbo.AnnouncementAudienceType  the table type of the audience.
--
-- Parish.usp_PastorMessage_Manage, @ActionId in ascending order with no gaps:
--   1 = save (DefaultNumber.One)     insert or update the row of the parish; Result: 1, or 0 the parish is gone
--   2 = get (Two)                    the message with its last change, or no row
-- Parish.usp_Announcement_Manage, @ActionId in ascending order with no gaps; @UserId and @RoleId are the token's:
--   1 = insert (One)                 Result: the new Id, or 0 the parish is gone, -5 an audience a parish may not address, -99 the title exists in the parish
--   2 = update (Two)                 Result: 1, 0 (not a live announcement of the parish), -7 the caller is not the author, -5, -99 (the row itself excluded); the
--                                    audience is replaced in the transaction
--   3 = delete (Three)               soft delete; Result: 1, 0, -7
--   4 = get by id (Four)             two result sets: the announcement with IsDiocese, CanEdit and the author, then its audience ids and names (the codes in the order of the options, then the roles by name); no row when the caller
--                                    may not see it
--   5 = list (Five)                  one page of the announcements the caller may see (the parish's own, and the diocese's addressed to the parish level): current
--                                    ones (DateFrom <= today, DateTo empty or not past) by default, or those inside @FromDate..@ToDate; search: prefix of the title;
--                                    sort dateFrom (default, latest first) / title; then the count
--   6 = options (Six)                the audiences a parish may address: All, Family Head, Ministries Head and the roles of the parish (not Admin, Pastor, Associate
--                                    and Assistant Pastor, who see every announcement of the parish)
-- Visibility (the legacy rule, on the server): a parish announcement is seen by the Admin (role 1) and the Pastor (6), by its author, and by the callers its audience
-- names (All, the caller's role, Family Head when the caller heads a live family, Ministries Head when the caller is an active Director or President of a live
-- ministry); a diocese announcement of the parish's diocese is seen by the Admin and the Pastor unless it is addressed to the Diocese Ministries Head only, and by
-- the others when it is addressed to All, Parish or their role.
-- Depends on: 004_dbo_Role.sql, 013_dbo_Parish.sql, 065_Parish_Family.sql, 066_Parish_Member.sql, 083_Parish_Ministry.sql. Safe to run more than once. Run with
-- sqlcmd -I.
-- Indexes: UX_Announcement_Title, IX_Announcement_Parish, IX_Announcement_Diocese, IX_AnnouncementAudience_AudienceId.
-- Plan check (2026-11-13, one parish with 100,000 current announcements, half addressed to All and half to Staff, inserted and rolled back): a member's page 1
-- (50,000 visible) 2,118 + 176 audience reads and 1.8 s, the Pastor's page 1 (100,000 visible) 1,292 reads and 0.8 s, a prefix search 2,123 + 300 (0.2 s), page
-- 5,000 by title 1,292 (0.9 s). The first version tested the audience once per announcement (300,000 audience reads, 3.1 s); the audience branch now starts from
-- IX_AnnouncementAudience_AudienceId and the page is cut from the visible set. The cost left is the visible set itself (needed for the count); a parish holds a
-- few hundred current announcements, not 100,000.

IF OBJECT_ID(N'Parish.PastorMessage', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.PastorMessage
    (
        ParishId  int           NOT NULL,
        Message   nvarchar(max) NOT NULL,
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_PastorMessage_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_PastorMessage PRIMARY KEY CLUSTERED (ParishId),
        CONSTRAINT FK_PastorMessage_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
END
GO

IF OBJECT_ID(N'dbo.Announcement', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Announcement
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        DioceseId int           NOT NULL,
        ParishId  int           NULL,
        Title     nvarchar(200) NOT NULL,
        Content   nvarchar(max) NOT NULL,
        DateFrom  date          NOT NULL,
        DateTo    date          NULL,
        IsDeleted bit           NOT NULL CONSTRAINT DF_Announcement_IsDeleted DEFAULT (0),
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_Announcement_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_Announcement PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Announcement_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Announcement_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_Announcement_Dates CHECK (DateTo IS NULL OR DateTo >= DateFrom)
    );
    CREATE UNIQUE INDEX UX_Announcement_Title ON dbo.Announcement (DioceseId, ParishId, Title) WHERE IsDeleted = 0;
    CREATE INDEX IX_Announcement_Parish ON dbo.Announcement (ParishId, DateFrom DESC, Id DESC) INCLUDE (Title, DateTo, CreatedBy) WHERE IsDeleted = 0;
    CREATE INDEX IX_Announcement_Diocese ON dbo.Announcement (DioceseId, DateFrom DESC, Id DESC) INCLUDE (Title, DateTo) WHERE IsDeleted = 0 AND ParishId IS NULL;
END
GO

IF OBJECT_ID(N'dbo.AnnouncementAudience', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AnnouncementAudience
    (
        AnnouncementId int NOT NULL,
        AudienceId     int NOT NULL,
        CONSTRAINT PK_AnnouncementAudience PRIMARY KEY CLUSTERED (AnnouncementId, AudienceId),
        CONSTRAINT FK_AnnouncementAudience_Announcement FOREIGN KEY (AnnouncementId) REFERENCES dbo.Announcement (Id),
        CONSTRAINT CK_AnnouncementAudience_AudienceId CHECK (AudienceId > 0 OR AudienceId BETWEEN -6 AND -1)
    );
    CREATE INDEX IX_AnnouncementAudience_AudienceId ON dbo.AnnouncementAudience (AudienceId);
END
GO

IF TYPE_ID(N'dbo.AnnouncementAudienceType') IS NULL
BEGIN
    CREATE TYPE dbo.AnnouncementAudienceType AS TABLE (AudienceId int NOT NULL PRIMARY KEY);
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_PastorMessage_Manage
    @ActionId  int,
    @ParishId  int,
    @Message   nvarchar(max) = NULL,
    @UpdatedBy int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        UPDATE Parish.PastorMessage WITH (UPDLOCK, HOLDLOCK) SET Message = @Message, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE ParishId = @ParishId;

        IF @@ROWCOUNT = 0
            INSERT INTO Parish.PastorMessage (ParishId, Message, CreatedBy) VALUES (@ParishId, @Message, @UpdatedBy);

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        SELECT pm.Message, COALESCE(pm.UpdatedAt, pm.CreatedAt) AS ChangedAt
        FROM Parish.PastorMessage AS pm
        WHERE pm.ParishId = @ParishId;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_PastorMessage_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Announcement_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int                          = NULL,
    @RoleId         int                          = NULL,
    @Id             int                          = NULL,
    @Title          nvarchar(200)                = NULL,
    @Content        nvarchar(max)                = NULL,
    @DateFrom       date                         = NULL,
    @DateTo         date                         = NULL,
    @Audiences      dbo.AnnouncementAudienceType READONLY,
    @FromDate       date                         = NULL,
    @ToDate         date                         = NULL,
    @PageNumber     int                          = 1,
    @PageSize       int                          = 10,
    @Search         nvarchar(100)                = NULL,
    @SortBy         nvarchar(50)                 = NULL,
    @SortDescending bit                          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DioceseId int = (SELECT p.DioceseId FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0);

    -- The roles a parish may address (the Admin and the pastors see every parish announcement anyway), with the three legacy codes.
    DECLARE @Offered TABLE (AudienceId int NOT NULL PRIMARY KEY, Name nvarchar(50) NOT NULL, SortOrder int NOT NULL);
    IF @ActionId IN (1, 2, 6)
    BEGIN
        INSERT INTO @Offered (AudienceId, Name, SortOrder) VALUES (-1, N'All', 1), (-4, N'Family Head', 2), (-6, N'Ministries Head', 3);
        INSERT INTO @Offered (AudienceId, Name, SortOrder)
        SELECT r.Id, r.Name, 4
        FROM dbo.Role AS r
        WHERE r.IsDeleted = 0 AND r.RoleType IN (0, 2) AND (r.ParishId IS NULL OR r.ParishId = @ParishId) AND r.Id NOT IN (1, 6, 11, 12);
    END

    IF @ActionId IN (1, 2)
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM dbo.Announcement WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM dbo.Announcement WHERE Id = @Id AND CreatedBy = @UserId)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Audiences) OR EXISTS (SELECT 1 FROM @Audiences AS a WHERE NOT EXISTS (SELECT 1 FROM @Offered AS o WHERE o.AudienceId = a.AudienceId))
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Announcement WITH (UPDLOCK, HOLDLOCK)
                   WHERE DioceseId = @DioceseId AND ParishId = @ParishId AND Title = @Title AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                INSERT INTO dbo.Announcement (DioceseId, ParishId, Title, Content, DateFrom, DateTo, CreatedBy)
                VALUES (@DioceseId, @ParishId, @Title, @Content, @DateFrom, @DateTo, @UserId);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE dbo.Announcement
                SET Title = @Title, Content = @Content, DateFrom = @DateFrom, DateTo = @DateTo, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                DELETE FROM dbo.AnnouncementAudience WHERE AnnouncementId = @Id;
            END

            INSERT INTO dbo.AnnouncementAudience (AnnouncementId, AudienceId) SELECT @Id, a.AudienceId FROM @Audiences AS a;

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
        IF NOT EXISTS (SELECT 1 FROM dbo.Announcement WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.Announcement WHERE Id = @Id AND CreatedBy = @UserId)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE dbo.Announcement SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT o.AudienceId AS Id, o.Name FROM @Offered AS o ORDER BY o.SortOrder, o.Name;
        RETURN;
    END

    -- The audiences the caller matches (actions 4 and 5).
    DECLARE @SeesAll bit = CASE WHEN @RoleId IN (1, 6) THEN 1 ELSE 0 END;
    DECLARE @MemberId int = (SELECT m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0);
    DECLARE @Mine TABLE (AudienceId int NOT NULL PRIMARY KEY);
    INSERT INTO @Mine (AudienceId) VALUES (-1);
    IF @RoleId > 0
        INSERT INTO @Mine (AudienceId) VALUES (@RoleId);
    IF EXISTS (SELECT 1 FROM Parish.Family AS f WHERE f.HeadMemberId = @MemberId AND f.ParishId = @ParishId AND f.IsDeleted = 0)
        INSERT INTO @Mine (AudienceId) VALUES (-4);
    IF EXISTS (SELECT 1
               FROM Parish.MinistryMember AS mm
                    INNER JOIN Parish.Ministry AS mi ON mi.Id = mm.MinistryId
               WHERE mi.ParishId = @ParishId AND mi.IsDeleted = 0 AND mm.IsDeleted = 0 AND mm.Status = 1 AND mm.ManagementRoleId IN (1, 2)
                 AND ((mm.PersonType = 10 AND mm.MemberId = @MemberId) OR (mm.PersonType = 6 AND mm.UserId = @UserId)))
        INSERT INTO @Mine (AudienceId) VALUES (-6);
    DECLARE @MineDiocese TABLE (AudienceId int NOT NULL PRIMARY KEY);
    INSERT INTO @MineDiocese (AudienceId) VALUES (-1), (-3);
    IF @RoleId > 0
        INSERT INTO @MineDiocese (AudienceId) VALUES (@RoleId);

    DECLARE @Today date = CAST(SYSDATETIME() AS date);
    DECLARE @Visible TABLE (Id int NOT NULL PRIMARY KEY, DateFrom date NOT NULL, Title nvarchar(200) NOT NULL);

    -- Three set-based branches (a UNION removes the overlaps): the parish rows the caller sees by role or authorship; the parish rows whose audience the caller
    -- matches, driven from IX_AnnouncementAudience_AudienceId; the diocese rows addressed to the parish level.
    INSERT INTO @Visible (Id, DateFrom, Title)
    SELECT a.Id, a.DateFrom, a.Title
    FROM dbo.Announcement AS a
    WHERE a.ParishId = @ParishId AND a.IsDeleted = 0
      AND (@ActionId <> 4 OR a.Id = @Id)
      AND (@ActionId = 4 OR (@FromDate IS NULL AND a.DateFrom <= @Today AND (a.DateTo IS NULL OR a.DateTo >= @Today))
                         OR (@FromDate IS NOT NULL AND a.DateFrom >= @FromDate AND a.DateFrom <= @ToDate AND (a.DateTo IS NULL OR a.DateTo <= @ToDate)))
      AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
      AND (@SeesAll = 1 OR a.CreatedBy = @UserId)
    UNION
    SELECT a.Id, a.DateFrom, a.Title
    FROM (SELECT DISTINCT aa.AnnouncementId FROM dbo.AnnouncementAudience AS aa INNER JOIN @Mine AS m ON m.AudienceId = aa.AudienceId) AS x
         INNER JOIN dbo.Announcement AS a ON a.Id = x.AnnouncementId
    WHERE @SeesAll = 0 AND a.ParishId = @ParishId AND a.IsDeleted = 0
      AND (@ActionId <> 4 OR a.Id = @Id)
      AND (@ActionId = 4 OR (@FromDate IS NULL AND a.DateFrom <= @Today AND (a.DateTo IS NULL OR a.DateTo >= @Today))
                         OR (@FromDate IS NOT NULL AND a.DateFrom >= @FromDate AND a.DateFrom <= @ToDate AND (a.DateTo IS NULL OR a.DateTo <= @ToDate)))
      AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
    UNION
    SELECT a.Id, a.DateFrom, a.Title
    FROM dbo.Announcement AS a
    WHERE a.DioceseId = @DioceseId AND a.ParishId IS NULL AND a.IsDeleted = 0
      AND (@ActionId <> 4 OR a.Id = @Id)
      AND (@ActionId = 4 OR (@FromDate IS NULL AND a.DateFrom <= @Today AND (a.DateTo IS NULL OR a.DateTo >= @Today))
                         OR (@FromDate IS NOT NULL AND a.DateFrom >= @FromDate AND a.DateFrom <= @ToDate AND (a.DateTo IS NULL OR a.DateTo <= @ToDate)))
      AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
      AND ((@SeesAll = 1 AND EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS aa WHERE aa.AnnouncementId = a.Id AND aa.AudienceId <> -5))
           OR EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS aa INNER JOIN @MineDiocese AS m ON m.AudienceId = aa.AudienceId WHERE aa.AnnouncementId = a.Id))
    OPTION (RECOMPILE);
    IF @ActionId = 4
    BEGIN
        SELECT a.Id, a.Title, a.Content, a.DateFrom, a.DateTo, CAST(CASE WHEN a.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               CAST(CASE WHEN a.ParishId = @ParishId AND a.CreatedBy = @UserId THEN 1 ELSE 0 END AS bit) AS CanEdit,
               CONCAT_WS(N' ', u.FirstName, u.LastName) AS AuthorName
        FROM @Visible AS v
             INNER JOIN dbo.Announcement AS a ON a.Id = v.Id
             LEFT JOIN dbo.UserDetails AS u ON u.Id = a.CreatedBy;

        SELECT aa.AudienceId AS Id, COALESCE(r.Name, codes.Name) AS Name
        FROM @Visible AS v
             INNER JOIN dbo.AnnouncementAudience AS aa ON aa.AnnouncementId = v.Id
             LEFT JOIN dbo.Role AS r ON r.Id = aa.AudienceId
             LEFT JOIN (VALUES (-1, N'All'), (-2, N'Diocese'), (-3, N'Parish'), (-4, N'Family Head'), (-5, N'Diocese Ministries Head'), (-6, N'Ministries Head'))
                       AS codes (Id, Name) ON codes.Id = aa.AudienceId
        ORDER BY CASE aa.AudienceId WHEN -1 THEN 1 WHEN -4 THEN 2 WHEN -6 THEN 3 WHEN -3 THEN 4 WHEN -2 THEN 5 WHEN -5 THEN 6 ELSE 7 END, COALESCE(r.Name, codes.Name);
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT v.Id
        FROM @Visible AS v
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN v.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN v.Title END DESC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN v.DateFrom END ASC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN v.Id END ASC,
                 v.DateFrom DESC, v.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT a.Id, a.Title, a.DateFrom, a.DateTo, CAST(CASE WHEN a.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               CAST(CASE WHEN a.ParishId = @ParishId AND a.CreatedBy = @UserId THEN 1 ELSE 0 END AS bit) AS CanEdit,
               (SELECT STRING_AGG(COALESCE(r.Name, codes.Name), N', ') WITHIN GROUP (ORDER BY CASE aa.AudienceId WHEN -1 THEN 1 WHEN -4 THEN 2 WHEN -6 THEN 3 WHEN -3 THEN 4 WHEN -2 THEN 5 WHEN -5 THEN 6 ELSE 7 END, COALESCE(r.Name, codes.Name))
                FROM dbo.AnnouncementAudience AS aa
                     LEFT JOIN dbo.Role AS r ON r.Id = aa.AudienceId
                     LEFT JOIN (VALUES (-1, N'All'), (-2, N'Diocese'), (-3, N'Parish'), (-4, N'Family Head'), (-5, N'Diocese Ministries Head'), (-6, N'Ministries Head'))
                               AS codes (Id, Name) ON codes.Id = aa.AudienceId
                WHERE aa.AnnouncementId = a.Id) AS PostTo
        FROM @Page AS pg
             INNER JOIN dbo.Announcement AS a ON a.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Visible;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Announcement_Manage: unknown @ActionId.', 1;
END
GO
