-- Parish Prayer, Bible readings, livestream and Mass readings: scripts 858 to 878 combined into one script (owner request 2026-12-11).
-- The 21 scripts below were merged in their original order, unchanged except where a part says otherwise, and the originals were deleted:
--   858_Parish_Prayer.sql
--   859_Parish_Prayer_IntentionLength_PrayToggle.sql
--   860_Parish_ModuleFeature_PrayerSingleMenu.sql
--   861_Parish_Prayer_PostedAs_OptionalIntention.sql
--   862_Parish_Rosary_Novena.sql
--   863_Parish_Bible_Readings.sql
--   864_Parish_Today_Resources.sql
--   865_Parish_Livestream_Adoration.sql
--   866_Parish_PrayerContent_Manage.sql
--   867_Parish_PrayerContent_Manage2.sql
--   868_Parish_PrayerGaps.sql
--   869_Parish_SaintOfTheDay.sql
--   870_Parish_ModuleFeature_PrayerContentMenus.sql
--   871_Parish_CatholicResource_File.sql
--   872_Parish_PrayerWall_DeleteOwn.sql
--   873_Parish_PrayerRequest_HasPrayed.sql
--   874_Parish_PrayerRequest_IsMine.sql
--   875_Parish_CatholicResource_ChurchWideList.sql
--   876_Parish_ModuleFeature_ReadingPlans.sql
--   877_Parish_ReadingPlan_ReaderCounts.sql
--   878_Parish_MassReading_FullText.sql
-- Re-runnable on an empty or an already migrated database: every part is guarded (IF NOT EXISTS, CREATE OR ALTER, ADD only when missing). One change to part 858: its menu row guard for
-- Parish.ModuleFeature 131 accepts the route /prayer-wall (fresh build) and /prayer (after part 860 ran), so the combined script can run again on a database that already has 860.
-- Depends on the scripts before 858. Run with sqlcmd -C -I -b.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- =====================================================================================================================
-- Part 858_Parish_Prayer.sql
-- =====================================================================================================================
-- The parish prayer wall (Parish, owner request 2026-12-09: the "Prayer requests & wall" tab of the Parishioner Portal prototype, https://demo.optionc.com/parish/prayer.html#prayer).
-- Two pages with separate menu features and rights: the MEMBER page "Prayer Wall" (feature 131: the wall, "I prayed", the request form, "My prayer requests") and the
-- ADMIN page "Prayer Requests" (feature 130: every request with its audience, hide / close / delete, the Prayers of the Faithful and Mass intention flag, and the
-- prayer chain members). Nothing is e-mailed (owner decision: store only): the audience of a request only decides who can read it.
--
-- Tables
--   Parish.PrayerRequest         one intention: the parish and the signed-in user of the token (UserId, and the user's member row when there is one), "Pray for" (PrayFor),
--                                category (1 Healing, 2 Repose of the soul, 3 Family, 4 Thanksgiving, 5 Guidance, 6 Other), intention text, audience (1 Prayer wall, 2 Prayer chain
--                                only, 3 Clergy only), anonymous flag (the wall shows "Anonymous"; the staff page always shows the requester), include in the Prayers of the
--                                Faithful on Sunday, included in the Mass intentions (set by staff), status (1 Active, 2 Closed by the requester or staff, 3 Hidden by staff),
--                                the number of prayers, ExpiresAt (a wall request shows for 30 days: CreatedAt + 30 days; NULL for the other audiences); soft delete, audit.
--   Parish.PrayerRequestPrayed   one row per user and request that pressed "I prayed" (primary key RequestId, UserId: a user prays once).
--   Parish.PrayerChainMember     a member of the parish prayer chain (unique per parish and member).
--
-- Parish.usp_PrayerWall_Manage (member page), @ActionId in ascending order with no gaps; @ParishId and @UserId are the token's:
--   1 = insert a request (DefaultNumber.One)        Result: the new Id (the user's member row is stored when there is one; an Audience 1 request gets ExpiresAt)
--   2 = close the caller's request (Two)            Result: 1, 0 (not the caller's own active request of the parish)
--   3 = "I prayed" (Three)                          Result: 1 (the count rises by one), 0 (not on the wall: wrong parish, not Audience 1, not Active, expired), -1 (the caller already prayed)
--   4 = wall list (Four)                            one page of the Audience 1, Active, not expired requests of the parish (@Category filter; newest first, Id DESC), then the count;
--                                                   with HasPrayed and IsMine of the caller; PostedBy is "Anonymous" or "First L."
--   5 = my requests (Five)                          one page of the caller's own requests (any audience and status, newest first), then the count
--   6 = summary (Six)                               IntentionCount and PrayerCount of the wall, ChainMemberCount of the active prayer chain, in one row
-- Parish.usp_PrayerRequest_Manage (admin page), @ActionId in ascending order with no gaps:
--   1 = get by id (One)                             one request with the requester's name and e-mail, or no row
--   2 = list (Two)                                  one page (filters @Audience, @Category, @Status; search: a prefix of "Pray for" or of the requester's first or last name;
--                                                   sortBy createdAt (default, newest first), prayFor, category, status, prayedCount; Id as the tie-breaker), then the count
--   3 = set the status (Three)                      @Status 1 to 3; Result: 1, 0 (not a live request of the parish)
--   4 = set the Mass intention flag (Four)          Result: 1, 0
--   5 = delete (Five)                               soft delete; Result: 1, 0
-- Parish.usp_PrayerChain_Manage (admin page), @ActionId in ascending order with no gaps:
--   1 = add a member (One)                          Result: the new Id, -1 (the member is already in the chain), -2 (not a live member of the parish)
--   2 = remove a member (Two)                       Result: 1, 0
--   3 = list (Three)                                one page (search: a prefix of the member's last or first name; by last name, first name, Id), then the count
-- Menu: Parish.ModuleFeature 130 "Prayer Requests" (/prayer-requests) and 131 "Prayer Wall" (/prayer-wall), both top items like 62 Mass Requests. Default rights (ParishId NULL;
-- a right that exists is never changed): 130 Read/Write for Admin 1, Pastor 6, Staff 7, Associate Pastor 11 and Assistant Pastor 12; 131 Read/Write for the same roles and for
-- Member 10 (every user may post and pray). Every right stays editable on the User Rights page.
-- Indexes (created with the tables): IX_PrayerRequest_Wall (filtered to the wall rows), IX_PrayerRequest_Admin, IX_PrayerRequest_Mine, IX_PrayerChainMember_Parish; the lookups by
-- primary key need none. Plan check: pending, no development database was reachable when the script was written (see Source/Tests/Database/Parish/prayer).
-- Depends on: 054_Parish_ModuleFeature.sql, 057_Parish_UserRight.sql, 064_Parish_People.sql (Parish.Member), 005_dbo_UserDetails.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'Parish.PrayerRequest', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.PrayerRequest
    (
        Id                         int           IDENTITY (1, 1) NOT NULL,
        ParishId                   int           NOT NULL,
        UserId                     int           NOT NULL,
        MemberId                   int           NULL,
        PrayFor                    nvarchar(150) NOT NULL,
        Category                   tinyint       NOT NULL,
        Intention                  nvarchar(1000) NOT NULL,
        Audience                   tinyint       NOT NULL CONSTRAINT DF_PrayerRequest_Audience DEFAULT (1),
        IsAnonymous                bit           NOT NULL CONSTRAINT DF_PrayerRequest_IsAnonymous DEFAULT (0),
        IncludeInPrayersOfFaithful bit           NOT NULL CONSTRAINT DF_PrayerRequest_IncludePof DEFAULT (0),
        IncludedInMassIntentions   bit           NOT NULL CONSTRAINT DF_PrayerRequest_IncludedMass DEFAULT (0),
        Status                     tinyint       NOT NULL CONSTRAINT DF_PrayerRequest_Status DEFAULT (1),
        PrayedCount                int           NOT NULL CONSTRAINT DF_PrayerRequest_PrayedCount DEFAULT (0),
        ExpiresAt                  datetime2(3)  NULL,
        IsDeleted                  bit           NOT NULL CONSTRAINT DF_PrayerRequest_IsDeleted DEFAULT (0),
        CreatedBy                  int           NULL,
        CreatedAt                  datetime2(3)  NOT NULL CONSTRAINT DF_PrayerRequest_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy                  int           NULL,
        UpdatedAt                  datetime2(3)  NULL,
        CONSTRAINT PK_PrayerRequest PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PrayerRequest_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_PrayerRequest_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_PrayerRequest_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT CK_PrayerRequest_Category CHECK (Category BETWEEN 1 AND 6),
        CONSTRAINT CK_PrayerRequest_Audience CHECK (Audience BETWEEN 1 AND 3),
        CONSTRAINT CK_PrayerRequest_Status CHECK (Status BETWEEN 1 AND 3),
        CONSTRAINT CK_PrayerRequest_PrayedCount CHECK (PrayedCount >= 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrayerRequest_Wall' AND object_id = OBJECT_ID(N'Parish.PrayerRequest'))
    CREATE INDEX IX_PrayerRequest_Wall ON Parish.PrayerRequest (ParishId, CreatedAt DESC, Id DESC)
        INCLUDE (UserId, Category, Intention, IsAnonymous, PrayedCount, ExpiresAt) WHERE Audience = 1 AND Status = 1 AND IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrayerRequest_Admin' AND object_id = OBJECT_ID(N'Parish.PrayerRequest'))
    CREATE INDEX IX_PrayerRequest_Admin ON Parish.PrayerRequest (ParishId, CreatedAt DESC, Id DESC)
        INCLUDE (UserId, PrayFor, Category, Audience, Status, PrayedCount, IsAnonymous, IncludeInPrayersOfFaithful, IncludedInMassIntentions) WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrayerRequest_Mine' AND object_id = OBJECT_ID(N'Parish.PrayerRequest'))
    CREATE INDEX IX_PrayerRequest_Mine ON Parish.PrayerRequest (UserId, CreatedAt DESC, Id DESC)
        INCLUDE (ParishId, PrayFor, Category, Intention, Audience, IsAnonymous, Status, PrayedCount, IncludedInMassIntentions) WHERE IsDeleted = 0;
GO

IF OBJECT_ID(N'Parish.PrayerRequestPrayed', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.PrayerRequestPrayed
    (
        RequestId int          NOT NULL,
        UserId    int          NOT NULL,
        PrayedAt  datetime2(3) NOT NULL CONSTRAINT DF_PrayerRequestPrayed_PrayedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_PrayerRequestPrayed PRIMARY KEY CLUSTERED (RequestId, UserId),
        CONSTRAINT FK_PrayerRequestPrayed_Request FOREIGN KEY (RequestId) REFERENCES Parish.PrayerRequest (Id),
        CONSTRAINT FK_PrayerRequestPrayed_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id)
    );
END
GO

IF OBJECT_ID(N'Parish.PrayerChainMember', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.PrayerChainMember
    (
        Id        int          IDENTITY (1, 1) NOT NULL,
        ParishId  int          NOT NULL,
        MemberId  int          NOT NULL,
        IsActive  bit          NOT NULL CONSTRAINT DF_PrayerChainMember_IsActive DEFAULT (1),
        CreatedBy int          NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_PrayerChainMember_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int          NULL,
        UpdatedAt datetime2(3) NULL,
        CONSTRAINT PK_PrayerChainMember PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PrayerChainMember_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_PrayerChainMember_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT UX_PrayerChainMember_ParishMember UNIQUE (ParishId, MemberId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrayerChainMember_Parish' AND object_id = OBJECT_ID(N'Parish.PrayerChainMember'))
    CREATE INDEX IX_PrayerChainMember_Parish ON Parish.PrayerChainMember (ParishId, IsActive) INCLUDE (MemberId);
GO

-- Member page: the wall, "I prayed", the form and the caller's own requests.
CREATE OR ALTER PROCEDURE Parish.usp_PrayerWall_Manage
    @ActionId                   int,
    @ParishId                   int,
    @UserId                     int,
    @Id                         int            = NULL,
    @PrayFor                    nvarchar(150)  = NULL,
    @Category                   tinyint        = NULL,
    @Intention                  nvarchar(1000) = NULL,
    @Audience                   tinyint        = NULL,
    @IsAnonymous                bit            = NULL,
    @IncludeInPrayersOfFaithful bit            = NULL,
    @PageNumber                 int            = 1,
    @PageSize                   int            = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();

    IF @ActionId = 1        -- insert
    BEGIN
        IF @Category NOT BETWEEN 1 AND 6 OR @Audience NOT BETWEEN 1 AND 3
            THROW 50002, N'Parish.usp_PrayerWall_Manage: the category must be 1 to 6 and the audience 1 to 3.', 1;

        DECLARE @MemberId int;
        SELECT @MemberId = m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.UserId IS NOT NULL AND m.ParishId = @ParishId AND m.IsDeleted = 0;

        INSERT INTO Parish.PrayerRequest (ParishId, UserId, MemberId, PrayFor, Category, Intention, Audience, IsAnonymous, IncludeInPrayersOfFaithful, ExpiresAt, CreatedBy, CreatedAt)
        VALUES (@ParishId, @UserId, @MemberId, @PrayFor, @Category, @Intention, @Audience, ISNULL(@IsAnonymous, 0), ISNULL(@IncludeInPrayersOfFaithful, 0),
                CASE WHEN @Audience = 1 THEN DATEADD(DAY, 30, @Now) END, @UserId, @Now);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
    END
    ELSE IF @ActionId = 2   -- close the caller's own active request
    BEGIN
        UPDATE Parish.PrayerRequest SET Status = 2, UpdatedBy = @UserId, UpdatedAt = @Now
        WHERE Id = @Id AND ParishId = @ParishId AND UserId = @UserId AND Status = 1 AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 3   -- "I prayed"
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.PrayerRequest AS r
                       WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.PrayerRequestPrayed AS p WHERE p.RequestId = @Id AND p.UserId = @UserId)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO Parish.PrayerRequestPrayed (RequestId, UserId, PrayedAt) VALUES (@Id, @UserId, @Now);
            UPDATE Parish.PrayerRequest SET PrayedCount = PrayedCount + 1 WHERE Id = @Id;
            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            -- Two clicks at once: the primary key refused the second row, so the caller already prayed.
            IF ERROR_NUMBER() IN (2601, 2627)
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- wall list: one page, then the count
    BEGIN
        SELECT r.Id, r.PrayFor, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Intention,
               CASE WHEN r.IsAnonymous = 1 THEN N'Anonymous'
                    ELSE u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + LEFT(u.LastName, 1) + N'.' END END AS PostedBy,
               r.CreatedAt AS PostedAt, r.PrayedCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.PrayerRequestPrayed AS p WHERE p.RequestId = r.Id AND p.UserId = @UserId) THEN 1 ELSE 0 END AS bit) AS HasPrayed,
               CAST(CASE WHEN r.UserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsMine
        FROM Parish.PrayerRequest AS r
        INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now
          AND (@Category IS NULL OR r.Category = @Category)
        ORDER BY r.CreatedAt DESC, r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.PrayerRequest AS r
        WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now
          AND (@Category IS NULL OR r.Category = @Category)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 5   -- my requests: one page, then the count
    BEGIN
        SELECT r.Id, r.PrayFor, r.Intention, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Audience, CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END AS AudienceName,
               r.IsAnonymous, r.CreatedAt, r.Status, CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END AS StatusName,
               r.PrayedCount, r.IncludedInMassIntentions
        FROM Parish.PrayerRequest AS r
        WHERE r.UserId = @UserId AND r.ParishId = @ParishId AND r.IsDeleted = 0
        ORDER BY r.CreatedAt DESC, r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM Parish.PrayerRequest AS r WHERE r.UserId = @UserId AND r.ParishId = @ParishId AND r.IsDeleted = 0;
    END
    ELSE IF @ActionId = 6   -- summary
    BEGIN
        SELECT (SELECT COUNT(1) FROM Parish.PrayerRequest AS r
                WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now) AS IntentionCount,
               (SELECT ISNULL(SUM(CAST(r.PrayedCount AS bigint)), 0) FROM Parish.PrayerRequest AS r
                WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now) AS PrayerCount,
               (SELECT COUNT(1) FROM Parish.PrayerChainMember AS c WHERE c.ParishId = @ParishId AND c.IsActive = 1) AS ChainMemberCount;
    END
    ELSE
        THROW 50001, N'Parish.usp_PrayerWall_Manage: unknown ActionId.', 1;
END
GO

-- Admin page: every request of the parish.
CREATE OR ALTER PROCEDURE Parish.usp_PrayerRequest_Manage
    @ActionId                 int,
    @ParishId                 int,
    @UserId                   int            = NULL,
    @Id                       int            = NULL,
    @Audience                 tinyint        = NULL,
    @Category                 tinyint        = NULL,
    @Status                   tinyint        = NULL,
    @IncludedInMassIntentions bit            = NULL,
    @PageNumber               int            = 1,
    @PageSize                 int            = 10,
    @Search                   nvarchar(100)  = NULL,
    @SortBy                   nvarchar(50)   = NULL,
    @SortDescending           bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- get by id
    BEGIN
        SELECT r.Id, r.PrayFor, r.Intention, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Audience, CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END AS AudienceName,
               u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + u.LastName END AS RequesterName, u.Email AS RequesterEmail,
               r.IsAnonymous, r.IncludeInPrayersOfFaithful, r.IncludedInMassIntentions, r.Status,
               CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END AS StatusName, r.PrayedCount, r.CreatedAt
        FROM Parish.PrayerRequest AS r
        INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.IsDeleted = 0;
    END
    ELSE IF @ActionId = 2   -- list: one page, then the count
    BEGIN
        DECLARE @SearchTerm nvarchar(100) = NULLIF(LTRIM(RTRIM(@Search)), N'');
        DECLARE @LikeTerm nvarchar(102) = CASE WHEN @SearchTerm IS NULL THEN NULL ELSE N'%' + @SearchTerm + N'%' END;

        SELECT r.Id, r.PrayFor, r.Intention, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Audience, CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END AS AudienceName,
               u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + u.LastName END AS RequesterName, u.Email AS RequesterEmail,
               r.IsAnonymous, r.IncludeInPrayersOfFaithful, r.IncludedInMassIntentions, r.Status,
               CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END AS StatusName, r.PrayedCount, r.CreatedAt
        FROM Parish.PrayerRequest AS r
        INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@Audience IS NULL OR r.Audience = @Audience)
          AND (@Category IS NULL OR r.Category = @Category)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@LikeTerm IS NULL
               OR r.PrayFor LIKE @LikeTerm
               OR r.Intention LIKE @LikeTerm
               OR u.FirstName LIKE @LikeTerm
               OR u.LastName LIKE @LikeTerm
               OR (u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + u.LastName END) LIKE @LikeTerm
               OR CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END LIKE @LikeTerm
               OR CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END LIKE @LikeTerm
               OR CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END LIKE @LikeTerm)
        ORDER BY CASE WHEN @SortBy = N'prayFor' AND @SortDescending = 1 THEN r.PrayFor END DESC,
                 CASE WHEN @SortBy = N'prayFor' AND @SortDescending = 0 THEN r.PrayFor END ASC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 1 THEN r.Category END DESC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 0 THEN r.Category END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.Status END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.Status END ASC,
                 CASE WHEN @SortBy = N'prayedCount' AND @SortDescending = 1 THEN r.PrayedCount END DESC,
                 CASE WHEN @SortBy = N'prayedCount' AND @SortDescending = 0 THEN r.PrayedCount END ASC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 0 THEN r.CreatedAt END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy = N'createdAt' OR @SortBy NOT IN (N'prayFor', N'category', N'status', N'prayedCount') THEN r.CreatedAt END DESC,
                 r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.PrayerRequest AS r
        INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@Audience IS NULL OR r.Audience = @Audience)
          AND (@Category IS NULL OR r.Category = @Category)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@LikeTerm IS NULL
               OR r.PrayFor LIKE @LikeTerm
               OR r.Intention LIKE @LikeTerm
               OR u.FirstName LIKE @LikeTerm
               OR u.LastName LIKE @LikeTerm
               OR (u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + u.LastName END) LIKE @LikeTerm
               OR CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END LIKE @LikeTerm
               OR CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END LIKE @LikeTerm
               OR CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END LIKE @LikeTerm)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 3   -- set the status
    BEGIN
        IF @Status NOT BETWEEN 1 AND 3
            THROW 50002, N'Parish.usp_PrayerRequest_Manage: the status must be 1 to 3.', 1;

        UPDATE Parish.PrayerRequest SET Status = @Status, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 4   -- set the Mass intention flag
    BEGIN
        UPDATE Parish.PrayerRequest SET IncludedInMassIntentions = ISNULL(@IncludedInMassIntentions, 0), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 5   -- delete (soft)
    BEGIN
        UPDATE Parish.PrayerRequest SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE
        THROW 50001, N'Parish.usp_PrayerRequest_Manage: unknown ActionId.', 1;
END
GO

-- Admin page: the prayer chain members of the parish.
CREATE OR ALTER PROCEDURE Parish.usp_PrayerChain_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @MemberId       int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- add a member
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = @MemberId AND m.ParishId = @ParishId AND m.IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.PrayerChainMember AS c WHERE c.ParishId = @ParishId AND c.MemberId = @MemberId)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        BEGIN TRY
            INSERT INTO Parish.PrayerChainMember (ParishId, MemberId, CreatedBy) VALUES (@ParishId, @MemberId, @UserId);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END TRY
        BEGIN CATCH
            -- Two adds at once: the unique key refused the second row.
            IF ERROR_NUMBER() IN (2601, 2627)
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- remove a member
    BEGIN
        DELETE FROM Parish.PrayerChainMember WHERE Id = @Id AND ParishId = @ParishId;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 3   -- list: one page, then the count
    BEGIN
        SELECT c.Id, c.MemberId, m.FirstName + N' ' + m.LastName AS MemberName, m.Email, c.IsActive
        FROM Parish.PrayerChainMember AS c
        INNER JOIN Parish.Member AS m ON m.Id = c.MemberId
        WHERE c.ParishId = @ParishId AND m.IsDeleted = 0
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%')
        ORDER BY m.LastName, m.FirstName, c.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.PrayerChainMember AS c
        INNER JOIN Parish.Member AS m ON m.Id = c.MemberId
        WHERE c.ParishId = @ParishId AND m.IsDeleted = 0
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, N'Parish.usp_PrayerChain_Manage: unknown ActionId.', 1;
END
GO

-- Menu rows 130 and 131 and their default rights (the same guard as 123 and 124: stop when an id is used by another row).
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 130)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (130, NULL, N'Prayer Requests', 1, N'/prayer-requests', N'ClipboardList', 41, 1);
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 131)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (131, NULL, N'Prayer Wall', 1, N'/prayer-wall', N'HeartHandshake', 42, 1);
GO

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 130 AND RoutePath = N'/prayer-requests')
    THROW 50004, N'Parish.ModuleFeature 130 is used by another row: choose the next free id for Prayer Requests.', 1;
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 131 AND RoutePath IN (N'/prayer-wall', N'/prayer'))
    THROW 50004, N'Parish.ModuleFeature 131 is used by another row: choose the next free id for Prayer Wall.', 1;
GO

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, d.RoleId, d.FeatureId, d.AccessRight
FROM (VALUES (1, 130, 1), (6, 130, 1), (7, 130, 1), (11, 130, 1), (12, 130, 1),
             (1, 131, 1), (6, 131, 1), (7, 131, 1), (10, 131, 1), (11, 131, 1), (12, 131, 1)) AS d (RoleId, FeatureId, AccessRight)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = d.RoleId AND mr.FeatureId = d.FeatureId);
GO


