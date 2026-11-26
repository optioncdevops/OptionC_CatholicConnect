-- Parish ministry, activity and meeting lists: the search box matches every column the grid shows, not only the start of the title or the name.
-- Procedures (ActionId 5, list): usp_Ministry_Manage (the ministry, association, council and community lists), usp_Activity_Manage, usp_Meeting_Manage; usp_MyMinistry_Get (ActionId 3 activities and 4 meetings of My Ministries).
-- @Search now matches, anywhere in the text and in any case (same method as script 168, wildcards of the typed text escaped):
--   Ministry: name, establishment date (MM/DD/YYYY), director names ("Last, First" as the grid prints them), active member count, status text (Active / Inactive).
--   Activity (and the activities of My Ministries): title, date and start time (MM/DD/YYYY h:mm AM), headed by (every organizer, as the grid prints them), status text (Planned ... Cancelled, Yet To Start),
--   and for My Ministries also sponsored by and expenses (as the grid shows them, 1,234.50).
--   Meeting (and the meetings of My Ministries): name, start and end date and time, venue, attendees; the Meetings list also the action item count and the attachment count it shows.
-- The page and the count use the same predicate. Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in scripts 100 and 101.
-- The parish scope, the parent (ministry, community) and the IsDeleted filters stay first, so the scan stays bounded to one parish or one ministry.
-- Cost: a contains-match cannot use an index seek; these lists are some tens to some hundreds of rows per parish or ministry, so the cost is small. Check the plan on realistic volume.
-- Depends on: 100_Parish_MinistryTables.sql (ministry, activity, meeting), 101_Parish_MyMinistryEdit.sql (my ministries). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_Ministry_Manage
    @ActionId       int,
    @ParishId       int,
    @Kind           tinyint,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @EstablishedOn  date          = NULL,
    @IsActive       bit           = 1,
    @Vision         nvarchar(500) = NULL,
    @Mission        nvarchar(500) = NULL,
    @Description    nvarchar(500) = NULL,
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

    DECLARE @DirectorRoleId int = 1;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.vw_Ministry WHERE Id = @Id AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.vw_Ministry WHERE ParishId = @ParishId AND Kind = @Kind AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @NewId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The id comes from the key table of the three kinds, so a ministry id names one council, association or community.
            INSERT INTO Parish.MinistryKey (Kind) VALUES (@Kind);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            IF @Kind = 1
                INSERT INTO Parish.Association (Id, ParishId, Name, EstablishedOn, IsActive, Vision, Mission, Description, CreatedBy)
                VALUES (@NewId, @ParishId, @Name, @EstablishedOn, @IsActive, @Vision, @Mission, @Description, @CreatedBy);
            ELSE IF @Kind = 2
                INSERT INTO Parish.Council (Id, ParishId, Name, EstablishedOn, IsActive, Vision, Mission, Description, CreatedBy)
                VALUES (@NewId, @ParishId, @Name, @EstablishedOn, @IsActive, @Vision, @Mission, @Description, @CreatedBy);
            ELSE
                INSERT INTO Parish.Community (Id, ParishId, Name, EstablishedOn, IsActive, Vision, Mission, Description, CreatedBy)
                VALUES (@NewId, @ParishId, @Name, @EstablishedOn, @IsActive, @Vision, @Mission, @Description, @CreatedBy);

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

    IF @ActionId = 2
    BEGIN
        DECLARE @Updated int = 0;
        IF @Kind = 1
        BEGIN
            UPDATE Parish.Association
            SET Name = @Name, EstablishedOn = @EstablishedOn, IsActive = @IsActive, Vision = @Vision, Mission = @Mission, Description = @Description,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            SET @Updated = @@ROWCOUNT;
        END
        ELSE IF @Kind = 2
        BEGIN
            UPDATE Parish.Council
            SET Name = @Name, EstablishedOn = @EstablishedOn, IsActive = @IsActive, Vision = @Vision, Mission = @Mission, Description = @Description,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            SET @Updated = @@ROWCOUNT;
        END
        ELSE IF @Kind = 4
        BEGIN
            UPDATE Parish.Community
            SET Name = @Name, EstablishedOn = @EstablishedOn, IsActive = @IsActive, Vision = @Vision, Mission = @Mission, Description = @Description,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            SET @Updated = @@ROWCOUNT;
        END

        SELECT @Updated AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.vw_Ministry WHERE Id = @Id AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @Kind = 1
            BEGIN
                UPDATE Parish.AssociationMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE AssociationId = @Id AND IsDeleted = 0;
                UPDATE Parish.Association SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            END
            ELSE IF @Kind = 2
            BEGIN
                UPDATE Parish.CouncilMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE CouncilId = @Id AND IsDeleted = 0;
                UPDATE Parish.Council SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            END
            ELSE
            BEGIN
                UPDATE Parish.CommunityMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE CommunityId = @Id AND IsDeleted = 0;
                UPDATE Parish.Community SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            END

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

    IF @ActionId = 4
    BEGIN
        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive, g.Vision, g.Mission, g.Description,
               (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS m WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount
        FROM Parish.vw_Ministry AS g
        WHERE g.Id = @Id AND g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT g.Id
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0
          AND (@SearchPattern IS NULL OR g.Name LIKE @SearchPattern OR CONVERT(varchar(10), g.EstablishedOn, 101) LIKE @SearchPattern OR CASE WHEN g.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.vw_MinistryMember AS sm LEFT JOIN Parish.Member AS pm ON pm.Id = sm.MemberId LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = sm.ReligiousPersonId LEFT JOIN dbo.UserDetails AS u ON u.Id = sm.UserId WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1 AND sm.ManagementRoleId = @DirectorRoleId AND COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.vw_MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1) AS nvarchar(20)) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN g.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN g.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN g.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN g.IsActive END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                 g.Name ASC,
                 g.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive,
               (SELECT STRING_AGG(COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName), N'; ')
                FROM Parish.vw_MinistryMember AS m
                     LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1 AND m.ManagementRoleId = @DirectorRoleId) AS DirectorNames,
               (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS m WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount
        FROM @Page AS pg
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0
          AND (@SearchPattern IS NULL OR g.Name LIKE @SearchPattern OR CONVERT(varchar(10), g.EstablishedOn, 101) LIKE @SearchPattern OR CASE WHEN g.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.vw_MinistryMember AS sm LEFT JOIN Parish.Member AS pm ON pm.Id = sm.MemberId LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = sm.ReligiousPersonId LEFT JOIN dbo.UserDetails AS u ON u.Id = sm.UserId WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1 AND sm.ManagementRoleId = @DirectorRoleId AND COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.vw_MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1) AS nvarchar(20)) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT Id, Name FROM dbo.ManagementRole WHERE IsActive = 1 ORDER BY SortOrder, Id;
        SELECT r.Id, r.Name FROM dbo.Role AS r WHERE r.Id IN (6, 8, 9, 10) ORDER BY CASE r.Id WHEN 10 THEN 1 WHEN 6 THEN 2 WHEN 8 THEN 3 ELSE 4 END;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Ministry_Manage: unknown @ActionId.', 1;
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
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Church tinyint = 0, @BaseCommunityKind tinyint = 5, @ProgramKind tinyint = 6, @ActiveMember tinyint = 1;

    IF @ActionId = 7
    BEGIN
        SELECT a.Id, a.ParentKind, a.ParentId,
               CASE a.ParentKind WHEN 0 THEN p.Name WHEN 5 THEN b.Name WHEN 6 THEN g.Name ELSE m.Name END AS ParentName,
               a.Title, a.StartsAt, a.Status
        FROM Parish.Activity AS a
             INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId
             LEFT JOIN Parish.vw_Ministry AS m ON a.ParentKind IN (1, 2, 4) AND m.Id = a.ParentId AND m.IsDeleted = 0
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
        SELECT @ParentName = Name, @ParentEstablishedOn = EstablishedOn, @ParentActive = IsActive FROM Parish.vw_Ministry WHERE Id = @ParentId AND ParishId = @ParishId AND Kind = @ParentKind AND IsDeleted = 0;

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
                   WHERE NOT ((@ParentKind IN (0, 6) AND EXISTS (SELECT 1 FROM Parish.vw_Ministry AS m WHERE m.Id = o.Id AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1))
                              OR (@ParentKind IN (1, 2, 4) AND EXISTS (SELECT 1 FROM Parish.vw_MinistryMember AS mm WHERE mm.Id = o.Id AND mm.MinistryId = @ParentId AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember))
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
             LEFT JOIN Parish.vw_Ministry AS m ON m.Id = o.MinistryId
             LEFT JOIN Parish.vw_MinistryMember AS mm ON mm.Id = o.MinistryMemberId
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
          AND (@SearchPattern IS NULL OR a.Title LIKE @SearchPattern OR CONVERT(varchar(10), a.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, a.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, a.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, a.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, a.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CASE a.Status WHEN 1 THEN N'Planned' WHEN 2 THEN N'Pending' WHEN 3 THEN N'In Progress' WHEN 4 THEN N'Completed' WHEN 5 THEN N'Postponed' WHEN 6 THEN N'Cancelled' ELSE N'Yet To Start' END LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.ActivityOrganizer AS o LEFT JOIN Parish.vw_Ministry AS gm ON gm.Id = o.MinistryId LEFT JOIN Parish.vw_MinistryMember AS mm ON mm.Id = o.MinistryMemberId LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId LEFT JOIN Parish.Member AS pm ON pm.Id = o.MemberId WHERE o.ActivityId = a.Id AND COALESCE(gm.Name, mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName, pm.LastName + N', ' + pm.FirstName) LIKE @SearchPattern))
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
                     LEFT JOIN Parish.vw_Ministry AS m ON m.Id = o.MinistryId
                     LEFT JOIN Parish.vw_MinistryMember AS mm ON mm.Id = o.MinistryMemberId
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
          AND (@SearchPattern IS NULL OR a.Title LIKE @SearchPattern OR CONVERT(varchar(10), a.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, a.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, a.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, a.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, a.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CASE a.Status WHEN 1 THEN N'Planned' WHEN 2 THEN N'Pending' WHEN 3 THEN N'In Progress' WHEN 4 THEN N'Completed' WHEN 5 THEN N'Postponed' WHEN 6 THEN N'Cancelled' ELSE N'Yet To Start' END LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.ActivityOrganizer AS o LEFT JOIN Parish.vw_Ministry AS gm ON gm.Id = o.MinistryId LEFT JOIN Parish.vw_MinistryMember AS mm ON mm.Id = o.MinistryMemberId LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId LEFT JOIN Parish.Member AS pm ON pm.Id = o.MemberId WHERE o.ActivityId = a.Id AND COALESCE(gm.Name, mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName, pm.LastName + N', ' + pm.FirstName) LIKE @SearchPattern))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT @ParentName AS Name, @ParentEstablishedOn AS EstablishedOn, @ParentActive AS IsActive WHERE @ParentName IS NOT NULL;

        IF @ParentName IS NULL
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(210)) AS Name;
        ELSE IF @ParentKind IN (0, 6)
            SELECT m.Id, m.Name FROM Parish.vw_Ministry AS m WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 ORDER BY m.Name, m.Id;
        ELSE IF @ParentKind = 5
            SELECT pm.Id, pm.LastName + N', ' + pm.FirstName AS Name
            FROM Parish.Family AS f
                 INNER JOIN Parish.Member AS pm ON pm.FamilyId = f.Id
            WHERE f.BaseCommunityId = @ParentId AND f.IsDeleted = 0 AND pm.IsDeleted = 0 AND pm.IsArchived = 0
            ORDER BY pm.LastName, pm.FirstName, pm.Id;
        ELSE
            SELECT mm.Id, COALESCE(mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) + N' (' + r.Name + N')' AS Name
            FROM Parish.vw_MinistryMember AS mm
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

