-- The announcements and the Bishop's message of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md rows 3.1 and 3.2, phase 8, decision D18). Replaces the legacy
-- Diocese.Announcements + dbo.AnnouncementsXref with [Diocese].[GetAnnouncementDetails], [Diocese].[SaveAnnouncementDetails], [Diocese].[DeleteAnnouncementDetails],
-- [Parish].[GetAnnouncementSupportData] and Diocese.BishopMessages with [Diocese].[GetBishopMessageDetails], [Diocese].[SaveBishopMessageDetails]. The legacy defects are not
-- reproduced: no [Authorize] (the role and the user came from the browser, so the visibility rule was bypassable: now both come from the token); an update that matched a row of ANY
-- diocese and overwrote DioceseId and CreatedBy with client values; a delete that did not check the author although the screen did (now 403 for a non-author); an update that
-- returned 200 and then also -99 (two result sets); a filtered list that sent createdBy instead of userId so IsAuthor was always 0; the text stored as rich HTML and rendered with
-- dangerouslySetInnerHTML (stored XSS: the text is PLAIN TEXT now and the page shows it as text); the message rendered as raw HTML on the dashboard.
-- Tables (dbo: the Parish portal shares them, Parish README decision 10):
--   dbo.Announcement          Id, DioceseId, ParishId (NULL = a diocese announcement; the Parish portal writes its own rows with a parish, so every Diocese query filters ParishId IS NULL),
--                             Title (200, unique per diocese and parish among the live rows: the legacy -99 rule, now UX_Announcement_Title), Content (the text; the column is nvarchar(max) as the
--                             Parish portal created it, the API holds it to 4,000 characters), DateFrom, DateTo (NULL = no end; never before DateFrom), soft delete, audit columns.
--   dbo.AnnouncementAudience  the audience of an announcement, one row per code: a positive code is a dbo.Role id, the negative codes are the legacy special audiences (-1 All, -2 Diocese,
--                             -3 Parish, -4 Family Head, -5 Diocese Ministries Head, -6 Ministries Head of a parish). The Diocese portal offers -1, -3, -5, -6 (named "Parish Ministries Head"
--                             in its list, as the legacy page did) and the roles below; -2 and -4 are Parish-portal codes.
--   Diocese.BishopMessage     one current message per diocese (DioceseId is the primary key), plain text up to 4,000 characters, audit columns. It is in the Diocese schema because only the
--                             Diocese service uses it (rule 0.25), like Parish.PastorMessage.
-- The two announcement tables and their indexes were created on the shared development database by the Parish portal's phase (the same definitions are repeated here, guarded by IF
-- OBJECT_ID IS NULL, so a database built from these scripts has them; on the shared database they already exist and are left as they are). This script adds only
-- IX_Announcement_Diocese_List (the list of the Diocese portal, below) and Diocese.BishopMessage.
-- Diocese.usp_Announcement_Manage: @DioceseId, @CallerId (the signed-in user: visibility, authorship) and the audit users always come from the token. @ActionId in ascending order with no
-- gaps:
--   1 = insert (DefaultNumber.One)    @Title, @Content, @DateFrom, @DateTo, @Audiences (a JSON array of codes, at least one, each offered, none twice). Result: the new Id, or -2 an audience
--                                     is not offered or not a number or listed twice or none, -99 the title exists in the diocese
--   2 = update (Two)                  @Id and the same values. Result: 1, 0 the announcement is not a live diocese announcement of the diocese, -3 the caller is not its author, -2, -99
--                                     (the row itself excluded). The audience is replaced in the transaction; DioceseId and CreatedBy are never touched
--   3 = delete (Three)                @Id; soft delete. Result: 1, 0, -3
--   4 = get by id (Four)              @Id; two result sets: the row (Id, Title, Content, DateFrom, DateTo, IsAuthor), then its audience (Id, Name); both empty when the announcement is not
--                                     one the caller may see (another diocese, deleted, or outside the caller's audience: the visibility rule below, WITHOUT the date rule)
--   5 = list (Five)                   one page (search: prefix of the title; sort title, dateFrom (the default when no sort is given: latest first), dateTo; Id is the tie-breaker) of the
--                                     announcements the caller may see (Id, Title, DateFrom, DateTo, IsAuthor, PostTo = the audience names joined with ", "), then TotalCount. Date rule: with
--                                     no @FromDate the announcements whose DateTo is today (UTC date) or later or empty; with @FromDate and @ToDate (the "previous announcements" filter) those
--                                     whose DateFrom is inside the range and whose DateTo is empty or not after @ToDate (the rule of the Parish portal's procedure)
--   6 = audience options (Six)        (Id, Name): All, Parish, Diocese Ministries Head, Parish Ministries Head, then the roles the diocese can address: the global roles of RoleType 0 and 1 and
--                                     the diocese's own roles (RoleType 1), not deleted, minus Admin (1), Bishop (4), Associate Pastor (11) and Assistant Pastor (12), by name
-- Visibility (actions 4 and 5): a caller who holds the Admin role (1) or the Bishop role (4) (dbo.UserDetails.PrimaryRoleId or dbo.UserRole) sees every live diocese announcement of the
-- diocese; any other caller sees those he or she wrote, those addressed to All (-1), to a role the caller holds, and, when the caller is an ACTIVE Director, President or Vice President
-- (management roles 1 to 3) of an ACTIVE live ministry of the diocese (the CanEdit rule of the Groups pages, script 092), those addressed to -5. One statement for the page and one for
-- the total, each a single pass over the diocese's range of IX_Announcement_Diocese_List with a probe of the audience's primary key per row for a caller who is not an Admin or a Bishop.
-- Diocese.usp_BishopMessage_Manage: @DioceseId and @UpdatedBy from the token. @ActionId: 1 = get (One) the row (Message) or none; 2 = save (Two) inserts or updates the diocese's one
-- row in one transaction (saving the same text again is a success). Result: 1.
-- Depends on: 003_dbo_Diocese.sql, 004_dbo_Role.sql, 005_dbo_UserDetails.sql, 013_dbo_Parish.sql, 056_dbo_Role_ParishId.sql, 089_Diocese_Ministry.sql. Safe to run more than once.
-- Run with sqlcmd -C -I -b.
-- Indexes: UX_Announcement_Title (the title rule), IX_Announcement_Diocese_List (DioceseId, ParishId, IsDeleted, DateFrom, Id) INCLUDE (Title, DateTo, CreatedBy): a plain index, not a
-- filtered one, because the optimizer did not match the filtered IX_Announcement_Diocese for the list (it scanned the whole table, 3,082 reads for one diocese of 1,000 rows, or read a
-- key lookup per row), whereas this one is sought on the diocese and the parish level and covers every column the list reads; PK_Announcement (the rows of the page and the get by id),
-- PK_AnnouncementAudience (the probe and the audience of a row). IX_Announcement_Diocese, IX_Announcement_Parish and IX_AnnouncementAudience_AudienceId are the Parish portal's.
-- Plan check (2026-11-16, shared development database, rolled back; .claude/phases/Diocese/phase-8-communication/db-plan-100-announcement.sql, steady state, ms of one call):
--   100 dioceses of 1,000 announcements, the caller's diocese 1: Admin page 1 31 ms (page 4 reads, count 12 reads), page 2000 (past the end here) sorted by title 47 ms, search 31 ms, range 31 ms; a Pastor
--   who is a council President (515 of the 1,000 rows visible): page 1 93 ms, deep page by end date 120 ms, range 78 ms, search 78 ms; get by id 0 to 9 ms; options 0 ms; update 31 ms; insert 15 ms.
--   Stress, all 100,000 in the caller's diocese: Admin page 1 46 ms (7 reads, count 842 reads), deep page by title 119 ms, search 62 ms, range 47 ms; the Pastor (26,000 to 68,000 rows
--   visible, one probe of the audience per row) page 1 234 ms, deep page 515 ms, range 775 ms, search 198 ms; get by id and update 15 ms. No scan of the clustered index, no key lookup
--   in the list; the first call of a procedure compiles (about 120 ms); the rows were rolled back and the counts return to zero.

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
    CREATE INDEX IX_Announcement_Parish ON dbo.Announcement (ParishId, DateFrom, Id) INCLUDE (Title, DateTo, CreatedBy) WHERE IsDeleted = 0;
    CREATE INDEX IX_Announcement_Diocese ON dbo.Announcement (DioceseId, DateFrom, Id) INCLUDE (Title, DateTo) WHERE IsDeleted = 0 AND ParishId IS NULL;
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
        CONSTRAINT CK_AnnouncementAudience_AudienceId CHECK (AudienceId > 0 OR (AudienceId >= -6 AND AudienceId <= -1))
    );
    CREATE INDEX IX_AnnouncementAudience_AudienceId ON dbo.AnnouncementAudience (AudienceId);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Announcement') AND name = N'IX_Announcement_Diocese_List')
    CREATE INDEX IX_Announcement_Diocese_List ON dbo.Announcement (DioceseId, ParishId, IsDeleted, DateFrom, Id) INCLUDE (Title, DateTo, CreatedBy);