-- =====================================================================================================================
-- Part 859_Parish_Prayer_IntentionLength_PrayToggle.sql
-- =====================================================================================================================
-- Parish prayer wall, two changes to match the Parishioner Portal prototype (https://demo.optionc.com/parish/prayer.html#prayer), owner request 2026-12-09:
--   1. "Your intention" holds at most 400 characters (the prototype's limit): Parish.PrayerRequest.Intention nvarchar(1000) -> nvarchar(400). The two indexes that carry the column
--      (IX_PrayerRequest_Wall, IX_PrayerRequest_Mine) are dropped and created again around the change, because a column in an index cannot be shortened. The change stops with an error
--      (nothing is truncated) when a stored intention is longer than 400 characters.
--   2. "I prayed" is a toggle: Parish.usp_PrayerWall_Manage ActionId 3 withdraws the caller's earlier prayer (the row of Parish.PrayerRequestPrayed is deleted, PrayedCount drops by one,
--      never below 0) instead of answering -1. Result: 1 the prayer was recorded, 2 the prayer was withdrawn, 0 not on the wall (wrong parish, not Audience 1, not Active, expired).
--      -1 is retired. The other ActionIds are those of script 858, unchanged.
-- Depends on 858_Parish_Prayer.sql. Safe to run more than once. Run with sqlcmd -C -I -b. No list or plan change: the list procedures and indexes are the same as in 858.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Parish.PrayerRequest') AND name = N'Intention' AND max_length <> 800)
BEGIN
    IF EXISTS (SELECT 1 FROM Parish.PrayerRequest WHERE LEN(Intention) > 400)
        THROW 50003, N'Parish.PrayerRequest.Intention holds a text longer than 400 characters: shorten it before running this script.', 1;

    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrayerRequest_Wall' AND object_id = OBJECT_ID(N'Parish.PrayerRequest'))
        DROP INDEX IX_PrayerRequest_Wall ON Parish.PrayerRequest;
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrayerRequest_Mine' AND object_id = OBJECT_ID(N'Parish.PrayerRequest'))
        DROP INDEX IX_PrayerRequest_Mine ON Parish.PrayerRequest;

    ALTER TABLE Parish.PrayerRequest ALTER COLUMN Intention nvarchar(400) NOT NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrayerRequest_Wall' AND object_id = OBJECT_ID(N'Parish.PrayerRequest'))
    CREATE INDEX IX_PrayerRequest_Wall ON Parish.PrayerRequest (ParishId, CreatedAt DESC, Id DESC)
        INCLUDE (UserId, Category, Intention, IsAnonymous, PrayedCount, ExpiresAt) WHERE Audience = 1 AND Status = 1 AND IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrayerRequest_Mine' AND object_id = OBJECT_ID(N'Parish.PrayerRequest'))
    CREATE INDEX IX_PrayerRequest_Mine ON Parish.PrayerRequest (UserId, CreatedAt DESC, Id DESC)
        INCLUDE (ParishId, PrayFor, Category, Intention, Audience, IsAnonymous, Status, PrayedCount, IncludedInMassIntentions) WHERE IsDeleted = 0;
GO

-- Parish.usp_PrayerWall_Manage version 2 (member page), @ActionId in ascending order with no gaps; @ParishId and @UserId are the token's:
--   1 = insert a request (DefaultNumber.One)        Result: the new Id (the user's member row is stored when there is one; an Audience 1 request gets ExpiresAt)
--   2 = close the caller's request (Two)            Result: 1, 0 (not the caller's own active request of the parish)
--   3 = "I prayed", a toggle (Three)                Result: 1 (the prayer is recorded, the count rises by one), 2 (the caller's earlier prayer is withdrawn, the count drops by one),
--                                                   0 (not on the wall: wrong parish, not Audience 1, not Active, expired); -1 is retired
--   4 = wall list (Four)                            one page of the Audience 1, Active, not expired requests of the parish (@Category filter; newest first, Id DESC), then the count;
--                                                   with HasPrayed and IsMine of the caller; PostedBy is "Anonymous" or "First L."
--   5 = my requests (Five)                          one page of the caller's own requests (any audience and status, newest first), then the count
--   6 = summary (Six)                               IntentionCount and PrayerCount of the wall, ChainMemberCount of the active prayer chain, in one row
CREATE OR ALTER PROCEDURE Parish.usp_PrayerWall_Manage
    @ActionId                   int,
    @ParishId                   int,
    @UserId                     int,
    @Id                         int            = NULL,
    @PrayFor                    nvarchar(150)  = NULL,
    @Category                   tinyint        = NULL,
    @Intention                  nvarchar(400)  = NULL,
    @Audience                   tinyint        = NULL,
    @IsAnonymous                bit            = NULL,
    @IncludeInPrayersOfFaithful bit            = NULL,
    @PageNumber                 int            = 1,
    @PageSize                   int            = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();

    IF @ActionId = 1        -- insert
    BEGIN
        IF @Category NOT BETWEEN 1 AND 6 OR @Audience NOT BETWEEN 1 AND 3
            THROW 50002, N'Parish.usp_PrayerWall_Manage: the category must be 1 to 6 and the audience 1 to 3.', 1;

        DECLARE @MemberId int;
        SELECT @MemberId = m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.UserId IS NOT NULL AND m.ParishId = @ParishId AND m.IsDeleted = 0;

        INSERT INTO Parish.PrayerRequest (ParishId, UserId, MemberId, PrayFor, Category, Intention, Audience, IsAnonymous, IncludeInPrayersOfFaithful, ExpiresAt, CreatedBy, CreatedAt)
        VALUES (@ParishId, @UserId, @MemberId, @PrayFor, @Category, @Intention, @Audience, ISNULL(@IsAnonymous, 0), ISNULL(@IncludeInPrayersOfFaithful, 0),
                CASE WHEN @Audience = 1 THEN DATEADD(DAY, 30, @Now) END, @UserId, @Now);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
    END
    ELSE IF @ActionId = 2   -- close the caller's own active request
    BEGIN
        UPDATE Parish.PrayerRequest SET Status = 2, UpdatedBy = @UserId, UpdatedAt = @Now
        WHERE Id = @Id AND ParishId = @ParishId AND UserId = @UserId AND Status = 1 AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 3   -- "I prayed": a toggle
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.PrayerRequest AS r
                       WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            DELETE FROM Parish.PrayerRequestPrayed WHERE RequestId = @Id AND UserId = @UserId;

            IF @@ROWCOUNT > 0
            BEGIN
                UPDATE Parish.PrayerRequest SET PrayedCount = CASE WHEN PrayedCount > 0 THEN PrayedCount - 1 ELSE 0 END WHERE Id = @Id;
                COMMIT TRANSACTION;
                SELECT 2 AS Result;
            END
            ELSE
            BEGIN
                INSERT INTO Parish.PrayerRequestPrayed (RequestId, UserId, PrayedAt) VALUES (@Id, @UserId, @Now);
                UPDATE Parish.PrayerRequest SET PrayedCount = PrayedCount + 1 WHERE Id = @Id;
                COMMIT TRANSACTION;
                SELECT 1 AS Result;
            END
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            -- Two clicks at once: the primary key refused the second row, so the first click already recorded the prayer.
            IF ERROR_NUMBER() IN (2601, 2627)
                SELECT 1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- wall list: one page, then the count
    BEGIN
        SELECT r.Id, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Intention,
               CASE WHEN r.IsAnonymous = 1 THEN N'Anonymous'
                    ELSE u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + LEFT(u.LastName, 1) + N'.' END END AS PostedBy,
               r.CreatedAt AS PostedAt, r.PrayedCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.PrayerRequestPrayed AS p WHERE p.RequestId = r.Id AND p.UserId = @UserId) THEN 1 ELSE 0 END AS bit) AS HasPrayed,
               CAST(CASE WHEN r.UserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsMine
        FROM Parish.PrayerRequest AS r
        INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now
          AND (@Category IS NULL OR r.Category = @Category)
        ORDER BY r.CreatedAt DESC, r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.PrayerRequest AS r
        WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now
          AND (@Category IS NULL OR r.Category = @Category)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 5   -- my requests: one page, then the count
    BEGIN
        SELECT r.Id, r.PrayFor, r.Intention, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Audience, CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END AS AudienceName,
               r.IsAnonymous, r.CreatedAt, r.Status, CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END AS StatusName,
               r.PrayedCount, r.IncludedInMassIntentions
        FROM Parish.PrayerRequest AS r
        WHERE r.UserId = @UserId AND r.ParishId = @ParishId AND r.IsDeleted = 0
        ORDER BY r.CreatedAt DESC, r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM Parish.PrayerRequest AS r WHERE r.UserId = @UserId AND r.ParishId = @ParishId AND r.IsDeleted = 0;
    END
    ELSE IF @ActionId = 6   -- summary
    BEGIN
        SELECT (SELECT COUNT(1) FROM Parish.PrayerRequest AS r
                WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now) AS IntentionCount,
               (SELECT ISNULL(SUM(CAST(r.PrayedCount AS bigint)), 0) FROM Parish.PrayerRequest AS r
                WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now) AS PrayerCount,
               (SELECT COUNT(1) FROM Parish.PrayerChainMember AS c WHERE c.ParishId = @ParishId AND c.IsActive = 1) AS ChainMemberCount;
    END
    ELSE
        THROW 50001, N'Parish.usp_PrayerWall_Manage: unknown ActionId.', 1;
END
GO


-- =====================================================================================================================
-- Part 860_Parish_ModuleFeature_PrayerSingleMenu.sql
-- =====================================================================================================================
-- Parish Prayer: one menu entry with tabs (owner request 2026-12-09: "in the single menu all the functionality need to show as tab").
-- Parish.ModuleFeature 131 "Prayer Wall" becomes the menu item "Prayer" (route /prayer, Kind 1, top link). Parish.ModuleFeature 130 "Prayer Requests" stays a feature of its own
-- (its rights, defaults and API checks do not change) but becomes a child row of 131 (Kind 2, route marker /prayer-requests): it is not drawn in the sidebar (the sidebar draws a
-- Kind 2 row only under a header without a route), and the Prayer page reads its right to show the staff tabs (Prayer Requests, Prayer Chain Members). Ids and rights stay.
-- Run order: 858, 859, then this script. Re-running 858 after this script stops at its row guard (131 is no longer /prayer-wall); run the three in order on a fresh build only.
-- No procedure, no list, no new index: no plan check. Depends on 858_Parish_Prayer.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 131) OR NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 130)
    THROW 50006, N'Parish.ModuleFeature 130 or 131 is missing: run 858_Parish_Prayer.sql first.', 1;
GO

BEGIN TRANSACTION;

UPDATE Parish.ModuleFeature SET Title = N'Prayer', RoutePath = N'/prayer'
WHERE Id = 131 AND (Title <> N'Prayer' OR RoutePath IS NULL OR RoutePath <> N'/prayer');

UPDATE Parish.ModuleFeature SET ParentId = 131, Kind = 2
WHERE Id = 130 AND (ParentId IS NULL OR ParentId <> 131 OR Kind <> 2);

COMMIT TRANSACTION;
GO


-- =====================================================================================================================
-- Part 861_Parish_Prayer_PostedAs_OptionalIntention.sql
-- =====================================================================================================================
-- Parish prayer wall, two more changes to match the Parishioner Portal prototype (https://demo.optionc.com/parish/prayer.html#prayer), owner request 2026-12-09:
--   1. "Posted as": Parish.PrayerRequest.PostedAs nvarchar(100) NULL, a display name the member may type on the form (the prototype shows "Tom & Jenny"). The wall shows it instead of
--      "First L." unless the request is anonymous ("Anonymous" always wins). It is plain text, escaped by the client; the staff page still shows the requester's own name.
--   2. "Your intention" is optional: the column stays NOT NULL, an empty text is stored as an empty string (ISNULL(@Intention, N'')), the wall card shows no text line for it.
-- IX_PrayerRequest_Wall is dropped and created again with PostedAs in its INCLUDE list, so the wall page is still read from the index alone. Parish.usp_PrayerWall_Manage version 3 has the
-- new @PostedAs parameter (after @Intention, default NULL) and the ActionIds of 858 and 859 unchanged (1 insert, 2 close, 3 "I prayed" toggle, 4 wall list, 5 my requests, 6 summary).
-- Depends on 858 and 859. Safe to run more than once. Run with sqlcmd -C -I -b. Plan check: pending, no development database was reachable (see Source/Tests/Database/Parish/prayer).
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH(N'Parish.PrayerRequest', N'PostedAs') IS NULL
    ALTER TABLE Parish.PrayerRequest ADD PostedAs nvarchar(100) NULL;
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrayerRequest_Wall' AND object_id = OBJECT_ID(N'Parish.PrayerRequest')
           AND NOT EXISTS (SELECT 1 FROM sys.index_columns AS ic INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                           WHERE ic.object_id = OBJECT_ID(N'Parish.PrayerRequest') AND ic.index_id = sys.indexes.index_id AND c.name = N'PostedAs'))
    DROP INDEX IX_PrayerRequest_Wall ON Parish.PrayerRequest;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrayerRequest_Wall' AND object_id = OBJECT_ID(N'Parish.PrayerRequest'))
    CREATE INDEX IX_PrayerRequest_Wall ON Parish.PrayerRequest (ParishId, CreatedAt DESC, Id DESC)
        INCLUDE (UserId, Category, Intention, PostedAs, IsAnonymous, PrayedCount, ExpiresAt) WHERE Audience = 1 AND Status = 1 AND IsDeleted = 0;
GO