CREATE OR ALTER PROCEDURE Parish.usp_Meeting_Manage
    @ActionId         int,
    @ParishId         int,
    @Kind             tinyint,
    @MinistryId       int                          = NULL,
    @Id               int                          = NULL,
    @Name             nvarchar(100)                = NULL,
    @Venue            nvarchar(100)                = NULL,
    @Attendees        smallint                     = NULL,
    @StartsAt         datetime2(0)                 = NULL,
    @EndsAt           datetime2(0)                 = NULL,
    @Agenda           nvarchar(max)                = NULL,
    @Proceedings      nvarchar(max)                = NULL,
    @Remarks          nvarchar(max)                = NULL,
    @ActionItems      Parish.MeetingActionItemType READONLY,
    @AttachmentId     int                          = NULL,
    @OriginalFileName nvarchar(255)                = NULL,
    @StoredFileName   nvarchar(100)                = NULL,
    @SizeBytes        int                          = NULL,
    @CreatedBy        int                          = NULL,
    @UpdatedBy        int                          = NULL,
    @PageNumber       int                          = 1,
    @PageSize         int                          = 10,
    @Search           nvarchar(100)                = NULL,
    @SortBy           nvarchar(50)                 = NULL,
    @SortDescending   bit                          = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @MaxAttachments int = 5, @ActiveMember tinyint = 1;

    -- The meeting's ministry for every action on an existing meeting (never the request's).
    IF @ActionId IN (2, 3, 4, 7, 8, 9)
    BEGIN
        SELECT @MinistryId = m.MinistryId
        FROM Parish.Meeting AS m
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId
        WHERE m.Id = @Id AND m.IsDeleted = 0 AND g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId IN (2, 3, 7, 8)
                SELECT 0 AS Result;
            RETURN;
        END
    END

    DECLARE @MinistryName nvarchar(100), @EstablishedOn date, @MinistryActive bit;
    SELECT @MinistryName = Name, @EstablishedOn = EstablishedOn, @MinistryActive = IsActive
    FROM Parish.vw_Ministry
    WHERE Id = @MinistryId AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0;

    IF @ActionId IN (1, 2, 3, 7, 8)
    BEGIN
        IF @MinistryName IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MinistryActive = 0
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF CAST(@StartsAt AS date) < @EstablishedOn
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @ActionItems AS i
                   WHERE NOT EXISTS (SELECT 1 FROM Parish.vw_MinistryMember AS mm
                                     WHERE mm.Id = i.ResponsibleMinistryMemberId AND mm.MinistryId = @MinistryId AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Meeting WHERE MinistryId = @MinistryId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                INSERT INTO Parish.Meeting (MinistryId, Name, Venue, Attendees, StartsAt, EndsAt, Agenda, Proceedings, Remarks, CreatedBy)
                VALUES (@MinistryId, @Name, @Venue, @Attendees, @StartsAt, @EndsAt, @Agenda, @Proceedings, @Remarks, @CreatedBy);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.Meeting
                SET Name = @Name, Venue = @Venue, Attendees = @Attendees, StartsAt = @StartsAt, EndsAt = @EndsAt, Agenda = @Agenda, Proceedings = @Proceedings,
                    Remarks = @Remarks, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                DELETE FROM Parish.MeetingActionItem WHERE MeetingId = @Id;
            END

            INSERT INTO Parish.MeetingActionItem (MeetingId, RowNo, Item, ResponsibleMinistryMemberId, Deadline)
            SELECT @Id, i.RowNo, i.Item, i.ResponsibleMinistryMemberId, i.Deadline FROM @ActionItems AS i;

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
        UPDATE Parish.Meeting SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        IF @MinistryName IS NULL
            RETURN;

        SELECT m.Id, m.MinistryId, @MinistryName AS MinistryName, @MinistryActive AS MinistryIsActive, m.Name, m.Venue, m.Attendees, m.StartsAt, m.EndsAt, m.Agenda,
               m.Proceedings, m.Remarks
        FROM Parish.Meeting AS m
        WHERE m.Id = @Id;

        SELECT i.RowNo, i.Item, i.ResponsibleMinistryMemberId,
               COALESCE(mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS ResponsibleName, i.Deadline
        FROM Parish.MeetingActionItem AS i
             INNER JOIN Parish.vw_MinistryMember AS mm ON mm.Id = i.ResponsibleMinistryMemberId
             LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
        WHERE i.MeetingId = @Id
        ORDER BY i.RowNo;

        SELECT a.Id, a.OriginalFileName, a.SizeBytes FROM Parish.MeetingAttachment AS a WHERE a.MeetingId = @Id ORDER BY a.Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        IF @MinistryName IS NULL
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(100)) AS Name, CAST(NULL AS nvarchar(100)) AS Venue, CAST(0 AS smallint) AS Attendees,
                   CAST(NULL AS datetime2(0)) AS StartsAt, CAST(NULL AS datetime2(0)) AS EndsAt, 0 AS ActionItemCount, 0 AS AttachmentCount;
            SELECT 0 AS TotalCount;
            RETURN;
        END

        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM Parish.Meeting AS m
        WHERE m.MinistryId = @MinistryId AND m.IsDeleted = 0
          AND (@SearchPattern IS NULL OR m.Name LIKE @SearchPattern OR CONVERT(varchar(10), m.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, m.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, m.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, m.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, m.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CONVERT(varchar(10), m.EndsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, m.EndsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, m.EndsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, m.EndsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, m.EndsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR m.Venue LIKE @SearchPattern OR CAST(m.Attendees AS nvarchar(20)) LIKE @SearchPattern
               OR CAST((SELECT COUNT(1) FROM Parish.MeetingActionItem AS i WHERE i.MeetingId = m.Id) AS nvarchar(20)) LIKE @SearchPattern OR CAST((SELECT COUNT(1) FROM Parish.MeetingAttachment AS ma WHERE ma.MeetingId = m.Id) AS nvarchar(20)) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN m.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.Name END DESC,
                 CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN m.StartsAt END ASC,
                 m.StartsAt DESC,
                 m.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, m.Name, m.Venue, m.Attendees, m.StartsAt, m.EndsAt,
               (SELECT COUNT(1) FROM Parish.MeetingActionItem AS i WHERE i.MeetingId = m.Id) AS ActionItemCount,
               (SELECT COUNT(1) FROM Parish.MeetingAttachment AS a WHERE a.MeetingId = m.Id) AS AttachmentCount
        FROM @Page AS pg
             INNER JOIN Parish.Meeting AS m ON m.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Meeting AS m
        WHERE m.MinistryId = @MinistryId AND m.IsDeleted = 0
          AND (@SearchPattern IS NULL OR m.Name LIKE @SearchPattern OR CONVERT(varchar(10), m.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, m.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, m.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, m.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, m.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CONVERT(varchar(10), m.EndsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, m.EndsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, m.EndsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, m.EndsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, m.EndsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR m.Venue LIKE @SearchPattern OR CAST(m.Attendees AS nvarchar(20)) LIKE @SearchPattern
               OR CAST((SELECT COUNT(1) FROM Parish.MeetingActionItem AS i WHERE i.MeetingId = m.Id) AS nvarchar(20)) LIKE @SearchPattern OR CAST((SELECT COUNT(1) FROM Parish.MeetingAttachment AS ma WHERE ma.MeetingId = m.Id) AS nvarchar(20)) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT @MinistryName AS Name, @EstablishedOn AS EstablishedOn, @MinistryActive AS IsActive WHERE @MinistryName IS NOT NULL;

        SELECT mm.Id, COALESCE(mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) + N' (' + r.Name + N')' AS Name
        FROM Parish.vw_MinistryMember AS mm
             INNER JOIN dbo.ManagementRole AS r ON r.Id = mm.ManagementRoleId
             LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
        WHERE mm.MinistryId = @MinistryId AND @MinistryName IS NOT NULL AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember
        ORDER BY r.SortOrder, Name, mm.Id;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        IF (SELECT COUNT(1) FROM Parish.MeetingAttachment WITH (UPDLOCK, HOLDLOCK) WHERE MeetingId = @Id) >= @MaxAttachments
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        INSERT INTO Parish.MeetingAttachment (MeetingId, OriginalFileName, StoredFileName, SizeBytes, CreatedBy)
        VALUES (@Id, @OriginalFileName, @StoredFileName, @SizeBytes, @CreatedBy);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @Removed TABLE (StoredFileName nvarchar(100) NOT NULL);
        DELETE FROM Parish.MeetingAttachment OUTPUT deleted.StoredFileName INTO @Removed WHERE Id = @AttachmentId AND MeetingId = @Id;

        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result, (SELECT TOP (1) StoredFileName FROM @Removed) AS StoredFileName;
        RETURN;
    END

    IF @ActionId = 9
    BEGIN
        SELECT a.StoredFileName, a.OriginalFileName FROM Parish.MeetingAttachment AS a WHERE a.Id = @AttachmentId AND a.MeetingId = @Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Meeting_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_MyMinistry_Get
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int           = NULL,
    @MeetingId      int           = NULL,
    @AttachmentId   int           = NULL,
    @MinistryMemberId int         = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    DECLARE @ActiveMember tinyint = 1, @ParishionerType tinyint = 10, @PastorType tinyint = 6;
    DECLARE @MemberId int = (SELECT m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0);

    DECLARE @Mine TABLE (MinistryId int NOT NULL PRIMARY KEY);
    INSERT INTO @Mine (MinistryId)
    SELECT DISTINCT mm.MinistryId
    FROM Parish.vw_MinistryMember AS mm
    WHERE mm.IsDeleted = 0 AND mm.Status = @ActiveMember
      AND ((mm.PersonType = @ParishionerType AND mm.PersonId = @MemberId) OR (mm.PersonType = @PastorType AND mm.PersonId = @UserId));

    -- The caller's ministries where the caller is an active office bearer: any management role but Member (P64); they may edit the ministry from Groups.
    DECLARE @MemberRoleId int = 8;
    DECLARE @Bearer TABLE (MinistryId int NOT NULL PRIMARY KEY);
    INSERT INTO @Bearer (MinistryId)
    SELECT DISTINCT mm.MinistryId
    FROM Parish.vw_MinistryMember AS mm
    WHERE mm.IsDeleted = 0 AND mm.Status = @ActiveMember AND mm.ManagementRoleId <> @MemberRoleId
      AND ((mm.PersonType = @ParishionerType AND mm.PersonId = @MemberId) OR (mm.PersonType = @PastorType AND mm.PersonId = @UserId));

    IF @ActionId = 1
    BEGIN
        SELECT g.Id, g.Kind, g.Name, g.Description, g.IsActive,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM @Bearer AS b WHERE b.MinistryId = g.Id) THEN 1 ELSE 0 END AS bit) AS CanEdit,
               (SELECT STRING_AGG(r.Name, N', ')
                FROM Parish.vw_MinistryMember AS mm
                     INNER JOIN dbo.ManagementRole AS r ON r.Id = mm.ManagementRoleId
                WHERE mm.MinistryId = g.Id AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember
                  AND ((mm.PersonType = @ParishionerType AND mm.PersonId = @MemberId) OR (mm.PersonType = @PastorType AND mm.PersonId = @UserId))) AS MyRoles,
               (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS mm WHERE mm.MinistryId = g.Id AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember) AS MemberCount,
               (SELECT COUNT(1) FROM Parish.Activity AS a WHERE a.ParishId = @ParishId AND a.ParentKind = g.Kind AND a.ParentId = g.Id AND a.IsDeleted = 0) AS ActivityCount,
               (SELECT COUNT(1) FROM Parish.Meeting AS t WHERE t.MinistryId = g.Id AND t.IsDeleted = 0) AS MeetingCount
        FROM @Mine AS x
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = x.MinistryId
        WHERE g.ParishId = @ParishId AND g.IsDeleted = 0
        ORDER BY g.Kind, g.Name;
        RETURN;
    END

    -- Every other action reads one ministry, and only when it is the caller's.
    DECLARE @Kind tinyint;
    SELECT @Kind = g.Kind
    FROM @Mine AS x
         INNER JOIN Parish.vw_Ministry AS g ON g.Id = x.MinistryId
    WHERE x.MinistryId = @Id AND g.ParishId = @ParishId AND g.IsDeleted = 0;

    IF @ActionId = 2
    BEGIN
        IF @Kind IS NULL
            RETURN;

        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive, g.Vision, g.Mission, g.Description,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM @Bearer AS b WHERE b.MinistryId = g.Id) THEN 1 ELSE 0 END AS bit) AS CanEdit
        FROM Parish.vw_Ministry AS g
        WHERE g.Id = @Id;

        SELECT mm.Id, COALESCE(mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS Name,
               r.Name AS RoleName, mm.DateFrom, mm.DateTo, mm.Status
        FROM Parish.vw_MinistryMember AS mm
             INNER JOIN dbo.ManagementRole AS r ON r.Id = mm.ManagementRoleId
             LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
        WHERE mm.MinistryId = @Id AND mm.IsDeleted = 0
        ORDER BY mm.Status, r.Id, Name;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF @Kind IS NULL
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(100)) AS Title, CAST(NULL AS datetime2(0)) AS StartsAt, CAST(NULL AS tinyint) AS Status,
                   CAST(NULL AS nvarchar(max)) AS HeadedBy, CAST(NULL AS nvarchar(50)) AS SponsoredBy, CAST(NULL AS decimal(16, 2)) AS Expenses;
            SELECT 0 AS TotalCount;
            RETURN;
        END

        DECLARE @Activities TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Activities (Id)
        SELECT a.Id
        FROM Parish.Activity AS a
        WHERE a.ParishId = @ParishId AND a.ParentKind = @Kind AND a.ParentId = @Id AND a.IsDeleted = 0
          AND (@SearchPattern IS NULL OR a.Title LIKE @SearchPattern OR CONVERT(varchar(10), a.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, a.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, a.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, a.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, a.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CASE a.Status WHEN 1 THEN N'Planned' WHEN 2 THEN N'Pending' WHEN 3 THEN N'In Progress' WHEN 4 THEN N'Completed' WHEN 5 THEN N'Postponed' WHEN 6 THEN N'Cancelled' ELSE N'Yet To Start' END LIKE @SearchPattern OR a.SponsoredBy LIKE @SearchPattern OR CONVERT(varchar(30), CAST(a.Expenses AS money), 1) LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.ActivityOrganizer AS o LEFT JOIN Parish.vw_Ministry AS gm ON gm.Id = o.MinistryId LEFT JOIN Parish.vw_MinistryMember AS mm ON mm.Id = o.MinistryMemberId LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId LEFT JOIN Parish.Member AS pm ON pm.Id = o.MemberId WHERE o.ActivityId = a.Id AND COALESCE(gm.Name, mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName, pm.LastName + N', ' + pm.FirstName) LIKE @SearchPattern))
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN a.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN a.Title END DESC,
                 CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN a.StartsAt END ASC,
                 a.StartsAt DESC,
                 a.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT a.Id, a.Title, a.StartsAt, a.Status,
               (SELECT STRING_AGG(COALESCE(m.Name, mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName,
                                           pm.LastName + N', ' + pm.FirstName), N'; ')
                FROM Parish.ActivityOrganizer AS o
                     LEFT JOIN Parish.vw_Ministry AS m ON m.Id = o.MinistryId
                     LEFT JOIN Parish.vw_MinistryMember AS mm ON mm.Id = o.MinistryMemberId
                     LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
                     LEFT JOIN Parish.Member AS pm ON pm.Id = o.MemberId
                WHERE o.ActivityId = a.Id) AS HeadedBy,
               a.SponsoredBy, a.Expenses
        FROM @Activities AS pg
             INNER JOIN Parish.Activity AS a ON a.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Activity AS a
        WHERE a.ParishId = @ParishId AND a.ParentKind = @Kind AND a.ParentId = @Id AND a.IsDeleted = 0
          AND (@SearchPattern IS NULL OR a.Title LIKE @SearchPattern OR CONVERT(varchar(10), a.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, a.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, a.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, a.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, a.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CASE a.Status WHEN 1 THEN N'Planned' WHEN 2 THEN N'Pending' WHEN 3 THEN N'In Progress' WHEN 4 THEN N'Completed' WHEN 5 THEN N'Postponed' WHEN 6 THEN N'Cancelled' ELSE N'Yet To Start' END LIKE @SearchPattern OR a.SponsoredBy LIKE @SearchPattern OR CONVERT(varchar(30), CAST(a.Expenses AS money), 1) LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.ActivityOrganizer AS o LEFT JOIN Parish.vw_Ministry AS gm ON gm.Id = o.MinistryId LEFT JOIN Parish.vw_MinistryMember AS mm ON mm.Id = o.MinistryMemberId LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId LEFT JOIN Parish.Member AS pm ON pm.Id = o.MemberId WHERE o.ActivityId = a.Id AND COALESCE(gm.Name, mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName, pm.LastName + N', ' + pm.FirstName) LIKE @SearchPattern))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        IF @Kind IS NULL
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(100)) AS Name, CAST(NULL AS nvarchar(100)) AS Venue, CAST(0 AS smallint) AS Attendees,
                   CAST(NULL AS datetime2(0)) AS StartsAt, CAST(NULL AS datetime2(0)) AS EndsAt;
            SELECT 0 AS TotalCount;
            RETURN;
        END

        DECLARE @Meetings TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Meetings (Id)
        SELECT t.Id
        FROM Parish.Meeting AS t
        WHERE t.MinistryId = @Id AND t.IsDeleted = 0
          AND (@SearchPattern IS NULL OR t.Name LIKE @SearchPattern OR CONVERT(varchar(10), t.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, t.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, t.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, t.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, t.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CONVERT(varchar(10), t.EndsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, t.EndsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, t.EndsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, t.EndsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, t.EndsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR t.Venue LIKE @SearchPattern OR CAST(t.Attendees AS nvarchar(20)) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN t.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN t.Name END DESC,
                 CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN t.StartsAt END ASC,
                 t.StartsAt DESC,
                 t.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT t.Id, t.Name, t.Venue, t.Attendees, t.StartsAt, t.EndsAt
        FROM @Meetings AS pg
             INNER JOIN Parish.Meeting AS t ON t.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Meeting AS t
        WHERE t.MinistryId = @Id AND t.IsDeleted = 0
          AND (@SearchPattern IS NULL OR t.Name LIKE @SearchPattern OR CONVERT(varchar(10), t.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, t.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, t.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, t.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, t.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CONVERT(varchar(10), t.EndsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, t.EndsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, t.EndsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, t.EndsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, t.EndsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR t.Venue LIKE @SearchPattern OR CAST(t.Attendees AS nvarchar(20)) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        IF @Kind IS NULL OR NOT EXISTS (SELECT 1 FROM Parish.Meeting AS t WHERE t.Id = @MeetingId AND t.MinistryId = @Id AND t.IsDeleted = 0)
            RETURN;

        SELECT t.Id, t.MinistryId, g.Name AS MinistryName, g.IsActive AS MinistryIsActive, t.Name, t.Venue, t.Attendees, t.StartsAt, t.EndsAt, t.Agenda,
               t.Proceedings, t.Remarks
        FROM Parish.Meeting AS t
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = t.MinistryId
        WHERE t.Id = @MeetingId;

        SELECT i.RowNo, i.Item, i.ResponsibleMinistryMemberId,
               COALESCE(mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS ResponsibleName, i.Deadline
        FROM Parish.MeetingActionItem AS i
             INNER JOIN Parish.vw_MinistryMember AS mm ON mm.Id = i.ResponsibleMinistryMemberId
             LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
        WHERE i.MeetingId = @MeetingId
        ORDER BY i.RowNo;

        SELECT a.Id, a.OriginalFileName, a.SizeBytes FROM Parish.MeetingAttachment AS a WHERE a.MeetingId = @MeetingId ORDER BY a.Id;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT a.StoredFileName, a.OriginalFileName
        FROM Parish.MeetingAttachment AS a
             INNER JOIN Parish.Meeting AS t ON t.Id = a.MeetingId
        WHERE @Kind IS NOT NULL AND a.Id = @AttachmentId AND a.MeetingId = @MeetingId AND t.MinistryId = @Id AND t.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        -- The edit right of Groups (P64): the ministry (@Id, or the ministry of the member row @MinistryMemberId) with its kind when the caller is an active office
        -- bearer of it, else no row.
        DECLARE @Target int = COALESCE(@Id, (SELECT mm.MinistryId FROM Parish.vw_MinistryMember AS mm WHERE mm.Id = @MinistryMemberId AND mm.IsDeleted = 0));
        SELECT g.Id AS MinistryId, g.Kind
        FROM Parish.vw_Ministry AS g
        WHERE g.Id = @Target AND g.ParishId = @ParishId AND g.IsDeleted = 0
          AND EXISTS (SELECT 1 FROM @Bearer AS b WHERE b.MinistryId = g.Id);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_MyMinistry_Get: unknown @ActionId.', 1;
END
GO