GO

IF OBJECT_ID(N'Diocese.BishopMessage', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.BishopMessage
    (
        DioceseId int            NOT NULL,
        Message   nvarchar(4000) NOT NULL,
        CreatedBy int            NULL,
        CreatedAt datetime2(3)   NOT NULL CONSTRAINT DF_BishopMessage_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int            NULL,
        UpdatedAt datetime2(3)   NULL,
        CONSTRAINT PK_BishopMessage PRIMARY KEY CLUSTERED (DioceseId),
        CONSTRAINT FK_BishopMessage_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id)
    );
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Announcement_Manage
    @ActionId       int,
    @DioceseId      int,
    @CallerId       int,
    @Id             int            = NULL,
    @Title          nvarchar(200)  = NULL,
    @Content        nvarchar(4000) = NULL,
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

CREATE OR ALTER PROCEDURE Diocese.usp_BishopMessage_Manage
    @ActionId  int,
    @DioceseId int,
    @Message   nvarchar(4000) = NULL,
    @CreatedBy int            = NULL,
    @UpdatedBy int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 2
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1
    BEGIN
        SELECT b.Message FROM Diocese.BishopMessage AS b WHERE b.DioceseId = @DioceseId;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF EXISTS (SELECT 1 FROM Diocese.BishopMessage WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @DioceseId)
            UPDATE Diocese.BishopMessage SET Message = @Message, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE DioceseId = @DioceseId;
        ELSE
            INSERT INTO Diocese.BishopMessage (DioceseId, Message, CreatedBy) VALUES (@DioceseId, @Message, @CreatedBy);

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END
GO