CREATE OR ALTER PROCEDURE Parish.usp_PrayerWall_Manage
    @ActionId                   int,
    @ParishId                   int,
    @UserId                     int,
    @Id                         int            = NULL,
    @PrayFor                    nvarchar(150)  = NULL,
    @Category                   tinyint        = NULL,
    @Intention                  nvarchar(400)  = NULL,
    @PostedAs                   nvarchar(100)  = NULL,
    @Audience                   tinyint        = NULL,
    @IsAnonymous                bit            = NULL,
    @IncludeInPrayersOfFaithful bit            = NULL,
    @PageNumber                 int            = 1,
    @PageSize                   int            = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();

    IF @ActionId = 1        -- insert
    BEGIN
        IF @Category NOT BETWEEN 1 AND 6 OR @Audience NOT BETWEEN 1 AND 3
            THROW 50002, N'Parish.usp_PrayerWall_Manage: the category must be 1 to 6 and the audience 1 to 3.', 1;

        DECLARE @MemberId int;
        SELECT @MemberId = m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.UserId IS NOT NULL AND m.ParishId = @ParishId AND m.IsDeleted = 0;

        INSERT INTO Parish.PrayerRequest (ParishId, UserId, MemberId, PrayFor, Category, Intention, PostedAs, Audience, IsAnonymous, IncludeInPrayersOfFaithful, ExpiresAt, CreatedBy, CreatedAt)
        VALUES (@ParishId, @UserId, @MemberId, @PrayFor, @Category, ISNULL(@Intention, N''), NULLIF(LTRIM(RTRIM(@PostedAs)), N''), @Audience, ISNULL(@IsAnonymous, 0), ISNULL(@IncludeInPrayersOfFaithful, 0),
                CASE WHEN @Audience = 1 THEN DATEADD(DAY, 30, @Now) END, @UserId, @Now);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
    END
    ELSE IF @ActionId = 2   -- close the caller's own active request
    BEGIN
        UPDATE Parish.PrayerRequest SET Status = 2, UpdatedBy = @UserId, UpdatedAt = @Now
        WHERE Id = @Id AND ParishId = @ParishId AND UserId = @UserId AND Status = 1 AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 3   -- "I prayed": a toggle
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.PrayerRequest AS r
                       WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            DELETE FROM Parish.PrayerRequestPrayed WHERE RequestId = @Id AND UserId = @UserId;

            IF @@ROWCOUNT > 0
            BEGIN
                UPDATE Parish.PrayerRequest SET PrayedCount = CASE WHEN PrayedCount > 0 THEN PrayedCount - 1 ELSE 0 END WHERE Id = @Id;
                COMMIT TRANSACTION;
                SELECT 2 AS Result;
            END
            ELSE
            BEGIN
                INSERT INTO Parish.PrayerRequestPrayed (RequestId, UserId, PrayedAt) VALUES (@Id, @UserId, @Now);
                UPDATE Parish.PrayerRequest SET PrayedCount = PrayedCount + 1 WHERE Id = @Id;
                COMMIT TRANSACTION;
                SELECT 1 AS Result;
            END
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            -- Two clicks at once: the primary key refused the second row, so the first click already recorded the prayer.
            IF ERROR_NUMBER() IN (2601, 2627)
                SELECT 1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- wall list: one page, then the count
    BEGIN
        SELECT r.Id, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Intention,
               CASE WHEN r.IsAnonymous = 1 THEN N'Anonymous' WHEN r.PostedAs IS NOT NULL THEN r.PostedAs
                    ELSE u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + LEFT(u.LastName, 1) + N'.' END END AS PostedBy,
               r.CreatedAt AS PostedAt, r.PrayedCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.PrayerRequestPrayed AS p WHERE p.RequestId = r.Id AND p.UserId = @UserId) THEN 1 ELSE 0 END AS bit) AS HasPrayed,
               CAST(CASE WHEN r.UserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsMine
        FROM Parish.PrayerRequest AS r
        INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now
          AND (@Category IS NULL OR r.Category = @Category)
        ORDER BY r.CreatedAt DESC, r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.PrayerRequest AS r
        WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now
          AND (@Category IS NULL OR r.Category = @Category)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 5   -- my requests: one page, then the count
    BEGIN
        SELECT r.Id, r.PrayFor, r.Intention, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Audience, CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END AS AudienceName,
               r.IsAnonymous, r.CreatedAt, r.Status, CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END AS StatusName,
               r.PrayedCount, r.IncludedInMassIntentions
        FROM Parish.PrayerRequest AS r
        WHERE r.UserId = @UserId AND r.ParishId = @ParishId AND r.IsDeleted = 0
        ORDER BY r.CreatedAt DESC, r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM Parish.PrayerRequest AS r WHERE r.UserId = @UserId AND r.ParishId = @ParishId AND r.IsDeleted = 0;
    END
    ELSE IF @ActionId = 6   -- summary
    BEGIN
        SELECT (SELECT COUNT(1) FROM Parish.PrayerRequest AS r
                WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now) AS IntentionCount,
               (SELECT ISNULL(SUM(CAST(r.PrayedCount AS bigint)), 0) FROM Parish.PrayerRequest AS r
                WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now) AS PrayerCount,
               (SELECT COUNT(1) FROM Parish.PrayerChainMember AS c WHERE c.ParishId = @ParishId AND c.IsActive = 1) AS ChainMemberCount;
    END
    ELSE
        THROW 50001, N'Parish.usp_PrayerWall_Manage: unknown ActionId.', 1;
END
GO


-- =====================================================================================================================
-- Part 862_Parish_Rosary_Novena.sql
-- =====================================================================================================================
-- Parish Rosary and Novenas (owner request 2026-12-09: the "Rosary" and "Novenas" tabs of the Parishioner Portal prototype, https://demo.optionc.com/parish/prayer.html#rosary and #novenas).
-- Both are tabs of the member Prayer page (menu feature 131, no new menu row, no new right). Staff maintenance of the novena templates comes with the staff content slice.
--
-- Tables
--   Parish.RosaryMystery    the 20 mysteries of the Rosary (SetNo 1 Joyful, 2 Sorrowful, 3 Glorious, 4 Luminous; Position 1 to 5; title; fruit). Church-wide text, seeded, read only.
--   Parish.DevotionPrayer   the prayers of the Rosary (Code, Title, Body): Sign of the Cross, Apostles' Creed, Our Father, Hail Mary, Glory Be, Fatima Prayer, Hail Holy Queen, Closing Prayer. Seeded, read only.
--   Parish.Novena           a novena: ParishId NULL for a template every parish sees, else a novena of one parish; StartDate and EndDate (the number of days is the span, 9 for a novena,
--                           25 for the St. Andrew Christmas Novena); the prayer, a note and a feast note; IsActive; soft delete; audit.
--   Parish.NovenaMember     one row per user who joined a novena (PK NovenaId, UserId): the reminder time (a time of day, nothing is sent yet) and the intention.
--   Parish.NovenaDayCheck   one row per user, novena and day that was checked off (PK NovenaId, UserId, DayNo).
-- Parish.usp_Rosary_Get    (no ActionId, one purpose) two result sets: the mysteries (SetNo, SetName, Position, Title, Fruit) and the prayers (Code, Title, Body).
-- Parish.usp_Novena_Manage (member page), @ActionId in ascending order with no gaps; @ParishId and @UserId are the token's; the day is the server's UTC date:
--   1 = list (DefaultNumber.One)      three result sets: the page of novenas (the parish's and the templates, active, not deleted, ended at most 60 days ago or joined by the caller; in progress
--                                     first, then upcoming, then completed; Status 1 Upcoming, 2 In progress, 3 Completed; DayNumber while in progress; IsJoined, ReminderTime, Intention of the
--                                     caller), the checked days of those novenas for the caller (NovenaId, DayNo), then the count
--   2 = join (Two)                    Result: 1 joined, 0 (no such novena, or it has completed), -1 (already joined)
--   3 = update the join (Three)       @ReminderTime and @Intention of a joined novena. Result: 1, 0 (not joined)
--   4 = leave (Four)                  removes the join and every checked day. Result: 1, 0 (not joined)
--   5 = check a day (Five)            a toggle. Result: 1 (checked), 2 (unchecked), 0 (no such day of the novena), -1 (not joined), -2 (the day has not come yet)
-- Indexes (created with the tables): IX_Novena_Parish (ParishId, StartDate), IX_NovenaMember_User (UserId) INCLUDE (NovenaId); the lookups by primary key need none. Plan check: pending (no
-- development database was reachable when the script was written; Source/Tests/Database/Parish/rosary-novena).
-- Depends on: 005_dbo_UserDetails.sql, 054_Parish_ModuleFeature.sql, 858_Parish_Prayer.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'Parish.RosaryMystery', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.RosaryMystery
    (
        SetNo    tinyint       NOT NULL,
        Position tinyint       NOT NULL,
        SetName  nvarchar(30)  NOT NULL,
        Title    nvarchar(100) NOT NULL,
        Fruit    nvarchar(100) NOT NULL,
        CONSTRAINT PK_RosaryMystery PRIMARY KEY CLUSTERED (SetNo, Position),
        CONSTRAINT CK_RosaryMystery_SetNo CHECK (SetNo BETWEEN 1 AND 4),
        CONSTRAINT CK_RosaryMystery_Position CHECK (Position BETWEEN 1 AND 5)
    );
END
GO

IF OBJECT_ID(N'Parish.DevotionPrayer', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.DevotionPrayer
    (
        Code  nvarchar(30)   NOT NULL,
        Title nvarchar(100)  NOT NULL,
        Body  nvarchar(2000) NOT NULL,
        CONSTRAINT PK_DevotionPrayer PRIMARY KEY CLUSTERED (Code)
    );
END
GO

IF OBJECT_ID(N'Parish.Novena', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Novena
    (
        Id        int            IDENTITY (1, 1) NOT NULL,
        ParishId  int            NULL,
        Title     nvarchar(150)  NOT NULL,
        StartDate date           NOT NULL,
        EndDate   date           NOT NULL,
        Prayer    nvarchar(2000) NOT NULL,
        Note      nvarchar(300)  NOT NULL CONSTRAINT DF_Novena_Note DEFAULT (N''),
        FeastNote nvarchar(200)  NOT NULL CONSTRAINT DF_Novena_FeastNote DEFAULT (N''),
        IsActive  bit            NOT NULL CONSTRAINT DF_Novena_IsActive DEFAULT (1),
        IsDeleted bit            NOT NULL CONSTRAINT DF_Novena_IsDeleted DEFAULT (0),
        CreatedBy int            NULL,
        CreatedAt datetime2(3)   NOT NULL CONSTRAINT DF_Novena_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int            NULL,
        UpdatedAt datetime2(3)   NULL,
        CONSTRAINT PK_Novena PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Novena_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_Novena_Dates CHECK (EndDate >= StartDate AND DATEDIFF(DAY, StartDate, EndDate) < 60)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Novena_Parish' AND object_id = OBJECT_ID(N'Parish.Novena'))
    CREATE INDEX IX_Novena_Parish ON Parish.Novena (ParishId, StartDate, EndDate) INCLUDE (Title) WHERE IsDeleted = 0 AND IsActive = 1;
GO

IF OBJECT_ID(N'Parish.NovenaMember', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.NovenaMember
    (
        NovenaId     int           NOT NULL,
        UserId       int           NOT NULL,
        ReminderTime time(0)       NULL,
        Intention    nvarchar(200) NOT NULL CONSTRAINT DF_NovenaMember_Intention DEFAULT (N''),
        JoinedAt     datetime2(3)  NOT NULL CONSTRAINT DF_NovenaMember_JoinedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_NovenaMember PRIMARY KEY CLUSTERED (NovenaId, UserId),
        CONSTRAINT FK_NovenaMember_Novena FOREIGN KEY (NovenaId) REFERENCES Parish.Novena (Id),
        CONSTRAINT FK_NovenaMember_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NovenaMember_User' AND object_id = OBJECT_ID(N'Parish.NovenaMember'))
    CREATE INDEX IX_NovenaMember_User ON Parish.NovenaMember (UserId) INCLUDE (NovenaId);
GO

IF OBJECT_ID(N'Parish.NovenaDayCheck', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.NovenaDayCheck
    (
        NovenaId  int          NOT NULL,
        UserId    int          NOT NULL,
        DayNo     smallint     NOT NULL,
        CheckedAt datetime2(3) NOT NULL CONSTRAINT DF_NovenaDayCheck_CheckedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_NovenaDayCheck PRIMARY KEY CLUSTERED (NovenaId, UserId, DayNo),
        CONSTRAINT FK_NovenaDayCheck_Member FOREIGN KEY (NovenaId, UserId) REFERENCES Parish.NovenaMember (NovenaId, UserId),
        CONSTRAINT CK_NovenaDayCheck_DayNo CHECK (DayNo BETWEEN 1 AND 60)
    );
END
GO

-- Seed: the mysteries of the Rosary (church-wide text).
INSERT INTO Parish.RosaryMystery (SetNo, Position, SetName, Title, Fruit)
SELECT v.SetNo, v.Position, v.SetName, v.Title, v.Fruit
FROM (VALUES
    (1, 1, N'Joyful', N'The Annunciation', N'Humility'),
    (1, 2, N'Joyful', N'The Visitation', N'Love of neighbour'),
    (1, 3, N'Joyful', N'The Nativity', N'Poverty of spirit'),
    (1, 4, N'Joyful', N'The Presentation in the Temple', N'Obedience'),
    (1, 5, N'Joyful', N'The Finding of Jesus in the Temple', N'Joy in finding Jesus'),
    (2, 1, N'Sorrowful', N'The Agony in the Garden', N'Sorrow for sin'),
    (2, 2, N'Sorrowful', N'The Scourging at the Pillar', N'Purity'),
    (2, 3, N'Sorrowful', N'The Crowning with Thorns', N'Courage'),
    (2, 4, N'Sorrowful', N'The Carrying of the Cross', N'Patience'),
    (2, 5, N'Sorrowful', N'The Crucifixion', N'Perseverance'),
    (3, 1, N'Glorious', N'The Resurrection', N'Faith'),
    (3, 2, N'Glorious', N'The Ascension', N'Hope'),
    (3, 3, N'Glorious', N'The Descent of the Holy Spirit', N'Love of God'),
    (3, 4, N'Glorious', N'The Assumption of Mary', N'Grace of a happy death'),
    (3, 5, N'Glorious', N'The Coronation of Mary', N'Trust in Mary''s intercession'),
    (4, 1, N'Luminous', N'The Baptism of Jesus', N'Openness to the Holy Spirit'),
    (4, 2, N'Luminous', N'The Wedding at Cana', N'To Jesus through Mary'),
    (4, 3, N'Luminous', N'The Proclamation of the Kingdom', N'Repentance and trust in God'),
    (4, 4, N'Luminous', N'The Transfiguration', N'Desire for holiness'),
    (4, 5, N'Luminous', N'The Institution of the Eucharist', N'Adoration')
) AS v (SetNo, Position, SetName, Title, Fruit)
WHERE NOT EXISTS (SELECT 1 FROM Parish.RosaryMystery AS m WHERE m.SetNo = v.SetNo AND m.Position = v.Position);
GO

-- Seed: the prayers of the Rosary (traditional texts).
INSERT INTO Parish.DevotionPrayer (Code, Title, Body)
SELECT v.Code, v.Title, v.Body
FROM (VALUES
    (N'SignOfTheCross', N'Sign of the Cross', N'In the name of the Father, and of the Son, and of the Holy Spirit. Amen.'),
    (N'ApostlesCreed', N'Apostles'' Creed', N'I believe in God, the Father Almighty, Creator of heaven and earth; and in Jesus Christ, His only Son, our Lord; who was conceived by the Holy Spirit, born of the Virgin Mary, suffered under Pontius Pilate, was crucified, died, and was buried. He descended into hell; the third day He rose again from the dead; He ascended into heaven, and sits at the right hand of God, the Father Almighty; from thence He shall come to judge the living and the dead. I believe in the Holy Spirit, the holy Catholic Church, the communion of saints, the forgiveness of sins, the resurrection of the body, and life everlasting. Amen.'),
    (N'OurFather', N'Our Father', N'Our Father, who art in heaven, hallowed be thy name; thy kingdom come; thy will be done on earth as it is in heaven. Give us this day our daily bread; and forgive us our trespasses as we forgive those who trespass against us; and lead us not into temptation, but deliver us from evil. Amen.'),
    (N'HailMary', N'Hail Mary', N'Hail Mary, full of grace, the Lord is with thee; blessed art thou among women, and blessed is the fruit of thy womb, Jesus. Holy Mary, Mother of God, pray for us sinners, now and at the hour of our death. Amen.'),
    (N'GloryBe', N'Glory Be', N'Glory be to the Father, and to the Son, and to the Holy Spirit, as it was in the beginning, is now, and ever shall be, world without end. Amen.'),
    (N'FatimaPrayer', N'Fatima Prayer', N'O my Jesus, forgive us our sins, save us from the fires of hell, lead all souls to heaven, especially those who are most in need of thy mercy. Amen.'),
    (N'HailHolyQueen', N'Hail, Holy Queen', N'Hail, holy Queen, Mother of mercy, our life, our sweetness and our hope. To thee do we cry, poor banished children of Eve; to thee do we send up our sighs, mourning and weeping in this valley of tears. Turn then, most gracious advocate, thine eyes of mercy toward us, and after this our exile, show unto us the blessed fruit of thy womb, Jesus. O clement, O loving, O sweet Virgin Mary. Pray for us, O holy Mother of God, that we may be made worthy of the promises of Christ.'),
    (N'ClosingPrayer', N'Closing Prayer', N'O God, whose only-begotten Son, by His life, death and resurrection, has purchased for us the rewards of eternal life, grant, we beseech thee, that meditating upon these mysteries of the most holy Rosary of the Blessed Virgin Mary, we may imitate what they contain and obtain what they promise, through the same Christ our Lord. Amen.')
) AS v (Code, Title, Body)
WHERE NOT EXISTS (SELECT 1 FROM Parish.DevotionPrayer AS p WHERE p.Code = v.Code);
GO

-- Seed: the novena templates of the prototype (ParishId NULL: every parish sees them; the dates are those of the 2026/27 liturgical year).
INSERT INTO Parish.Novena (ParishId, Title, StartDate, EndDate, Prayer, Note, FeastNote)
SELECT NULL, v.Title, v.StartDate, v.EndDate, v.Prayer, v.Note, v.FeastNote
FROM (VALUES
    (N'Novena to the Immaculate Conception', CAST('2026-11-29' AS date), CAST('2026-12-07' AS date),
     N'O Immaculate Virgin Mary, conceived without sin, look graciously on us who honour you today. Obtain for us purity of heart and the grace to follow your Son faithfully. Amen.',
     N'', N'Concludes on the eve of the Solemnity of the Immaculate Conception.'),
    (N'Novena to Our Lady of Guadalupe', CAST('2026-12-03' AS date), CAST('2026-12-11' AS date),
     N'Our Lady of Guadalupe, Mother of the Americas, you appeared to St. Juan Diego with tenderness and called him your little son. Look with the same love on all who pray to you today. Present our intention to your Son, Jesus, and help us to trust in His care. Amen.',
     N'', N'Feast of Our Lady of Guadalupe, December 12.'),
    (N'Christmas Novena', CAST('2026-12-16' AS date), CAST('2026-12-24' AS date),
     N'Lord Jesus, as we wait for your birth, prepare a place for you in our hearts and homes. Make us generous to the poor, patient with one another, and ready to welcome you with joy. Come, Lord Jesus. Amen.',
     N'', N''),
    (N'St. Andrew Christmas Novena', CAST('2026-11-30' AS date), CAST('2026-12-24' AS date),
     N'Hail and blessed be the hour and moment in which the Son of God was born of the most pure Virgin Mary, at midnight, in Bethlehem, in the piercing cold. In that hour vouchsafe, O my God, to hear my prayer and grant my desires, through the merits of Our Saviour Jesus Christ, and of His blessed Mother. Amen.',
     N'A traditional Advent devotion: not nine days, but prayed fifteen times a day until Christmas Eve.', N''),
    (N'Novena to St. Joseph', CAST('2027-03-10' AS date), CAST('2027-03-18' AS date),
     N'St. Joseph, guardian of the Holy Family, watch over our families and our work. Teach us your quiet faithfulness and pray for us in every need. Amen.',
     N'', N'Ends on the eve of the Solemnity of St. Joseph, March 19.')
) AS v (Title, StartDate, EndDate, Prayer, Note, FeastNote)
WHERE NOT EXISTS (SELECT 1 FROM Parish.Novena AS n WHERE n.ParishId IS NULL AND n.Title = v.Title AND n.StartDate = v.StartDate);
GO

CREATE OR ALTER PROCEDURE Parish.usp_Rosary_Get
AS
BEGIN
    SET NOCOUNT ON;

    SELECT m.SetNo, m.SetName, m.Position, m.Title, m.Fruit FROM Parish.RosaryMystery AS m ORDER BY m.SetNo, m.Position;
    SELECT p.Code, p.Title, p.Body FROM Parish.DevotionPrayer AS p ORDER BY p.Code;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Novena_Manage
    @ActionId     int,
    @ParishId     int,
    @UserId       int,
    @Id           int           = NULL,
    @DayNo        int           = NULL,
    @ReminderTime nvarchar(8)   = NULL,
    @Intention    nvarchar(200) = NULL,
    @PageNumber   int           = 1,
    @PageSize     int           = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date), @Reminder time(0) = TRY_CAST(NULLIF(LTRIM(RTRIM(@ReminderTime)), N'') AS time(0));

    IF @ActionId = 1        -- list: the page, the checked days of the page, then the count
    BEGIN
        DECLARE @Page TABLE (Id int NOT NULL PRIMARY KEY);

        INSERT INTO @Page (Id)
        SELECT n.Id
        FROM Parish.Novena AS n
        LEFT JOIN Parish.NovenaMember AS m ON m.NovenaId = n.Id AND m.UserId = @UserId
        WHERE n.IsDeleted = 0 AND n.IsActive = 1 AND (n.ParishId IS NULL OR n.ParishId = @ParishId)
          AND (n.EndDate >= DATEADD(DAY, -60, @Today) OR m.UserId IS NOT NULL)
        ORDER BY CASE WHEN @Today BETWEEN n.StartDate AND n.EndDate THEN 0 WHEN @Today < n.StartDate THEN 1 ELSE 2 END, n.StartDate, n.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT n.Id, n.Title, n.StartDate, n.EndDate, DATEDIFF(DAY, n.StartDate, n.EndDate) + 1 AS TotalDays, n.Prayer, n.Note, n.FeastNote,
               CAST(CASE WHEN n.ParishId IS NULL THEN 0 ELSE 1 END AS bit) AS IsParishNovena,
               CASE WHEN @Today < n.StartDate THEN 1 WHEN @Today > n.EndDate THEN 3 ELSE 2 END AS Status,
               CASE WHEN @Today BETWEEN n.StartDate AND n.EndDate THEN DATEDIFF(DAY, n.StartDate, @Today) + 1 END AS DayNumber,
               CAST(CASE WHEN m.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsJoined, m.ReminderTime, ISNULL(m.Intention, N'') AS Intention
        FROM @Page AS pg
        INNER JOIN Parish.Novena AS n ON n.Id = pg.Id
        LEFT JOIN Parish.NovenaMember AS m ON m.NovenaId = n.Id AND m.UserId = @UserId
        ORDER BY CASE WHEN @Today BETWEEN n.StartDate AND n.EndDate THEN 0 WHEN @Today < n.StartDate THEN 1 ELSE 2 END, n.StartDate, n.Id;

        SELECT c.NovenaId, c.DayNo
        FROM @Page AS pg
        INNER JOIN Parish.NovenaDayCheck AS c ON c.NovenaId = pg.Id AND c.UserId = @UserId
        ORDER BY c.NovenaId, c.DayNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Novena AS n
        LEFT JOIN Parish.NovenaMember AS m ON m.NovenaId = n.Id AND m.UserId = @UserId
        WHERE n.IsDeleted = 0 AND n.IsActive = 1 AND (n.ParishId IS NULL OR n.ParishId = @ParishId)
          AND (n.EndDate >= DATEADD(DAY, -60, @Today) OR m.UserId IS NOT NULL);
    END
    ELSE IF @ActionId = 2   -- join
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Novena AS n
                       WHERE n.Id = @Id AND n.IsDeleted = 0 AND n.IsActive = 1 AND (n.ParishId IS NULL OR n.ParishId = @ParishId) AND n.EndDate >= @Today)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.NovenaMember AS m WHERE m.NovenaId = @Id AND m.UserId = @UserId)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        BEGIN TRY
            INSERT INTO Parish.NovenaMember (NovenaId, UserId, ReminderTime, Intention) VALUES (@Id, @UserId, @Reminder, ISNULL(@Intention, N''));
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            -- Two clicks at once: the primary key refused the second row.
            IF ERROR_NUMBER() IN (2601, 2627)
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- update the join
    BEGIN
        UPDATE m SET ReminderTime = @Reminder, Intention = ISNULL(@Intention, N'')
        FROM Parish.NovenaMember AS m
        INNER JOIN Parish.Novena AS n ON n.Id = m.NovenaId
        WHERE m.NovenaId = @Id AND m.UserId = @UserId AND n.IsDeleted = 0 AND (n.ParishId IS NULL OR n.ParishId = @ParishId);

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 4   -- leave
    BEGIN
        BEGIN TRANSACTION;
        DELETE FROM Parish.NovenaDayCheck WHERE NovenaId = @Id AND UserId = @UserId;
        DELETE FROM Parish.NovenaMember WHERE NovenaId = @Id AND UserId = @UserId;
        DECLARE @Left int = @@ROWCOUNT;
        COMMIT TRANSACTION;

        SELECT CASE WHEN @Left > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 5   -- check a day (a toggle)
    BEGIN
        DECLARE @StartDate date, @TotalDays int;
        SELECT @StartDate = n.StartDate, @TotalDays = DATEDIFF(DAY, n.StartDate, n.EndDate) + 1
        FROM Parish.Novena AS n
        INNER JOIN Parish.NovenaMember AS m ON m.NovenaId = n.Id AND m.UserId = @UserId
        WHERE n.Id = @Id AND n.IsDeleted = 0 AND (n.ParishId IS NULL OR n.ParishId = @ParishId);

        IF @StartDate IS NULL
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF @DayNo IS NULL OR @DayNo NOT BETWEEN 1 AND @TotalDays
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF DATEADD(DAY, @DayNo - 1, @StartDate) > @Today
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        DELETE FROM Parish.NovenaDayCheck WHERE NovenaId = @Id AND UserId = @UserId AND DayNo = @DayNo;

        IF @@ROWCOUNT > 0
            SELECT 2 AS Result;
        ELSE
        BEGIN
            BEGIN TRY
                INSERT INTO Parish.NovenaDayCheck (NovenaId, UserId, DayNo) VALUES (@Id, @UserId, @DayNo);
            END TRY
            BEGIN CATCH
                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH

            SELECT 1 AS Result;
        END
    END
    ELSE
        THROW 50001, N'Parish.usp_Novena_Manage: unknown ActionId.', 1;
END
GO


-- =====================================================================================================================
-- Part 863_Parish_Bible_Readings.sql
-- =====================================================================================================================
-- Parish Bible readings (owner request 2026-12-09: the "Bible readings" tab of the Parishioner Portal prototype, https://demo.optionc.com/parish/prayer.html#bible).
-- A tab of the member Prayer page (menu feature 131, no new menu row, no new right). Staff maintenance of the readings and the plans comes with the staff content slice.
--
-- Tables
--   Parish.MassReading        the Mass readings of one day: ParishId NULL = the church-wide reading every parish sees, else a reading the parish entered for that day (it replaces the church one of
--                              the same Kind); ReadingDate; Kind (1 First Reading, 2 Responsorial Psalm, 3 Second Reading, 4 Alleluia, 5 Gospel); Reference; Summary; Text (usually only the Gospel has
--                              text; public-domain Douay-Rheims) and TextNote (the translation credit); soft delete; audit. Unique per (ParishId or church-wide, ReadingDate, Kind).
--   Parish.ReadingPlan         a reading plan: ParishId NULL = a plan every parish sees, StartDate and EndDate (the plan is shown while today is inside), IsActive, soft delete, audit.
--   Parish.ReadingPlanItem     the passages of a plan (PK PlanId, Position; Reference; Title).
--   Parish.ReadingPlanProgress one row per user, plan and passage that was read (PK PlanId, UserId, Position).
-- Parish.usp_Reading_Get       (no ActionId, one purpose; @ParishId) two result sets for today (the server's UTC date): one row (ReadingDate, SourceUrl: the USCCB page of the day), then the readings of
--                              the day by Kind (the parish's reading wins over the church-wide one of the same Kind).
-- Parish.usp_ReadingPlan_Manage (member page), @ActionId in ascending order with no gaps; @ParishId and @UserId are the token's:
--   1 = get (DefaultNumber.One)     two result sets: the plan header of today (Id, Title, Description; no row when no plan is running; a parish plan wins over a church-wide one, then the latest start),
--                                   then its passages (Position, Reference, Title, IsRead of the caller)
--   2 = toggle a passage (Two)      @Id = plan, @Position. Result: 1 (marked read), 2 (marked unread), 0 (no such visible plan or passage)
-- Indexes (created with the tables): UX_MassReading_Church, UX_MassReading_Parish (also serve the lookup by date), IX_ReadingPlan_Parish (ParishId, StartDate, EndDate); the passages and the progress are read by
-- their primary key. Plan check: pending (no development database was reachable when the script was written; Source/Tests/Database/Parish/readings).
-- Seed: the readings of 2026-12-08 (Immaculate Conception, as in the prototype) and of 2026-12-09 (Wednesday of the Second Week of Advent; entered from the lectionary by hand, to be checked against
-- https://bible.usccb.org before go-live; the Alleluia verse of that day is left out), and the church-wide Advent plan of the prototype (14 passages, 2026-11-29 to 2026-12-24).
-- Depends on: 005_dbo_UserDetails.sql, 054_Parish_ModuleFeature.sql, 858_Parish_Prayer.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'Parish.MassReading', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MassReading
    (
        Id          int            IDENTITY (1, 1) NOT NULL,
        ParishId    int            NULL,
        ReadingDate date           NOT NULL,
        Kind        tinyint        NOT NULL,
        Reference   nvarchar(100)  NOT NULL,
        Summary     nvarchar(300)  NOT NULL CONSTRAINT DF_MassReading_Summary DEFAULT (N''),
        [Text]      nvarchar(4000) NOT NULL CONSTRAINT DF_MassReading_Text DEFAULT (N''),
        TextNote    nvarchar(200)  NOT NULL CONSTRAINT DF_MassReading_TextNote DEFAULT (N''),
        IsDeleted   bit            NOT NULL CONSTRAINT DF_MassReading_IsDeleted DEFAULT (0),
        CreatedBy   int            NULL,
        CreatedAt   datetime2(3)   NOT NULL CONSTRAINT DF_MassReading_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int            NULL,
        UpdatedAt   datetime2(3)   NULL,
        CONSTRAINT PK_MassReading PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MassReading_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_MassReading_Kind CHECK (Kind BETWEEN 1 AND 5)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_MassReading_Church' AND object_id = OBJECT_ID(N'Parish.MassReading'))
    CREATE UNIQUE INDEX UX_MassReading_Church ON Parish.MassReading (ReadingDate, Kind) INCLUDE (Reference, Summary, TextNote) WHERE ParishId IS NULL AND IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_MassReading_Parish' AND object_id = OBJECT_ID(N'Parish.MassReading'))
    CREATE UNIQUE INDEX UX_MassReading_Parish ON Parish.MassReading (ParishId, ReadingDate, Kind) WHERE ParishId IS NOT NULL AND IsDeleted = 0;
GO

IF OBJECT_ID(N'Parish.ReadingPlan', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ReadingPlan
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        ParishId    int           NULL,
        Title       nvarchar(150) NOT NULL,
        Description nvarchar(300) NOT NULL CONSTRAINT DF_ReadingPlan_Description DEFAULT (N''),
        StartDate   date          NOT NULL,
        EndDate     date          NOT NULL,
        IsActive    bit           NOT NULL CONSTRAINT DF_ReadingPlan_IsActive DEFAULT (1),
        IsDeleted   bit           NOT NULL CONSTRAINT DF_ReadingPlan_IsDeleted DEFAULT (0),
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_ReadingPlan_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_ReadingPlan PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ReadingPlan_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_ReadingPlan_Dates CHECK (EndDate >= StartDate)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ReadingPlan_Parish' AND object_id = OBJECT_ID(N'Parish.ReadingPlan'))
    CREATE INDEX IX_ReadingPlan_Parish ON Parish.ReadingPlan (ParishId, StartDate, EndDate) INCLUDE (Title) WHERE IsDeleted = 0 AND IsActive = 1;
GO

IF OBJECT_ID(N'Parish.ReadingPlanItem', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ReadingPlanItem
    (
        PlanId    int           NOT NULL,
        Position  smallint      NOT NULL,
        Reference nvarchar(100) NOT NULL,
        Title     nvarchar(150) NOT NULL CONSTRAINT DF_ReadingPlanItem_Title DEFAULT (N''),
        CONSTRAINT PK_ReadingPlanItem PRIMARY KEY CLUSTERED (PlanId, Position),
        CONSTRAINT FK_ReadingPlanItem_Plan FOREIGN KEY (PlanId) REFERENCES Parish.ReadingPlan (Id),
        CONSTRAINT CK_ReadingPlanItem_Position CHECK (Position > 0)
    );
END
GO

IF OBJECT_ID(N'Parish.ReadingPlanProgress', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ReadingPlanProgress
    (
        PlanId   int          NOT NULL,
        UserId   int          NOT NULL,
        Position smallint     NOT NULL,
        ReadAt   datetime2(3) NOT NULL CONSTRAINT DF_ReadingPlanProgress_ReadAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ReadingPlanProgress PRIMARY KEY CLUSTERED (PlanId, UserId, Position),
        CONSTRAINT FK_ReadingPlanProgress_Item FOREIGN KEY (PlanId, Position) REFERENCES Parish.ReadingPlanItem (PlanId, Position),
        CONSTRAINT FK_ReadingPlanProgress_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ReadingPlanProgress_User' AND object_id = OBJECT_ID(N'Parish.ReadingPlanProgress'))
    CREATE INDEX IX_ReadingPlanProgress_User ON Parish.ReadingPlanProgress (UserId) INCLUDE (PlanId, Position);
GO

-- Seed: the readings of the two days (church-wide).
INSERT INTO Parish.MassReading (ParishId, ReadingDate, Kind, Reference, Summary, [Text], TextNote)
SELECT NULL, v.ReadingDate, v.Kind, v.Reference, v.Summary, v.[Text], v.TextNote
FROM (VALUES
    (CAST('2026-12-08' AS date), CAST(1 AS tinyint), N'Genesis 3:9-15, 20', N'God promises enmity between the serpent and the woman.', N'', N''),
    (CAST('2026-12-08' AS date), CAST(2 AS tinyint), N'Psalm 98:1, 2-3ab, 3cd-4', N'Sing to the Lord a new song, for he has done marvellous deeds.', N'', N''),
    (CAST('2026-12-08' AS date), CAST(3 AS tinyint), N'Ephesians 1:3-6, 11-12', N'Chosen in Christ before the foundation of the world.', N'', N''),
    (CAST('2026-12-08' AS date), CAST(4 AS tinyint), N'Luke 1:28', N'Hail, full of grace.', N'', N''),
    (CAST('2026-12-08' AS date), CAST(5 AS tinyint), N'Luke 1:26-38', N'The Annunciation.',
     N'26 And in the sixth month, the angel Gabriel was sent from God into a city of Galilee, called Nazareth, 27 To a virgin espoused to a man whose name was Joseph, of the house of David; and the virgin''s name was Mary. 28 And the angel being come in, said unto her: Hail, full of grace, the Lord is with thee: blessed art thou among women. 29 Who having heard, was troubled at his saying, and thought with herself what manner of salutation this should be. 30 And the angel said to her: Fear not, Mary, for thou hast found grace with God. 31 Behold thou shalt conceive in thy womb, and shalt bring forth a son; and thou shalt call his name Jesus.',
     N'Douay-Rheims translation (public domain), verses 26-31. The full Gospel as proclaimed at Mass is on the USCCB site.'),
    (CAST('2026-12-09' AS date), CAST(1 AS tinyint), N'Isaiah 40:25-31', N'The Lord gives strength to the weary.', N'', N''),
    (CAST('2026-12-09' AS date), CAST(2 AS tinyint), N'Psalm 103:1-2, 3-4, 8, 10', N'The Lord is kind and merciful.', N'', N''),
    (CAST('2026-12-09' AS date), CAST(5 AS tinyint), N'Matthew 11:28-30', N'Come to me, all you who labour.',
     N'28 Come to me, all you that labour, and are burdened, and I will refresh you. 29 Take up my yoke upon you, and learn of me, because I am meek, and humble of heart: and you shall find rest to your souls. 30 For my yoke is sweet and my burden light.',
     N'Douay-Rheims translation (public domain). The readings as proclaimed at Mass are on the USCCB site.')
) AS v (ReadingDate, Kind, Reference, Summary, [Text], TextNote)
WHERE NOT EXISTS (SELECT 1 FROM Parish.MassReading AS r WHERE r.ParishId IS NULL AND r.ReadingDate = v.ReadingDate AND r.Kind = v.Kind AND r.IsDeleted = 0);
GO

-- Seed: the church-wide Advent plan of the prototype.
IF NOT EXISTS (SELECT 1 FROM Parish.ReadingPlan WHERE ParishId IS NULL AND Title = N'Advent with the Infancy Narratives')
BEGIN
    INSERT INTO Parish.ReadingPlan (ParishId, Title, Description, StartDate, EndDate)
    VALUES (NULL, N'Advent with the Infancy Narratives', N'An Advent plan, one short passage a day.', '2026-11-29', '2026-12-24');

    INSERT INTO Parish.ReadingPlanItem (PlanId, Position, Reference, Title)
    SELECT SCOPE_IDENTITY(), v.Position, v.Reference, v.Title
    FROM (VALUES
        (1, N'Luke 1:5-25', N'Zechariah and the promise of John'),
        (2, N'Luke 1:26-38', N'The Annunciation'),
        (3, N'Luke 1:39-45', N'The Visitation'),
        (4, N'Luke 1:46-56', N'Mary''s Magnificat'),
        (5, N'Luke 1:57-66', N'The birth of John the Baptist'),
        (6, N'Luke 1:67-80', N'The Benedictus'),
        (7, N'Matthew 1:1-17', N'The genealogy of Jesus'),
        (8, N'Matthew 1:18-25', N'Joseph''s dream'),
        (9, N'Isaiah 7:10-14', N'The sign of Emmanuel'),
        (10, N'Isaiah 9:1-6', N'A child is born for us'),
        (11, N'Isaiah 11:1-10', N'A shoot from the stump of Jesse'),
        (12, N'Micah 5:1-4', N'From Bethlehem shall come a ruler'),
        (13, N'Luke 2:1-14', N'The birth of Jesus'),
        (14, N'Luke 2:15-20', N'The shepherds')
    ) AS v (Position, Reference, Title);
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Reading_Get
    @ParishId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);

    SELECT @Today AS ReadingDate, CONCAT(N'https://bible.usccb.org/bible/readings/', FORMAT(@Today, N'MMddyy'), N'.cfm') AS SourceUrl;

    SELECT r.Kind, r.Reference, r.Summary, r.[Text], r.TextNote
    FROM (SELECT d.Kind, d.Reference, d.Summary, d.[Text], d.TextNote,
                 ROW_NUMBER() OVER (PARTITION BY d.Kind ORDER BY CASE WHEN d.ParishId IS NULL THEN 1 ELSE 0 END) AS Rn
          FROM Parish.MassReading AS d
          WHERE d.ReadingDate = @Today AND d.IsDeleted = 0 AND (d.ParishId = @ParishId OR d.ParishId IS NULL)) AS r
    WHERE r.Rn = 1
    ORDER BY r.Kind;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_ReadingPlan_Manage
    @ActionId int,
    @ParishId int,
    @UserId   int,
    @Id       int = NULL,
    @Position int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);

    IF @ActionId = 1        -- get the plan of today with the caller's progress
    BEGIN
        DECLARE @PlanId int =
        (
            SELECT TOP (1) p.Id
            FROM Parish.ReadingPlan AS p
            WHERE p.IsDeleted = 0 AND p.IsActive = 1 AND (p.ParishId IS NULL OR p.ParishId = @ParishId) AND @Today BETWEEN p.StartDate AND p.EndDate
            ORDER BY CASE WHEN p.ParishId IS NULL THEN 1 ELSE 0 END, p.StartDate DESC, p.Id DESC
        );

        SELECT p.Id, p.Title, p.Description FROM Parish.ReadingPlan AS p WHERE p.Id = @PlanId;

        SELECT i.Position, i.Reference, i.Title, CAST(CASE WHEN g.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsRead
        FROM Parish.ReadingPlanItem AS i
        LEFT JOIN Parish.ReadingPlanProgress AS g ON g.PlanId = i.PlanId AND g.Position = i.Position AND g.UserId = @UserId
        WHERE i.PlanId = @PlanId
        ORDER BY i.Position;
    END
    ELSE IF @ActionId = 2   -- toggle a passage
    BEGIN
        IF @Position IS NULL OR NOT EXISTS (SELECT 1
                                            FROM Parish.ReadingPlan AS p
                                            INNER JOIN Parish.ReadingPlanItem AS i ON i.PlanId = p.Id AND i.Position = @Position
                                            WHERE p.Id = @Id AND p.IsDeleted = 0 AND p.IsActive = 1 AND (p.ParishId IS NULL OR p.ParishId = @ParishId))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        DELETE FROM Parish.ReadingPlanProgress WHERE PlanId = @Id AND UserId = @UserId AND Position = @Position;

        IF @@ROWCOUNT > 0
            SELECT 2 AS Result;
        ELSE
        BEGIN
            BEGIN TRY
                INSERT INTO Parish.ReadingPlanProgress (PlanId, UserId, Position) VALUES (@Id, @UserId, @Position);
            END TRY
            BEGIN CATCH
                -- Two clicks at once: the primary key refused the second row, the passage is read either way.
                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH

            SELECT 1 AS Result;
        END
    END
    ELSE
        THROW 50001, N'Parish.usp_ReadingPlan_Manage: unknown ActionId.', 1;
END
GO


-- =====================================================================================================================
-- Part 864_Parish_Today_Resources.sql
-- =====================================================================================================================
-- Parish "Today" and "Catholic resources" tabs (owner request 2026-12-09: https://demo.optionc.com/parish/prayer.html#today and #resources of the Parishioner Portal prototype).
-- Tabs of the member Prayer page (menu feature 131, no new menu row, no new right). The livestream and adoration tiles of the Today tab come with the Livestream slice; the staff maintenance of the liturgical
-- days, the resources and the daily prayer comes with the staff content slice.
--
-- Tables
--   Parish.LiturgicalDay      the liturgical day: ParishId NULL = church-wide, else the parish's own row for that date (it replaces the church one, e.g. to add the Mass times); DayDate; Title (the feast);
--                             ShortName (the page header); Season ("Advent, Week 2"); Colour; Quote and QuoteSource; Details; soft delete; audit. Unique per (ParishId or church-wide, DayDate).
--   Parish.DailyPrayer        the prayer of the day (Code PK; the Angelus is seeded; Title, Body).
--   Parish.PrayerCandle       a candle a member lit: private Intention, LitAt, ExpiresAt (24 hours later). One burning candle per user at a time.
--   Parish.PrayerJournalEntry a private journal entry of a member (Entry, EntryDate = the server's UTC date, soft delete).
--   Parish.CatholicResource   a resource: Kind 1 = a link on the "Catholic resources" card (ParishId NULL = every parish, else the parish's own), Kind 2 = an item under "From the parish" (ParishId required);
--                             Title, Description, Url (empty when the item has none), SortOrder; soft delete; audit.
-- Parish.usp_PrayerToday_Get    (no ActionId, one purpose; @ParishId, @UserId) five result sets for the server's UTC date: the date; the liturgical day (no row when none is loaded; the parish's row wins);
--                               the candles (BurningCount of the parish, MyExpiresAt of the caller or NULL); the caller's joined novena in progress today (no row when none); the Angelus (no row when none).
-- Parish.usp_Candle_Manage      @ActionId 1 = light a candle (DefaultNumber.One). Result: 1 lit, -1 the caller already has a candle burning.
-- Parish.usp_PrayerJournal_Manage @ActionId in ascending order with no gaps; @ParishId and @UserId are the token's:
--   1 = list (DefaultNumber.One)    two result sets: the caller's entries of the parish, newest first (Id, Entry, EntryDate, CreatedAt), then the count
--   2 = add (Two)                   Result: the new Id, or 0 when the entry is empty
--   3 = delete (Three)              soft delete of the caller's own entry. Result: 1, 0 (not the caller's or no such entry)
-- Parish.usp_Resource_Get       (no ActionId; @ParishId) two result sets: the links (Kind 1; church-wide and the parish's), then the parish items (Kind 2), each by SortOrder, Id.
-- Indexes (created with the tables): UX_LiturgicalDay_Church, UX_LiturgicalDay_Parish, IX_PrayerCandle_User (UserId, ExpiresAt), IX_PrayerCandle_Parish (ParishId, ExpiresAt), IX_PrayerJournal_User
-- (UserId, ParishId, Id DESC) WHERE IsDeleted = 0, IX_CatholicResource_Parish (ParishId, Kind, SortOrder). Plan check: pending (no development database was reachable when the script was written;
-- Source/Tests/Database/Parish/today-resources).
-- Seed: the liturgical days of 2026-12-08 (Immaculate Conception, as in the prototype, without the Mass times, which belong to a parish) and 2026-12-09 (Wednesday of the Second Week of Advent; entered by hand,
-- to be checked against https://bible.usccb.org before go-live), the Angelus, and the five church-wide links of the prototype (the diocese link is parish-specific and is not seeded).
-- Depends on: 005_dbo_UserDetails.sql, 054_Parish_ModuleFeature.sql, 862_Parish_Rosary_Novena.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'Parish.LiturgicalDay', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.LiturgicalDay
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        ParishId    int           NULL,
        DayDate     date          NOT NULL,
        Title       nvarchar(200) NOT NULL,
        ShortName   nvarchar(100) NOT NULL CONSTRAINT DF_LiturgicalDay_ShortName DEFAULT (N''),
        Season      nvarchar(100) NOT NULL CONSTRAINT DF_LiturgicalDay_Season DEFAULT (N''),
        Colour      nvarchar(30)  NOT NULL CONSTRAINT DF_LiturgicalDay_Colour DEFAULT (N''),
        Quote       nvarchar(500) NOT NULL CONSTRAINT DF_LiturgicalDay_Quote DEFAULT (N''),
        QuoteSource nvarchar(100) NOT NULL CONSTRAINT DF_LiturgicalDay_QuoteSource DEFAULT (N''),
        Details     nvarchar(500) NOT NULL CONSTRAINT DF_LiturgicalDay_Details DEFAULT (N''),
        IsDeleted   bit           NOT NULL CONSTRAINT DF_LiturgicalDay_IsDeleted DEFAULT (0),
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_LiturgicalDay_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_LiturgicalDay PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_LiturgicalDay_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LiturgicalDay_Church' AND object_id = OBJECT_ID(N'Parish.LiturgicalDay'))
    CREATE UNIQUE INDEX UX_LiturgicalDay_Church ON Parish.LiturgicalDay (DayDate) WHERE ParishId IS NULL AND IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LiturgicalDay_Parish' AND object_id = OBJECT_ID(N'Parish.LiturgicalDay'))
    CREATE UNIQUE INDEX UX_LiturgicalDay_Parish ON Parish.LiturgicalDay (ParishId, DayDate) WHERE ParishId IS NOT NULL AND IsDeleted = 0;
GO

IF OBJECT_ID(N'Parish.DailyPrayer', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.DailyPrayer
    (
        Code  nvarchar(30)   NOT NULL,
        Title nvarchar(100)  NOT NULL,
        Body  nvarchar(2000) NOT NULL,
        CONSTRAINT PK_DailyPrayer PRIMARY KEY CLUSTERED (Code)
    );
END
GO

IF OBJECT_ID(N'Parish.PrayerCandle', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.PrayerCandle
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        ParishId  int           NOT NULL,
        UserId    int           NOT NULL,
        Intention nvarchar(300) NOT NULL CONSTRAINT DF_PrayerCandle_Intention DEFAULT (N''),
        LitAt     datetime2(3)  NOT NULL CONSTRAINT DF_PrayerCandle_LitAt DEFAULT (SYSUTCDATETIME()),
        ExpiresAt datetime2(3)  NOT NULL,
        CONSTRAINT PK_PrayerCandle PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PrayerCandle_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_PrayerCandle_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_PrayerCandle_Expires CHECK (ExpiresAt > LitAt)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrayerCandle_User' AND object_id = OBJECT_ID(N'Parish.PrayerCandle'))
    CREATE INDEX IX_PrayerCandle_User ON Parish.PrayerCandle (UserId, ExpiresAt);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrayerCandle_Parish' AND object_id = OBJECT_ID(N'Parish.PrayerCandle'))
    CREATE INDEX IX_PrayerCandle_Parish ON Parish.PrayerCandle (ParishId, ExpiresAt);
GO

IF OBJECT_ID(N'Parish.PrayerJournalEntry', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.PrayerJournalEntry
    (
        Id        int            IDENTITY (1, 1) NOT NULL,
        ParishId  int            NOT NULL,
        UserId    int            NOT NULL,
        Entry     nvarchar(1000) NOT NULL,
        EntryDate date           NOT NULL,
        CreatedAt datetime2(3)   NOT NULL CONSTRAINT DF_PrayerJournalEntry_CreatedAt DEFAULT (SYSUTCDATETIME()),
        IsDeleted bit            NOT NULL CONSTRAINT DF_PrayerJournalEntry_IsDeleted DEFAULT (0),
        CONSTRAINT PK_PrayerJournalEntry PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PrayerJournalEntry_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_PrayerJournalEntry_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_PrayerJournalEntry_Entry CHECK (LEN(Entry) > 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrayerJournal_User' AND object_id = OBJECT_ID(N'Parish.PrayerJournalEntry'))
    CREATE INDEX IX_PrayerJournal_User ON Parish.PrayerJournalEntry (UserId, ParishId, Id DESC) INCLUDE (Entry, EntryDate, CreatedAt) WHERE IsDeleted = 0;
GO

IF OBJECT_ID(N'Parish.CatholicResource', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.CatholicResource
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        ParishId    int           NULL,
        Kind        tinyint       NOT NULL,
        Title       nvarchar(150) NOT NULL,
        Description nvarchar(300) NOT NULL CONSTRAINT DF_CatholicResource_Description DEFAULT (N''),
        Url         nvarchar(500) NOT NULL CONSTRAINT DF_CatholicResource_Url DEFAULT (N''),
        SortOrder   smallint      NOT NULL CONSTRAINT DF_CatholicResource_SortOrder DEFAULT (0),
        IsDeleted   bit           NOT NULL CONSTRAINT DF_CatholicResource_IsDeleted DEFAULT (0),
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_CatholicResource_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_CatholicResource PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CatholicResource_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_CatholicResource_Kind CHECK (Kind IN (1, 2)),
        CONSTRAINT CK_CatholicResource_ParishItem CHECK (Kind = 1 OR ParishId IS NOT NULL)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CatholicResource_Parish' AND object_id = OBJECT_ID(N'Parish.CatholicResource'))
    CREATE INDEX IX_CatholicResource_Parish ON Parish.CatholicResource (ParishId, Kind, SortOrder) INCLUDE (Title, Description, Url) WHERE IsDeleted = 0;
GO

-- Seed: the liturgical days of the two prototype days (church-wide).
INSERT INTO Parish.LiturgicalDay (ParishId, DayDate, Title, ShortName, Season, Colour, Quote, QuoteSource, Details)
SELECT NULL, v.DayDate, v.Title, v.ShortName, v.Season, v.Colour, v.Quote, v.QuoteSource, v.Details
FROM (VALUES
    (CAST('2026-12-08' AS date), N'Solemnity of the Immaculate Conception of the Blessed Virgin Mary', N'Immaculate Conception', N'Advent, Week 2', N'white',
     N'Hail, full of grace, the Lord is with thee: blessed art thou among women.', N'Luke 1:28 ' + NCHAR(183) + N' Douay-Rheims', N'A Holy Day of Obligation ' + NCHAR(183) + N' liturgical colour white.'),
    (CAST('2026-12-09' AS date), N'Wednesday of the Second Week of Advent', N'Second Week of Advent', N'Advent, Week 2', N'violet',
     N'Come to me, all you that labour, and are burdened, and I will refresh you.', N'Matthew 11:28 ' + NCHAR(183) + N' Douay-Rheims', N'Optional Memorial of St. Juan Diego ' + NCHAR(183) + N' liturgical colour violet.')
) AS v (DayDate, Title, ShortName, Season, Colour, Quote, QuoteSource, Details)
WHERE NOT EXISTS (SELECT 1 FROM Parish.LiturgicalDay AS d WHERE d.ParishId IS NULL AND d.DayDate = v.DayDate AND d.IsDeleted = 0);
GO

-- Seed: the Angelus (NCHAR avoids ANSI/UTF-8 mojibake when run via sqlcmd without -f 65001).
DECLARE @AngelusBody nvarchar(max) =
       N'Prayed at 6 AM, noon and 6 PM.' + NCHAR(10) + NCHAR(10)
       + N'V. The Angel of the Lord declared unto Mary,' + NCHAR(10) + N'R. And she conceived of the Holy Spirit. Hail Mary' + NCHAR(8230) + NCHAR(10)
       + N'V. Behold the handmaid of the Lord,' + NCHAR(10) + N'R. Be it done unto me according to thy word. Hail Mary' + NCHAR(8230) + NCHAR(10)
       + N'V. And the Word was made flesh,' + NCHAR(10) + N'R. And dwelt among us. Hail Mary' + NCHAR(8230) + NCHAR(10) + NCHAR(10)
       + N'Then: ' + NCHAR(8220) + N'Pray for us, O holy Mother of God, that we may be made worthy of the promises of Christ,' + NCHAR(8221) + N' and the closing prayer.';

IF EXISTS (SELECT 1 FROM Parish.DailyPrayer WHERE Code = N'Angelus')
BEGIN
    UPDATE Parish.DailyPrayer
    SET Body = @AngelusBody
    WHERE Code = N'Angelus' AND (Body LIKE N'%â€%' OR Body LIKE N'%Â·%');
END
ELSE
BEGIN
    INSERT INTO Parish.DailyPrayer (Code, Title, Body)
    VALUES (N'Angelus', N'The Angelus', @AngelusBody);
END
GO

-- Seed: the church-wide links of the "Catholic resources" card.
INSERT INTO Parish.CatholicResource (ParishId, Kind, Title, Description, Url, SortOrder)
SELECT NULL, 1, v.Title, v.Description, v.Url, v.SortOrder
FROM (VALUES
    (N'USCCB Daily Readings', N'Readings for every day of the year', N'https://bible.usccb.org/', 1),
    (N'Catechism of the Catholic Church', N'The full text on the Vatican website', N'https://www.vatican.va/archive/ENG0015/_INDEX.HTM', 2),
    (N'The Holy See', N'News and documents from the Vatican', N'https://www.vatican.va/', 3),
    (N'Liturgy of the Hours', N'Pray the Church''s daily prayer (Universalis)', N'https://universalis.com/', 4),
    (N'USCCB - Prayers & Devotions', N'Traditional prayers, novenas and devotions', N'https://www.usccb.org/prayer-and-worship', 5)
) AS v (Title, Description, Url, SortOrder)
WHERE NOT EXISTS (SELECT 1 FROM Parish.CatholicResource AS r WHERE r.ParishId IS NULL AND r.Kind = 1 AND r.Url = v.Url AND r.IsDeleted = 0);
GO

CREATE OR ALTER PROCEDURE Parish.usp_PrayerToday_Get
    @ParishId int,
    @UserId   int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date), @Now datetime2(3) = SYSUTCDATETIME();

    SELECT @Today AS TodayDate;

    SELECT TOP (1) d.Title, d.ShortName, d.Season, d.Colour, d.Quote, d.QuoteSource, d.Details
    FROM Parish.LiturgicalDay AS d
    WHERE d.DayDate = @Today AND d.IsDeleted = 0 AND (d.ParishId = @ParishId OR d.ParishId IS NULL)
    ORDER BY CASE WHEN d.ParishId IS NULL THEN 1 ELSE 0 END;

    SELECT (SELECT COUNT(1) FROM Parish.PrayerCandle AS c WHERE c.ParishId = @ParishId AND c.ExpiresAt > @Now) AS BurningCandleCount,
           (SELECT MAX(c.ExpiresAt) FROM Parish.PrayerCandle AS c WHERE c.UserId = @UserId AND c.ExpiresAt > @Now) AS MyCandleExpiresAt;

    SELECT TOP (1) n.Id, n.Title, DATEDIFF(DAY, n.StartDate, @Today) + 1 AS DayNumber, DATEDIFF(DAY, n.StartDate, n.EndDate) + 1 AS TotalDays
    FROM Parish.NovenaMember AS m
    INNER JOIN Parish.Novena AS n ON n.Id = m.NovenaId
    WHERE m.UserId = @UserId AND n.IsDeleted = 0 AND n.IsActive = 1 AND (n.ParishId IS NULL OR n.ParishId = @ParishId) AND @Today BETWEEN n.StartDate AND n.EndDate
    ORDER BY n.EndDate, n.Id;

    SELECT p.Title, p.Body FROM Parish.DailyPrayer AS p WHERE p.Code = N'Angelus';
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Candle_Manage
    @ActionId  int,
    @ParishId  int,
    @UserId    int,
    @Intention nvarchar(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- light a candle: one burning candle per user
    BEGIN
        DECLARE @Now datetime2(3) = SYSUTCDATETIME();

        BEGIN TRANSACTION;

        IF EXISTS (SELECT 1 FROM Parish.PrayerCandle WITH (UPDLOCK, HOLDLOCK) WHERE UserId = @UserId AND ExpiresAt > @Now)
        BEGIN
            COMMIT TRANSACTION;
            SELECT -1 AS Result;
            RETURN;
        END

        INSERT INTO Parish.PrayerCandle (ParishId, UserId, Intention, LitAt, ExpiresAt) VALUES (@ParishId, @UserId, LEFT(ISNULL(@Intention, N''), 300), @Now, DATEADD(HOUR, 24, @Now));
        COMMIT TRANSACTION;

        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, N'Parish.usp_Candle_Manage: unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_PrayerJournal_Manage
    @ActionId   int,
    @ParishId   int,
    @UserId     int,
    @Id         int            = NULL,
    @Entry      nvarchar(1000) = NULL,
    @PageNumber int            = 1,
    @PageSize   int            = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- list: the page, then the count
    BEGIN
        SELECT j.Id, j.Entry, j.EntryDate, j.CreatedAt
        FROM Parish.PrayerJournalEntry AS j
        WHERE j.UserId = @UserId AND j.ParishId = @ParishId AND j.IsDeleted = 0
        ORDER BY j.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM Parish.PrayerJournalEntry AS j WHERE j.UserId = @UserId AND j.ParishId = @ParishId AND j.IsDeleted = 0;
    END
    ELSE IF @ActionId = 2   -- add
    BEGIN
        DECLARE @Text nvarchar(1000) = LTRIM(RTRIM(ISNULL(@Entry, N'')));

        IF LEN(@Text) = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        INSERT INTO Parish.PrayerJournalEntry (ParishId, UserId, Entry, EntryDate) VALUES (@ParishId, @UserId, @Text, CAST(SYSUTCDATETIME() AS date));
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
    END
    ELSE IF @ActionId = 3   -- delete the caller's own entry
    BEGIN
        UPDATE Parish.PrayerJournalEntry SET IsDeleted = 1 WHERE Id = @Id AND UserId = @UserId AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE
        THROW 50001, N'Parish.usp_PrayerJournal_Manage: unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Resource_Get
    @ParishId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT r.Id, r.Title, r.Description, r.Url
    FROM Parish.CatholicResource AS r
    WHERE r.Kind = 1 AND r.IsDeleted = 0 AND (r.ParishId IS NULL OR r.ParishId = @ParishId)
    ORDER BY r.SortOrder, r.Id;

    SELECT r.Id, r.Title, r.Description, r.Url
    FROM Parish.CatholicResource AS r
    WHERE r.Kind = 2 AND r.IsDeleted = 0 AND r.ParishId = @ParishId
    ORDER BY r.SortOrder, r.Id;
END
GO


-- =====================================================================================================================
-- Part 865_Parish_Livestream_Adoration.sql
-- =====================================================================================================================
-- Parish "Livestream & videos" tab and the adoration hours of the member Prayer page (owner request 2026-12-09: https://demo.optionc.com/parish/prayer.html#watch and #adoration of the Parishioner Portal prototype).
-- Menu feature 131 (no new menu row, no new right). The staff maintenance of the events, the videos and the adoration hours comes with the staff content slice; until then they are loaded by script, so no
-- parish content is seeded (the stream and video addresses belong to each parish).
--
-- Tables
--   Parish.LivestreamEvent  a broadcast of the parish: Title, Presider, StartsAt and EndsAt (UTC), WhenText (the text of the upcoming list, e.g. "Every Sunday · 10:30 AM CT"), Tag, StreamUrl, ReplayUrl
--                           (empty when none); soft delete; audit.
--   Parish.ParishVideo      a recorded video: Kind 1 = recorded homily, Kind 2 = faith formation video; Title, Subtitle (the line under a homily), Category (the formation filter), DurationSeconds,
--                           VideoUrl, PublishedOn, SortOrder; soft delete; audit.
--   Parish.VideoProgress    what a member did with a video: Status 1 = watched, 2 = continue watching; PK (VideoId, UserId).
--   Parish.AdorationHour    one hour of Eucharistic adoration: AdorationDate, StartHour (0 to 23), Location; unique per (ParishId, AdorationDate, StartHour); soft delete; audit.
--   Parish.AdorationSignup  a member keeping an hour: PK (AdorationHourId, UserId).
-- Parish.usp_Livestream_Get (no ActionId; @ParishId, @UserId) four result sets: the featured event (no row when none; Status 1 upcoming, 2 live, 3 ended; the latest event that started within 24 hours,
--                           else the next one); the upcoming events (up to 10, without the featured one); the five latest recorded homilies; the formation videos with the caller's Progress (0 none, 1 watched, 2 continue).
-- Parish.usp_Video_Manage   @ActionId 1 = save the caller's progress on a video (DefaultNumber.One). Result: 1 saved, 0 no such video or a status other than 1 and 2. A watched video stays watched.
-- Parish.usp_Adoration_Manage @ActionId in ascending order with no gaps; @ParishId and @UserId are the token's:
--   1 = get (DefaultNumber.One)    two result sets: the day (DayDate and Location, NULL when no day is planned; @DayDate NULL means the next day from today with hours), then its hours with Adorers and IsMine
--   2 = sign up (Two)              Result: 1 signed up, 0 no such upcoming hour, -1 the caller already keeps that hour
--   3 = cancel (Three)             Result: 1 cancelled, 0 the caller was not signed up
-- Indexes (created with the tables): IX_LivestreamEvent_Parish (ParishId, StartsAt), IX_ParishVideo_Parish (ParishId, Kind, PublishedOn DESC), UX_AdorationHour_Slot, IX_AdorationSignup_User (UserId).
-- Plan check: pending (no development database was reachable when the script was written; Source/Tests/Database/Parish/livestream-adoration).
-- Depends on: 005_dbo_UserDetails.sql, 054_Parish_ModuleFeature.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'Parish.LivestreamEvent', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.LivestreamEvent
    (
        Id        int            IDENTITY (1, 1) NOT NULL,
        ParishId  int            NOT NULL,
        Title     nvarchar(200)  NOT NULL,
        Presider  nvarchar(100)  NOT NULL CONSTRAINT DF_LivestreamEvent_Presider DEFAULT (N''),
        StartsAt  datetime2(0)   NOT NULL,
        EndsAt    datetime2(0)   NOT NULL,
        WhenText  nvarchar(100)  NOT NULL CONSTRAINT DF_LivestreamEvent_WhenText DEFAULT (N''),
        Tag       nvarchar(50)   NOT NULL CONSTRAINT DF_LivestreamEvent_Tag DEFAULT (N''),
        StreamUrl nvarchar(500)  NOT NULL CONSTRAINT DF_LivestreamEvent_StreamUrl DEFAULT (N''),
        ReplayUrl nvarchar(500)  NOT NULL CONSTRAINT DF_LivestreamEvent_ReplayUrl DEFAULT (N''),
        IsDeleted bit            NOT NULL CONSTRAINT DF_LivestreamEvent_IsDeleted DEFAULT (0),
        CreatedBy int            NULL,
        CreatedAt datetime2(3)   NOT NULL CONSTRAINT DF_LivestreamEvent_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int            NULL,
        UpdatedAt datetime2(3)   NULL,
        CONSTRAINT PK_LivestreamEvent PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_LivestreamEvent_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_LivestreamEvent_Times CHECK (EndsAt >= StartsAt)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LivestreamEvent_Parish' AND object_id = OBJECT_ID(N'Parish.LivestreamEvent'))
    CREATE INDEX IX_LivestreamEvent_Parish ON Parish.LivestreamEvent (ParishId, StartsAt) WHERE IsDeleted = 0;
GO

IF OBJECT_ID(N'Parish.ParishVideo', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ParishVideo
    (
        Id              int            IDENTITY (1, 1) NOT NULL,
        ParishId        int            NOT NULL,
        Kind            tinyint        NOT NULL,
        Title           nvarchar(200)  NOT NULL,
        Subtitle        nvarchar(200)  NOT NULL CONSTRAINT DF_ParishVideo_Subtitle DEFAULT (N''),
        Category        nvarchar(50)   NOT NULL CONSTRAINT DF_ParishVideo_Category DEFAULT (N''),
        DurationSeconds int            NOT NULL CONSTRAINT DF_ParishVideo_Duration DEFAULT (0),
        VideoUrl        nvarchar(500)  NOT NULL CONSTRAINT DF_ParishVideo_VideoUrl DEFAULT (N''),
        PublishedOn     date           NOT NULL,
        SortOrder       int            NOT NULL CONSTRAINT DF_ParishVideo_SortOrder DEFAULT (0),
        IsDeleted       bit            NOT NULL CONSTRAINT DF_ParishVideo_IsDeleted DEFAULT (0),
        CreatedBy       int            NULL,
        CreatedAt       datetime2(3)   NOT NULL CONSTRAINT DF_ParishVideo_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy       int            NULL,
        UpdatedAt       datetime2(3)   NULL,
        CONSTRAINT PK_ParishVideo PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ParishVideo_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_ParishVideo_Kind CHECK (Kind IN (1, 2)),
        CONSTRAINT CK_ParishVideo_Duration CHECK (DurationSeconds >= 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ParishVideo_Parish' AND object_id = OBJECT_ID(N'Parish.ParishVideo'))
    CREATE INDEX IX_ParishVideo_Parish ON Parish.ParishVideo (ParishId, Kind, PublishedOn DESC) WHERE IsDeleted = 0;
GO

IF OBJECT_ID(N'Parish.VideoProgress', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.VideoProgress
    (
        VideoId   int          NOT NULL,
        UserId    int          NOT NULL,
        Status    tinyint      NOT NULL,
        UpdatedAt datetime2(3) NOT NULL CONSTRAINT DF_VideoProgress_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_VideoProgress PRIMARY KEY CLUSTERED (VideoId, UserId),
        CONSTRAINT FK_VideoProgress_Video FOREIGN KEY (VideoId) REFERENCES Parish.ParishVideo (Id),
        CONSTRAINT FK_VideoProgress_User FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_VideoProgress_Status CHECK (Status IN (1, 2))
    );
END
GO

IF OBJECT_ID(N'Parish.AdorationHour', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.AdorationHour
    (
        Id             int           IDENTITY (1, 1) NOT NULL,
        ParishId       int           NOT NULL,
        AdorationDate  date          NOT NULL,
        StartHour      tinyint       NOT NULL,
        Location       nvarchar(100) NOT NULL CONSTRAINT DF_AdorationHour_Location DEFAULT (N''),
        IsDeleted      bit           NOT NULL CONSTRAINT DF_AdorationHour_IsDeleted DEFAULT (0),
        CreatedBy      int           NULL,
        CreatedAt      datetime2(3)  NOT NULL CONSTRAINT DF_AdorationHour_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int           NULL,
        UpdatedAt      datetime2(3)  NULL,
        CONSTRAINT PK_AdorationHour PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_AdorationHour_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_AdorationHour_Hour CHECK (StartHour BETWEEN 0 AND 23)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_AdorationHour_Slot' AND object_id = OBJECT_ID(N'Parish.AdorationHour'))
    CREATE UNIQUE INDEX UX_AdorationHour_Slot ON Parish.AdorationHour (ParishId, AdorationDate, StartHour) WHERE IsDeleted = 0;
GO

IF OBJECT_ID(N'Parish.AdorationSignup', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.AdorationSignup
    (
        AdorationHourId int          NOT NULL,
        UserId          int          NOT NULL,
        CreatedAt       datetime2(3) NOT NULL CONSTRAINT DF_AdorationSignup_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_AdorationSignup PRIMARY KEY CLUSTERED (AdorationHourId, UserId),
        CONSTRAINT FK_AdorationSignup_Hour FOREIGN KEY (AdorationHourId) REFERENCES Parish.AdorationHour (Id),
        CONSTRAINT FK_AdorationSignup_User FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AdorationSignup_User' AND object_id = OBJECT_ID(N'Parish.AdorationSignup'))
    CREATE INDEX IX_AdorationSignup_User ON Parish.AdorationSignup (UserId);
GO

CREATE OR ALTER PROCEDURE Parish.usp_Livestream_Get
    @ParishId int,
    @UserId   int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Now datetime2(0) = SYSUTCDATETIME(), @FeaturedId int;

    -- The featured event: the latest one that started within the last 24 hours, else the next one.
    SELECT TOP (1) @FeaturedId = Id FROM Parish.LivestreamEvent
    WHERE ParishId = @ParishId AND IsDeleted = 0 AND StartsAt <= @Now AND StartsAt >= DATEADD(HOUR, -24, @Now)
    ORDER BY StartsAt DESC, Id DESC;

    IF @FeaturedId IS NULL
        SELECT TOP (1) @FeaturedId = Id FROM Parish.LivestreamEvent
        WHERE ParishId = @ParishId AND IsDeleted = 0 AND StartsAt > @Now
        ORDER BY StartsAt, Id;

    SELECT e.Id, e.Title, e.Presider, e.StartsAt, e.EndsAt, e.WhenText, e.StreamUrl, e.ReplayUrl,
           CAST(CASE WHEN e.StartsAt > @Now THEN 1 WHEN e.EndsAt >= @Now THEN 2 ELSE 3 END AS int) AS Status
    FROM Parish.LivestreamEvent AS e WHERE e.Id = @FeaturedId;

    SELECT TOP (10) e.Id, e.Title, e.WhenText, e.Tag FROM Parish.LivestreamEvent AS e
    WHERE e.ParishId = @ParishId AND e.IsDeleted = 0 AND e.StartsAt > @Now AND e.Id <> ISNULL(@FeaturedId, 0)
    ORDER BY e.StartsAt, e.Id;

    SELECT TOP (5) v.Id, v.Title, v.Subtitle, v.DurationSeconds, v.VideoUrl FROM Parish.ParishVideo AS v
    WHERE v.ParishId = @ParishId AND v.IsDeleted = 0 AND v.Kind = 1
    ORDER BY v.PublishedOn DESC, v.Id DESC;

    SELECT v.Id, v.Title, v.Category, v.DurationSeconds, v.VideoUrl, CAST(ISNULL(p.Status, 0) AS int) AS Progress
    FROM Parish.ParishVideo AS v LEFT JOIN Parish.VideoProgress AS p ON p.VideoId = v.Id AND p.UserId = @UserId
    WHERE v.ParishId = @ParishId AND v.IsDeleted = 0 AND v.Kind = 2
    ORDER BY v.SortOrder, v.PublishedOn DESC, v.Id;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Video_Manage
    @ActionId int,
    @ParishId int,
    @UserId   int,
    @Id       int = NULL,
    @Status   int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        IF @Status NOT IN (1, 2) OR NOT EXISTS (SELECT 1 FROM Parish.ParishVideo WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT CAST(0 AS int) AS Result;
            RETURN;
        END

        MERGE Parish.VideoProgress WITH (HOLDLOCK) AS t
        USING (SELECT @Id AS VideoId, @UserId AS UserId) AS s ON t.VideoId = s.VideoId AND t.UserId = s.UserId
        WHEN MATCHED AND t.Status <> 1 THEN UPDATE SET Status = @Status, UpdatedAt = SYSUTCDATETIME()
        WHEN NOT MATCHED THEN INSERT (VideoId, UserId, Status) VALUES (@Id, @UserId, @Status);

        SELECT CAST(1 AS int) AS Result;
        RETURN;
    END;

    THROW 50001, N'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Adoration_Manage
    @ActionId int,
    @ParishId int,
    @UserId   int,
    @Id       int  = NULL,
    @DayDate  date = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);

    IF @ActionId = 1
    BEGIN
        IF @DayDate IS NULL
            SELECT @DayDate = MIN(AdorationDate) FROM Parish.AdorationHour WHERE ParishId = @ParishId AND IsDeleted = 0 AND AdorationDate >= @Today;

        SELECT @DayDate AS DayDate, (SELECT TOP (1) Location FROM Parish.AdorationHour WHERE ParishId = @ParishId AND IsDeleted = 0 AND AdorationDate = @DayDate ORDER BY StartHour) AS Location;

        SELECT h.Id, CAST(h.StartHour AS int) AS StartHour,
               (SELECT COUNT(1) FROM Parish.AdorationSignup AS s WHERE s.AdorationHourId = h.Id) AS Adorers,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.AdorationSignup AS m WHERE m.AdorationHourId = h.Id AND m.UserId = @UserId) THEN 1 ELSE 0 END AS bit) AS IsMine
        FROM Parish.AdorationHour AS h
        WHERE h.ParishId = @ParishId AND h.IsDeleted = 0 AND h.AdorationDate = @DayDate
        ORDER BY h.StartHour;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.AdorationHour WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0 AND AdorationDate >= @Today)
        BEGIN
            SELECT CAST(0 AS int) AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;
        IF EXISTS (SELECT 1 FROM Parish.AdorationSignup WITH (UPDLOCK, HOLDLOCK) WHERE AdorationHourId = @Id AND UserId = @UserId)
        BEGIN
            COMMIT TRANSACTION;
            SELECT CAST(-1 AS int) AS Result;
            RETURN;
        END

        INSERT INTO Parish.AdorationSignup (AdorationHourId, UserId) VALUES (@Id, @UserId);
        COMMIT TRANSACTION;
        SELECT CAST(1 AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DELETE s FROM Parish.AdorationSignup AS s
        INNER JOIN Parish.AdorationHour AS h ON h.Id = s.AdorationHourId
        WHERE s.AdorationHourId = @Id AND s.UserId = @UserId AND h.ParishId = @ParishId;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END;

    THROW 50001, N'Unknown ActionId.', 1;
END
GO


-- =====================================================================================================================
-- Part 866_Parish_PrayerContent_Manage.sql
-- =====================================================================================================================
-- Parish staff "Prayer Content" page, slice 5a (owner request 2026-12-10: "Yes, staff content"): the staff maintenance of the livestream events, the recorded videos and the adoration hours that script 865 left to scripts.
-- Menu feature 132 "Prayer Content" (route /prayer-content): a child row of 131 like 130 (Kind 2, not drawn in the sidebar; the Prayer page reads its right to show the staff tab). Default rights (ParishId NULL):
-- Admin 1, Pastor 6, Staff 7, Associate 11 and Assistant Pastor 12 Read/Write, the same roles as 130.
-- No new table. Three procedures, each one feature with @ActionId in ascending order and no gaps; @ParishId and @UserId are the token's (UserContextData), never the client's:
--   Parish.usp_LivestreamEvent_Manage  1 = list (paged: @PageNumber, @PageSize, @Search on Title and Presider, @SortBy startsAt | title, default startsAt descending; set 1 the page, set 2 TotalCount)
--                                      2 = save (@Id 0 adds, else updates; Result = the id, 0 when the event is not found)
--                                      3 = delete (soft; Result 1 or 0)
--   Parish.usp_ParishVideo_Manage      1 = list (paged, @SortBy publishedOn | title | kind, default publishedOn descending; Kind column 1 homily, 2 formation)
--                                      2 = save (Result = the id, 0 when not found)    3 = delete (soft; Result 1 or 0)
--   Parish.usp_AdorationHour_Manage    1 = list (paged, @Search on Location, @SortBy date | hour, default date descending then hour; each row with Adorers)
--                                      2 = save: @Id 0 adds every hour from @StartHour to @EndHour (EndHour NULL = StartHour) that the parish does not already have on @DayDate; Result = how many were added (0 = all exist already);
--                                          @Id above 0 moves or renames that hour; Result = the id, 0 not found, -1 another hour already holds the slot
--                                      3 = delete (soft; the sign-ups stay as rows; Result 1 or 0)
-- A procedure answers a business miss with Result 0, -1 and never raises it. Plan check: pending (no development database was reachable; Source/Tests/Database/Parish/prayer-content). Indexes: those of script 865.
-- Depends on: 054_Parish_ModuleFeature.sql, 858 to 860, 865_Parish_Livestream_Adoration.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'Parish.LivestreamEvent', N'U') IS NULL OR OBJECT_ID(N'Parish.ParishVideo', N'U') IS NULL OR OBJECT_ID(N'Parish.AdorationHour', N'U') IS NULL
    THROW 50006, N'Script 865 is missing: run 865_Parish_Livestream_Adoration.sql first.', 1;
GO

CREATE OR ALTER PROCEDURE Parish.usp_LivestreamEvent_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int            = NULL,
    @Title          nvarchar(200)  = NULL,
    @Presider       nvarchar(100)  = NULL,
    @StartsAt       datetime2(0)   = NULL,
    @EndsAt         datetime2(0)   = NULL,
    @WhenText       nvarchar(100)  = NULL,
    @Tag            nvarchar(50)   = NULL,
    @StreamUrl      nvarchar(500)  = NULL,
    @ReplayUrl      nvarchar(500)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 20,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

        SELECT e.Id, e.Title, e.Presider, e.StartsAt, e.EndsAt, e.WhenText, e.Tag, e.StreamUrl, e.ReplayUrl
        FROM Parish.LivestreamEvent AS e
        WHERE e.ParishId = @ParishId AND e.IsDeleted = 0 AND (@Like IS NULL OR e.Title LIKE @Like OR e.Presider LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN e.Title END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN e.Title END ASC,
                 CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN e.StartsAt END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy <> N'title' THEN e.StartsAt END DESC,
                 e.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.LivestreamEvent AS e
        WHERE e.ParishId = @ParishId AND e.IsDeleted = 0 AND (@Like IS NULL OR e.Title LIKE @Like OR e.Presider LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Parish.LivestreamEvent (ParishId, Title, Presider, StartsAt, EndsAt, WhenText, Tag, StreamUrl, ReplayUrl, CreatedBy)
            VALUES (@ParishId, @Title, ISNULL(@Presider, N''), @StartsAt, @EndsAt, ISNULL(@WhenText, N''), ISNULL(@Tag, N''), ISNULL(@StreamUrl, N''), ISNULL(@ReplayUrl, N''), @UserId);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
            RETURN;
        END

        UPDATE Parish.LivestreamEvent
        SET Title = @Title, Presider = ISNULL(@Presider, N''), StartsAt = @StartsAt, EndsAt = @EndsAt, WhenText = ISNULL(@WhenText, N''), Tag = ISNULL(@Tag, N''),
            StreamUrl = ISNULL(@StreamUrl, N''), ReplayUrl = ISNULL(@ReplayUrl, N''), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN @Id ELSE 0 END AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.LivestreamEvent SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_LivestreamEvent_Manage: unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_ParishVideo_Manage
    @ActionId        int,
    @ParishId        int,
    @UserId          int,
    @Id              int            = NULL,
    @Kind            int            = NULL,
    @Title           nvarchar(200)  = NULL,
    @Subtitle        nvarchar(200)  = NULL,
    @Category        nvarchar(50)   = NULL,
    @DurationSeconds int            = NULL,
    @VideoUrl        nvarchar(500)  = NULL,
    @PublishedOn     date           = NULL,
    @SortOrder       int            = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 20,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

        SELECT v.Id, CAST(v.Kind AS int) AS Kind, v.Title, v.Subtitle, v.Category, v.DurationSeconds, v.VideoUrl, v.PublishedOn, v.SortOrder
        FROM Parish.ParishVideo AS v
        WHERE v.ParishId = @ParishId AND v.IsDeleted = 0 AND (@Like IS NULL OR v.Title LIKE @Like OR v.Subtitle LIKE @Like OR v.Category LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN v.Title END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN v.Title END ASC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN v.Kind END DESC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN v.Kind END ASC,
                 CASE WHEN @SortBy = N'publishedOn' AND @SortDescending = 0 THEN v.PublishedOn END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'title', N'kind') THEN v.PublishedOn END DESC,
                 v.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.ParishVideo AS v
        WHERE v.ParishId = @ParishId AND v.IsDeleted = 0 AND (@Like IS NULL OR v.Title LIKE @Like OR v.Subtitle LIKE @Like OR v.Category LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Parish.ParishVideo (ParishId, Kind, Title, Subtitle, Category, DurationSeconds, VideoUrl, PublishedOn, SortOrder, CreatedBy)
            VALUES (@ParishId, @Kind, @Title, ISNULL(@Subtitle, N''), ISNULL(@Category, N''), ISNULL(@DurationSeconds, 0), ISNULL(@VideoUrl, N''), @PublishedOn, ISNULL(@SortOrder, 0), @UserId);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
            RETURN;
        END

        UPDATE Parish.ParishVideo
        SET Kind = @Kind, Title = @Title, Subtitle = ISNULL(@Subtitle, N''), Category = ISNULL(@Category, N''), DurationSeconds = ISNULL(@DurationSeconds, 0),
            VideoUrl = ISNULL(@VideoUrl, N''), PublishedOn = @PublishedOn, SortOrder = ISNULL(@SortOrder, 0), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN @Id ELSE 0 END AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.ParishVideo SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_ParishVideo_Manage: unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_AdorationHour_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int            = NULL,
    @DayDate        date           = NULL,
    @StartHour      int            = NULL,
    @EndHour        int            = NULL,
    @Location       nvarchar(100)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 20,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

        SELECT h.Id, h.AdorationDate AS DayDate, CAST(h.StartHour AS int) AS StartHour, h.Location,
               (SELECT COUNT(1) FROM Parish.AdorationSignup AS s WHERE s.AdorationHourId = h.Id) AS Adorers
        FROM Parish.AdorationHour AS h
        WHERE h.ParishId = @ParishId AND h.IsDeleted = 0 AND (@Like IS NULL OR h.Location LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN h.AdorationDate END ASC,
                 CASE WHEN @SortBy = N'hour' AND @SortDescending = 1 THEN h.StartHour END DESC,
                 CASE WHEN @SortBy = N'hour' AND @SortDescending = 0 THEN h.StartHour END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy <> N'hour' THEN h.AdorationDate END DESC,
                 h.StartHour, h.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.AdorationHour AS h
        WHERE h.ParishId = @ParishId AND h.IsDeleted = 0 AND (@Like IS NULL OR h.Location LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF ISNULL(@Id, 0) = 0
        BEGIN
            DECLARE @Last int = ISNULL(@EndHour, @StartHour), @Added int;

            INSERT INTO Parish.AdorationHour (ParishId, AdorationDate, StartHour, Location, CreatedBy)
            SELECT @ParishId, @DayDate, n.H, ISNULL(@Location, N''), @UserId
            FROM (SELECT TOP (24) CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS int) AS H FROM sys.all_columns) AS n
            WHERE n.H BETWEEN @StartHour AND @Last
              AND NOT EXISTS (SELECT 1 FROM Parish.AdorationHour AS x WHERE x.ParishId = @ParishId AND x.AdorationDate = @DayDate AND x.StartHour = n.H AND x.IsDeleted = 0);
            SET @Added = @@ROWCOUNT;
            SELECT @Added AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Parish.AdorationHour WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT CAST(0 AS int) AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.AdorationHour WHERE ParishId = @ParishId AND AdorationDate = @DayDate AND StartHour = @StartHour AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            SELECT CAST(-1 AS int) AS Result;
            RETURN;
        END

        UPDATE Parish.AdorationHour SET AdorationDate = @DayDate, StartHour = @StartHour, Location = ISNULL(@Location, N''), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT @Id AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.AdorationHour SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_AdorationHour_Manage: unknown ActionId.', 1;
END
GO

-- Menu row 132 (the guard of 130 and 131: stop when the id is used by another row) and its default rights.
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 132)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (132, 131, N'Prayer Content', 2, N'/prayer-content', N'LibraryBig', 43, 1);
GO

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 132 AND RoutePath = N'/prayer-content')
    THROW 50004, N'Parish.ModuleFeature 132 is used by another row: choose the next free id for Prayer Content.', 1;
GO

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, d.RoleId, d.FeatureId, d.AccessRight
FROM (VALUES (1, 132, 1), (6, 132, 1), (7, 132, 1), (11, 132, 1), (12, 132, 1)) AS d (RoleId, FeatureId, AccessRight)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = d.RoleId AND mr.FeatureId = d.FeatureId);
GO


-- =====================================================================================================================
-- Part 867_Parish_PrayerContent_Manage2.sql
-- =====================================================================================================================
-- Parish staff "Prayer Content" page, slice 5b (owner request 2026-12-10: "Yes, slice 5b"): the staff maintenance of the daily readings, the reading plans, the novenas, the liturgical days and the
-- Catholic resources that scripts 862 to 864 left to scripts. Menu feature 132 (script 866) covers them: no new menu row and no new right.
-- A parish maintains only ITS OWN rows (ParishId = the token's parish). The church-wide rows (ParishId NULL: the seeded readings, plan, liturgical days, links and every Novena template) stay read only and are
-- not listed. The daily prayer (Parish.DailyPrayer), the Rosary mysteries and the Rosary prayers are church-wide tables without a parish column and are not maintained here.
-- No new table. Five procedures, each one feature with @ActionId in ascending order and no gaps; @ParishId and @UserId are the token's (UserContextData), never the client's. Every list is paged in SQL
-- (@PageNumber, @PageSize, @Search, @SortBy with a CASE whitelist and a unique tie-breaker, @SortDescending; set 1 the page, set 2 TotalCount). A business miss answers Result 0 or -1 and is never raised.
--   Parish.usp_ParishDailyReading_Manage     1 = list (search Reference and Summary; @SortBy date | kind | reference, default date descending then Kind)   2 = save (Result = the id, 0 not found,
--                                        -1 the parish already has a reading of that Kind on that date)   3 = delete (soft; Result 1 or 0)
--   Parish.usp_ParishReadingPlan_Manage  1 = list (with ItemCount; search Title; @SortBy startDate | title, default startDate descending)   2 = save (header and passages: @ItemsJson is a JSON array of
--                                        {"Reference","Title"} objects, the position is the order; passages after the new last position are removed with their progress; Result = the id, 0 not found)
--                                        3 = delete (soft; Result 1 or 0)   4 = get one (two result sets: the header, then the passages with Position, Reference, Title)
--   Parish.usp_ParishNovena_Manage       1 = list (with MemberCount; search Title; @SortBy startDate | title, default startDate descending)   2 = save (Result = the id, 0 not found)   3 = delete (soft;
--                                        the joins stay as rows; Result 1 or 0)
--   Parish.usp_LiturgicalDay_Manage      1 = list (search Title, Season and ShortName; @SortBy date | title, default date descending)   2 = save (Result = the id, 0 not found, -1 the parish already has
--                                        a row for that date)   3 = delete (soft; Result 1 or 0)
--   Parish.usp_CatholicResource_Manage   1 = list (the parish's own links and items; search Title and Description; @SortBy sortOrder | title | kind, default Kind then SortOrder)   2 = save (Result = the
--                                        id, 0 not found)   3 = delete (soft; Result 1 or 0)
-- Indexes: those of scripts 862 to 864 (UX_MassReading_Parish, IX_ReadingPlan_Parish, IX_Novena_Parish, UX_LiturgicalDay_Parish, IX_CatholicResource_Parish); the lists filter on ParishId first. Plan check: pending
-- (no development database was reachable; Source/Tests/Database/Parish/prayer-content).
-- Depends on: 862_Parish_Rosary_Novena.sql, 863_Parish_Bible_Readings.sql, 864_Parish_Today_Resources.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'Parish.MassReading', N'U') IS NULL OR OBJECT_ID(N'Parish.ReadingPlanItem', N'U') IS NULL OR OBJECT_ID(N'Parish.Novena', N'U') IS NULL
   OR OBJECT_ID(N'Parish.LiturgicalDay', N'U') IS NULL OR OBJECT_ID(N'Parish.CatholicResource', N'U') IS NULL
    THROW 50006, N'Scripts 862 to 864 are missing: run them first.', 1;
GO

CREATE OR ALTER PROCEDURE Parish.usp_ParishDailyReading_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int            = NULL,
    @ReadingDate    date           = NULL,
    @Kind           int            = NULL,
    @Reference      nvarchar(100)  = NULL,
    @Summary        nvarchar(300)  = NULL,
    @Text           nvarchar(4000) = NULL,
    @TextNote       nvarchar(200)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 20,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

        SELECT r.Id, r.ReadingDate, CAST(r.Kind AS int) AS Kind, r.Reference, r.Summary, r.[Text] AS [Text], r.TextNote
        FROM Parish.MassReading AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0 AND (@Like IS NULL OR r.Reference LIKE @Like OR r.Summary LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'reference' AND @SortDescending = 1 THEN r.Reference END DESC,
                 CASE WHEN @SortBy = N'reference' AND @SortDescending = 0 THEN r.Reference END ASC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN r.Kind END DESC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN r.Kind END ASC,
                 CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN r.ReadingDate END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'reference', N'kind') THEN r.ReadingDate END DESC,
                 r.Kind, r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.MassReading AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0 AND (@Like IS NULL OR r.Reference LIKE @Like OR r.Summary LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        BEGIN TRANSACTION;

        IF ISNULL(@Id, 0) > 0 AND NOT EXISTS (SELECT 1 FROM Parish.MassReading WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            COMMIT TRANSACTION;
            SELECT CAST(0 AS int) AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.MassReading WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND ReadingDate = @ReadingDate AND Kind = @Kind AND IsDeleted = 0 AND Id <> ISNULL(@Id, 0))
        BEGIN
            COMMIT TRANSACTION;
            SELECT CAST(-1 AS int) AS Result;
            RETURN;
        END

        IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Parish.MassReading (ParishId, ReadingDate, Kind, Reference, Summary, [Text], TextNote, CreatedBy)
            VALUES (@ParishId, @ReadingDate, @Kind, @Reference, ISNULL(@Summary, N''), ISNULL(@Text, N''), ISNULL(@TextNote, N''), @UserId);
            SET @Id = SCOPE_IDENTITY();
        END
        ELSE
            UPDATE Parish.MassReading
            SET ReadingDate = @ReadingDate, Kind = @Kind, Reference = @Reference, Summary = ISNULL(@Summary, N''), [Text] = ISNULL(@Text, N''), TextNote = ISNULL(@TextNote, N''),
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        COMMIT TRANSACTION;
        SELECT CAST(@Id AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.MassReading SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_ParishDailyReading_Manage: unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_ParishReadingPlan_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int            = NULL,
    @Title          nvarchar(150)  = NULL,
    @Description    nvarchar(300)  = NULL,
    @StartDate      date           = NULL,
    @EndDate        date           = NULL,
    @IsActive       bit            = NULL,
    @ItemsJson      nvarchar(max)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 20,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

        SELECT p.Id, p.Title, p.Description, p.StartDate, p.EndDate, p.IsActive, (SELECT COUNT(1) FROM Parish.ReadingPlanItem AS i WHERE i.PlanId = p.Id) AS ItemCount
        FROM Parish.ReadingPlan AS p
        WHERE p.ParishId = @ParishId AND p.IsDeleted = 0 AND (@Like IS NULL OR p.Title LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN p.Title END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN p.Title END ASC,
                 CASE WHEN @SortBy = N'startDate' AND @SortDescending = 0 THEN p.StartDate END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy <> N'title' THEN p.StartDate END DESC,
                 p.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.ReadingPlan AS p
        WHERE p.ParishId = @ParishId AND p.IsDeleted = 0 AND (@Like IS NULL OR p.Title LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF ISNULL(@Id, 0) > 0 AND NOT EXISTS (SELECT 1 FROM Parish.ReadingPlan WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT CAST(0 AS int) AS Result;
            RETURN;
        END

        DECLARE @Items TABLE (Position smallint NOT NULL PRIMARY KEY, Reference nvarchar(100) NOT NULL, Title nvarchar(150) NOT NULL);
        INSERT INTO @Items (Position, Reference, Title)
        SELECT CAST(CAST(j.[key] AS int) + 1 AS smallint), JSON_VALUE(j.value, '$.Reference'), ISNULL(JSON_VALUE(j.value, '$.Title'), N'')
        FROM OPENJSON(ISNULL(@ItemsJson, N'[]')) AS j;

        BEGIN TRANSACTION;

        IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Parish.ReadingPlan (ParishId, Title, Description, StartDate, EndDate, IsActive, CreatedBy)
            VALUES (@ParishId, @Title, ISNULL(@Description, N''), @StartDate, @EndDate, ISNULL(@IsActive, 1), @UserId);
            SET @Id = SCOPE_IDENTITY();
        END
        ELSE
            UPDATE Parish.ReadingPlan
            SET Title = @Title, Description = ISNULL(@Description, N''), StartDate = @StartDate, EndDate = @EndDate, IsActive = ISNULL(@IsActive, 1), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        -- Passages beyond the new last position go with their progress; the others are updated or added by position, so the progress of a kept passage stays.
        DELETE g FROM Parish.ReadingPlanProgress AS g WHERE g.PlanId = @Id AND NOT EXISTS (SELECT 1 FROM @Items AS i WHERE i.Position = g.Position);
        DELETE t FROM Parish.ReadingPlanItem AS t WHERE t.PlanId = @Id AND NOT EXISTS (SELECT 1 FROM @Items AS i WHERE i.Position = t.Position);
        UPDATE t SET Reference = i.Reference, Title = i.Title FROM Parish.ReadingPlanItem AS t INNER JOIN @Items AS i ON i.Position = t.Position WHERE t.PlanId = @Id AND (t.Reference <> i.Reference OR t.Title <> i.Title);
        INSERT INTO Parish.ReadingPlanItem (PlanId, Position, Reference, Title)
        SELECT @Id, i.Position, i.Reference, i.Title FROM @Items AS i WHERE NOT EXISTS (SELECT 1 FROM Parish.ReadingPlanItem AS t WHERE t.PlanId = @Id AND t.Position = i.Position);

        COMMIT TRANSACTION;
        SELECT CAST(@Id AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.ReadingPlan SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT p.Id, p.Title, p.Description, p.StartDate, p.EndDate, p.IsActive FROM Parish.ReadingPlan AS p WHERE p.Id = @Id AND p.ParishId = @ParishId AND p.IsDeleted = 0;

        SELECT CAST(i.Position AS int) AS Position, i.Reference, i.Title FROM Parish.ReadingPlanItem AS i
        INNER JOIN Parish.ReadingPlan AS p ON p.Id = i.PlanId
        WHERE i.PlanId = @Id AND p.ParishId = @ParishId AND p.IsDeleted = 0
        ORDER BY i.Position;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_ParishReadingPlan_Manage: unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_ParishNovena_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int            = NULL,
    @Title          nvarchar(150)  = NULL,
    @StartDate      date           = NULL,
    @EndDate        date           = NULL,
    @Prayer         nvarchar(2000) = NULL,
    @Note           nvarchar(300)  = NULL,
    @FeastNote      nvarchar(200)  = NULL,
    @IsActive       bit            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 20,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

        SELECT n.Id, n.Title, n.StartDate, n.EndDate, n.Prayer, n.Note, n.FeastNote, n.IsActive, (SELECT COUNT(1) FROM Parish.NovenaMember AS m WHERE m.NovenaId = n.Id) AS MemberCount
        FROM Parish.Novena AS n
        WHERE n.ParishId = @ParishId AND n.IsDeleted = 0 AND (@Like IS NULL OR n.Title LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN n.Title END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN n.Title END ASC,
                 CASE WHEN @SortBy = N'startDate' AND @SortDescending = 0 THEN n.StartDate END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy <> N'title' THEN n.StartDate END DESC,
                 n.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.Novena AS n
        WHERE n.ParishId = @ParishId AND n.IsDeleted = 0 AND (@Like IS NULL OR n.Title LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Parish.Novena (ParishId, Title, StartDate, EndDate, Prayer, Note, FeastNote, IsActive, CreatedBy)
            VALUES (@ParishId, @Title, @StartDate, @EndDate, @Prayer, ISNULL(@Note, N''), ISNULL(@FeastNote, N''), ISNULL(@IsActive, 1), @UserId);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
            RETURN;
        END

        UPDATE Parish.Novena
        SET Title = @Title, StartDate = @StartDate, EndDate = @EndDate, Prayer = @Prayer, Note = ISNULL(@Note, N''), FeastNote = ISNULL(@FeastNote, N''), IsActive = ISNULL(@IsActive, 1),
            UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN @Id ELSE 0 END AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.Novena SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_ParishNovena_Manage: unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_LiturgicalDay_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int            = NULL,
    @DayDate        date           = NULL,
    @Title          nvarchar(200)  = NULL,
    @ShortName      nvarchar(100)  = NULL,
    @Season         nvarchar(100)  = NULL,
    @Colour         nvarchar(30)   = NULL,
    @Quote          nvarchar(500)  = NULL,
    @QuoteSource    nvarchar(100)  = NULL,
    @Details        nvarchar(500)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 20,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

        SELECT d.Id, d.DayDate, d.Title, d.ShortName, d.Season, d.Colour, d.Quote, d.QuoteSource, d.Details
        FROM Parish.LiturgicalDay AS d
        WHERE d.ParishId = @ParishId AND d.IsDeleted = 0 AND (@Like IS NULL OR d.Title LIKE @Like OR d.Season LIKE @Like OR d.ShortName LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN d.Title END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN d.Title END ASC,
                 CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN d.DayDate END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy <> N'title' THEN d.DayDate END DESC,
                 d.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.LiturgicalDay AS d
        WHERE d.ParishId = @ParishId AND d.IsDeleted = 0 AND (@Like IS NULL OR d.Title LIKE @Like OR d.Season LIKE @Like OR d.ShortName LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        BEGIN TRANSACTION;

        IF ISNULL(@Id, 0) > 0 AND NOT EXISTS (SELECT 1 FROM Parish.LiturgicalDay WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            COMMIT TRANSACTION;
            SELECT CAST(0 AS int) AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.LiturgicalDay WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND DayDate = @DayDate AND IsDeleted = 0 AND Id <> ISNULL(@Id, 0))
        BEGIN
            COMMIT TRANSACTION;
            SELECT CAST(-1 AS int) AS Result;
            RETURN;
        END

        IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Parish.LiturgicalDay (ParishId, DayDate, Title, ShortName, Season, Colour, Quote, QuoteSource, Details, CreatedBy)
            VALUES (@ParishId, @DayDate, @Title, ISNULL(@ShortName, N''), ISNULL(@Season, N''), ISNULL(@Colour, N''), ISNULL(@Quote, N''), ISNULL(@QuoteSource, N''), ISNULL(@Details, N''), @UserId);
            SET @Id = SCOPE_IDENTITY();
        END
        ELSE
            UPDATE Parish.LiturgicalDay
            SET DayDate = @DayDate, Title = @Title, ShortName = ISNULL(@ShortName, N''), Season = ISNULL(@Season, N''), Colour = ISNULL(@Colour, N''), Quote = ISNULL(@Quote, N''),
                QuoteSource = ISNULL(@QuoteSource, N''), Details = ISNULL(@Details, N''), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        COMMIT TRANSACTION;
        SELECT CAST(@Id AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.LiturgicalDay SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_LiturgicalDay_Manage: unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_CatholicResource_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int            = NULL,
    @Kind           int            = NULL,
    @Title          nvarchar(150)  = NULL,
    @Description    nvarchar(300)  = NULL,
    @Url            nvarchar(500)  = NULL,
    @SortOrder      int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 20,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

        SELECT r.Id, CAST(r.Kind AS int) AS Kind, r.Title, r.Description, r.Url, CAST(r.SortOrder AS int) AS SortOrder
        FROM Parish.CatholicResource AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0 AND (@Like IS NULL OR r.Title LIKE @Like OR r.Description LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN r.Title END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN r.Title END ASC,
                 CASE WHEN @SortBy = N'sortOrder' AND @SortDescending = 1 THEN r.SortOrder END DESC,
                 CASE WHEN @SortBy = N'sortOrder' AND @SortDescending = 0 THEN r.SortOrder END ASC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN r.Kind END DESC,
                 r.Kind, r.SortOrder, r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.CatholicResource AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0 AND (@Like IS NULL OR r.Title LIKE @Like OR r.Description LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Parish.CatholicResource (ParishId, Kind, Title, Description, Url, SortOrder, CreatedBy)
            VALUES (@ParishId, @Kind, @Title, ISNULL(@Description, N''), ISNULL(@Url, N''), ISNULL(@SortOrder, 0), @UserId);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
            RETURN;
        END

        UPDATE Parish.CatholicResource
        SET Kind = @Kind, Title = @Title, Description = ISNULL(@Description, N''), Url = ISNULL(@Url, N''), SortOrder = ISNULL(@SortOrder, 0), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN @Id ELSE 0 END AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.CatholicResource SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_CatholicResource_Manage: unknown ActionId.', 1;
END
GO


-- =====================================================================================================================
-- Part 868_Parish_PrayerGaps.sql
-- =====================================================================================================================
-- Parish Prayer & Faith Life, slice 6 (owner request 2026-12-10: "what all are missing, please do it"): what the comparison with https://demo.optionc.com/parish/prayer.html found missing.
--   1. Rosary gatherings ("Pray with the parish": Rosary before morning Mass, Family Rosary night ...): table Parish.RosaryGathering, kept by staff on the Prayer Content page (feature 132), read by members.
--   2. The push on going live: table Parish.LivestreamReminder (a member's opt-in, one row per parish and user), column Parish.LivestreamEvent.NotifiedAt, and the staff action Go Live, which writes one
--      bell row (Parish.Notification) for every opted-in member of the parish, once per event.
--   3. Who joined: the staff list of the members of a novena and of the adorers of an adoration hour (the member's private intention is never returned).
-- All objects are in the Parish schema. @ParishId and @UserId are the token's (UserContextData), never the client's. A business miss answers Result 0 or -1 and is never raised.
--   Parish.usp_RosaryGathering_Manage    @ActionId 1 = list (staff, paged: @PageNumber, @PageSize, @Search on Title and WhenText, @SortBy sortOrder | title, default SortOrder then Id; set 1 the page,
--                                        set 2 TotalCount)   2 = save (Result = the id, 0 not found)   3 = delete (soft; Result 1 or 0)
--   Parish.usp_RosaryGathering_Get       (no ActionId, one purpose; @ParishId) the gatherings of the parish for the member page, ordered by SortOrder then Id (a handful of rows, not paged)
--   Parish.usp_LivestreamReminder_Manage 1 = get (Result 1 when the caller is opted in, else 0)   2 = set (@IsOn 1 opts in, 0 opts out; Result = @IsOn)
--   Parish.usp_LivestreamEvent_GoLive    (@ParishId, @UserId, @Id) Result = the number of members notified (0 when nobody opted in), -1 when the event was already announced, -2 when it is not found
--   Parish.usp_NovenaMember_List         (paged: @Id = the novena, @PageNumber, @PageSize, @Search on name, @SortBy name | joinedAt, default JoinedAt) the members of a novena of the parish; set 1 the page, set 2 TotalCount
--   Parish.usp_AdorationAdorer_List      (paged: @Id = the adoration hour, same paging) the adorers of an hour of the parish; set 1 the page, set 2 TotalCount
-- Indexes (created with the tables): IX_RosaryGathering_Parish (ParishId, SortOrder) filtered on IsDeleted = 0; PK_LivestreamReminder (ParishId, UserId) serves the Go Live fan-out; the member lists read
-- PK_NovenaMember and PK_AdorationSignup by their leading column. Plan check: pending (no development database was reachable; Source/Tests/Database/Parish/prayer-content).
-- Depends on: 862_Parish_Rosary_Novena.sql, 865_Parish_Livestream_Adoration.sql, the Parish.Notification table (script 081), 867. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'Parish.Novena', N'U') IS NULL OR OBJECT_ID(N'Parish.LivestreamEvent', N'U') IS NULL OR OBJECT_ID(N'Parish.AdorationSignup', N'U') IS NULL OR OBJECT_ID(N'Parish.Notification', N'U') IS NULL
    THROW 50006, N'Scripts 862 and 865 and the Parish.Notification table are missing: run them first.', 1;
GO

IF OBJECT_ID(N'Parish.RosaryGathering', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.RosaryGathering
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        ParishId  int           NOT NULL,
        Title     nvarchar(150) NOT NULL,
        WhenText  nvarchar(150) NOT NULL CONSTRAINT DF_RosaryGathering_WhenText DEFAULT (N''),
        Tag       nvarchar(30)  NOT NULL CONSTRAINT DF_RosaryGathering_Tag DEFAULT (N''),
        SortOrder smallint      NOT NULL CONSTRAINT DF_RosaryGathering_SortOrder DEFAULT (0),
        IsDeleted bit           NOT NULL CONSTRAINT DF_RosaryGathering_IsDeleted DEFAULT (0),
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_RosaryGathering_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_RosaryGathering PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_RosaryGathering_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE INDEX IX_RosaryGathering_Parish ON Parish.RosaryGathering (ParishId, SortOrder) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.LivestreamReminder', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.LivestreamReminder
    (
        ParishId  int          NOT NULL,
        UserId    int          NOT NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_LivestreamReminder_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_LivestreamReminder PRIMARY KEY CLUSTERED (ParishId, UserId),
        CONSTRAINT FK_LivestreamReminder_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_LivestreamReminder_User FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id)
    );
END
GO

IF COL_LENGTH(N'Parish.LivestreamEvent', N'NotifiedAt') IS NULL
    ALTER TABLE Parish.LivestreamEvent ADD NotifiedAt datetime2(3) NULL;
GO

CREATE OR ALTER PROCEDURE Parish.usp_RosaryGathering_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int            = NULL,
    @Title          nvarchar(150)  = NULL,
    @WhenText       nvarchar(150)  = NULL,
    @Tag            nvarchar(30)   = NULL,
    @SortOrder      int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 20,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

        SELECT g.Id, g.Title, g.WhenText, g.Tag, CAST(g.SortOrder AS int) AS SortOrder
        FROM Parish.RosaryGathering AS g
        WHERE g.ParishId = @ParishId AND g.IsDeleted = 0 AND (@Like IS NULL OR g.Title LIKE @Like OR g.WhenText LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN g.Title END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN g.Title END ASC,
                 CASE WHEN @SortBy = N'sortOrder' AND @SortDescending = 1 THEN g.SortOrder END DESC,
                 g.SortOrder, g.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.RosaryGathering AS g
        WHERE g.ParishId = @ParishId AND g.IsDeleted = 0 AND (@Like IS NULL OR g.Title LIKE @Like OR g.WhenText LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Parish.RosaryGathering (ParishId, Title, WhenText, Tag, SortOrder, CreatedBy)
            VALUES (@ParishId, @Title, ISNULL(@WhenText, N''), ISNULL(@Tag, N''), ISNULL(@SortOrder, 0), @UserId);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
            RETURN;
        END

        UPDATE Parish.RosaryGathering
        SET Title = @Title, WhenText = ISNULL(@WhenText, N''), Tag = ISNULL(@Tag, N''), SortOrder = ISNULL(@SortOrder, 0), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN @Id ELSE 0 END AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.RosaryGathering SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_RosaryGathering_Manage: unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_RosaryGathering_Get
    @ParishId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT g.Id, g.Title, g.WhenText, g.Tag
    FROM Parish.RosaryGathering AS g
    WHERE g.ParishId = @ParishId AND g.IsDeleted = 0
    ORDER BY g.SortOrder, g.Id;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_LivestreamReminder_Manage
    @ActionId int,
    @ParishId int,
    @UserId   int,
    @IsOn     bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.LivestreamReminder WHERE ParishId = @ParishId AND UserId = @UserId) THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF ISNULL(@IsOn, 0) = 1
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM Parish.LivestreamReminder WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND UserId = @UserId)
                INSERT INTO Parish.LivestreamReminder (ParishId, UserId) VALUES (@ParishId, @UserId);
        END
        ELSE
            DELETE FROM Parish.LivestreamReminder WHERE ParishId = @ParishId AND UserId = @UserId;
        SELECT CAST(ISNULL(@IsOn, 0) AS int) AS Result;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_LivestreamReminder_Manage: unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_LivestreamEvent_GoLive
    @ParishId int,
    @UserId   int,
    @Id       int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Title nvarchar(200), @Presider nvarchar(100), @Notified datetime2(3), @Count int = 0;

    BEGIN TRANSACTION;

    SELECT @Title = Title, @Presider = Presider, @Notified = NotifiedAt
    FROM Parish.LivestreamEvent WITH (UPDLOCK, HOLDLOCK)
    WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

    IF @Title IS NULL
    BEGIN
        COMMIT TRANSACTION;
        SELECT CAST(-2 AS int) AS Result;
        RETURN;
    END

    IF @Notified IS NOT NULL
    BEGIN
        COMMIT TRANSACTION;
        SELECT CAST(-1 AS int) AS Result;
        RETURN;
    END

    INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
    SELECT @ParishId, r.UserId, @UserId, LEFT(N'We are live: ' + @Title, 200), CASE WHEN @Presider = N'' THEN NULL ELSE LEFT(N'With ' + @Presider, 2000) END, N'/prayer'
    FROM Parish.LivestreamReminder AS r
    WHERE r.ParishId = @ParishId;
    SET @Count = @@ROWCOUNT;

    UPDATE Parish.LivestreamEvent SET NotifiedAt = SYSUTCDATETIME(), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

    COMMIT TRANSACTION;
    SELECT @Count AS Result;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_NovenaMember_List
    @ParishId       int,
    @Id             int,
    @PageNumber     int           = 1,
    @PageSize       int           = 20,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

    SELECT LTRIM(CONCAT(u.FirstName, N' ', u.LastName)) AS Name, m.JoinedAt, CONVERT(nvarchar(5), m.ReminderTime, 108) AS ReminderTime
    FROM Parish.NovenaMember AS m
    INNER JOIN Parish.Novena AS n ON n.Id = m.NovenaId AND n.ParishId = @ParishId AND n.IsDeleted = 0
    INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
    WHERE m.NovenaId = @Id AND (@Like IS NULL OR u.FirstName LIKE @Like OR u.LastName LIKE @Like)
    ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN u.FirstName END DESC,
             CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN u.FirstName END ASC,
             CASE WHEN @SortBy = N'joinedAt' AND @SortDescending = 0 THEN m.JoinedAt END ASC,
             m.JoinedAt DESC, m.UserId
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);

    SELECT COUNT(1) AS TotalCount
    FROM Parish.NovenaMember AS m
    INNER JOIN Parish.Novena AS n ON n.Id = m.NovenaId AND n.ParishId = @ParishId AND n.IsDeleted = 0
    INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
    WHERE m.NovenaId = @Id AND (@Like IS NULL OR u.FirstName LIKE @Like OR u.LastName LIKE @Like)
    OPTION (RECOMPILE);
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_AdorationAdorer_List
    @ParishId       int,
    @Id             int,
    @PageNumber     int           = 1,
    @PageSize       int           = 20,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

    SELECT LTRIM(CONCAT(u.FirstName, N' ', u.LastName)) AS Name, s.CreatedAt AS JoinedAt, CAST(NULL AS nvarchar(5)) AS ReminderTime
    FROM Parish.AdorationSignup AS s
    INNER JOIN Parish.AdorationHour AS h ON h.Id = s.AdorationHourId AND h.ParishId = @ParishId AND h.IsDeleted = 0
    INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
    WHERE s.AdorationHourId = @Id AND (@Like IS NULL OR u.FirstName LIKE @Like OR u.LastName LIKE @Like)
    ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN u.FirstName END DESC,
             CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN u.FirstName END ASC,
             CASE WHEN @SortBy = N'joinedAt' AND @SortDescending = 0 THEN s.CreatedAt END ASC,
             s.CreatedAt DESC, s.UserId
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);

    SELECT COUNT(1) AS TotalCount
    FROM Parish.AdorationSignup AS s
    INNER JOIN Parish.AdorationHour AS h ON h.Id = s.AdorationHourId AND h.ParishId = @ParishId AND h.IsDeleted = 0
    INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
    WHERE s.AdorationHourId = @Id AND (@Like IS NULL OR u.FirstName LIKE @Like OR u.LastName LIKE @Like)
    OPTION (RECOMPILE);
END
GO


-- =====================================================================================================================
-- Part 869_Parish_SaintOfTheDay.sql
-- =====================================================================================================================
-- 869_Parish_SaintOfTheDay.sql
-- The saint of the day on the Prayer "Today" tab. Church-wide (the General Roman Calendar of the day, by month and day: the same every year).
-- Tables:
--   Parish.SaintOfDay   MonthNo (1-12), DayNo (1-31), SortOrder (1 = the main saint of that day), Name, Title (e.g. Bishop and Doctor of the Church), Rank (Solemnity, Feast, Memorial, Optional Memorial),
--                       Summary (a short life, plain text), Patronage (may be empty). Unique per (MonthNo, DayNo, SortOrder). A starter set: the fixed-date memorials and feasts of the General Roman Calendar
--                       (about 110 days); a day with no row shows no saint card.
-- Procedures:
--   Parish.usp_PrayerToday_Get   (changed here, CREATE OR ALTER of script 864) now returns a sixth result set, the saint of the day (TOP 1 by SortOrder, none when the day has no row).
-- Indexes (created with the table): UX_SaintOfDay_Day (MonthNo, DayNo, SortOrder).
-- Plan check: pending (one seek on UX_SaintOfDay_Day per call).
-- Depends on: 864_Parish_Today_Resources.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'Parish.SaintOfDay', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.SaintOfDay
    (
        Id         int            IDENTITY (1, 1) NOT NULL,
        MonthNo    tinyint        NOT NULL,
        DayNo      tinyint        NOT NULL,
        SortOrder  tinyint        NOT NULL CONSTRAINT DF_SaintOfDay_SortOrder DEFAULT (1),
        Name       nvarchar(150)  NOT NULL,
        Title      nvarchar(150)  NOT NULL CONSTRAINT DF_SaintOfDay_Title DEFAULT (N''),
        [Rank]     nvarchar(50)   NOT NULL CONSTRAINT DF_SaintOfDay_Rank DEFAULT (N''),
        Summary    nvarchar(500)  NOT NULL CONSTRAINT DF_SaintOfDay_Summary DEFAULT (N''),
        Patronage  nvarchar(200)  NOT NULL CONSTRAINT DF_SaintOfDay_Patronage DEFAULT (N''),
        IsDeleted  bit            NOT NULL CONSTRAINT DF_SaintOfDay_IsDeleted DEFAULT (0),
        CreatedAt  datetime2(3)   NOT NULL CONSTRAINT DF_SaintOfDay_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_SaintOfDay PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_SaintOfDay_Day CHECK (MonthNo BETWEEN 1 AND 12 AND DayNo BETWEEN 1 AND 31)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_SaintOfDay_Day' AND object_id = OBJECT_ID(N'Parish.SaintOfDay'))
    CREATE UNIQUE INDEX UX_SaintOfDay_Day ON Parish.SaintOfDay (MonthNo, DayNo, SortOrder) INCLUDE (Name, Title, [Rank], Summary, Patronage) WHERE IsDeleted = 0;
GO

-- Seed: the fixed-date memorials and feasts of the General Roman Calendar (starter set; summaries are short and plain).
INSERT INTO Parish.SaintOfDay (MonthNo, DayNo, SortOrder, Name, Title, [Rank], Summary, Patronage)
SELECT v.MonthNo, v.DayNo, 1, v.Name, v.Title, v.[Rank], v.Summary, v.Patronage
FROM (VALUES
 (1, 2,  N'Saints Basil the Great and Gregory Nazianzen', N'Bishops and Doctors of the Church', N'Memorial', N'Close friends from Cappadocia and Athens who defended the divinity of Christ and shaped the Church''s theology and monastic life.', N''),
 (1, 17, N'Saint Anthony of Egypt', N'Abbot', N'Memorial', N'Gave away his inheritance to follow the Gospel and went into the Egyptian desert; the father of Christian monasticism.', N'Monks, basket makers'),
 (1, 20, N'Saint Sebastian', N'Martyr', N'Optional Memorial', N'A Roman soldier who encouraged persecuted Christians and was put to death under Diocletian.', N'Soldiers, athletes'),
 (1, 21, N'Saint Agnes', N'Virgin and Martyr', N'Memorial', N'A young Roman girl who gave her life rather than renounce Christ, around the year 304.', N'Girls, chastity'),
 (1, 24, N'Saint Francis de Sales', N'Bishop and Doctor of the Church', N'Memorial', N'Bishop of Geneva who taught that holiness is for everyone, in every state of life, in gentleness and charity.', N'Writers, journalists'),
 (1, 28, N'Saint Thomas Aquinas', N'Priest and Doctor of the Church', N'Memorial', N'Dominican friar whose Summa Theologiae joined faith and reason.', N'Students, universities'),
 (1, 31, N'Saint John Bosco', N'Priest', N'Memorial', N'Turin priest who gave poor and abandoned boys a home, schooling and a trade, and founded the Salesians.', N'Youth, apprentices'),
 (2, 3,  N'Saint Blaise', N'Bishop and Martyr', N'Optional Memorial', N'Bishop of Sebaste in Armenia who died a martyr around 316; remembered for the blessing of throats.', N'Throat ailments'),
 (2, 5,  N'Saint Agatha', N'Virgin and Martyr', N'Memorial', N'A young woman of Catania in Sicily who stayed faithful to Christ through torture during the persecution of Decius.', N'Nurses'),
 (2, 6,  N'Saint Paul Miki and Companions', N'Martyrs', N'Memorial', N'Twenty-six Christians, Japanese and foreign, crucified at Nagasaki in 1597 for the faith.', N'Japan'),
 (2, 10, N'Saint Scholastica', N'Virgin', N'Memorial', N'Sister of Saint Benedict who lived a consecrated life of prayer near Monte Cassino.', N'Nuns'),
 (2, 11, N'Our Lady of Lourdes', N'', N'Optional Memorial', N'Recalls the appearances of the Blessed Virgin Mary to Saint Bernadette Soubirous at Lourdes in 1858; the World Day of the Sick.', N'The sick'),
 (2, 14, N'Saints Cyril and Methodius', N'Monk and Bishop', N'Memorial', N'Brothers from Thessalonica who brought the Gospel to the Slavic peoples and gave them a written language.', N'Europe'),
 (2, 22, N'The Chair of Saint Peter', N'Apostle', N'Feast', N'A feast of the unity of the Church, built on Peter whom Christ made the rock and shepherd of his flock.', N''),
 (3, 4,  N'Saint Casimir', N'Prince', N'Optional Memorial', N'Polish prince known for his prayer, penance and care for the poor; he died young in 1484.', N'Poland, Lithuania'),
 (3, 7,  N'Saints Perpetua and Felicity', N'Martyrs', N'Memorial', N'Two young mothers of Carthage who died for the faith in the arena in 203.', N'Mothers'),
 (3, 17, N'Saint Patrick', N'Bishop', N'Optional Memorial', N'Kidnapped as a boy and enslaved in Ireland, he returned as a bishop and brought the Irish to the faith.', N'Ireland'),
 (3, 19, N'Saint Joseph', N'Spouse of the Blessed Virgin Mary', N'Solemnity', N'The just man, a carpenter of Nazareth, who guarded Mary and raised Jesus as his own son.', N'The Universal Church, fathers, workers'),
 (3, 25, N'The Annunciation of the Lord', N'', N'Solemnity', N'The angel Gabriel announces to Mary that she will conceive the Son of God, and she says yes.', N''),
 (4, 2,  N'Saint Francis of Paola', N'Hermit', N'Optional Memorial', N'Italian hermit who founded the Minims and was known for humility, penance and miracles.', N'Seafarers'),
 (4, 4,  N'Saint Isidore of Seville', N'Bishop and Doctor of the Church', N'Optional Memorial', N'Spanish bishop and scholar who gathered the learning of his age into his Etymologies.', N'Internet users, students'),
 (4, 7,  N'Saint John Baptist de La Salle', N'Priest', N'Memorial', N'French priest who founded the Brothers of the Christian Schools to teach poor children.', N'Teachers'),
 (4, 11, N'Saint Stanislaus', N'Bishop and Martyr', N'Memorial', N'Bishop of Krakow who defended justice and was killed in 1079.', N'Poland'),
 (4, 21, N'Saint Anselm', N'Bishop and Doctor of the Church', N'Optional Memorial', N'Archbishop of Canterbury and monk, a teacher of faith seeking understanding.', N''),
 (4, 23, N'Saint George', N'Martyr', N'Optional Memorial', N'A soldier martyred around 303 whose courage became a model for Christian knights.', N'England, soldiers, scouts'),
 (4, 25, N'Saint Mark', N'Evangelist', N'Feast', N'Companion of Peter and Paul and the author of the shortest Gospel.', N'Notaries, lawyers'),
 (4, 28, N'Saint Peter Chanel', N'Priest and Martyr', N'Optional Memorial', N'French missionary priest killed on the island of Futuna in the Pacific in 1841.', N'Oceania'),
 (4, 29, N'Saint Catherine of Siena', N'Virgin and Doctor of the Church', N'Feast', N'A Dominican laywoman who counselled popes, cared for the sick and wrote of God''s mercy; Patroness of Europe.', N'Europe, nurses'),
 (4, 30, N'Saint Pius V', N'Pope', N'Optional Memorial', N'Dominican pope who carried out the reforms of the Council of Trent.', N''),
 (5, 1,  N'Saint Joseph the Worker', N'', N'Optional Memorial', N'Holds up Saint Joseph, the carpenter, as the model of honest work offered to God.', N'Workers'),
 (5, 2,  N'Saint Athanasius', N'Bishop and Doctor of the Church', N'Memorial', N'Bishop of Alexandria who defended the divinity of Christ against Arianism and was exiled five times.', N''),
 (5, 3,  N'Saints Philip and James', N'Apostles', N'Feast', N'Two of the twelve apostles who followed Jesus and bore witness to his resurrection.', N''),
 (5, 12, N'Saints Nereus and Achilleus', N'Martyrs', N'Optional Memorial', N'Roman soldiers who left the army and gave their lives for Christ.', N''),
 (5, 14, N'Saint Matthias', N'Apostle', N'Feast', N'Chosen by lot to take the place of Judas among the twelve apostles.', N''),
 (5, 26, N'Saint Philip Neri', N'Priest', N'Memorial', N'The "Apostle of Rome", a joyful priest who founded the Oratory and drew young people to God.', N'Rome'),
 (5, 31, N'The Visitation of the Blessed Virgin Mary', N'', N'Feast', N'Mary visits her cousin Elizabeth, who greets her as the mother of her Lord; the Magnificat is sung.', N''),
 (6, 1,  N'Saint Justin', N'Martyr', N'Memorial', N'A philosopher who became a Christian, defended the faith and was beheaded in Rome around 165.', N'Philosophers'),
 (6, 3,  N'Saints Charles Lwanga and Companions', N'Martyrs', N'Memorial', N'Young pages and servants of the court of Uganda burned to death in 1886 for refusing to renounce Christ.', N'Youth, Africa'),
 (6, 5,  N'Saint Boniface', N'Bishop and Martyr', N'Memorial', N'English Benedictine who carried the Gospel to Germany and died a martyr in 754.', N'Germany'),
 (6, 11, N'Saint Barnabas', N'Apostle', N'Memorial', N'The "son of encouragement" who introduced Paul to the apostles and travelled with him.', N''),
 (6, 13, N'Saint Anthony of Padua', N'Priest and Doctor of the Church', N'Memorial', N'Franciscan preacher of Lisbon and Padua, beloved for his teaching and care for the poor.', N'The poor, lost things'),
 (6, 21, N'Saint Aloysius Gonzaga', N'Religious', N'Memorial', N'Italian Jesuit who died at 23 caring for plague victims.', N'Youth'),
 (6, 24, N'The Nativity of Saint John the Baptist', N'', N'Solemnity', N'The birth of the forerunner who prepared the way for Christ.', N''),
 (6, 28, N'Saint Irenaeus', N'Bishop and Martyr', N'Memorial', N'Bishop of Lyon in the second century who defended the apostolic faith against heresy.', N''),
 (6, 29, N'Saints Peter and Paul', N'Apostles', N'Solemnity', N'The rock on which Christ built his Church, and the apostle of the nations; both gave their lives in Rome.', N'Rome'),
 (7, 3,  N'Saint Thomas', N'Apostle', N'Feast', N'The apostle who doubted and then professed, "My Lord and my God".', N'India, architects'),
 (7, 11, N'Saint Benedict', N'Abbot', N'Memorial', N'Father of Western monasticism whose Rule says "pray and work"; Patron of Europe.', N'Europe, monks'),
 (7, 14, N'Saint Kateri Tekakwitha', N'Virgin', N'Memorial', N'A Mohawk-Algonquin woman who embraced the faith despite hardship, known as the Lily of the Mohawks.', N'Ecology, Native Americans'),
 (7, 22, N'Saint Mary Magdalene', N'Disciple of the Lord', N'Feast', N'The first witness of the Resurrection, sent by Jesus to tell the apostles.', N'Penitents'),
 (7, 25, N'Saint James', N'Apostle', N'Feast', N'Brother of John and one of the first called by the Lord; the first apostle to be martyred.', N'Spain, pilgrims'),
 (7, 26, N'Saints Joachim and Anne', N'Parents of the Blessed Virgin Mary', N'Memorial', N'The grandparents of Jesus, remembered by the Church as models of faithful parents and grandparents.', N'Grandparents'),
 (7, 29, N'Saint Martha', N'Disciple of the Lord', N'Memorial', N'The sister of Mary and Lazarus of Bethany who welcomed Jesus and professed her faith in him.', N'Hosts, cooks'),
 (7, 31, N'Saint Ignatius of Loyola', N'Priest', N'Memorial', N'A soldier who gave his life to God, wrote the Spiritual Exercises and founded the Jesuits.', N'Retreats, soldiers'),
 (8, 1,  N'Saint Alphonsus Liguori', N'Bishop and Doctor of the Church', N'Memorial', N'Lawyer turned priest and bishop who founded the Redemptorists and wrote on moral theology and prayer.', N'Confessors'),
 (8, 4,  N'Saint John Vianney', N'Priest', N'Memorial', N'The Cure of Ars, who spent long hours in the confessional and drew thousands to God.', N'Parish priests'),
 (8, 6,  N'The Transfiguration of the Lord', N'', N'Feast', N'On the mountain Jesus is revealed in glory to Peter, James and John.', N''),
 (8, 8,  N'Saint Dominic', N'Priest', N'Memorial', N'Spanish priest who founded the Order of Preachers to teach the truth with prayer and study.', N'Astronomers'),
 (8, 10, N'Saint Lawrence', N'Deacon and Martyr', N'Feast', N'Roman deacon who showed the poor as the treasure of the Church and was martyred in 258.', N'Deacons, cooks'),
 (8, 11, N'Saint Clare', N'Virgin', N'Memorial', N'Friend of Saint Francis who founded the Poor Clares and lived in poverty and prayer at San Damiano.', N'Television'),
 (8, 14, N'Saint Maximilian Kolbe', N'Priest and Martyr', N'Memorial', N'Polish Franciscan who offered his life in place of a stranger at Auschwitz in 1941.', N'Prisoners, families'),
 (8, 15, N'The Assumption of the Blessed Virgin Mary', N'', N'Solemnity', N'Mary, at the end of her earthly life, was taken up body and soul into heavenly glory.', N''),
 (8, 20, N'Saint Bernard', N'Abbot and Doctor of the Church', N'Memorial', N'Abbot of Clairvaux and tireless preacher with a deep love for Our Lady.', N'Beekeepers'),
 (8, 21, N'Saint Pius X', N'Pope', N'Memorial', N'A pope from a poor family who encouraged frequent Communion and the catechism.', N''),
 (8, 22, N'The Queenship of the Blessed Virgin Mary', N'', N'Memorial', N'Honours Mary as Queen who shares in the glory of her Son.', N''),
 (8, 24, N'Saint Bartholomew', N'Apostle', N'Feast', N'One of the twelve apostles, identified with Nathanael, "an Israelite in whom there is no guile".', N''),
 (8, 27, N'Saint Monica', N'', N'Memorial', N'A mother who prayed for years for her son Augustine until he came to the faith.', N'Mothers'),
 (8, 28, N'Saint Augustine', N'Bishop and Doctor of the Church', N'Memorial', N'Bishop of Hippo whose "Confessions" tell the story of a restless heart finding rest in God.', N'Theologians, printers'),
 (8, 29, N'The Passion of Saint John the Baptist', N'Martyr', N'Memorial', N'The Baptist, who spoke the truth to King Herod, gave his life for it.', N''),
 (9, 3,  N'Saint Gregory the Great', N'Pope and Doctor of the Church', N'Memorial', N'Pope who cared for Rome in a time of hardship, wrote on pastoral care and sent missionaries to England.', N'Musicians, teachers'),
 (9, 8,  N'The Nativity of the Blessed Virgin Mary', N'', N'Feast', N'The birthday of Mary, whose birth announced the dawn of salvation.', N''),
 (9, 13, N'Saint John Chrysostom', N'Bishop and Doctor of the Church', N'Memorial', N'Patriarch of Constantinople, called "Golden Mouth" for his preaching.', N'Preachers'),
 (9, 14, N'The Exaltation of the Holy Cross', N'', N'Feast', N'The Church honours the cross on which Christ redeemed the world.', N''),
 (9, 15, N'Our Lady of Sorrows', N'', N'Memorial', N'Recalls Mary standing by the cross of her Son.', N''),
 (9, 20, N'Saints Andrew Kim Taegon, Paul Chong Hasang and Companions', N'Martyrs', N'Memorial', N'Korean priests and lay Christians who gave their lives for the faith in the nineteenth century.', N'Korea'),
 (9, 21, N'Saint Matthew', N'Apostle and Evangelist', N'Feast', N'A tax collector whom Jesus called to follow him, and the author of the first Gospel.', N'Accountants'),
 (9, 23, N'Saint Pius of Pietrelcina', N'Priest', N'Memorial', N'Padre Pio, a Capuchin friar of San Giovanni Rotondo, known for prayer, confession and the stigmata.', N''),
 (9, 27, N'Saint Vincent de Paul', N'Priest', N'Memorial', N'French priest who served the poor and founded the Congregation of the Mission and the Daughters of Charity.', N'Charities'),
 (9, 29, N'Saints Michael, Gabriel and Raphael', N'Archangels', N'Feast', N'Michael defends, Gabriel announces and Raphael heals: the three archangels named in Scripture.', N'Police, travellers'),
 (9, 30, N'Saint Jerome', N'Priest and Doctor of the Church', N'Memorial', N'Translated the Bible into Latin and said that ignorance of Scripture is ignorance of Christ.', N'Scholars, translators'),
 (10, 1, N'Saint Therese of the Child Jesus', N'Virgin and Doctor of the Church', N'Memorial', N'A young Carmelite of Lisieux whose "little way" of trust and love has taught many.', N'Missions, florists'),
 (10, 2, N'The Holy Guardian Angels', N'', N'Memorial', N'God gives each of us an angel to guide and protect us on the way.', N'Guardian angels'),
 (10, 4, N'Saint Francis of Assisi', N'Religious', N'Memorial', N'Gave up wealth to follow Christ in poverty and joy and founded the Franciscans.', N'Animals, ecology, Italy'),
 (10, 7, N'Our Lady of the Rosary', N'', N'Memorial', N'The Church honours Mary and the Rosary, in which we meditate on the life of Christ.', N''),
 (10, 15, N'Saint Teresa of Jesus', N'Virgin and Doctor of the Church', N'Memorial', N'Spanish Carmelite reformer and mystic, author of "The Interior Castle".', N'Spain'),
 (10, 16, N'Saint Margaret Mary Alacoque', N'Virgin', N'Optional Memorial', N'A French Visitation nun who spread devotion to the Sacred Heart of Jesus.', N''),
 (10, 17, N'Saint Ignatius of Antioch', N'Bishop and Martyr', N'Memorial', N'Bishop of Antioch who wrote seven letters on his way to martyrdom in Rome around 107.', N''),
 (10, 18, N'Saint Luke', N'Evangelist', N'Feast', N'The physician and companion of Paul who wrote the Gospel and the Acts of the Apostles.', N'Physicians, artists'),
 (10, 28, N'Saints Simon and Jude', N'Apostles', N'Feast', N'Two of the twelve apostles; Jude is the patron of hopeless causes.', N'Hopeless causes'),
 (11, 1, N'All Saints', N'', N'Solemnity', N'The Church honours all the saints, known and unknown, who now share God''s glory.', N''),
 (11, 2, N'The Commemoration of All the Faithful Departed', N'All Souls', N'Solemnity', N'We pray for the dead, that they may rest in peace and see the light of God.', N'The holy souls'),
 (11, 4, N'Saint Charles Borromeo', N'Bishop', N'Memorial', N'Archbishop of Milan who reformed his diocese and served plague victims.', N'Seminarians'),
 (11, 9, N'The Dedication of the Lateran Basilica', N'', N'Feast', N'The cathedral of the Pope in Rome, the mother church of all churches.', N''),
 (11, 10, N'Saint Leo the Great', N'Pope and Doctor of the Church', N'Memorial', N'Pope who defended the faith about Christ and met Attila to spare Rome.', N''),
 (11, 11, N'Saint Martin of Tours', N'Bishop', N'Memorial', N'A Roman soldier who shared his cloak with a beggar and later became bishop of Tours.', N'Soldiers, France'),
 (11, 12, N'Saint Josaphat', N'Bishop and Martyr', N'Memorial', N'A Ukrainian Catholic archbishop who worked for Church unity and was killed in 1623.', N'Ukraine'),
 (11, 15, N'Saint Albert the Great', N'Bishop and Doctor of the Church', N'Optional Memorial', N'Dominican scholar and teacher of Saint Thomas Aquinas, who studied both faith and nature.', N'Scientists'),
 (11, 16, N'Saint Margaret of Scotland', N'', N'Optional Memorial', N'Queen of Scotland who cared for the poor and renewed the life of the Church.', N'Scotland'),
 (11, 17, N'Saint Elizabeth of Hungary', N'Religious', N'Memorial', N'A princess who gave her life to caring for the poor and the sick.', N'Charities'),
 (11, 21, N'The Presentation of the Blessed Virgin Mary', N'', N'Memorial', N'Recalls Mary''s offering of herself to God from her earliest years.', N''),
 (11, 22, N'Saint Cecilia', N'Virgin and Martyr', N'Memorial', N'A young Roman woman who died for Christ; celebrated as the patron of church music.', N'Musicians'),
 (11, 24, N'Saint Andrew Dung-Lac and Companions', N'Martyrs', N'Memorial', N'One hundred and seventeen martyrs of Vietnam, priests and lay people, who died between 1625 and 1886.', N'Vietnam'),
 (11, 25, N'Saint Catherine of Alexandria', N'Virgin and Martyr', N'Optional Memorial', N'A learned young woman of Alexandria who died for the faith.', N'Students, philosophers'),
 (11, 30, N'Saint Andrew', N'Apostle', N'Feast', N'The first apostle called by Jesus, and the brother of Simon Peter.', N'Fishermen, Scotland'),
 (12, 3, N'Saint Francis Xavier', N'Priest', N'Memorial', N'A Jesuit missionary who carried the Gospel to India, Japan and the East.', N'Missions'),
 (12, 4, N'Saint John Damascene', N'Priest and Doctor of the Church', N'Optional Memorial', N'Syrian monk who defended holy images and wrote on the faith of the Church.', N''),
 (12, 6, N'Saint Nicholas', N'Bishop', N'Optional Memorial', N'Fourth-century bishop of Myra, known for his secret gifts to the poor.', N'Children, sailors'),
 (12, 7, N'Saint Ambrose', N'Bishop and Doctor of the Church', N'Memorial', N'Bishop of Milan whose preaching led Augustine to the faith.', N'Beekeepers, Milan'),
 (12, 8, N'The Immaculate Conception of the Blessed Virgin Mary', N'', N'Solemnity', N'From the first moment of her life Mary was preserved from sin, in view of the merits of Christ.', N'The United States'),
 (12, 9, N'Saint Juan Diego', N'', N'Optional Memorial', N'The Mexican man to whom Our Lady of Guadalupe appeared in 1531 on the hill of Tepeyac.', N'Indigenous peoples'),
 (12, 10, N'Our Lady of Loreto', N'', N'Optional Memorial', N'Honours the house of the Holy Family at Nazareth, kept in the shrine of Loreto in Italy.', N'Aviators, travellers'),
 (12, 11, N'Saint Damasus I', N'Pope', N'Optional Memorial', N'Fourth-century pope who cared for the catacombs and asked Saint Jerome to translate the Bible.', N'Archaeologists'),
 (12, 12, N'Our Lady of Guadalupe', N'', N'Feast', N'The Virgin Mary appeared to Saint Juan Diego in 1531 and left her image on his tilma; Patroness of the Americas.', N'The Americas, the unborn'),
 (12, 13, N'Saint Lucy', N'Virgin and Martyr', N'Memorial', N'A young woman of Syracuse who gave her life for Christ around 304; her name means "light".', N'The blind, eye ailments'),
 (12, 14, N'Saint John of the Cross', N'Priest and Doctor of the Church', N'Memorial', N'Carmelite friar and poet who wrote of the soul''s dark night and union with God.', N'Mystics, poets'),
 (12, 21, N'Saint Peter Canisius', N'Priest and Doctor of the Church', N'Optional Memorial', N'Jesuit catechist who renewed Catholic life in Germany.', N'Catholic press'),
 (12, 23, N'Saint John of Kanty', N'Priest', N'Optional Memorial', N'A Polish priest and professor who gave to the poor all he had.', N'Students'),
 (12, 25, N'The Nativity of the Lord', N'Christmas', N'Solemnity', N'The Son of God is born in Bethlehem for our salvation.', N''),
 (12, 26, N'Saint Stephen', N'The First Martyr', N'Feast', N'A deacon who forgave his killers as he died, the first to give his life for Christ.', N'Deacons, stonemasons'),
 (12, 27, N'Saint John', N'Apostle and Evangelist', N'Feast', N'The beloved disciple who stood at the cross and wrote the fourth Gospel.', N'Theologians, writers'),
 (12, 28, N'The Holy Innocents', N'Martyrs', N'Feast', N'The children of Bethlehem who died in the place of the infant Christ.', N'Children'),
 (12, 29, N'Saint Thomas Becket', N'Bishop and Martyr', N'Optional Memorial', N'Archbishop of Canterbury killed in his cathedral in 1170 for defending the Church.', N'Secular clergy'),
 (12, 31, N'Saint Sylvester I', N'Pope', N'Optional Memorial', N'Pope in the age of Constantine, when the Church came out of the catacombs.', N'')
) AS v (MonthNo, DayNo, Name, Title, [Rank], Summary, Patronage)
WHERE NOT EXISTS (SELECT 1 FROM Parish.SaintOfDay AS s WHERE s.MonthNo = v.MonthNo AND s.DayNo = v.DayNo AND s.SortOrder = 1 AND s.IsDeleted = 0);
GO

-- Seed: today's liturgical day (no quotation: staff can add one in Prayer Content, Liturgical Days).
INSERT INTO Parish.LiturgicalDay (ParishId, DayDate, Title, ShortName, Season, Colour, Quote, QuoteSource, Details)
SELECT NULL, CAST('2026-12-10' AS date), N'Thursday of the Second Week of Advent', N'Second Week of Advent', N'Advent, Week 2', N'violet', N'', N'', N'Optional Memorial of Our Lady of Loreto · liturgical colour violet.'
WHERE NOT EXISTS (SELECT 1 FROM Parish.LiturgicalDay AS d WHERE d.ParishId IS NULL AND d.DayDate = CAST('2026-12-10' AS date) AND d.IsDeleted = 0);
GO

CREATE OR ALTER PROCEDURE Parish.usp_PrayerToday_Get
    @ParishId int,
    @UserId   int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date), @Now datetime2(3) = SYSUTCDATETIME();

    SELECT @Today AS TodayDate;

    SELECT TOP (1) d.Title, d.ShortName, d.Season, d.Colour, d.Quote, d.QuoteSource, d.Details
    FROM Parish.LiturgicalDay AS d
    WHERE d.DayDate = @Today AND d.IsDeleted = 0 AND (d.ParishId = @ParishId OR d.ParishId IS NULL)
    ORDER BY CASE WHEN d.ParishId IS NULL THEN 1 ELSE 0 END;

    SELECT (SELECT COUNT(1) FROM Parish.PrayerCandle AS c WHERE c.ParishId = @ParishId AND c.ExpiresAt > @Now) AS BurningCandleCount,
           (SELECT MAX(c.ExpiresAt) FROM Parish.PrayerCandle AS c WHERE c.UserId = @UserId AND c.ExpiresAt > @Now) AS MyCandleExpiresAt;

    SELECT TOP (1) n.Id, n.Title, DATEDIFF(DAY, n.StartDate, @Today) + 1 AS DayNumber, DATEDIFF(DAY, n.StartDate, n.EndDate) + 1 AS TotalDays
    FROM Parish.NovenaMember AS m
    INNER JOIN Parish.Novena AS n ON n.Id = m.NovenaId
    WHERE m.UserId = @UserId AND n.IsDeleted = 0 AND n.IsActive = 1 AND (n.ParishId IS NULL OR n.ParishId = @ParishId) AND @Today BETWEEN n.StartDate AND n.EndDate
    ORDER BY n.EndDate, n.Id;

    SELECT p.Title, p.Body FROM Parish.DailyPrayer AS p WHERE p.Code = N'Angelus';

    SELECT TOP (1) s.Name, s.Title, s.[Rank], s.Summary, s.Patronage
    FROM Parish.SaintOfDay AS s
    WHERE s.MonthNo = MONTH(@Today) AND s.DayNo = DAY(@Today) AND s.IsDeleted = 0
    ORDER BY s.SortOrder;
END
GO


-- =====================================================================================================================
-- Part 870_Parish_ModuleFeature_PrayerContentMenus.sql
-- =====================================================================================================================
-- Parish Prayer Content menus (owner request 2026-12-10: "except the Daily Readings and Liturgical Days all other menus need to move under Worship & Scheduling, each a separate menu").
-- Five new top menu links of the Worship & Scheduling section, drawn right after 63 Daily Reading (SortOrder 41; the menu sorts by SortOrder, then Id):
--   133 Livestream & Videos (/prayer-livestream-videos), 134 Adoration Hours (/prayer-adoration-hours), 135 Novenas (/prayer-novenas), 136 Rosary Gatherings (/prayer-rosary-gatherings),
--   137 Resources (/prayer-resources). They replace the Media, Devotions & Gatherings and Resources groups of the Prayer Content tab of the Prayer page (feature 132), which keeps Daily Readings,
--   Reading Plans and Liturgical Days.
-- The API keeps checking its rights on feature 132 (no change to a procedure or an endpoint): every role and parish override that holds a right on 132 gets the same right on each new menu row,
-- so the menu link and the API agree. A right changed later on one of the rows has to be changed on 132 as well.
-- No procedure, no list, no new index: no plan check. Depends on 866_Parish_PrayerContent_Manage.sql (feature 132). Safe to run more than once. Run with sqlcmd -C -I -b.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 132)
    THROW 50006, N'Parish.ModuleFeature 132 is missing: run 866_Parish_PrayerContent_Manage.sql first.', 1;
GO

BEGIN TRANSACTION;

DECLARE @Menu TABLE (Id int NOT NULL, Title nvarchar(100) NOT NULL, RoutePath nvarchar(200) NOT NULL, Icon nvarchar(50) NOT NULL);
INSERT INTO @Menu (Id, Title, RoutePath, Icon) VALUES
    (133, N'Livestream & Videos', N'/prayer-livestream-videos', N'Video'),
    (134, N'Adoration Hours',     N'/prayer-adoration-hours',    N'Clock'),
    (135, N'Novenas',             N'/prayer-novenas',            N'Flame'),
    (136, N'Rosary Gatherings',   N'/prayer-rosary-gatherings',  N'Cross'),
    (137, N'Resources',           N'/prayer-resources',          N'ExternalLink');

-- An id used by another row stops the script.
IF EXISTS (SELECT 1 FROM Parish.ModuleFeature AS f INNER JOIN @Menu AS m ON m.Id = f.Id WHERE f.RoutePath IS NULL OR f.RoutePath <> m.RoutePath)
    THROW 50004, N'Parish.ModuleFeature 133 to 137 are used by other rows: choose the next free ids for the Prayer Content menus.', 1;

INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
SELECT m.Id, NULL, m.Title, 1, m.RoutePath, m.Icon, 41, 1
FROM @Menu AS m
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature AS f WHERE f.Id = m.Id);

-- The rights of feature 132 (defaults and parish overrides) are copied to the new rows.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT r.ParishId, r.RoleId, m.Id, r.AccessRight
FROM Parish.ModuleRight AS r
CROSS JOIN @Menu AS m
WHERE r.FeatureId = 132
  AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS x WHERE x.FeatureId = m.Id AND x.RoleId = r.RoleId AND ((x.ParishId IS NULL AND r.ParishId IS NULL) OR x.ParishId = r.ParishId));

COMMIT TRANSACTION;
GO


-- =====================================================================================================================
-- Part 871_Parish_CatholicResource_File.sql
-- =====================================================================================================================
-- Parish staff "Prayer Content" page, Catholic resources (owner request 2026-12-11): an admin can upload one file (PDF, PNG or JPEG, at most 10 MB, checked by the API) for a resource instead of, or
-- besides, its link. A member who opens a resource with a file sees it in a modal (ResourceController.GetResourceFile); a resource with only a link still opens the link. Menu features 131 and 132: no new menu
-- row and no new right.
-- The file itself lives in the Parish portal folder under ApplicationFilePath:Doc_BasePath (ParishFilePaths.ResourceFolder, "Prayer/Resources"), under a server-chosen name (a GUID and the extension taken from
-- the file's signature); the row keeps the uploaded name (shown only) and the stored name. The service deletes a replaced or removed file after the row change.
--
-- Table
--   Parish.CatholicResource   new columns OriginalFileName nvarchar(260) NOT NULL DEFAULT N'' (the name the file was uploaded under) and StoredFileName nvarchar(260) NOT NULL DEFAULT N'' (the server's name;
--                             N'' = no file). Guarded with COL_LENGTH.
-- Parish.usp_CatholicResource_Manage (copied from script 867 and extended; @ActionId in ascending order with no gaps; @ParishId and @UserId are the token's, never the client's):
--   1 = list (DefaultNumber.One)     unchanged, and each row adds HasFile (bit) and FileName (= OriginalFileName)
--   2 = save (Two)                   unchanged (Result = the id, 0 not found); the file columns are not touched
--   3 = delete (Three)               unchanged (soft; Result 1 or 0); the file stays in the folder like the row
--   4 = set the file (Four)          @OriginalFileName, @StoredFileName on a live row of the parish; one row: Result (the id, 0 not found) and PreviousStoredFileName (the stored name before, N'' when none)
--   5 = clear the file (Five)        both file columns to N'' on a live row of the parish; same one row as 4
-- Parish.usp_Resource_Get       (copied from script 864; no ActionId; @ParishId) both result sets add HasFile (bit) and FileName.
-- Parish.usp_Resource_GetFile   (new; no ActionId; @ParishId, @Id) one row OriginalFileName, StoredFileName of a live resource of the parish (ParishId = @ParishId) that has a file, or no row.
-- Indexes: none new. Actions 4 and 5 and usp_Resource_GetFile seek the primary key PK_CatholicResource (Id); the lists keep IX_CatholicResource_Parish (ParishId, Kind, SortOrder) INCLUDE (Title, Description,
-- Url) and read the two new columns by a key lookup per row (a parish has a handful of resources). Plan check: pending (no development database was reachable when the script was written;
-- Source/Tests/Database/Parish/prayer-content).
-- Depends on: 864_Parish_Today_Resources.sql, 867_Parish_PrayerContent_Manage2.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'Parish.CatholicResource', N'U') IS NULL OR OBJECT_ID(N'Parish.usp_CatholicResource_Manage', N'P') IS NULL
    THROW 50006, N'Scripts 864 and 867 are missing: run them first.', 1;
GO

IF COL_LENGTH(N'Parish.CatholicResource', N'OriginalFileName') IS NULL
    ALTER TABLE Parish.CatholicResource ADD OriginalFileName nvarchar(260) NOT NULL CONSTRAINT DF_CatholicResource_OriginalFileName DEFAULT (N'');
GO

IF COL_LENGTH(N'Parish.CatholicResource', N'StoredFileName') IS NULL
    ALTER TABLE Parish.CatholicResource ADD StoredFileName nvarchar(260) NOT NULL CONSTRAINT DF_CatholicResource_StoredFileName DEFAULT (N'');
GO

CREATE OR ALTER PROCEDURE Parish.usp_CatholicResource_Manage
    @ActionId         int,
    @ParishId         int,
    @UserId           int,
    @Id               int            = NULL,
    @Kind             int            = NULL,
    @Title            nvarchar(150)  = NULL,
    @Description      nvarchar(300)  = NULL,
    @Url              nvarchar(500)  = NULL,
    @SortOrder        int            = NULL,
    @OriginalFileName nvarchar(260)  = NULL,
    @StoredFileName   nvarchar(260)  = NULL,
    @PageNumber       int            = 1,
    @PageSize         int            = 20,
    @Search           nvarchar(100)  = NULL,
    @SortBy           nvarchar(50)   = NULL,
    @SortDescending   bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

        SELECT r.Id, CAST(r.Kind AS int) AS Kind, r.Title, r.Description, r.Url, CAST(r.SortOrder AS int) AS SortOrder,
               CAST(CASE WHEN r.StoredFileName <> N'' THEN 1 ELSE 0 END AS bit) AS HasFile, r.OriginalFileName AS FileName
        FROM Parish.CatholicResource AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0 AND (@Like IS NULL OR r.Title LIKE @Like OR r.Description LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN r.Title END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN r.Title END ASC,
                 CASE WHEN @SortBy = N'sortOrder' AND @SortDescending = 1 THEN r.SortOrder END DESC,
                 CASE WHEN @SortBy = N'sortOrder' AND @SortDescending = 0 THEN r.SortOrder END ASC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN r.Kind END DESC,
                 r.Kind, r.SortOrder, r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.CatholicResource AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0 AND (@Like IS NULL OR r.Title LIKE @Like OR r.Description LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Parish.CatholicResource (ParishId, Kind, Title, Description, Url, SortOrder, CreatedBy)
            VALUES (@ParishId, @Kind, @Title, ISNULL(@Description, N''), ISNULL(@Url, N''), ISNULL(@SortOrder, 0), @UserId);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
            RETURN;
        END

        UPDATE Parish.CatholicResource
        SET Kind = @Kind, Title = @Title, Description = ISNULL(@Description, N''), Url = ISNULL(@Url, N''), SortOrder = ISNULL(@SortOrder, 0), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN @Id ELSE 0 END AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.CatholicResource SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END

    IF @ActionId IN (4, 5)
    BEGIN
        DECLARE @Previous TABLE (StoredFileName nvarchar(260) NOT NULL);

        UPDATE Parish.CatholicResource
        SET OriginalFileName = CASE WHEN @ActionId = 4 THEN ISNULL(@OriginalFileName, N'') ELSE N'' END,
            StoredFileName = CASE WHEN @ActionId = 4 THEN ISNULL(@StoredFileName, N'') ELSE N'' END,
            UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.StoredFileName INTO @Previous (StoredFileName)
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM @Previous) THEN @Id ELSE 0 END AS int) AS Result,
               ISNULL((SELECT TOP (1) p.StoredFileName FROM @Previous AS p), N'') AS PreviousStoredFileName;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_CatholicResource_Manage: unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Resource_Get
    @ParishId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT r.Id, r.Title, r.Description, r.Url, CAST(CASE WHEN r.StoredFileName <> N'' THEN 1 ELSE 0 END AS bit) AS HasFile, r.OriginalFileName AS FileName
    FROM Parish.CatholicResource AS r
    WHERE r.Kind = 1 AND r.IsDeleted = 0 AND (r.ParishId IS NULL OR r.ParishId = @ParishId)
    ORDER BY r.SortOrder, r.Id;

    SELECT r.Id, r.Title, r.Description, r.Url, CAST(CASE WHEN r.StoredFileName <> N'' THEN 1 ELSE 0 END AS bit) AS HasFile, r.OriginalFileName AS FileName
    FROM Parish.CatholicResource AS r
    WHERE r.Kind = 2 AND r.IsDeleted = 0 AND r.ParishId = @ParishId
    ORDER BY r.SortOrder, r.Id;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Resource_GetFile
    @ParishId int,
    @Id       int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT r.OriginalFileName, r.StoredFileName
    FROM Parish.CatholicResource AS r
    WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.IsDeleted = 0 AND r.StoredFileName <> N'';
END
GO


-- =====================================================================================================================
-- Part 872_Parish_PrayerWall_DeleteOwn.sql
-- =====================================================================================================================
-- Parish prayer wall: the member who created a prayer request can delete it (owner request 2026-12-11). Parish.usp_PrayerWall_Manage version 4 = script 861 plus ActionId 7 (soft delete of the caller's own
-- request in the parish; Result 1 deleted, 0 not found). ActionIds 1 to 6 are unchanged. No table or index change (look-up by primary key and UserId).
-- Depends on 858, 859 and 861. Safe to run more than once. Run with sqlcmd -C -I -b. Plan check: pending, no development database was reachable (see Source/Tests/Database/Parish/prayer).
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_PrayerWall_Manage
    @ActionId                   int,
    @ParishId                   int,
    @UserId                     int,
    @Id                         int            = NULL,
    @PrayFor                    nvarchar(150)  = NULL,
    @Category                   tinyint        = NULL,
    @Intention                  nvarchar(400)  = NULL,
    @PostedAs                   nvarchar(100)  = NULL,
    @Audience                   tinyint        = NULL,
    @IsAnonymous                bit            = NULL,
    @IncludeInPrayersOfFaithful bit            = NULL,
    @PageNumber                 int            = 1,
    @PageSize                   int            = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();

    IF @ActionId = 1        -- insert
    BEGIN
        IF @Category NOT BETWEEN 1 AND 6 OR @Audience NOT BETWEEN 1 AND 3
            THROW 50002, N'Parish.usp_PrayerWall_Manage: the category must be 1 to 6 and the audience 1 to 3.', 1;

        DECLARE @MemberId int;
        SELECT @MemberId = m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.UserId IS NOT NULL AND m.ParishId = @ParishId AND m.IsDeleted = 0;

        INSERT INTO Parish.PrayerRequest (ParishId, UserId, MemberId, PrayFor, Category, Intention, PostedAs, Audience, IsAnonymous, IncludeInPrayersOfFaithful, ExpiresAt, CreatedBy, CreatedAt)
        VALUES (@ParishId, @UserId, @MemberId, @PrayFor, @Category, ISNULL(@Intention, N''), NULLIF(LTRIM(RTRIM(@PostedAs)), N''), @Audience, ISNULL(@IsAnonymous, 0), ISNULL(@IncludeInPrayersOfFaithful, 0),
                CASE WHEN @Audience = 1 THEN DATEADD(DAY, 30, @Now) END, @UserId, @Now);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
    END
    ELSE IF @ActionId = 2   -- close the caller's own active request
    BEGIN
        UPDATE Parish.PrayerRequest SET Status = 2, UpdatedBy = @UserId, UpdatedAt = @Now
        WHERE Id = @Id AND ParishId = @ParishId AND UserId = @UserId AND Status = 1 AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 3   -- "I prayed": a toggle
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.PrayerRequest AS r
                       WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            DELETE FROM Parish.PrayerRequestPrayed WHERE RequestId = @Id AND UserId = @UserId;

            IF @@ROWCOUNT > 0
            BEGIN
                UPDATE Parish.PrayerRequest SET PrayedCount = CASE WHEN PrayedCount > 0 THEN PrayedCount - 1 ELSE 0 END WHERE Id = @Id;
                COMMIT TRANSACTION;
                SELECT 2 AS Result;
            END
            ELSE
            BEGIN
                INSERT INTO Parish.PrayerRequestPrayed (RequestId, UserId, PrayedAt) VALUES (@Id, @UserId, @Now);
                UPDATE Parish.PrayerRequest SET PrayedCount = PrayedCount + 1 WHERE Id = @Id;
                COMMIT TRANSACTION;
                SELECT 1 AS Result;
            END
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            -- Two clicks at once: the primary key refused the second row, so the first click already recorded the prayer.
            IF ERROR_NUMBER() IN (2601, 2627)
                SELECT 1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- wall list: one page, then the count
    BEGIN
        SELECT r.Id, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Intention,
               CASE WHEN r.IsAnonymous = 1 THEN N'Anonymous' WHEN r.PostedAs IS NOT NULL THEN r.PostedAs
                    ELSE u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + LEFT(u.LastName, 1) + N'.' END END AS PostedBy,
               r.CreatedAt AS PostedAt, r.PrayedCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.PrayerRequestPrayed AS p WHERE p.RequestId = r.Id AND p.UserId = @UserId) THEN 1 ELSE 0 END AS bit) AS HasPrayed,
               CAST(CASE WHEN r.UserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsMine
        FROM Parish.PrayerRequest AS r
        INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now
          AND (@Category IS NULL OR r.Category = @Category)
        ORDER BY r.CreatedAt DESC, r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.PrayerRequest AS r
        WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now
          AND (@Category IS NULL OR r.Category = @Category)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 5   -- my requests: one page, then the count
    BEGIN
        SELECT r.Id, r.PrayFor, r.Intention, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Audience, CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END AS AudienceName,
               r.IsAnonymous, r.CreatedAt, r.Status, CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END AS StatusName,
               r.PrayedCount, r.IncludedInMassIntentions
        FROM Parish.PrayerRequest AS r
        WHERE r.UserId = @UserId AND r.ParishId = @ParishId AND r.IsDeleted = 0
        ORDER BY r.CreatedAt DESC, r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM Parish.PrayerRequest AS r WHERE r.UserId = @UserId AND r.ParishId = @ParishId AND r.IsDeleted = 0;
    END
    ELSE IF @ActionId = 6   -- summary
    BEGIN
        SELECT (SELECT COUNT(1) FROM Parish.PrayerRequest AS r
                WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now) AS IntentionCount,
               (SELECT ISNULL(SUM(CAST(r.PrayedCount AS bigint)), 0) FROM Parish.PrayerRequest AS r
                WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now) AS PrayerCount,
               (SELECT COUNT(1) FROM Parish.PrayerChainMember AS c WHERE c.ParishId = @ParishId AND c.IsActive = 1) AS ChainMemberCount;
    END
    ELSE IF @ActionId = 7   -- delete the caller's own request (soft delete, whatever its status)
    BEGIN
        UPDATE Parish.PrayerRequest SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = @Now
        WHERE Id = @Id AND ParishId = @ParishId AND UserId = @UserId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE
        THROW 50001, N'Parish.usp_PrayerWall_Manage: unknown ActionId.', 1;
END
GO


-- =====================================================================================================================
-- Part 873_Parish_PrayerRequest_HasPrayed.sql
-- =====================================================================================================================
-- Parish prayer requests of the staff (Registrations > Prayer Requests): the list (usp_PrayerRequest_Manage ActionId 2) also returns HasPrayed, whether the caller (@UserId) already offered a prayer for the
-- request, so the staff card can show the same I Prayed button as the member wall (owner request 2026-12-11). Everything else is script 858 unchanged. No table or index change (a primary-key look-up on PrayerRequestPrayed).
-- Depends on 858. Safe to run more than once. Run with sqlcmd -C -I -b. Plan check: pending, no development database was reachable.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_PrayerRequest_Manage
    @ActionId                 int,
    @ParishId                 int,
    @UserId                   int            = NULL,
    @Id                       int            = NULL,
    @Audience                 tinyint        = NULL,
    @Category                 tinyint        = NULL,
    @Status                   tinyint        = NULL,
    @IncludedInMassIntentions bit            = NULL,
    @PageNumber               int            = 1,
    @PageSize                 int            = 10,
    @Search                   nvarchar(100)  = NULL,
    @SortBy                   nvarchar(50)   = NULL,
    @SortDescending           bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- get by id
    BEGIN
        SELECT r.Id, r.PrayFor, r.Intention, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Audience, CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END AS AudienceName,
               u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + u.LastName END AS RequesterName, u.Email AS RequesterEmail,
               r.IsAnonymous, r.IncludeInPrayersOfFaithful, r.IncludedInMassIntentions, r.Status,
               CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END AS StatusName, r.PrayedCount, r.CreatedAt
        FROM Parish.PrayerRequest AS r
        INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.IsDeleted = 0;
    END
    ELSE IF @ActionId = 2   -- list: one page, then the count
    BEGIN
        DECLARE @SearchTerm nvarchar(100) = NULLIF(LTRIM(RTRIM(@Search)), N'');
        DECLARE @LikeTerm nvarchar(102) = CASE WHEN @SearchTerm IS NULL THEN NULL ELSE N'%' + @SearchTerm + N'%' END;

        SELECT r.Id, r.PrayFor, r.Intention, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Audience, CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END AS AudienceName,
               u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + u.LastName END AS RequesterName, u.Email AS RequesterEmail,
               r.IsAnonymous, r.IncludeInPrayersOfFaithful, r.IncludedInMassIntentions, r.Status,
               CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END AS StatusName, r.PrayedCount, r.CreatedAt,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.PrayerRequestPrayed AS p WHERE p.RequestId = r.Id AND p.UserId = @UserId) THEN 1 ELSE 0 END AS bit) AS HasPrayed
        FROM Parish.PrayerRequest AS r
        INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@Audience IS NULL OR r.Audience = @Audience)
          AND (@Category IS NULL OR r.Category = @Category)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@LikeTerm IS NULL
               OR r.PrayFor LIKE @LikeTerm
               OR r.Intention LIKE @LikeTerm
               OR u.FirstName LIKE @LikeTerm
               OR u.LastName LIKE @LikeTerm
               OR (u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + u.LastName END) LIKE @LikeTerm
               OR CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END LIKE @LikeTerm
               OR CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END LIKE @LikeTerm
               OR CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END LIKE @LikeTerm)
        ORDER BY CASE WHEN @SortBy = N'prayFor' AND @SortDescending = 1 THEN r.PrayFor END DESC,
                 CASE WHEN @SortBy = N'prayFor' AND @SortDescending = 0 THEN r.PrayFor END ASC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 1 THEN r.Category END DESC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 0 THEN r.Category END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.Status END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.Status END ASC,
                 CASE WHEN @SortBy = N'prayedCount' AND @SortDescending = 1 THEN r.PrayedCount END DESC,
                 CASE WHEN @SortBy = N'prayedCount' AND @SortDescending = 0 THEN r.PrayedCount END ASC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 0 THEN r.CreatedAt END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy = N'createdAt' OR @SortBy NOT IN (N'prayFor', N'category', N'status', N'prayedCount') THEN r.CreatedAt END DESC,
                 r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.PrayerRequest AS r
        INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@Audience IS NULL OR r.Audience = @Audience)
          AND (@Category IS NULL OR r.Category = @Category)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@LikeTerm IS NULL
               OR r.PrayFor LIKE @LikeTerm
               OR r.Intention LIKE @LikeTerm
               OR u.FirstName LIKE @LikeTerm
               OR u.LastName LIKE @LikeTerm
               OR (u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + u.LastName END) LIKE @LikeTerm
               OR CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END LIKE @LikeTerm
               OR CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END LIKE @LikeTerm
               OR CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END LIKE @LikeTerm)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 3   -- set the status
    BEGIN
        IF @Status NOT BETWEEN 1 AND 3
            THROW 50002, N'Parish.usp_PrayerRequest_Manage: the status must be 1 to 3.', 1;

        UPDATE Parish.PrayerRequest SET Status = @Status, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 4   -- set the Mass intention flag
    BEGIN
        UPDATE Parish.PrayerRequest SET IncludedInMassIntentions = ISNULL(@IncludedInMassIntentions, 0), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 5   -- delete (soft)
    BEGIN
        UPDATE Parish.PrayerRequest SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE
        THROW 50001, N'Parish.usp_PrayerRequest_Manage: unknown ActionId.', 1;
END
GO


-- =====================================================================================================================
-- Part 874_Parish_PrayerRequest_IsMine.sql
-- =====================================================================================================================
-- Parish prayer requests of the staff: the list (usp_PrayerRequest_Manage ActionId 2) also returns IsMine, whether the caller created the request, so the staff card shows "Your request" instead of I Prayed
-- (owner request 2026-12-11). Script 873 plus this column. Depends on 858 and 873. Safe to run more than once. Run with sqlcmd -C -I -b.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_PrayerRequest_Manage
    @ActionId                 int,
    @ParishId                 int,
    @UserId                   int            = NULL,
    @Id                       int            = NULL,
    @Audience                 tinyint        = NULL,
    @Category                 tinyint        = NULL,
    @Status                   tinyint        = NULL,
    @IncludedInMassIntentions bit            = NULL,
    @PageNumber               int            = 1,
    @PageSize                 int            = 10,
    @Search                   nvarchar(100)  = NULL,
    @SortBy                   nvarchar(50)   = NULL,
    @SortDescending           bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- get by id
    BEGIN
        SELECT r.Id, r.PrayFor, r.Intention, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Audience, CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END AS AudienceName,
               u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + u.LastName END AS RequesterName, u.Email AS RequesterEmail,
               r.IsAnonymous, r.IncludeInPrayersOfFaithful, r.IncludedInMassIntentions, r.Status,
               CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END AS StatusName, r.PrayedCount, r.CreatedAt
        FROM Parish.PrayerRequest AS r
        INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.IsDeleted = 0;
    END
    ELSE IF @ActionId = 2   -- list: one page, then the count
    BEGIN
        DECLARE @SearchTerm nvarchar(100) = NULLIF(LTRIM(RTRIM(@Search)), N'');
        DECLARE @LikeTerm nvarchar(102) = CASE WHEN @SearchTerm IS NULL THEN NULL ELSE N'%' + @SearchTerm + N'%' END;

        SELECT r.Id, r.PrayFor, r.Intention, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Audience, CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END AS AudienceName,
               u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + u.LastName END AS RequesterName, u.Email AS RequesterEmail,
               r.IsAnonymous, r.IncludeInPrayersOfFaithful, r.IncludedInMassIntentions, r.Status,
               CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END AS StatusName, r.PrayedCount, r.CreatedAt,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.PrayerRequestPrayed AS p WHERE p.RequestId = r.Id AND p.UserId = @UserId) THEN 1 ELSE 0 END AS bit) AS HasPrayed,
               CAST(CASE WHEN r.UserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsMine
        FROM Parish.PrayerRequest AS r
        INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@Audience IS NULL OR r.Audience = @Audience)
          AND (@Category IS NULL OR r.Category = @Category)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@LikeTerm IS NULL
               OR r.PrayFor LIKE @LikeTerm
               OR r.Intention LIKE @LikeTerm
               OR u.FirstName LIKE @LikeTerm
               OR u.LastName LIKE @LikeTerm
               OR (u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + u.LastName END) LIKE @LikeTerm
               OR CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END LIKE @LikeTerm
               OR CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END LIKE @LikeTerm
               OR CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END LIKE @LikeTerm)
        ORDER BY CASE WHEN @SortBy = N'prayFor' AND @SortDescending = 1 THEN r.PrayFor END DESC,
                 CASE WHEN @SortBy = N'prayFor' AND @SortDescending = 0 THEN r.PrayFor END ASC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 1 THEN r.Category END DESC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 0 THEN r.Category END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.Status END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.Status END ASC,
                 CASE WHEN @SortBy = N'prayedCount' AND @SortDescending = 1 THEN r.PrayedCount END DESC,
                 CASE WHEN @SortBy = N'prayedCount' AND @SortDescending = 0 THEN r.PrayedCount END ASC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 0 THEN r.CreatedAt END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy = N'createdAt' OR @SortBy NOT IN (N'prayFor', N'category', N'status', N'prayedCount') THEN r.CreatedAt END DESC,
                 r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.PrayerRequest AS r
        INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@Audience IS NULL OR r.Audience = @Audience)
          AND (@Category IS NULL OR r.Category = @Category)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@LikeTerm IS NULL
               OR r.PrayFor LIKE @LikeTerm
               OR r.Intention LIKE @LikeTerm
               OR u.FirstName LIKE @LikeTerm
               OR u.LastName LIKE @LikeTerm
               OR (u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + u.LastName END) LIKE @LikeTerm
               OR CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END LIKE @LikeTerm
               OR CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END LIKE @LikeTerm
               OR CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END LIKE @LikeTerm)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 3   -- set the status
    BEGIN
        IF @Status NOT BETWEEN 1 AND 3
            THROW 50002, N'Parish.usp_PrayerRequest_Manage: the status must be 1 to 3.', 1;

        UPDATE Parish.PrayerRequest SET Status = @Status, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 4   -- set the Mass intention flag
    BEGIN
        UPDATE Parish.PrayerRequest SET IncludedInMassIntentions = ISNULL(@IncludedInMassIntentions, 0), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 5   -- delete (soft)
    BEGIN
        UPDATE Parish.PrayerRequest SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE
        THROW 50001, N'Parish.usp_PrayerRequest_Manage: unknown ActionId.', 1;
END
GO


-- =====================================================================================================================
-- Part 875_Parish_CatholicResource_ChurchWideList.sql
-- =====================================================================================================================
-- Parish.usp_CatholicResource_Manage ActionId 1 (the Resources list of the staff) also lists the church-wide links (ParishId NULL, Kind 1) that members see on Catholic Resources, with IsChurchWide = 1 so the
-- page shows them read-only (owner request 2026-12-11). Script 871 otherwise unchanged; ActionIds 2 to 5 still touch only the parish own rows. Depends on 871. Safe to run more than once. Run with sqlcmd -C -I -b.
-- The list keeps seeking IX_CatholicResource_Parish (ParishId, Kind, SortOrder) for the parish rows and the church-wide rows (ParishId IS NULL is an equality seek on the same index).
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_CatholicResource_Manage
    @ActionId         int,
    @ParishId         int,
    @UserId           int,
    @Id               int            = NULL,
    @Kind             int            = NULL,
    @Title            nvarchar(150)  = NULL,
    @Description      nvarchar(300)  = NULL,
    @Url              nvarchar(500)  = NULL,
    @SortOrder        int            = NULL,
    @OriginalFileName nvarchar(260)  = NULL,
    @StoredFileName   nvarchar(260)  = NULL,
    @PageNumber       int            = 1,
    @PageSize         int            = 20,
    @Search           nvarchar(100)  = NULL,
    @SortBy           nvarchar(50)   = NULL,
    @SortDescending   bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

        SELECT r.Id, CAST(r.Kind AS int) AS Kind, r.Title, r.Description, r.Url, CAST(r.SortOrder AS int) AS SortOrder,
               CAST(CASE WHEN r.StoredFileName <> N'' THEN 1 ELSE 0 END AS bit) AS HasFile, r.OriginalFileName AS FileName,
               CAST(CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsChurchWide
        FROM Parish.CatholicResource AS r
        WHERE (r.ParishId = @ParishId OR (r.ParishId IS NULL AND r.Kind = 1)) AND r.IsDeleted = 0 AND (@Like IS NULL OR r.Title LIKE @Like OR r.Description LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN r.Title END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN r.Title END ASC,
                 CASE WHEN @SortBy = N'sortOrder' AND @SortDescending = 1 THEN r.SortOrder END DESC,
                 CASE WHEN @SortBy = N'sortOrder' AND @SortDescending = 0 THEN r.SortOrder END ASC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN r.Kind END DESC,
                 r.Kind, r.SortOrder, r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.CatholicResource AS r
        WHERE (r.ParishId = @ParishId OR (r.ParishId IS NULL AND r.Kind = 1)) AND r.IsDeleted = 0 AND (@Like IS NULL OR r.Title LIKE @Like OR r.Description LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Parish.CatholicResource (ParishId, Kind, Title, Description, Url, SortOrder, CreatedBy)
            VALUES (@ParishId, @Kind, @Title, ISNULL(@Description, N''), ISNULL(@Url, N''), ISNULL(@SortOrder, 0), @UserId);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
            RETURN;
        END

        UPDATE Parish.CatholicResource
        SET Kind = @Kind, Title = @Title, Description = ISNULL(@Description, N''), Url = ISNULL(@Url, N''), SortOrder = ISNULL(@SortOrder, 0), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN @Id ELSE 0 END AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.CatholicResource SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END

    IF @ActionId IN (4, 5)
    BEGIN
        DECLARE @Previous TABLE (StoredFileName nvarchar(260) NOT NULL);

        UPDATE Parish.CatholicResource
        SET OriginalFileName = CASE WHEN @ActionId = 4 THEN ISNULL(@OriginalFileName, N'') ELSE N'' END,
            StoredFileName = CASE WHEN @ActionId = 4 THEN ISNULL(@StoredFileName, N'') ELSE N'' END,
            UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.StoredFileName INTO @Previous (StoredFileName)
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM @Previous) THEN @Id ELSE 0 END AS int) AS Result,
               ISNULL((SELECT TOP (1) p.StoredFileName FROM @Previous AS p), N'') AS PreviousStoredFileName;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_CatholicResource_Manage: unknown ActionId.', 1;
END
GO


-- =====================================================================================================================
-- Part 876_Parish_ModuleFeature_ReadingPlans.sql
-- =====================================================================================================================
-- Parish Reading Plans menu (owner request 2026-12-11: "only add the reading plan alone"): one new top menu link of the Worship & Scheduling section, drawn after the Prayer Content menus of script 870
-- (SortOrder 41; the menu sorts by SortOrder, then Id): 138 Reading Plans (/prayer-reading-plans). It gives the administrator the screen to create the plans members follow on the Bible Readings tab.
-- The API keeps checking its rights on feature 132 (no change to a procedure or an endpoint): every role and parish override that holds a right on 132 gets the same right on the new row.
-- No procedure, no list, no new index: no plan check. Depends on 870_Parish_ModuleFeature_PrayerContentMenus.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 132)
    THROW 50006, N'Parish.ModuleFeature 132 is missing: run 866_Parish_PrayerContent_Manage.sql first.', 1;
GO

BEGIN TRANSACTION;

-- An id used by another row stops the script.
IF EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 138 AND (RoutePath IS NULL OR RoutePath <> N'/prayer-reading-plans'))
    THROW 50004, N'Parish.ModuleFeature 138 is used by another row: choose the next free id for the Reading Plans menu.', 1;

INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
SELECT 138, NULL, N'Reading Plans', 1, N'/prayer-reading-plans', N'ListChecks', 41, 1
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 138);

-- The rights of feature 132 (defaults and parish overrides) are copied to the new row.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT r.ParishId, r.RoleId, 138, r.AccessRight
FROM Parish.ModuleRight AS r
WHERE r.FeatureId = 132
  AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS x WHERE x.FeatureId = 138 AND x.RoleId = r.RoleId AND ((x.ParishId IS NULL AND r.ParishId IS NULL) OR x.ParishId = r.ParishId));

COMMIT TRANSACTION;
GO


-- =====================================================================================================================
-- Part 877_Parish_ReadingPlan_ReaderCounts.sql
-- =====================================================================================================================
-- Parish reading plans of the staff: the list (usp_ParishReadingPlan_Manage ActionId 1) returns ReaderCount (members who read at least one passage of the plan) and the plan detail (ActionId 4) returns
-- ReadCount for each passage (members who marked it read), so the Reading Plans page can show how many members read each passage (owner request 2026-12-11). Script 867 otherwise unchanged. Depends on 863 and 867.
-- Plan check: the counts seek the clustered key of Parish.ReadingPlanProgress (PlanId, UserId, Position) by PlanId; pending, no development database was reachable. Safe to run more than once. Run with sqlcmd -C -I -b.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_ParishReadingPlan_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int            = NULL,
    @Title          nvarchar(150)  = NULL,
    @Description    nvarchar(300)  = NULL,
    @StartDate      date           = NULL,
    @EndDate        date           = NULL,
    @IsActive       bit            = NULL,
    @ItemsJson      nvarchar(max)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 20,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

        SELECT p.Id, p.Title, p.Description, p.StartDate, p.EndDate, p.IsActive, (SELECT COUNT(1) FROM Parish.ReadingPlanItem AS i WHERE i.PlanId = p.Id) AS ItemCount,
               (SELECT COUNT(DISTINCT g.UserId) FROM Parish.ReadingPlanProgress AS g WHERE g.PlanId = p.Id) AS ReaderCount
        FROM Parish.ReadingPlan AS p
        WHERE p.ParishId = @ParishId AND p.IsDeleted = 0 AND (@Like IS NULL OR p.Title LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN p.Title END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN p.Title END ASC,
                 CASE WHEN @SortBy = N'startDate' AND @SortDescending = 0 THEN p.StartDate END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy <> N'title' THEN p.StartDate END DESC,
                 p.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.ReadingPlan AS p
        WHERE p.ParishId = @ParishId AND p.IsDeleted = 0 AND (@Like IS NULL OR p.Title LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF ISNULL(@Id, 0) > 0 AND NOT EXISTS (SELECT 1 FROM Parish.ReadingPlan WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT CAST(0 AS int) AS Result;
            RETURN;
        END

        DECLARE @Items TABLE (Position smallint NOT NULL PRIMARY KEY, Reference nvarchar(100) NOT NULL, Title nvarchar(150) NOT NULL);
        INSERT INTO @Items (Position, Reference, Title)
        SELECT CAST(CAST(j.[key] AS int) + 1 AS smallint), JSON_VALUE(j.value, '$.Reference'), ISNULL(JSON_VALUE(j.value, '$.Title'), N'')
        FROM OPENJSON(ISNULL(@ItemsJson, N'[]')) AS j;

        BEGIN TRANSACTION;

        IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Parish.ReadingPlan (ParishId, Title, Description, StartDate, EndDate, IsActive, CreatedBy)
            VALUES (@ParishId, @Title, ISNULL(@Description, N''), @StartDate, @EndDate, ISNULL(@IsActive, 1), @UserId);
            SET @Id = SCOPE_IDENTITY();
        END
        ELSE
            UPDATE Parish.ReadingPlan
            SET Title = @Title, Description = ISNULL(@Description, N''), StartDate = @StartDate, EndDate = @EndDate, IsActive = ISNULL(@IsActive, 1), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        -- Passages beyond the new last position go with their progress; the others are updated or added by position, so the progress of a kept passage stays.
        DELETE g FROM Parish.ReadingPlanProgress AS g WHERE g.PlanId = @Id AND NOT EXISTS (SELECT 1 FROM @Items AS i WHERE i.Position = g.Position);
        DELETE t FROM Parish.ReadingPlanItem AS t WHERE t.PlanId = @Id AND NOT EXISTS (SELECT 1 FROM @Items AS i WHERE i.Position = t.Position);
        UPDATE t SET Reference = i.Reference, Title = i.Title FROM Parish.ReadingPlanItem AS t INNER JOIN @Items AS i ON i.Position = t.Position WHERE t.PlanId = @Id AND (t.Reference <> i.Reference OR t.Title <> i.Title);
        INSERT INTO Parish.ReadingPlanItem (PlanId, Position, Reference, Title)
        SELECT @Id, i.Position, i.Reference, i.Title FROM @Items AS i WHERE NOT EXISTS (SELECT 1 FROM Parish.ReadingPlanItem AS t WHERE t.PlanId = @Id AND t.Position = i.Position);

        COMMIT TRANSACTION;
        SELECT CAST(@Id AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.ReadingPlan SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT p.Id, p.Title, p.Description, p.StartDate, p.EndDate, p.IsActive FROM Parish.ReadingPlan AS p WHERE p.Id = @Id AND p.ParishId = @ParishId AND p.IsDeleted = 0;

        SELECT CAST(i.Position AS int) AS Position, i.Reference, i.Title,
               (SELECT COUNT(1) FROM Parish.ReadingPlanProgress AS g WHERE g.PlanId = i.PlanId AND g.Position = i.Position) AS ReadCount
        FROM Parish.ReadingPlanItem AS i
        INNER JOIN Parish.ReadingPlan AS p ON p.Id = i.PlanId
        WHERE i.PlanId = @Id AND p.ParishId = @ParishId AND p.IsDeleted = 0
        ORDER BY i.Position;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_ParishReadingPlan_Manage: unknown ActionId.', 1;
END
GO


-- =====================================================================================================================
-- Part 878_Parish_MassReading_FullText.sql
-- =====================================================================================================================
-- Parish Mass readings with the full text (owner request 2026-12-11: the Bible readings tab shows a card with "read more" and a separate page with every reading in full, as the Catholic Content
-- portal does). The church-wide readings are copied from the public USCCB page of the day (https://bible.usccb.org/bible/readings/MMddyy.cfm) by the Parish API background worker
-- (ReadingFeed settings); a reading a parish entered by hand is never touched, and a church-wide reading that already has text is never overwritten.
--
-- Tables
--   Parish.MassReading     column [Text] widened from nvarchar(4000) to nvarchar(max): a full first reading or Gospel can be longer than 4,000 characters.
--   Parish.MassReadingDay  one row per date for the church-wide readings: ReadingDate (PK), Title (the liturgical day, for example "Friday of the Second Week of Advent"), Translation, SourceUrl, CreatedAt.
--                          A row means the day was copied from the feed, so the worker does not fetch it again.
-- Parish.usp_Reading_Get       (no ActionId, one purpose) now takes @ReadingDate (NULL = today, the server's UTC date) and returns two result sets: the header (ReadingDate, SourceUrl, Title, Translation) and the readings
--                              by Kind (the parish's reading wins over the church-wide one of the same Kind). Title falls back to the liturgical day of the parish calendar when the day has no feed row.
-- Parish.usp_Reading_SaveFeed  (no ActionId, one purpose) @ReadingDate, @Title, @Translation, @SourceUrl, @SectionsJson (array of {kind, reference, summary, text}): saves one copied day in one
--                              transaction: fills the text of the church-wide readings that have none, adds the missing kinds and the day row. Result: the number of reading rows written.
-- Indexes: none new; MassReadingDay is read by its primary key, the readings by UX_MassReading_Church / UX_MassReading_Parish (script 863).
-- Depends on: 863_Parish_Bible_Readings.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Parish.MassReading') AND name = N'Text' AND max_length <> -1)
BEGIN
    IF EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_MassReading_Text')
        ALTER TABLE Parish.MassReading DROP CONSTRAINT DF_MassReading_Text;

    ALTER TABLE Parish.MassReading ALTER COLUMN [Text] nvarchar(max) NOT NULL;
    ALTER TABLE Parish.MassReading ADD CONSTRAINT DF_MassReading_Text DEFAULT (N'') FOR [Text];
END
GO

IF OBJECT_ID(N'Parish.MassReadingDay', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MassReadingDay
    (
        ReadingDate date          NOT NULL,
        Title       nvarchar(255) NOT NULL,
        Translation nvarchar(100) NOT NULL CONSTRAINT DF_MassReadingDay_Translation DEFAULT (N''),
        SourceUrl   nvarchar(300) NOT NULL CONSTRAINT DF_MassReadingDay_SourceUrl DEFAULT (N''),
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_MassReadingDay_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_MassReadingDay PRIMARY KEY CLUSTERED (ReadingDate)
    );
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Reading_Get
    @ParishId    int,
    @ReadingDate date = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Day date = COALESCE(@ReadingDate, CAST(SYSUTCDATETIME() AS date));

    SELECT @Day AS ReadingDate,
           COALESCE(d.SourceUrl, CONCAT(N'https://bible.usccb.org/bible/readings/', FORMAT(@Day, N'MMddyy'), N'.cfm')) AS SourceUrl,
           COALESCE(d.Title, (SELECT TOP (1) l.Title FROM Parish.LiturgicalDay AS l WHERE l.DayDate = @Day AND (l.ParishId = @ParishId OR l.ParishId IS NULL) ORDER BY CASE WHEN l.ParishId IS NULL THEN 1 ELSE 0 END), N'') AS Title,
           COALESCE(d.Translation, N'') AS Translation
    FROM (SELECT 1 AS One) AS x
    LEFT JOIN Parish.MassReadingDay AS d ON d.ReadingDate = @Day;

    SELECT r.Kind, r.Reference, r.Summary, r.[Text], r.TextNote
    FROM (SELECT d.Kind, d.Reference, d.Summary, d.[Text], d.TextNote,
                 ROW_NUMBER() OVER (PARTITION BY d.Kind ORDER BY CASE WHEN d.ParishId IS NULL THEN 1 ELSE 0 END) AS Rn
          FROM Parish.MassReading AS d
          WHERE d.ReadingDate = @Day AND d.IsDeleted = 0 AND (d.ParishId = @ParishId OR d.ParishId IS NULL)) AS r
    WHERE r.Rn = 1
    ORDER BY r.Kind;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Reading_SaveFeed
    @ReadingDate  date,
    @Title        nvarchar(255),
    @Translation  nvarchar(100),
    @SourceUrl    nvarchar(300),
    @SectionsJson nvarchar(max)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Written int = 0;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT s.Kind, s.Reference, s.Summary, s.[Text]
        INTO #Feed
        FROM OPENJSON(@SectionsJson) WITH (Kind tinyint '$.kind', Reference nvarchar(100) '$.reference', Summary nvarchar(300) '$.summary', [Text] nvarchar(max) '$.text') AS s;

        UPDATE r SET r.[Text] = f.[Text], r.TextNote = @Translation, r.UpdatedAt = SYSUTCDATETIME()
        FROM Parish.MassReading AS r
        INNER JOIN #Feed AS f ON f.Kind = r.Kind
        WHERE r.ParishId IS NULL AND r.ReadingDate = @ReadingDate AND r.IsDeleted = 0 AND r.[Text] = N'' AND f.[Text] <> N'';
        SET @Written = @@ROWCOUNT;

        INSERT INTO Parish.MassReading (ParishId, ReadingDate, Kind, Reference, Summary, [Text], TextNote)
        SELECT NULL, @ReadingDate, f.Kind, f.Reference, f.Summary, f.[Text], @Translation
        FROM #Feed AS f
        WHERE NOT EXISTS (SELECT 1 FROM Parish.MassReading AS r WHERE r.ParishId IS NULL AND r.ReadingDate = @ReadingDate AND r.Kind = f.Kind AND r.IsDeleted = 0);
        SET @Written += @@ROWCOUNT;

        IF NOT EXISTS (SELECT 1 FROM Parish.MassReadingDay WHERE ReadingDate = @ReadingDate)
            INSERT INTO Parish.MassReadingDay (ReadingDate, Title, Translation, SourceUrl) VALUES (@ReadingDate, @Title, @Translation, @SourceUrl);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH

    SELECT @Written AS Written;
END
GO

