-- The Groups pages of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md row 4.10, phase 6): "my ministries" and the details of one of them. Replaces the legacy
-- [Member].[FetchCouncilMembers] (it took the user id from the browser, so anyone could list anyone's groups, and joined four differently shaped tables by UNION; its
-- "Coordinator" column used the wrong role id) and [Diocese].[FetchMemberMinistriesDetails] (read by bare group id with the diocese filter commented out, the group id and
-- category typed Int16, the activity start time cut out of the text of a JavaScript Date with SUBSTRING(...,5,20)). Nothing is written here: the pages read the ministries of
-- script 089, their activities (090) and their minutes (091).
-- Diocese.usp_MinistryGroup_Manage: @DioceseId and @CallerId are the signed-in user's (from the token, never from the request). A person sees a ministry only while an ACTIVE
-- live member row (status 1) of a live ministry of the diocese names the caller; a ministry the caller does not belong to answers as if it did not exist. @ActionId in
-- ascending order with no gaps:
--   1 = my groups (DefaultNumber.One)  one page of the ministries (every kind) the caller is an active member of (search: prefix of the name; sort name (default), kind,
--                                      establishedOn; Id is the tie-breaker) with Id, Kind, Name, EstablishedOn, IsActive, Description, ActiveMemberCount, ActivityCount and
--                                      CanEdit (the caller holds an active Director, President or Vice President row, management roles 1 to 3 = the legacy 15 to 17, and the
--                                      ministry is active), then TotalCount
--   2 = header (Two)                   @MinistryId; one row Id, Kind, Name, EstablishedOn, IsActive, Vision, Mission, Description, CanEdit, or none
--   3 = members (Three)                @MinistryId; one page of the live members (search: prefix of the first or last name; sort name (default), dateFrom, status), with Id,
--                                      UserId, PersonName, ManagementRoleName, DateFrom, DateTo, Status, then TotalCount; empty when the caller is not a member
--   4 = activities (Four)              @MinistryId; one page of the live activities (search: prefix of the title; sort startsAt (default when no sort is given: latest
--                                      first), title) with Id, Title, StartsAt, Status, SponsoredBy, Expenses, OrganizerNames, then TotalCount
--   5 = minutes (Five)                 @MinistryId; one page of the live meetings (search: prefix of the name; sort startsAt (default when no sort is given: latest first), name)
--                                      with Id, Name, StartsAt, EndsAt, then TotalCount
-- Depends on: 089_Diocese_Ministry.sql, 090_Diocese_Activity.sql, 091_Diocese_Meeting.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: IX_MinistryMember_UserId (the groups of a person), IX_MinistryMember_MinistryId (members and counts), IX_Activity_Ministry_List and IX_MinutesOfMeeting_Ministry_List
-- (the activity and minute pages and counts).
-- Plan check: see .claude/phases/Diocese/phase-6-ministry-activity/db-plan-092-group.sql (a person who belongs to 50 ministries of a diocese with 100,000); results in LOG.md.

