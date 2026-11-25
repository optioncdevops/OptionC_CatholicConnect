-- Event list and details: IsInWishlist and WishlistId (owner request 2026-11-25). The donor Events page shows on each card whether the event is
-- already in the caller's wishlist, as Event Details does since 048, and both pages remove it again with the filled heart (Wishlist/Remove
-- takes the WishlistId), so both answer the id of the caller's listed row.
-- This script re-creates Donor.usp_EventDonor_Manage with CREATE OR ALTER (024 and 048 are applied and never edited), text of 048 unchanged
-- except:
--   ActionId 1 (donor event list, DefaultNumber.One), result set 1: two columns after IsGlobalShare, IsInWishlist (bit) and WishlistId (int).
--   ActionId 2 (event details, DefaultNumber.Two), result set 1: WishlistId (int) after IsInWishlist; IsInWishlist is now read from the same
--       OUTER APPLY as WishlistId (one seek per row instead of an EXISTS plus a seek); its condition and values are those of 048.
--   The row (OUTER APPLY wl): the caller (@UserId of the token) is a Donor (@RoleId <> 2) and Donor.MyWishlist has a listed row of his for the
--       event (DonorId = @UserId, EventId = e.EventId, IsDeleted 0 or NULL): exactly the rows Donor.usp_Wishlist_Manage ActionId 1 (023) answers
--       AlreadyAdded for; of several, the one it picks (TOP (1) listed first, then WishlistId DESC; only listed rows qualify here, so it is
--       MAX(WishlistId): TOP (1) ... ORDER BY WishlistId DESC drew a backward clustered scan, MAX keeps the seek). IsInWishlist 1 when that row
--       exists, else 0; WishlistId its id, else 0. Both always 0 for an Admin.
-- The filter, the paging (#Cards / #Page), the sort, the total count (result set 2), ActionIds 3 to 6, the parameters and every other column
-- are unchanged; any other @ActionId is still raised with THROW 50001. No table, type or index is created.
-- Index relied on: IX_MyWishlist_DonorId_IsDeleted (023: DonorId, IsDeleted INCLUDE EventId; the clustered key WishlistId is carried); the
-- predicate is SARGable (no function on a column: (IsDeleted = 0 OR IsDeleted IS NULL)) and runs only for the rows of the page (at most
-- @PageSize) or the one event of the details; a donor has only a few wishlist rows.
-- Plan check (2026-11-25, SET STATISTICS PROFILE and IO ON, real data, user 1628 / organisation 1040): Index Seek on
-- IX_MyWishlist_DonorId_IsDeleted (SEEK DonorId, residual EventId and IsDeleted) + Stream Aggregate per row, no lookup; Donor.MyWishlist 4 logical
-- reads for the list page, 2 for the details. Results: event 44 1 / 97 and event 67 1 / 98 (both listed), unlisted event 27 0 / 0, event 44 as an
-- Admin 0 / 0. The 100,000-row check is waived by the owner for every Donor phase.
-- Depends on: 023 (Donor.MyWishlist indexes), 024, 048 (and what they depend on). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_EventDonor_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @EventId        int           = NULL,
    @EventImageId   int           = NULL,
    @StatusId       int           = NULL,
    @Settings       Donor.EventSettingList READONLY,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Outcome int = 1, @SavedCount int = 0, @VisibleOrgId int;
    DECLARE @Orgs TABLE (OrganizationId int NOT NULL PRIMARY KEY);

    -- the organisations whose events a donor sees: home or membership accepted, not deleted, subscribed, with an active licence
    IF @ActionId IN (1, 2, 3) AND ISNULL(@RoleId, 0) <> 2
        INSERT INTO @Orgs (OrganizationId)
        SELECT m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        WHERE m.IsDeleted = 0 AND m.Isaccepted = 1 AND m.Issubscribed = 1
          AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today;

    -- the event of 2 and 3 when the caller may see it: a donor any shown status but Suspended, an Admin a not-deleted event of his organisation
    IF @ActionId IN (2, 3)
        SELECT @VisibleOrgId = e.OrgId
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.IsDeleted = 0
          AND ((ISNULL(@RoleId, 0) = 2 AND e.OrgId = @OrgId)
               OR (ISNULL(@RoleId, 0) <> 2 AND e.IsFundRaising = 1 AND e.StatusId <> 4 AND e.OrgId IN (SELECT g.OrganizationId FROM @Orgs AS g)));

    IF @ActionId = 1        -- donor event list
    BEGIN
        CREATE TABLE #Cards (EventId int NOT NULL PRIMARY KEY, EventName nvarchar(50) NOT NULL, OrganizationName varchar(250) NOT NULL,
                             StartDate date NOT NULL, DisplayStatusId int NOT NULL);

        INSERT INTO #Cards (EventId, EventName, OrganizationName, StartDate, DisplayStatusId)
        SELECT x.EventId, x.EventName, x.OrganizationName, x.StartDate, x.DisplayStatusId
        FROM
        (
            SELECT e.EventId, e.EventName, ISNULL(o.OrganizationName, '') AS OrganizationName, e.StartDate,
                   CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE CAST(e.StatusId AS int) END AS DisplayStatusId
            FROM Donor.Event AS e
            INNER JOIN @Orgs AS g ON g.OrganizationId = e.OrgId
            LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
            WHERE e.IsFundRaising = 1 AND e.IsDeleted = 0
              AND (@Search IS NULL OR e.EventName LIKE @Search + N'%' OR o.OrganizationName LIKE @Search + '%')
        ) AS x
        WHERE (@StatusId IS NULL AND x.DisplayStatusId IN (1, 2)) OR (@StatusId IN (1, 2, 3) AND x.DisplayStatusId = @StatusId);

        CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, EventId int NOT NULL);

        -- INSERT ... SELECT ... ORDER BY numbers the identity in the ORDER BY order, so RowNo keeps the page order.
        INSERT INTO #Page (EventId)
        SELECT c.EventId
        FROM #Cards AS c
        ORDER BY CASE WHEN @SortBy = 'name' AND @SortDescending = 0 THEN c.EventName END ASC,
                 CASE WHEN @SortBy = 'name' AND @SortDescending = 1 THEN c.EventName END DESC,
                 CASE WHEN @SortBy = 'start' AND @SortDescending = 0 THEN c.StartDate END ASC,
                 CASE WHEN @SortBy = 'start' AND @SortDescending = 1 THEN c.StartDate END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('name', 'start') AND @SortDescending = 0 THEN c.OrganizationName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('name', 'start') AND @SortDescending = 1 THEN c.OrganizationName END DESC,
                 c.StartDate, c.EventId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT e.EventId, e.EventName, e.Description, e.OrgId AS OrganizationId, c.OrganizationName, CAST(e.StartDate AS datetime) AS StartDate,
               CAST(e.EndDate AS datetime) AS EndDate, c.DisplayStatusId AS StatusId, e.TargetAmount AS GoalAmount,
               CASE WHEN ISNULL(fs.IsShow, 1) <> 0 THEN ISNULL(r.RaisedAmount, 0) END AS RaisedAmount,
               CAST(CASE WHEN ISNULL(fs.IsShow, 1) <> 0 THEN 1 ELSE 0 END AS bit) AS IsRaisedShown, e.IsGlobalShare,
               CAST(CASE WHEN wl.WishlistId IS NOT NULL THEN 1 ELSE 0 END AS bit) AS IsInWishlist, ISNULL(wl.WishlistId, 0) AS WishlistId,
               fi.EventImageId AS FirstImageId, ISNULL(ic.ImageCount, 0) AS ImageCount,
               CASE WHEN mm.MMOrganizationId > 0 THEN mm.MMOrganizationId END AS ProviderOrganizationId,
               CASE WHEN ud.MM_UserId > 0 THEN ud.MM_UserId END AS ProviderUserId
        FROM #Page AS p
        INNER JOIN #Cards AS c ON c.EventId = p.EventId
        INNER JOIN Donor.Event AS e ON e.EventId = p.EventId
        LEFT JOIN Donor.EventFundRaisingStatus AS fs ON fs.OrgId = e.OrgId AND fs.EventId = e.EventId
        LEFT JOIN dbo.MattMoneyDetails AS mm ON mm.OrganizationId = e.OrgId
        LEFT JOIN dbo.UserDetails AS ud ON ud.UserId = @UserId
        OUTER APPLY (SELECT TOP (1) m.EventImageId FROM Donor.EventImage AS m WHERE m.EventId = e.EventId ORDER BY m.SortOrder, m.EventImageId) AS fi
        OUTER APPLY (SELECT COUNT(*) AS ImageCount FROM Donor.EventImage AS m WHERE m.EventId = e.EventId) AS ic
        OUTER APPLY (SELECT SUM(f.Amount) AS RaisedAmount
                     FROM Donor.fn_OrganizationDonation(e.OrgId) AS f
                     WHERE f.EventId = e.EventId AND f.IsOrgDonation = 0) AS r
        OUTER APPLY (SELECT MAX(w.WishlistId) AS WishlistId
                     FROM Donor.MyWishlist AS w
                     WHERE ISNULL(@RoleId, 0) <> 2 AND w.DonorId = @UserId AND w.EventId = e.EventId AND (w.IsDeleted = 0 OR w.IsDeleted IS NULL)) AS wl
        ORDER BY p.RowNo
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM #Cards;
    END
    ELSE IF @ActionId = 2   -- event details: the event, then its images
    BEGIN
        SELECT e.EventId, e.EventName, e.Description, e.OrgId AS OrganizationId, ISNULL(o.OrganizationName, '') AS OrganizationName,
               CAST(e.StartDate AS datetime) AS StartDate, e.StartTime, CAST(e.EndDate AS datetime) AS EndDate, e.EndTime, e.Location,
               CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE CAST(e.StatusId AS int) END AS StatusId, e.IsFundRaising,
               e.TargetAmount AS GoalAmount, CASE WHEN ISNULL(fs.IsShow, 1) <> 0 THEN ISNULL(r.RaisedAmount, 0) END AS RaisedAmount,
               CAST(CASE WHEN ISNULL(fs.IsShow, 1) <> 0 THEN 1 ELSE 0 END AS bit) AS IsRaisedShown, ISNULL(r.DonorCount, 0) AS DonorCount,
               e.IsGlobalShare,
               COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(rs.FirstName, ' ', rs.LastName))), ''), NULLIF(LTRIM(RTRIM(CONCAT(gs.FirstName, ' ', gs.LastName))), '')) AS InvitedByName,
               gs.GroupName AS InvitedGroupName,
               CAST(COALESCE(rs.SharedOn, gs.SharedOn) AS datetime) AS InvitedOn,
               CASE WHEN mm.MMOrganizationId > 0 THEN mm.MMOrganizationId END AS ProviderOrganizationId,
               CASE WHEN ud.MM_UserId > 0 THEN ud.MM_UserId END AS ProviderUserId,
               CAST(CASE WHEN wl.WishlistId IS NOT NULL THEN 1 ELSE 0 END AS bit) AS IsInWishlist, ISNULL(wl.WishlistId, 0) AS WishlistId
        FROM Donor.Event AS e
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
        LEFT JOIN Donor.EventFundRaisingStatus AS fs ON fs.OrgId = e.OrgId AND fs.EventId = e.EventId
        LEFT JOIN dbo.MattMoneyDetails AS mm ON mm.OrganizationId = e.OrgId
        LEFT JOIN dbo.UserDetails AS ud ON ud.UserId = @UserId
        OUTER APPLY (SELECT SUM(f.Amount) AS RaisedAmount, COUNT(DISTINCT CASE WHEN f.DonorId > 0 THEN f.DonorId END) AS DonorCount
                     FROM Donor.fn_OrganizationDonation(e.OrgId) AS f
                     WHERE f.EventId = e.EventId AND f.IsOrgDonation = 0) AS r
        OUTER APPLY (SELECT TOP (1) u.FirstName, u.LastName, COALESCE(t.SharedOn, t.HitOn) AS SharedOn
                     FROM Donor.EventShareTreeView AS t
                     INNER JOIN dbo.UserDetails AS u ON u.UserId = t.SharedBy
                     WHERE t.EventId = e.EventId AND t.SharedTo = @UserId
                     ORDER BY t.SharedId) AS rs
        OUTER APPLY (SELECT TOP (1) g.GroupName, u.FirstName, u.LastName, s.SharedOn
                     FROM Donor.EventsSharedViaGroup AS s
                     INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = s.GroupId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                     INNER JOIN Donor.DonorGroupMembers AS gm ON gm.GroupId = s.GroupId AND gm.DonorId = @UserId AND gm.StatusId = 2
                                                             AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
                     LEFT JOIN dbo.UserDetails AS u ON u.UserId = s.SharedBy
                     WHERE s.EventId = e.EventId
                     ORDER BY s.SharedOn DESC, s.SharedId DESC) AS gs
        OUTER APPLY (SELECT MAX(w.WishlistId) AS WishlistId
                     FROM Donor.MyWishlist AS w
                     WHERE ISNULL(@RoleId, 0) <> 2 AND w.DonorId = @UserId AND w.EventId = e.EventId AND (w.IsDeleted = 0 OR w.IsDeleted IS NULL)) AS wl
        WHERE e.EventId = @EventId AND @VisibleOrgId IS NOT NULL;

        SELECT m.EventImageId, CAST(m.SortOrder AS int) AS SortOrder
        FROM Donor.EventImage AS m
        WHERE m.EventId = @EventId AND @VisibleOrgId IS NOT NULL
        ORDER BY m.SortOrder, m.EventImageId;
    END
    ELSE IF @ActionId = 3   -- image file name of an event the caller may see
        SELECT m.FileName
        FROM Donor.EventImage AS m
        WHERE m.EventImageId = @EventImageId AND m.EventId = @EventId AND @VisibleOrgId IS NOT NULL;
    ELSE IF @ActionId = 4   -- upcoming events of the Admin's organisation
    BEGIN
        DECLARE @Upcoming TABLE (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, EventId int NOT NULL);

        INSERT INTO @Upcoming (EventId)
        SELECT e.EventId
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StartDate > @Today AND e.StatusId IN (1, 2)
          AND (@Search IS NULL OR e.EventName LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = 'name' AND @SortDescending = 0 THEN e.EventName END ASC,
                 CASE WHEN @SortBy = 'name' AND @SortDescending = 1 THEN e.EventName END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'name' AND @SortDescending = 1 THEN e.StartDate END DESC,
                 e.StartDate, e.EventId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT e.EventId, e.EventName, CAST(e.StartDate AS datetime) AS StartDate, CAST(e.EndDate AS datetime) AS EndDate, CAST(e.StatusId AS int) AS StatusId,
               e.TargetAmount AS GoalAmount, ISNULL(r.RaisedAmount, 0) AS RaisedAmount
        FROM @Upcoming AS p
        INNER JOIN Donor.Event AS e ON e.EventId = p.EventId
        LEFT JOIN (SELECT f.EventId, SUM(f.Amount) AS RaisedAmount
                   FROM Donor.fn_OrganizationDonation(@OrgId) AS f
                   WHERE f.IsOrgDonation = 0 AND f.EventId IN (SELECT u.EventId FROM @Upcoming AS u)
                   GROUP BY f.EventId) AS r ON r.EventId = e.EventId
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StartDate > @Today AND e.StatusId IN (1, 2)
          AND (@Search IS NULL OR e.EventName LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 5   -- settings list of the Admin's organisation
    BEGIN
        DECLARE @Settled TABLE (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, EventId int NOT NULL);

        INSERT INTO @Settled (EventId)
        SELECT e.EventId
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1
          AND (@Search IS NULL OR e.EventName LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = 'start' AND @SortDescending = 0 THEN e.StartDate END ASC,
                 CASE WHEN @SortBy = 'start' AND @SortDescending = 1 THEN e.StartDate END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'start' AND @SortDescending = 1 THEN e.EventName END DESC,
                 e.EventName, e.EventId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT e.EventId, e.EventName, CAST(e.StartDate AS datetime) AS StartDate,
               CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE CAST(e.StatusId AS int) END AS StatusId,
               CAST(CASE WHEN ISNULL(fs.IsShow, 1) <> 0 THEN 1 ELSE 0 END AS bit) AS IsShowRaised,
               CAST(CASE WHEN fs.IsEventSurvey = 1 THEN 1 ELSE 0 END AS bit) AS IsEventSurvey
        FROM @Settled AS p
        INNER JOIN Donor.Event AS e ON e.EventId = p.EventId
        LEFT JOIN Donor.EventFundRaisingStatus AS fs ON fs.OrgId = e.OrgId AND fs.EventId = e.EventId
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1
          AND (@Search IS NULL OR e.EventName LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- save settings (typed list)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM @Settings)
               OR EXISTS (SELECT 1 FROM @Settings AS s
                          WHERE NOT EXISTS (SELECT 1 FROM Donor.Event AS e
                                            WHERE e.EventId = s.EventId AND e.OrgId = @OrgId AND e.IsFundRaising = 1 AND e.IsDeleted = 0))
                SET @Outcome = 2;
            ELSE
            BEGIN
                UPDATE f
                SET f.IsShow = CASE WHEN s.IsShowRaised = 1 THEN 1 ELSE 0 END, f.IsEventSurvey = CASE WHEN s.IsEventSurvey = 1 THEN 1 ELSE 0 END
                FROM Donor.EventFundRaisingStatus AS f WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN @Settings AS s ON s.EventId = f.EventId
                WHERE f.OrgId = @OrgId;

                INSERT INTO Donor.EventFundRaisingStatus (OrgId, EventId, IsShow, IsEventSurvey)
                SELECT @OrgId, s.EventId, CASE WHEN s.IsShowRaised = 1 THEN 1 ELSE 0 END, CASE WHEN s.IsEventSurvey = 1 THEN 1 ELSE 0 END
                FROM @Settings AS s
                WHERE NOT EXISTS (SELECT 1 FROM Donor.EventFundRaisingStatus AS f WITH (UPDLOCK, HOLDLOCK) WHERE f.OrgId = @OrgId AND f.EventId = s.EventId);

                SELECT @SavedCount = COUNT(*) FROM @Settings;
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, @SavedCount AS SavedCount;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
