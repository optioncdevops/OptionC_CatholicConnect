-- Office bearers edit their ministry from Groups (Doc/Migration/ParishPortal/README.md, owner decision P64 of 2026-11-14 changing P42, rework R6 of
-- .claude/phases/Parish/PHASES.md). An office bearer is an active, live member row of the ministry held by the caller (as a parishioner or a pastor) with any
-- management role but Member (8): the legacy Groups card opened the edit form of the ministry.
--
-- Parish.usp_MyMinistry_Get (first version in 087, current reader version in 100), @ActionId in ascending order with no gaps:
--   1 and 2   unchanged, with CanEdit (the caller is an office bearer of the ministry).
--   7 = edit right (Seven)   @Id, or @MinistryMemberId (the ministry of that member row): MinistryId and Kind when the caller is an active office bearer of that live
--                            ministry of the parish, else no row. The API checks it before every change made from Groups and then runs the ministry procedures
--                            (usp_Ministry_Manage, usp_MinistryMember_Manage) with that kind, their own rules unchanged (an inactive ministry keeps its members
--                            read only, -7).
-- Order: runs after 100 (a re-run of 100 restores its version; run this script again after it).
-- Depends on: 100_Parish_MinistryTables.sql. Safe to run more than once. Run with sqlcmd -I.
-- Plan check: the office-bearer rows come from IX_{Table}_Person of script 100 (the caller's rows only), like the membership rows of action 1: the plan of 087
--   and 100 holds.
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
          AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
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
          AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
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
          AND (@Search IS NULL OR t.Name LIKE @Search + N'%')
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
          AND (@Search IS NULL OR t.Name LIKE @Search + N'%')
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
