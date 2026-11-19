-- Invited Tree and Giving Tree (Donor phase 4 slice C, PHASE.md 1.1 Q3 and Q10; items D-A.37, D-B.26). Legacy re-specified (read with
-- OBJECT_DEFINITION and the page scripts, analysis Doc/Migration/Donor/Inventory/F_phase4_donor_events_recheck.md 1.9, 1.10):
-- Donor.GetInvitedTreeEvents and Donor.GetInvitedTreeView (Invited Tree), Donor.GetEventDOnors and Donor.GetGivingTree with
-- Donor.IsthisDonorDonatedOrNot (Giving Tree, menu new-tree-view).
-- Not carried over (defects 9, 19, 20, 21, 26): the donor and organisation ids from the browser (the event of another organisation was read);
-- referral rows of any event; one node per donation row of any payment status; the tree only when an invitee had a donation row; deleted events in
-- the pickers; the comma lists split five times per row; the JSON built by string concatenation in the API (the procedure answers flat rows with
-- the parent of each node; the serializer and the browser do the rest); the sixth loop on the wrong parent; the total restarting per root; the
-- dead the-giving-tree (Donor.GetTreeDonation, Donor.TreeDonationOnGroup) is dropped.
-- Kept from the legacy: the referral record Donor.EventShareTreeView of the event; the Invited Tree is the caller as the root with the people he
-- referred, every one with his donated amount (0 when none); the Giving Tree is the event's referral forest (roots: sharers who were not
-- referred in the event, and donors of the event without any referral row), keeping a branch only when the node or someone below it gave
-- (legacy IsthisDonorDonatedOrNot), with the event total; at most five levels below a root (the legacy display depth).
--
-- Objects:
--   Donor.usp_EventTree_Manage (@UserId, @OrgId and @RoleId of the token), @ActionId in ascending order with no gaps:
--       1 = Invited Tree events (DefaultNumber.One; Donor): the fund-raising, not-deleted, not-suspended events of the caller's organisations
--           (home or membership accepted, not deleted, subscribed; licence active): EventId, EventName, StartDate, by name. Bounded by the
--           caller's organisations, returned whole (a picker).
--       2 = Invited Tree (DefaultNumber.Two; @EventId, Donor): result set 1 the event (EventId, EventName, RaisedAmount) when it is one of 1, else
--           no row; result set 2 the nodes (NodeId, ParentId, Name, Depth, Amount): the caller (depth 0, parent 0) and, down to depth 5, every
--           referral row of the event whose sharer is a node (receiver known, not the caller), by depth then name.
--       3 = Giving Tree events (DefaultNumber.Three; Admin): the fund-raising, not-deleted events of @OrgId: EventId, EventName, StartDate, by name.
--       4 = Giving Tree (DefaultNumber.Four; @EventId, Admin): result set 1 the event of @OrgId (EventId, EventName, RaisedAmount), else no row;
--           result set 2 the nodes (NodeId, ParentId, Name, Depth, Amount) of the forest down to depth 5 under each root, only the nodes that gave
--           or have a descendant that gave, by depth then name.
--       Any other @ActionId is raised with THROW 50001.
-- Amounts: Donor.fn_OrganizationDonation of the event's organisation (016: paid online, cash, gift estimates, approved cheques), rows of the event,
-- summed per donor; the event total is the sum of all its rows. Legacy referral rows with EventId 0, SharedTo 0 or an unknown user are left out.
-- Indexes relied on: UX_EventShareTreeView_EventId_SharedTo and IX_EventShareTreeView_EventId_SharedBy (026), IX_Event_OrgId_IsDeleted_StartDate
-- (013), the indexes of 015 / 016 used by Donor.fn_OrganizationDonation, the primary keys.
-- Plan check (2026-11-17, SET STATISTICS IO ON, real data): see LOG.md.
-- Depends on: 012 (Donor.fn_UserOrganization), 013 (Donor.Event), 016 (Donor.fn_OrganizationDonation), 026 (the referral indexes). Safe to run
-- more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_EventTree_Manage
    @ActionId int,
    @UserId   int,
    @OrgId    int = NULL,
    @RoleId   int = NULL,
    @EventId  int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @EventOrgId int;
    DECLARE @Orgs TABLE (OrganizationId int NOT NULL PRIMARY KEY);
    DECLARE @Given TABLE (DonorId int NOT NULL PRIMARY KEY, Amount decimal(18, 2) NOT NULL);
    CREATE TABLE #Tree (NodeId int NOT NULL PRIMARY KEY, ParentId int NOT NULL, Depth int NOT NULL, Amount decimal(18, 2) NOT NULL);

    IF @ActionId IN (1, 2)
        INSERT INTO @Orgs (OrganizationId)
        SELECT m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        WHERE m.IsDeleted = 0 AND m.Isaccepted = 1 AND m.Issubscribed = 1
          AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today;

    IF @ActionId = 2
        SELECT @EventOrgId = e.OrgId
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.IsFundRaising = 1 AND e.IsDeleted = 0 AND e.StatusId <> 4
          AND e.OrgId IN (SELECT g.OrganizationId FROM @Orgs AS g);
    ELSE IF @ActionId = 4
        SELECT @EventOrgId = e.OrgId
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.OrgId = @OrgId AND e.IsFundRaising = 1 AND e.IsDeleted = 0;

    -- the counted donations of the event per donor
    IF @ActionId IN (2, 4) AND @EventOrgId IS NOT NULL
        INSERT INTO @Given (DonorId, Amount)
        SELECT f.DonorId, SUM(f.Amount)
        FROM Donor.fn_OrganizationDonation(@EventOrgId) AS f
        WHERE f.EventId = @EventId AND f.IsOrgDonation = 0 AND f.DonorId > 0
        GROUP BY f.DonorId;

    IF @ActionId IN (1, 3)  -- the event pickers
        SELECT e.EventId, e.EventName, CAST(e.StartDate AS datetime) AS StartDate
        FROM Donor.Event AS e
        WHERE e.IsFundRaising = 1 AND e.IsDeleted = 0
          AND ((@ActionId = 1 AND e.StatusId <> 4 AND e.OrgId IN (SELECT g.OrganizationId FROM @Orgs AS g))
               OR (@ActionId = 3 AND e.OrgId = @OrgId))
        ORDER BY e.EventName, e.EventId;
    ELSE IF @ActionId = 2   -- Invited Tree: the caller and the people he referred, down to five levels
    BEGIN
        SELECT e.EventId, e.EventName,
               ISNULL((SELECT SUM(f.Amount) FROM Donor.fn_OrganizationDonation(@EventOrgId) AS f WHERE f.EventId = e.EventId AND f.IsOrgDonation = 0), 0) AS RaisedAmount
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND @EventOrgId IS NOT NULL;

        IF @EventOrgId IS NOT NULL
        BEGIN
            WITH Branch AS
            (
                SELECT @UserId AS NodeId, 0 AS ParentId, 0 AS Depth
                UNION ALL
                SELECT t.SharedTo, t.SharedBy, b.Depth + 1
                FROM Donor.EventShareTreeView AS t
                INNER JOIN Branch AS b ON b.NodeId = t.SharedBy
                INNER JOIN dbo.UserDetails AS u ON u.UserId = t.SharedTo
                WHERE t.EventId = @EventId AND t.SharedTo > 0 AND t.SharedTo <> @UserId AND b.Depth < 5
            )
            INSERT INTO #Tree (NodeId, ParentId, Depth, Amount)
            SELECT b.NodeId, b.ParentId, b.Depth, ISNULL(g.Amount, 0)
            FROM Branch AS b
            LEFT JOIN @Given AS g ON g.DonorId = b.NodeId
            OPTION (MAXRECURSION 6);
        END

        SELECT t.NodeId, t.ParentId, ISNULL(NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), ''), '') AS Name, t.Depth, t.Amount
        FROM #Tree AS t
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = t.NodeId
        ORDER BY t.Depth, Name, t.NodeId;
    END
    ELSE IF @ActionId = 4   -- Giving Tree: the event's referral forest, kept where someone gave
    BEGIN
        SELECT e.EventId, e.EventName,
               ISNULL((SELECT SUM(f.Amount) FROM Donor.fn_OrganizationDonation(@EventOrgId) AS f WHERE f.EventId = e.EventId AND f.IsOrgDonation = 0), 0) AS RaisedAmount
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND @EventOrgId IS NOT NULL;

        IF @EventOrgId IS NOT NULL
        BEGIN
            DECLARE @Edges TABLE (SharedTo int NOT NULL PRIMARY KEY, SharedBy int NOT NULL);

            INSERT INTO @Edges (SharedTo, SharedBy)
            SELECT t.SharedTo, t.SharedBy
            FROM Donor.EventShareTreeView AS t
            INNER JOIN dbo.UserDetails AS r ON r.UserId = t.SharedTo
            INNER JOIN dbo.UserDetails AS s ON s.UserId = t.SharedBy
            WHERE t.EventId = @EventId AND t.SharedTo > 0 AND t.SharedBy > 0 AND t.SharedTo <> t.SharedBy;

            WITH Roots AS
            (
                SELECT DISTINCT x.SharedBy AS NodeId FROM @Edges AS x WHERE NOT EXISTS (SELECT 1 FROM @Edges AS y WHERE y.SharedTo = x.SharedBy)
                UNION
                SELECT g.DonorId FROM @Given AS g
                WHERE NOT EXISTS (SELECT 1 FROM @Edges AS y WHERE y.SharedTo = g.DonorId OR y.SharedBy = g.DonorId)
                  AND EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.UserId = g.DonorId)
            ),
            Forest AS
            (
                SELECT r.NodeId, 0 AS ParentId, 0 AS Depth FROM Roots AS r
                UNION ALL
                SELECT x.SharedTo, x.SharedBy, f.Depth + 1
                FROM @Edges AS x
                INNER JOIN Forest AS f ON f.NodeId = x.SharedBy
                WHERE f.Depth < 5
            )
            INSERT INTO #Tree (NodeId, ParentId, Depth, Amount)
            SELECT f.NodeId, f.ParentId, f.Depth, ISNULL(g.Amount, 0)
            FROM Forest AS f
            LEFT JOIN @Given AS g ON g.DonorId = f.NodeId
            OPTION (MAXRECURSION 6);

            -- keep a node that gave and every node above it
            WITH Kept AS
            (
                SELECT t.NodeId, t.ParentId FROM #Tree AS t WHERE t.Amount > 0
                UNION ALL
                SELECT t.NodeId, t.ParentId FROM #Tree AS t INNER JOIN Kept AS k ON k.ParentId = t.NodeId
            )
            DELETE t FROM #Tree AS t WHERE NOT EXISTS (SELECT 1 FROM Kept AS k WHERE k.NodeId = t.NodeId)
            OPTION (MAXRECURSION 6);
        END

        SELECT t.NodeId, t.ParentId, ISNULL(NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), ''), '') AS Name, t.Depth, t.Amount
        FROM #Tree AS t
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = t.NodeId
        ORDER BY t.Depth, Name, t.NodeId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
