-- =============================================================================================================
-- Script      : 880_Parish_MinistryInterest.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Community Directory, "I'm Interested" (owner request 2026-12-14, design directory.html, Ministries and Groups tabs): a parishioner tells a
--               ministry or group that they would like to learn more. The leader gets a portal message (Communication Center) and a notification and
--               replies there; when no leader of the ministry signs in, the message goes to the parish office. A person tells a ministry once.
-- Objects     :
--   Parish.MinistryInterest (new table)   Id, ParishId, Kind (1 association, 4 community), MinistryId, UserId (the person interested), Note,
--                 ConversationId (the portal message it started), CreatedAt. One row per person and ministry.
--   Parish.usp_MinistryInterest_Manage (new)
--     1 send      @ParishId, @UserId, @Kind, @MinistryId, @Note. Result: the new id; 0 the ministry is not an active ministry or group of the parish;
--                 -1 the person already told this ministry; -2 the person already serves in it. On success, in one transaction: the row, a
--                 Parish.Conversation from the person to the first active leader (ManagementRoleId 1) with an active sign-in other than the person
--                 (NULL = the parish office when there is none), its first Parish.ConversationMessage and, for a leader, a Parish.Notification
--                 (as Parish.usp_Conversation_Manage action 1, script 879).
--     any other value: THROW 50001.
--   Parish.usp_CommunityDirectory_Get   replaces script 869; action 4 adds IsMine (the signed-in user serves in the ministry: an active member row whose
--                 member, religious person or user is the user) and InterestSent (a Parish.MinistryInterest row of the user). Every other action is as
--                 script 869.
-- Indexes     : PK_MinistryInterest (Id); UX_MinistryInterest_User (UserId, Kind, MinistryId) (one interest per person and ministry, also against two
--               sends at once; serves the InterestSent look-up of action 4).
-- Plan check  : not run at 100,000 rows (one row per person and ministry; every read is by UserId on UX_MinistryInterest_User; the leader look-up is
--               bounded by one ministry).
-- Depends on  : 869_Parish_CommunityDirectory_SchoolLeaders.sql, 879_Parish_Conversation_DirectoryAndAttachments.sql (Parish.Conversation,
--               Parish.ConversationMessage, Parish.Notification).
-- Re-runnable : yes (IF NOT EXISTS, CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish. Run 880 again after every run of 869.
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'Parish.MinistryInterest', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MinistryInterest
    (
        Id              int             NOT NULL IDENTITY (1, 1),
        ParishId        int             NOT NULL,
        Kind            tinyint         NOT NULL,
        MinistryId      int             NOT NULL,
        UserId          int             NOT NULL,
        Note            nvarchar(1000)  NULL,
        ConversationId  int             NULL,
        CreatedAt       datetime2       NOT NULL CONSTRAINT DF_MinistryInterest_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_MinistryInterest PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MinistryInterest_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_MinistryInterest_User FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_MinistryInterest_Conversation FOREIGN KEY (ConversationId) REFERENCES Parish.Conversation (Id),
        CONSTRAINT CK_MinistryInterest_Kind CHECK (Kind IN (1, 4))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_MinistryInterest_User' AND object_id = OBJECT_ID(N'Parish.MinistryInterest'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_MinistryInterest_User ON Parish.MinistryInterest (UserId, Kind, MinistryId);
GO

CREATE OR ALTER PROCEDURE Parish.usp_MinistryInterest_Manage
    @ActionId    int,
    @ParishId    int,
    @UserId      int,
    @Kind        tinyint         = NULL,
    @MinistryId  int             = NULL,
    @Note        nvarchar(1000)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DirectorRoleId int = 1, @AssociationKind tinyint = 1, @CommunityKind tinyint = 4, @Now datetime2 = SYSUTCDATETIME();

    IF @ActionId = 1
    BEGIN
        DECLARE @MinistryName nvarchar(100);
        SELECT @MinistryName = g.Name
        FROM Parish.vw_Ministry AS g
             INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId AND p.IsDeleted = 0
        WHERE g.Id = @MinistryId AND g.Kind = @Kind AND g.Kind IN (@AssociationKind, @CommunityKind) AND g.ParishId = @ParishId
          AND g.IsDeleted = 0 AND g.IsActive = 1;

        IF @MinistryName IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1
                   FROM Parish.vw_MinistryMember AS m
                        LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId AND pm.IsDeleted = 0
                        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                   WHERE m.MinistryId = @MinistryId AND m.Kind = @Kind AND m.IsDeleted = 0 AND m.Status = 1
                     AND (m.UserId = @UserId OR pm.UserId = @UserId OR rp.UserId = @UserId))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.MinistryInterest WHERE UserId = @UserId AND Kind = @Kind AND MinistryId = @MinistryId)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        -- The first active leader of the ministry who signs in (never the person); NULL sends the message to the parish office.
        DECLARE @LeaderUserId int;
        SELECT TOP (1) @LeaderUserId = mu.Id
        FROM Parish.vw_MinistryMember AS m
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             INNER JOIN dbo.UserDetails AS mu ON mu.Id = COALESCE(m.UserId, CASE WHEN pm.IsDeleted = 0 THEN pm.UserId END, rp.UserId)
                                              AND mu.IsDeleted = 0 AND mu.IsActive = 1 AND mu.Id <> @UserId
        WHERE m.MinistryId = @MinistryId AND m.Kind = @Kind AND m.IsDeleted = 0 AND m.Status = 1 AND m.ManagementRoleId = @DirectorRoleId
        ORDER BY m.Id;

        DECLARE @Subject nvarchar(150) = LEFT(N'Interested in ' + @MinistryName, 150);
        DECLARE @Body nvarchar(2000) = ISNULL(NULLIF(LTRIM(RTRIM(@Note)), N''), N'I would like to learn more about ' + @MinistryName + N'.');
        DECLARE @ConversationId int, @NewId int;

        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO Parish.Conversation (ParishId, MemberUserId, RecipientUserId, Subject, CreatedAt, LastMessageAt)
            VALUES (@ParishId, @UserId, @LeaderUserId, @Subject, @Now, @Now);
            SET @ConversationId = CAST(SCOPE_IDENTITY() AS int);
            INSERT INTO Parish.ConversationMessage (ConversationId, FromUserId, Body, CreatedAt) VALUES (@ConversationId, @UserId, @Body, @Now);
            IF @LeaderUserId IS NOT NULL
                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                VALUES (@ParishId, @LeaderUserId, @UserId, LEFT(N'New message: ' + @Subject, 200), LEFT(@Body, 2000), N'/communication-center');
            INSERT INTO Parish.MinistryInterest (ParishId, Kind, MinistryId, UserId, Note, ConversationId, CreatedAt)
            VALUES (@ParishId, @Kind, @MinistryId, @UserId, NULLIF(LTRIM(RTRIM(@Note)), N''), @ConversationId, @Now);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            -- Two sends at once: the unique index refuses the second, and its message is rolled back with it.
            IF ERROR_NUMBER() IN (2601, 2627) BEGIN SELECT -1 AS Result; RETURN; END;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_MinistryInterest_Manage: unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_CommunityDirectory_Get
    @ActionId        int,
    @ParishId        int,
    @Kind            tinyint        = NULL,
    @Letter          nchar(1)       = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0,
    @UserId          int            = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                                ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    DECLARE @LetterPattern nvarchar(2) = CASE WHEN @Letter LIKE N'[A-Za-z]' THEN @Letter + N'%' END;
    DECLARE @DirectorRoleId int = 1, @CouncilKind tinyint = 2, @PastorRoleId int = 6, @ParishPriestLabel nvarchar(50) = N'Parish Priest',
            @MeetingCount int = 6, @Now datetime2 = SYSUTCDATETIME();
    DECLARE @HeadRoleCategoryId int = 1, @DeputyHeadRoleCategoryId int = 2;
    DECLARE @SonRelationshipId int = 8, @DaughterRelationshipId int = 10;
    DECLARE @LiveParish bit = CASE WHEN EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;
    SET @SortDescending = ISNULL(@SortDescending, 0);

    IF @ActionId = 1
    BEGIN
        SELECT (SELECT COUNT(1) FROM Parish.Family AS f INNER JOIN Parish.FamilyDirectoryListing AS dl ON dl.FamilyId = f.Id AND dl.IsListed = 1
                WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND @LiveParish = 1) AS FamilyCount,
               (SELECT COUNT(1) FROM Parish.Member AS m INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
                     INNER JOIN Parish.FamilyDirectoryListing AS dl ON dl.FamilyId = f.Id AND dl.IsListed = 1
                WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND m.IsDeleted = 0 AND m.IsArchived = 0 AND @LiveParish = 1) AS MemberCount,
               (SELECT COUNT(1) FROM Parish.Staff AS s INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
                WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsArchived = 0 AND u.IsDeleted = 0 AND @LiveParish = 1) AS StaffCount,
               (SELECT COUNT(1) FROM Parish.Association AS a WHERE a.ParishId = @ParishId AND a.IsDeleted = 0 AND @LiveParish = 1) AS AssociationCount,
               (SELECT COUNT(1) FROM Parish.Council AS c WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 AND @LiveParish = 1) AS CouncilCount,
               (SELECT COUNT(1) FROM Parish.Community AS c WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 AND @LiveParish = 1) AS CommunityCount;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        -- Script 866: only the households that chose to be listed, with only the details each one shares, for every viewer (staff included).
        DECLARE @Families TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Families (Id)
        SELECT f.Id
        FROM Parish.Family AS f
             INNER JOIN Parish.FamilyDirectoryListing AS dl ON dl.FamilyId = f.Id AND dl.IsListed = 1
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND @LiveParish = 1
          AND (@LetterPattern IS NULL OR f.Name LIKE @LetterPattern)
          AND (@SearchPattern IS NULL OR f.Name LIKE @SearchPattern OR (dl.ShowPhone = 1 AND f.HomePhone LIKE @SearchPattern) OR (dl.ShowEmail = 1 AND f.Email LIKE @SearchPattern)
               OR f.City LIKE @SearchPattern OR ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N'') LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN f.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN f.Code END DESC,
                 CASE WHEN @SortBy = N'headName' AND @SortDescending = 0 THEN h.LastName END ASC,
                 CASE WHEN @SortBy = N'headName' AND @SortDescending = 1 THEN h.LastName END DESC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN f.City END ASC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN f.City END DESC,
                 CASE WHEN @SortBy = N'memberCount' AND @SortDescending = 0 THEN (SELECT COUNT(1) FROM Parish.Member AS sc WHERE sc.FamilyId = f.Id AND sc.IsDeleted = 0 AND sc.IsArchived = 0) END ASC,
                 CASE WHEN @SortBy = N'memberCount' AND @SortDescending = 1 THEN (SELECT COUNT(1) FROM Parish.Member AS sc WHERE sc.FamilyId = f.Id AND sc.IsDeleted = 0 AND sc.IsArchived = 0) END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN f.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN f.IsActive END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN f.Name END DESC,
                 f.Name ASC,
                 f.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT f.Id, f.Code, f.Name, NULLIF(LTRIM(RTRIM(ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N''))), N',') AS HeadName,
               (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount,
               CASE WHEN dl.ShowPhone = 1 THEN f.HomePhone END AS HomePhone,
               CASE WHEN dl.ShowEmail = 1 THEN f.Email END AS Email,
               CASE WHEN dl.ShowAddress = 1 THEN NULLIF(LTRIM(RTRIM(ISNULL(f.AddressLine1, N'') + ISNULL(N' ' + f.AddressLine2, N''))), N'') END AS StreetAddress,
               f.City, st.Name AS StateName, f.IsActive,
               CASE WHEN dl.ShowChildren = 1 THEN (SELECT STRING_AGG(c.FirstName, N', ') WITHIN GROUP (ORDER BY c.DateOfBirth, c.Id)
                                                   FROM Parish.Member AS c
                                                   WHERE c.FamilyId = f.Id AND c.IsDeleted = 0 AND c.IsArchived = 0
                                                     AND c.RelationshipTypeId IN (@SonRelationshipId, @DaughterRelationshipId)) END AS ChildrenNames,
               CASE WHEN dl.ShowMinistries = 1 THEN (SELECT STRING_AGG(x.Name, N', ') WITHIN GROUP (ORDER BY x.Name)
                                                     FROM (SELECT DISTINCT g.Name
                                                           FROM Parish.Member AS fm
                                                                INNER JOIN Parish.vw_MinistryMember AS mm ON mm.MemberId = fm.Id AND mm.IsDeleted = 0 AND mm.Status = 1
                                                                INNER JOIN Parish.vw_Ministry AS g ON g.Id = mm.MinistryId AND g.Kind = mm.Kind AND g.IsDeleted = 0 AND g.IsActive = 1
                                                           WHERE fm.FamilyId = f.Id AND fm.IsDeleted = 0 AND fm.IsArchived = 0) AS x) END AS MinistryNames,
               CAST(CASE WHEN me.FamilyId IS NULL THEN 0 ELSE 1 END AS bit) AS IsMine,
               CASE WHEN dl.AllowMessages = 1 AND me.FamilyId IS NULL
                    THEN (SELECT TOP (1) u.Id
                          FROM Parish.Member AS fm
                               INNER JOIN dbo.UserDetails AS u ON u.Id = fm.UserId AND u.IsDeleted = 0 AND u.IsActive = 1
                          WHERE fm.FamilyId = f.Id AND fm.IsDeleted = 0 AND fm.IsArchived = 0
                          ORDER BY CASE WHEN fm.Id = f.HeadMemberId THEN 0 ELSE 1 END, fm.Id) END AS MessageUserId
        FROM @Families AS pg
             INNER JOIN Parish.Family AS f ON f.Id = pg.Id
             INNER JOIN Parish.FamilyDirectoryListing AS dl ON dl.FamilyId = f.Id
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
             LEFT JOIN dbo.State AS st ON st.Id = f.StateId
             OUTER APPLY (SELECT TOP (1) my.FamilyId FROM Parish.Member AS my WHERE my.FamilyId = f.Id AND my.UserId = @UserId AND my.IsDeleted = 0) AS me
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
             INNER JOIN Parish.FamilyDirectoryListing AS dl ON dl.FamilyId = f.Id AND dl.IsListed = 1
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND @LiveParish = 1
          AND (@LetterPattern IS NULL OR f.Name LIKE @LetterPattern)
          AND (@SearchPattern IS NULL OR f.Name LIKE @SearchPattern OR (dl.ShowPhone = 1 AND f.HomePhone LIKE @SearchPattern) OR (dl.ShowEmail = 1 AND f.Email LIKE @SearchPattern)
               OR f.City LIKE @SearchPattern OR ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N'') LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DECLARE @Staff TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, UserId int NOT NULL);

        INSERT INTO @Staff (UserId)
        SELECT s.UserId
        FROM Parish.Staff AS s
             INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
             LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsArchived = 0 AND u.IsDeleted = 0 AND @LiveParish = 1
          AND (@SearchPattern IS NULL OR s.Code LIKE @SearchPattern OR ISNULL(u.LastName, N'') + N', ' + ISNULL(u.FirstName, N'') LIKE @SearchPattern
               OR r.Name LIKE @SearchPattern OR ISNULL(s.ContactEmail, u.Email) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN s.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN s.Code END DESC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 0 THEN r.Name END ASC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 1 THEN r.Name END DESC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN ISNULL(s.ContactEmail, u.Email) END ASC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN ISNULL(s.ContactEmail, u.Email) END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN u.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN u.IsActive END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN u.FirstName END DESC,
                 u.LastName ASC,
                 u.FirstName ASC,
                 s.UserId ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT s.UserId, s.Code, LTRIM(RTRIM(ISNULL(u.LastName, N'') + N', ' + ISNULL(u.FirstName, N''))) AS Name,
               LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))) AS FullName, r.Name AS RoleName,
               ISNULL(s.ContactEmail, u.Email) AS Email, u.IsActive,
               CASE WHEN u.IsActive = 1 AND s.UserId <> ISNULL(@UserId, 0) THEN s.UserId END AS MessageUserId
        FROM @Staff AS pg
             INNER JOIN Parish.Staff AS s ON s.UserId = pg.UserId
             INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
             LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Staff AS s
             INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
             LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsArchived = 0 AND u.IsDeleted = 0 AND @LiveParish = 1
          AND (@SearchPattern IS NULL OR s.Code LIKE @SearchPattern OR ISNULL(u.LastName, N'') + N', ' + ISNULL(u.FirstName, N'') LIKE @SearchPattern
               OR r.Name LIKE @SearchPattern OR ISNULL(s.ContactEmail, u.Email) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        DECLARE @Ministries TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Ministries (Id)
        SELECT g.Id
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0 AND @LiveParish = 1
          AND (@SearchPattern IS NULL OR g.Name LIKE @SearchPattern OR g.Description LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN g.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN g.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'memberCount' AND @SortDescending = 0 THEN (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.Kind = g.Kind AND sm.IsDeleted = 0 AND sm.Status = 1) END ASC,
                 CASE WHEN @SortBy = N'memberCount' AND @SortDescending = 1 THEN (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.Kind = g.Kind AND sm.IsDeleted = 0 AND sm.Status = 1) END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN g.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN g.IsActive END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                 g.Name ASC,
                 g.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT g.Id, g.Kind, g.Name, g.Description, g.EstablishedOn, g.IsActive,
               (SELECT STRING_AGG(COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName), N'; ')
                FROM Parish.vw_MinistryMember AS m
                     LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                WHERE m.MinistryId = g.Id AND m.Kind = g.Kind AND m.IsDeleted = 0 AND m.Status = 1 AND m.ManagementRoleId = @DirectorRoleId) AS LeaderNames,
               (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS m WHERE m.MinistryId = g.Id AND m.Kind = g.Kind AND m.IsDeleted = 0 AND m.Status = 1) AS MemberCount,
               -- Script 880: the signed-in user serves in the ministry, or has already told it of an interest ("I'm Interested").
               CAST(CASE WHEN @UserId IS NOT NULL AND EXISTS (SELECT 1
                                                              FROM Parish.vw_MinistryMember AS m
                                                                   LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId AND pm.IsDeleted = 0
                                                                   LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                                                              WHERE m.MinistryId = g.Id AND m.Kind = g.Kind AND m.IsDeleted = 0 AND m.Status = 1
                                                                AND (m.UserId = @UserId OR pm.UserId = @UserId OR rp.UserId = @UserId))
                         THEN 1 ELSE 0 END AS bit) AS IsMine,
               CAST(CASE WHEN @UserId IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.MinistryInterest AS mi WHERE mi.UserId = @UserId AND mi.Kind = g.Kind AND mi.MinistryId = g.Id)
                         THEN 1 ELSE 0 END AS bit) AS InterestSent
        FROM @Ministries AS pg
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = pg.Id AND g.Kind = @Kind
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0 AND @LiveParish = 1
          AND (@SearchPattern IS NULL OR g.Name LIKE @SearchPattern OR g.Description LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT p.Id, p.Name, p.Patron, d.Name AS DioceseName, v.Name AS VicariateName, p.AddressLine1, p.AddressLine2, p.City, s.Name AS StateName, p.ZipCode,
               p.Landline, p.Mobile, p.Email, p.Website
        FROM dbo.Parish AS p
             INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
             LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId AND v.IsDeleted = 0
             LEFT JOIN dbo.State AS s ON s.Id = p.StateId
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;

        -- The parish priest first, then the clergy by role and name; names and roles only.
        SELECT x.UserId AS Id, x.Name, CASE WHEN x.IsParishPriest = 1 THEN @ParishPriestLabel ELSE r.Name END AS RoleName,
               CASE WHEN x.IsActive = 1 AND x.UserId <> ISNULL(@UserId, 0) THEN x.UserId END AS MessageUserId
        FROM (SELECT pa.Id AS UserId, LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS Name, @PastorRoleId AS RoleId, CAST(1 AS bit) AS IsParishPriest, pa.IsActive
              FROM dbo.Parish AS p
                   INNER JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId AND pa.IsDeleted = 0
              WHERE p.Id = @ParishId AND p.IsDeleted = 0
              UNION ALL
              SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), pc.RoleId, CAST(0 AS bit), u.IsActive
              FROM dbo.ParishClergy AS pc
                   INNER JOIN dbo.UserDetails AS u ON u.Id = pc.UserId AND u.IsDeleted = 0
              WHERE pc.ParishId = @ParishId AND @LiveParish = 1) AS x
             INNER JOIN dbo.Role AS r ON r.Id = x.RoleId
        ORDER BY x.IsParishPriest DESC, x.RoleId, x.Name, x.UserId;

        -- The recurring Mass times (no date), one row per time.
        SELECT mt.Id, t.Name AS TypeName,
               (SELECT STRING_AGG(md.Name, N', ') WITHIN GROUP (ORDER BY md.Id) FROM Parish.MassScheduleDay AS sd INNER JOIN Parish.MassDay AS md ON md.Id = sd.DayId
                WHERE sd.ScheduleId = ms.Id) AS Days,
               mt.StartsAt, mp.Name AS PlaceName, l.Name AS LanguageName, mt.Note
        FROM Parish.MassSchedule AS ms
             INNER JOIN Parish.MassType AS t ON t.Id = ms.TypeId
             INNER JOIN Parish.MassScheduleTime AS mt ON mt.ScheduleId = ms.Id
             INNER JOIN Parish.MassPlace AS mp ON mp.Id = mt.PlaceId
             INNER JOIN dbo.Language AS l ON l.Id = mt.LanguageId
        WHERE ms.ParishId = @ParishId AND ms.IsDeleted = 0 AND ms.ScheduleDate IS NULL AND @LiveParish = 1
        ORDER BY ms.TypeId, (SELECT MIN(sd.DayId) FROM Parish.MassScheduleDay AS sd WHERE sd.ScheduleId = ms.Id), mt.StartsAt, ms.Id, mt.RowNo;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT c.Id, c.Name, c.Description, c.EstablishedOn
        FROM Parish.vw_Ministry AS c
        WHERE c.ParishId = @ParishId AND c.Kind = @CouncilKind AND c.IsDeleted = 0 AND c.IsActive = 1 AND @LiveParish = 1
        ORDER BY c.Name, c.Id;

        SELECT m.Id, m.MinistryId AS CouncilId,
               COALESCE(pm.FirstName + N' ' + pm.LastName, rp.FirstName + N' ' + rp.LastName, u.FirstName + N' ' + u.LastName) AS Name,
               mr.Name AS RoleName, m.DateFrom, m.DateTo, mu.Id AS MessageUserId
        FROM Parish.vw_Ministry AS c
             INNER JOIN Parish.vw_MinistryMember AS m ON m.MinistryId = c.Id AND m.Kind = c.Kind AND m.IsDeleted = 0 AND m.Status = 1
             LEFT JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
             LEFT JOIN dbo.UserDetails AS mu ON mu.Id = COALESCE(m.UserId, CASE WHEN pm.IsDeleted = 0 THEN pm.UserId END, rp.UserId)
                                              AND mu.IsDeleted = 0 AND mu.IsActive = 1 AND mu.Id <> ISNULL(@UserId, 0)
        WHERE c.ParishId = @ParishId AND c.Kind = @CouncilKind AND c.IsDeleted = 0 AND c.IsActive = 1 AND @LiveParish = 1
        ORDER BY c.Name, c.Id, ISNULL(mr.SortOrder, 255), COALESCE(pm.LastName, rp.LastName, u.LastName), m.Id;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        SELECT x.Id, x.CouncilName, x.Name, x.Venue, x.StartsAt, x.IsUpcoming
        FROM (SELECT u.Id, u.CouncilName, u.Name, u.Venue, u.StartsAt, u.IsUpcoming
              FROM (SELECT TOP (@MeetingCount) mt.Id, c.Name AS CouncilName, mt.Name, mt.Venue, mt.StartsAt, CAST(1 AS bit) AS IsUpcoming
                    FROM Parish.Meeting AS mt
                         INNER JOIN Parish.Council AS c ON c.Id = mt.MinistryId AND c.IsDeleted = 0
                    WHERE c.ParishId = @ParishId AND mt.IsDeleted = 0 AND mt.StartsAt >= @Now AND @LiveParish = 1
                    ORDER BY mt.StartsAt, mt.Id) AS u
              UNION ALL
              SELECT p.Id, p.CouncilName, p.Name, p.Venue, p.StartsAt, p.IsUpcoming
              FROM (SELECT TOP (@MeetingCount) mt.Id, c.Name AS CouncilName, mt.Name, mt.Venue, mt.StartsAt, CAST(0 AS bit) AS IsUpcoming
                    FROM Parish.Meeting AS mt
                         INNER JOIN Parish.Council AS c ON c.Id = mt.MinistryId AND c.IsDeleted = 0
                    WHERE c.ParishId = @ParishId AND mt.IsDeleted = 0 AND mt.StartsAt < @Now AND @LiveParish = 1
                    ORDER BY mt.StartsAt DESC, mt.Id DESC) AS p) AS x
        ORDER BY x.IsUpcoming DESC, CASE WHEN x.IsUpcoming = 1 THEN x.StartsAt END ASC, x.StartsAt DESC, x.Id;
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @Schools TABLE (Id int NOT NULL PRIMARY KEY);

        -- Script 867: the classes of the signed-in user's own children (sons and daughters of the user's family, not archived) by the name of their Program
        -- (Parish.Member.ProgramId -> Parish.Program.Name), trimmed; matched to the class a school typed for a teacher (InstitutionStaff.RoleNote).
        DECLARE @ChildClasses TABLE (ClassName nvarchar(200) NOT NULL, FirstName nvarchar(200) NOT NULL);
        INSERT INTO @ChildClasses (ClassName, FirstName)
        SELECT LTRIM(RTRIM(pr.Name)), c.FirstName
        FROM Parish.Member AS c
             INNER JOIN Parish.Program AS pr ON pr.Id = c.ProgramId
        WHERE c.FamilyId IN (SELECT my.FamilyId FROM Parish.Member AS my WHERE my.UserId = @UserId AND my.IsDeleted = 0 AND my.IsArchived = 0)
          AND c.IsDeleted = 0 AND c.IsArchived = 0 AND c.RelationshipTypeId IN (@SonRelationshipId, @DaughterRelationshipId)
          AND @UserId IS NOT NULL;

        INSERT INTO @Schools (Id)
        SELECT i.Id
        FROM dbo.Institution AS i
        WHERE i.IsDeleted = 0 AND i.IsActive = 1 AND i.InstitutionTypeId IN (1, 2) AND @LiveParish = 1
          AND (i.LocatedInParishId = @ParishId OR i.SponsorParishId = @ParishId
               OR EXISTS (SELECT 1 FROM dbo.InstitutionParish AS ip WHERE ip.InstitutionId = i.Id AND ip.ParishId = @ParishId AND ip.IsDeleted = 0 AND ip.EndedOn IS NULL));

        SELECT i.Id, i.Name, t.Name AS TypeName, i.AddressLine1, i.AddressLine2, i.City, s.Name AS StateName, i.ZipCode, i.Phone, i.Email, i.Website
        FROM @Schools AS k
             INNER JOIN dbo.Institution AS i ON i.Id = k.Id
             INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
             LEFT JOIN dbo.State AS s ON s.Id = i.StateId
        ORDER BY i.Name, i.Id;

        SELECT st.Id, st.InstitutionId, LTRIM(RTRIM(ISNULL(st.FirstName, N'') + N' ' + ISNULL(st.LastName, N''))) AS Name, jr.Name AS RoleName,
               NULLIF(LTRIM(RTRIM(st.RoleNote)), N'') AS RoleNote, CAST(CASE WHEN jr.RoleCategoryId IN (@HeadRoleCategoryId, @DeputyHeadRoleCategoryId) THEN 1 ELSE 0 END AS bit) AS IsLeader,
               st.Email, st.Phone, mu.Id AS MessageUserId,
               (SELECT STRING_AGG(cc.FirstName, N', ') WITHIN GROUP (ORDER BY cc.FirstName) FROM @ChildClasses AS cc WHERE cc.ClassName = LTRIM(RTRIM(st.RoleNote))) AS ChildNames
        FROM @Schools AS k
             INNER JOIN dbo.InstitutionStaff AS st ON st.InstitutionId = k.Id AND st.IsDeleted = 0 AND st.IsActive = 1
             LEFT JOIN Institution.JobRole AS jr ON jr.Id = st.JobRoleId
             LEFT JOIN Parish.Member AS pm ON pm.Id = st.MemberId AND pm.IsDeleted = 0
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = st.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS mu ON mu.Id = COALESCE(st.UserId, pm.UserId, rp.UserId) AND mu.IsDeleted = 0 AND mu.IsActive = 1 AND mu.Id <> ISNULL(@UserId, 0)
        ORDER BY st.InstitutionId, CASE WHEN jr.RoleCategoryId IN (@HeadRoleCategoryId, @DeputyHeadRoleCategoryId) THEN 0 ELSE 1 END,
                 CASE WHEN EXISTS (SELECT 1 FROM @ChildClasses AS cc WHERE cc.ClassName = LTRIM(RTRIM(st.RoleNote))) THEN 0 ELSE 1 END,
                 ISNULL(jr.DisplayOrder, 32767), st.RoleNote, st.LastName, st.FirstName, st.Id;
        RETURN;
    END

    IF @ActionId = 9
    BEGIN
        DECLARE @Hits TABLE (ResultType varchar(20) NOT NULL, Id int NOT NULL, Name nvarchar(300) NOT NULL, Detail nvarchar(300) NULL);

        IF @SearchPattern IS NOT NULL AND @LiveParish = 1
        BEGIN
            INSERT INTO @Hits (ResultType, Id, Name, Detail)
            SELECT 'family', f.Id, f.Name, NULLIF(LTRIM(RTRIM(ISNULL(h.FirstName, N'') + N' ' + ISNULL(h.LastName, N''))), N'')
            FROM Parish.Family AS f
                 LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
            WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
              AND EXISTS (SELECT 1 FROM Parish.FamilyDirectoryListing AS dl WHERE dl.FamilyId = f.Id AND dl.IsListed = 1)
              AND (f.Name LIKE @SearchPattern OR ISNULL(h.FirstName, N'') + N' ' + ISNULL(h.LastName, N'') LIKE @SearchPattern);

            INSERT INTO @Hits (ResultType, Id, Name, Detail)
            SELECT 'staff', s.UserId, LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))), r.Name
            FROM Parish.Staff AS s
                 INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId AND u.IsDeleted = 0
                 LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsArchived = 0
              AND (ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'') LIKE @SearchPattern OR r.Name LIKE @SearchPattern);

            INSERT INTO @Hits (ResultType, Id, Name, Detail)
            SELECT CASE g.Kind WHEN 1 THEN 'association' WHEN 2 THEN 'council' ELSE 'community' END, g.Id, g.Name, g.Description
            FROM Parish.vw_Ministry AS g
            WHERE g.ParishId = @ParishId AND g.IsDeleted = 0 AND (g.Name LIKE @SearchPattern OR g.Description LIKE @SearchPattern);
        END

        SELECT h.ResultType, h.Id, h.Name, h.Detail
        FROM @Hits AS h
        ORDER BY h.Name, h.ResultType, h.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Hits;
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        SELECT DISTINCT UPPER(LEFT(f.Name, 1)) AS Letter
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND @LiveParish = 1 AND f.Name LIKE N'[A-Za-z]%'
          AND EXISTS (SELECT 1 FROM Parish.FamilyDirectoryListing AS dl WHERE dl.FamilyId = f.Id AND dl.IsListed = 1)
        ORDER BY Letter;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_CommunityDirectory_Get: unknown ActionId.', 1;
END
GO
