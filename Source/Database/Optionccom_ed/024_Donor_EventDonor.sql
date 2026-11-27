-- Donor events for donors, upcoming events and event settings (Donor phase 4 slice A, PHASE.md 1.1 Q6, Q7, Q8, Q12, Q13 and 2.1; items D-A.36,
-- D-B.2, D-B.3, D-B.6). Legacy re-specified (read with OBJECT_DEFINITION and the page scripts, analysis
-- Doc/Migration/Donor/Inventory/F_phase4_donor_events_recheck.md 1.2, 1.3, 1.6, 1.7, 1.11): Donor.GetEventInformation 1 (donor event cards),
-- Donor.GetExploreEventDetails (event details), Donor.GetUpComingEventDetails (upcoming events), Donor.GetEventInfo 2 and
-- Donor.UpdateEventFundStatus 3 (event settings).
-- Not carried over (defects 9, 11, 14, 15, 17, 18, 26): the donor and organisation ids from the browser (the caller is @UserId of the token, the
-- Admin's organisation @OrgId of the token); EMS.AutoEventCompleted and the IsDMSAccess update inside reads (the shown status of 013 is used: an
-- Active event whose end date has passed is shown as Completed, nothing is written); organisations taken from memberships that are not accepted;
-- events hidden because their organisation has no Planning or Active event; the organisation name read from another database; the status label of
-- Event.EventStatus on EMS.Status codes; IsShow without ISNULL; deleted events in the upcoming list; the positional comma lists of the settings
-- save, its insert that stored IsShow only and its missing organisation check and transaction; client-side paging.
-- Kept from the legacy: a donor sees the fund-raising events of the organisations he belongs to, grouped by organisation, with Goal and Raised
-- (Raised and its percentage only when the event's Show Raised Amount is on; no settings row = Show, as the cards read it); the event details
-- (Posted By, the dates, location, status, Goal, Raised, No of Donors Donated, the description, the images); the upcoming events of the Admin's
-- organisation (start date after today) with Goal and Raised; the two per-event switches of Event Settings stored in the legacy table
-- Donor.EventFundRaisingStatus (IsShow 1 = show the raised amount, 0 = hide; IsEventSurvey 1 = the event's own survey, 0 = the default survey;
-- the survey switch is read by phase 5).
--
-- Data (2026-11-17): Donor.EventFundRaisingStatus 8 legacy rows, no (OrgId, EventId) pair twice (checked before the unique index is created; the
-- index is skipped when a duplicate exists, so no legacy row is ever changed).
--
-- Objects:
--   UX_EventFundRaisingStatus_OrgId_EventId  Donor.EventFundRaisingStatus (OrgId, EventId) UNIQUE (created only when no pair is duplicated).
--   Donor.EventSettingList (EventId int PRIMARY KEY, IsShowRaised bit, IsEventSurvey bit)  table type of ActionId 6 (created only when missing).
--   Donor.usp_EventDonor_Manage (@UserId, @OrgId and @RoleId of the token), @ActionId in ascending order with no gaps:
--       1 = donor event list (DefaultNumber.One; Donor): the fund-raising, not-deleted events of the caller's organisations (home or membership
--           accepted, not deleted, subscribed; organisation licence active: IsDMSAccess = 1, DMSStartDate <= today <= DMSEndDate); @StatusId NULL =
--           shown status Planning (1) or Active (2), 1 / 2 / 3 = that shown status (Suspended is never listed); search = prefix of the event or
--           organisation name; sort organization (default: organisation name, then start date, then id), name, start; result set 1 one page
--           (EventId, EventName, Description, OrganizationId, OrganizationName, StartDate, EndDate, StatusId (shown), GoalAmount, RaisedAmount
--           (NULL when Show Raised Amount is off), IsRaisedShown, IsGlobalShare, FirstImageId, ImageCount, ProviderOrganizationId, ProviderUserId),
--           result set 2 TotalCount.
--       2 = event details (DefaultNumber.Two): result set 1 the event when the caller may see it (a Donor: the rule of 1 with any shown status but
--           Suspended; an Admin (@RoleId 2): a not-deleted event of @OrgId), else no row (EventId, EventName, Description, OrganizationId,
--           OrganizationName, StartDate, StartTime, EndDate, EndTime, Location, StatusId (shown), IsFundRaising, GoalAmount, RaisedAmount (NULL when
--           hidden), IsRaisedShown, DonorCount (distinct donors of the counted rows), IsGlobalShare, InvitedByName, InvitedGroupName, InvitedOn (the
--           caller's referral row of the event, else the latest share of the event in one of his joined groups), ProviderOrganizationId,
--           ProviderUserId); result set 2 its images (EventImageId, SortOrder).
--       3 = image file name (DefaultNumber.Three; @EventImageId): FileName of an image of an event the caller may see (rule of 2); no row otherwise.
--       4 = upcoming events (DefaultNumber.Four; Admin): the fund-raising, not-deleted events of @OrgId that start after today with stored status
--           Planning or Active; search = name prefix; sort start (default, soonest first), name; result set 1 one page (EventId, EventName,
--           StartDate, EndDate, StatusId, GoalAmount, RaisedAmount), result set 2 TotalCount.
--       5 = settings list (DefaultNumber.Five; Admin): the fund-raising, not-deleted events of @OrgId (any status); search = name prefix; sort name
--           (default), start; result set 1 one page (EventId, EventName, StartDate, StatusId (shown), IsShowRaised (no row = 1), IsEventSurvey (no
--           row = 0)), result set 2 TotalCount.
--       6 = save settings (DefaultNumber.Six; Admin; @Settings): outcome 2 when a row names an event that is not a fund-raising, not-deleted event
--           of @OrgId (nothing saved); else, in one transaction, the existing rows of @OrgId updated and the missing rows inserted with both
--           switches. Answer: Outcome, SavedCount.
--       Any other @ActionId is raised with THROW 50001.
--   Outcome codes (the Application enum DonationOutcome): 1 done, 2 not found.
-- Raised and No of Donors Donated: Donor.fn_OrganizationDonation of the event's organisation (016: paid online, cash, gift estimates, approved
-- cheques), rows of the event (IsOrgDonation 0); the donors counted once whatever the source (legacy defect 15 counted twice).
-- Indexes relied on: UX_EventFundRaisingStatus_OrgId_EventId, IX_Event_OrgId_IsDeleted_StartDate and IX_EventImage_EventId (013), the indexes of
-- 015 / 016 used by Donor.fn_OrganizationDonation, IX_Ref_DonorDetails_DonorId (004), IX_DonorGroupMembers_DonorId_StatusId (008), the primary
-- keys.
-- Plan check (2026-11-17, SET STATISTICS IO ON, real data): see LOG.md. The 100,000-row seed of rule 0.28 is open as for the earlier scripts.
-- Depends on: 012 (Donor.fn_UserOrganization), 013 (Donor.Event, Donor.EventImage), 016 (Donor.fn_OrganizationDonation). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_EventFundRaisingStatus_OrgId_EventId' AND object_id = OBJECT_ID(N'Donor.EventFundRaisingStatus'))
   AND NOT EXISTS (SELECT 1 FROM Donor.EventFundRaisingStatus GROUP BY OrgId, EventId HAVING COUNT(*) > 1)
    CREATE UNIQUE INDEX UX_EventFundRaisingStatus_OrgId_EventId ON Donor.EventFundRaisingStatus (OrgId, EventId) INCLUDE (IsShow, IsEventSurvey);
GO

IF TYPE_ID(N'Donor.EventSettingList') IS NULL
    CREATE TYPE Donor.EventSettingList AS TABLE
    (
        EventId       int NOT NULL PRIMARY KEY,
        IsShowRaised  bit NOT NULL,
        IsEventSurvey bit NOT NULL
    );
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
               CASE WHEN ud.MM_UserId > 0 THEN ud.MM_UserId END AS ProviderUserId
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
