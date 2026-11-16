-- The signed-in user's ministries, the legacy "Groups" page (Doc/Migration/ParishPortal/MAPPING.md row 7.7, phase 7 step E, menu feature 102). Replaces
-- [Parish].[FetchMemberMinistriesDetails] (four UNION branches over the old per-kind tables, the user id taken from the request) and
-- [Diocese].[FetchMemberMinistriesDetails] (one ministry with its members, activities and minutes, read by any id with no membership or parish check).
--
-- Index
--   IX_MinistryMember_Person  Parish.MinistryMember (PersonType, PersonId) INCLUDE (MinistryId, ManagementRoleId, Status) WHERE IsDeleted = 0: the caller's
--                             membership rows (a member row of PersonType 10 by the caller's Parish.Member, a pastor row of PersonType 6 by the user).
--
-- Parish.usp_MyMinistry_Get, @ActionId in ascending order with no gaps (reads only; a distinct job, so usp_{Feature}_{Purpose}). The caller is @UserId of the
-- token; a ministry is "mine" when the caller holds an active (Status 1), live member row of it, as a parishioner (the Parish.Member with UserId = @UserId)
-- or as a pastor (PersonType 6). Every action on one ministry answers as if it did not exist when it is not the caller's:
--   1 (DefaultNumber.One)    the cards: every live ministry of the parish that is the caller's, with the kind, the name, the description, the status, the
--                            caller's roles, the active member count, the live activity count and the live meeting count; by kind, then name (a handful, unpaged)
--   2 (Two)                  one ministry: the header (kind, name, establishment date, status, vision, mission, description), then its live member rows with
--                            the name, the role, the joining and exit dates and the status (the active first, Exit last); no result set when not the caller's
--   3 (Three)                one page of its live activities (search: prefix of the title; sort startsAt (default, latest first) / title) with the organiser
--                            names, the sponsor and the expenses, then the count
--   4 (Four)                 one page of its live meetings with the venue and the attendees (search: prefix of the name; sort startsAt (default, latest first)
--                            / name), then the count
--   5 (Five)                 one live meeting of it (@MeetingId): the meeting, its action items with the responsible names, its attachments (Id, OriginalFileName,
--                            SizeBytes); no result set when not the caller's
--   6 (Six)                  the StoredFileName and OriginalFileName of one attachment (@AttachmentId) of a live meeting of it, or no row
-- Depends on: 083_Parish_Ministry.sql, 085_Parish_Activity.sql, 086_Parish_Meeting.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: IX_MinistryMember_Person, IX_MinistryMember_MinistryId, IX_Activity_Parent, IX_Meeting_List, UX_Meeting_Name, UX_Member_UserId.
-- Plan check (2026-11-13, one council with 100,000 activities and 100,000 meetings, the caller a member, inserted and rolled back): the cards 3 + 3 reads for
-- the caller's rows, 709 for the activity count and 503 for the meeting count of that council (1,220 ms with the first compile); the activities page 1 3 reads
-- plus 20 for the organisers and 709 for the total (172 ms); the meetings page 1 3 + 503 (31 ms); the meetings page 5,000 by name 1,016 + 503 (209 ms).

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MinistryMember_Person' AND object_id = OBJECT_ID(N'Parish.MinistryMember'))
BEGIN
    CREATE INDEX IX_MinistryMember_Person ON Parish.MinistryMember (PersonType, PersonId) INCLUDE (MinistryId, ManagementRoleId, Status) WHERE IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_MyMinistry_Get
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int           = NULL,
    @MeetingId      int           = NULL,
    @AttachmentId   int           = NULL,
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
    FROM Parish.MinistryMember AS mm
    WHERE mm.IsDeleted = 0 AND mm.Status = @ActiveMember
      AND ((mm.PersonType = @ParishionerType AND mm.PersonId = @MemberId) OR (mm.PersonType = @PastorType AND mm.PersonId = @UserId));

    IF @ActionId = 1
    BEGIN
        SELECT g.Id, g.Kind, g.Name, g.Description, g.IsActive,
               (SELECT STRING_AGG(r.Name, N', ')
                FROM Parish.MinistryMember AS mm
                     INNER JOIN dbo.ManagementRole AS r ON r.Id = mm.ManagementRoleId
                WHERE mm.MinistryId = g.Id AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember
                  AND ((mm.PersonType = @ParishionerType AND mm.PersonId = @MemberId) OR (mm.PersonType = @PastorType AND mm.PersonId = @UserId))) AS MyRoles,
               (SELECT COUNT(1) FROM Parish.MinistryMember AS mm WHERE mm.MinistryId = g.Id AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember) AS MemberCount,
               (SELECT COUNT(1) FROM Parish.Activity AS a WHERE a.ParishId = @ParishId AND a.ParentKind = g.Kind AND a.ParentId = g.Id AND a.IsDeleted = 0) AS ActivityCount,
               (SELECT COUNT(1) FROM Parish.Meeting AS t WHERE t.MinistryId = g.Id AND t.IsDeleted = 0) AS MeetingCount
        FROM @Mine AS x
             INNER JOIN Parish.Ministry AS g ON g.Id = x.MinistryId
        WHERE g.ParishId = @ParishId AND g.IsDeleted = 0
        ORDER BY g.Kind, g.Name;
        RETURN;
    END

    -- Every other action reads one ministry, and only when it is the caller's.
    DECLARE @Kind tinyint;
    SELECT @Kind = g.Kind
    FROM @Mine AS x
         INNER JOIN Parish.Ministry AS g ON g.Id = x.MinistryId
    WHERE x.MinistryId = @Id AND g.ParishId = @ParishId AND g.IsDeleted = 0;

    IF @ActionId = 2
    BEGIN
        IF @Kind IS NULL
            RETURN;

        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive, g.Vision, g.Mission, g.Description
        FROM Parish.Ministry AS g
        WHERE g.Id = @Id;

        SELECT mm.Id, COALESCE(mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS Name,
               r.Name AS RoleName, mm.DateFrom, mm.DateTo, mm.Status
        FROM Parish.MinistryMember AS mm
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
                     LEFT JOIN Parish.Ministry AS m ON m.Id = o.MinistryId
                     LEFT JOIN Parish.MinistryMember AS mm ON mm.Id = o.MinistryMemberId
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
             INNER JOIN Parish.Ministry AS g ON g.Id = t.MinistryId
        WHERE t.Id = @MeetingId;

        SELECT i.RowNo, i.Item, i.ResponsibleMinistryMemberId,
               COALESCE(mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS ResponsibleName, i.Deadline
        FROM Parish.MeetingActionItem AS i
             INNER JOIN Parish.MinistryMember AS mm ON mm.Id = i.ResponsibleMinistryMemberId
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

    ;THROW 50001, N'Parish.usp_MyMinistry_Get: unknown @ActionId.', 1;
END
GO
