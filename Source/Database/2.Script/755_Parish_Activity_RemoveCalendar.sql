-- Parish.usp_Activity_Manage without the activity calendar (owner request 2026-12-08: the Activities page has no calendar; every activity of the parish is
-- shown on the Parish Calendar, Parish.usp_ParishCalendar_Manage of scripts 753 and 754). The API endpoint ActivityController.GetActivityCalendar is
-- removed in the same change.
--
-- Parish.usp_Activity_Manage (whole procedure again, from script 513, which is applied and not edited); changes:
--   ActionId 7 (the activities of every kind in a date range) is removed: it was the last ActionId, so 1 to 6 stay in order with no gap; a call with 7
--   now ends in the THROW of an unknown ActionId.
--   @FromDate and @ToDate are removed (only ActionId 7 read them).
--   ActionIds 1 to 6 are unchanged.
-- IX_Activity_Calendar stays: the Parish Calendar (usp_ParishCalendar_Manage ActionId 5) reads the activities through it.
-- Depends on: 513 (and the objects of 085 and 100). Safe to run more than once. Run with sqlcmd -I.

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