CREATE OR ALTER PROCEDURE Diocese.usp_MinistryGroup_Manage
    @ActionId       int,
    @DioceseId      int,
    @CallerId       int,
    @MinistryId     int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 5
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @DirectorRoleId int = 1, @PresidentRoleId int = 2, @VicePresidentRoleId int = 3;

    -- The ministries of the caller: active live member rows of live ministries of the diocese (the page of action 1 and the membership test of 2 to 5).
    IF @ActionId = 1
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT g.Id
        FROM Diocese.Ministry AS g
        WHERE g.DioceseId = @DioceseId AND g.IsDeleted = 0
          AND EXISTS (SELECT 1 FROM Diocese.MinistryMember AS m WHERE m.MinistryId = g.Id AND m.UserId = @CallerId AND m.IsDeleted = 0 AND m.Status = 1)
          AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN g.Kind END ASC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN g.Kind END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN g.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN g.EstablishedOn END DESC,
                 CASE WHEN ISNULL(@SortBy, N'name') = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                 g.Name ASC,
                 g.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive, g.Description,
               (SELECT COUNT(1) FROM Diocese.MinistryMember AS m WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount,
               (SELECT COUNT(1) FROM Diocese.Activity AS a WHERE a.MinistryId = g.Id AND a.IsDeleted = 0) AS ActivityCount,
               CAST(CASE WHEN g.IsActive = 1
                          AND EXISTS (SELECT 1 FROM Diocese.MinistryMember AS m
                                      WHERE m.MinistryId = g.Id AND m.UserId = @CallerId AND m.IsDeleted = 0 AND m.Status = 1
                                        AND m.ManagementRoleId IN (@DirectorRoleId, @PresidentRoleId, @VicePresidentRoleId))
                     THEN 1 ELSE 0 END AS bit) AS CanEdit
        FROM @Page AS pg
        INNER JOIN Diocese.Ministry AS g ON g.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Ministry AS g
        WHERE g.DioceseId = @DioceseId AND g.IsDeleted = 0
          AND EXISTS (SELECT 1 FROM Diocese.MinistryMember AS m WHERE m.MinistryId = g.Id AND m.UserId = @CallerId AND m.IsDeleted = 0 AND m.Status = 1)
          AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    DECLARE @IsMember bit = CASE WHEN EXISTS (SELECT 1
                                              FROM Diocese.Ministry AS g
                                              INNER JOIN Diocese.MinistryMember AS m ON m.MinistryId = g.Id AND m.UserId = @CallerId AND m.IsDeleted = 0 AND m.Status = 1
                                              WHERE g.Id = @MinistryId AND g.DioceseId = @DioceseId AND g.IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 2
    BEGIN
        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive, g.Vision, g.Mission, g.Description,
               CAST(CASE WHEN g.IsActive = 1
                          AND EXISTS (SELECT 1 FROM Diocese.MinistryMember AS m
                                      WHERE m.MinistryId = g.Id AND m.UserId = @CallerId AND m.IsDeleted = 0 AND m.Status = 1
                                        AND m.ManagementRoleId IN (@DirectorRoleId, @PresidentRoleId, @VicePresidentRoleId))
                     THEN 1 ELSE 0 END AS bit) AS CanEdit
        FROM Diocese.Ministry AS g
        WHERE @IsMember = 1 AND g.Id = @MinistryId AND g.DioceseId = @DioceseId AND g.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DECLARE @MemberPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @IsMember = 1
            INSERT INTO @MemberPage (Id)
            SELECT m.Id
            FROM Diocese.MinistryMember AS m
            INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
            WHERE m.MinistryId = @MinistryId AND m.IsDeleted = 0
              AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN m.DateFrom END ASC,
                     CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 1 THEN m.DateFrom END DESC,
                     CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN m.Status END ASC,
                     CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN m.Status END DESC,
                     CASE WHEN ISNULL(@SortBy, N'name') = N'name' AND @SortDescending = 1 THEN u.FirstName END DESC,
                     u.FirstName ASC, u.LastName ASC, m.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT m.Id, m.UserId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS PersonName, mr.Name AS ManagementRoleName, m.DateFrom, m.DateTo, m.Status
        FROM @MemberPage AS pg
        INNER JOIN Diocese.MinistryMember AS m ON m.Id = pg.Id
        INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.MinistryMember AS m
        INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE @IsMember = 1 AND m.MinistryId = @MinistryId AND m.IsDeleted = 0
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        DECLARE @ActivityPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @IsMember = 1
            INSERT INTO @ActivityPage (Id)
            SELECT a.Id
            FROM Diocese.Activity AS a
            WHERE a.MinistryId = @MinistryId AND a.IsDeleted = 0 AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN a.Title END ASC,
                     CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN a.Title END DESC,
                     CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN a.StartsAt END ASC,
                     CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 1 THEN a.StartsAt END DESC,
                     CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'title', N'startsAt') THEN a.StartsAt END DESC,
                     a.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT a.Id, a.Title, a.StartsAt, a.Status, a.SponsoredBy, a.Expenses,
               (SELECT STRING_AGG(LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), N'; ')
                FROM Diocese.ActivityOrganizer AS o
                INNER JOIN dbo.UserDetails AS u ON u.Id = o.UserId
                WHERE o.ActivityId = a.Id) AS OrganizerNames
        FROM @ActivityPage AS pg
        INNER JOIN Diocese.Activity AS a ON a.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Activity AS a
        WHERE @IsMember = 1 AND a.MinistryId = @MinistryId AND a.IsDeleted = 0 AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    -- 5 minutes.
    DECLARE @MeetingPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

    IF @IsMember = 1
        INSERT INTO @MeetingPage (Id)
        SELECT g.Id
        FROM Diocese.MinutesOfMeeting AS g
        WHERE g.MinistryId = @MinistryId AND g.IsDeleted = 0 AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN g.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                 CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN g.StartsAt END ASC,
                 CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 1 THEN g.StartsAt END DESC,
                 CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'name', N'startsAt') THEN g.StartsAt END DESC,
                 g.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

    SELECT g.Id, g.Name, g.StartsAt, g.EndsAt
    FROM @MeetingPage AS pg
    INNER JOIN Diocese.MinutesOfMeeting AS g ON g.Id = pg.Id
    ORDER BY pg.RowNo;

    SELECT COUNT(1) AS TotalCount
    FROM Diocese.MinutesOfMeeting AS g
    WHERE @IsMember = 1 AND g.MinistryId = @MinistryId AND g.IsDeleted = 0 AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
    OPTION (RECOMPILE);
END
GO
