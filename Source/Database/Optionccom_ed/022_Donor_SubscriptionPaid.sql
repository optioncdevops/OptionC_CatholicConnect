-- Subscribe page: the "Paid" amount and the Donate link of each organisation card (Donor phase 3 slice B, PHASE.md 1.1 Q14 and 2.2; carried from
-- phase 2). CREATE OR ALTER of Donor.usp_Subscription_Manage of 012 (012 is not edited): only ActionId 1 changes; ActionIds 2 to 6 are copied
-- from 012 unchanged. Legacy re-specified (read with OBJECT_DEFINITION, analysis Doc/Migration/Donor/Inventory/E_phase3_online_giving_recheck.md
-- 1.9): Donor.GetDonorOrganizationDetails ActionId 1 (PaidAmount per organisation, MattMoneyDetails.MMOrganizationId, IsDMSAccess).
-- Not carried over (defect 21): the gift estimates counted for the token organisation only while the other parts counted for every organisation
-- (now every part for every organisation of the donor, through Donor.fn_OrganizationDonation of 016, the one counting rule of the service); the
-- donor id from the browser (the caller is @UserId of the token); the provider set-up sent to the browser (it is read by IPaymentGateway.CanPay
-- in the service and never leaves the server).
-- Kept from the legacy: Paid = the caller's own organisation donations (EventId 0 / IsOrgDonation 1) to the organisation that count: online
-- donations with PaymentStatusId 3, in-hand cash, approved cheques and gift estimates; the Donate link needs the organisation's DMS access and
-- a provider set-up.
--
-- Objects:
--   Donor.usp_Subscription_Manage (the caller's own rows), @ActionId ascending:
--       1 = list (DefaultNumber.One): result set 1 the organisations of the caller (home and accepted, not deleted: OrganizationId,
--           OrganizationName, HasLogo, IsSubscribed, and now PaidAmount (the sum of Donor.fn_OrganizationDonation(OrganizationId) rows with
--           DonorId = the caller and IsOrgDonation 1; 0 when none), HasDmsAccess (dbo.Organizations.IsDMSAccess with the licence dates covering
--           today, as Donor.fn_UserMembership), ProviderOrganizationId (dbo.MattMoneyDetails.MMOrganizationId when above 0) and ProviderUserId
--           (the caller's dbo.UserDetails.MM_UserId when above 0)); result set 2 the joined groups, as 012. CanDonate is decided by the service
--           (HasDmsAccess and IPaymentGateway.CanPay). Bounded by the caller's memberships, returned whole.
--       2 to 6 = as 012 (organisation history, group history, set organisation subscription, set group subscription, organisation logo).
-- Indexes relied on: those of 012 and 016 (fn_OrganizationDonation: IX_Donations_DonateToOrgId_PaymentStatusId,
-- IX_InKindOrCashInHand_OrganizationId_DonationType_ReceivedOn and the child indexes on Ref_InHandId), the primary keys (dbo.MattMoneyDetails by
-- OrganizationId, dbo.UserDetails by UserId).
-- Plan check (2026-11-17, SET STATISTICS IO ON, real data): see LOG.md. The 100,000-row seed of rule 0.28 is open as for the earlier scripts.
-- Depends on: 012 (Donor.fn_UserOrganization), 016 (Donor.fn_OrganizationDonation). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Subscription_Manage
    @ActionId       int,
    @UserId         int,
    @OrganizationId int = NULL,
    @GroupId        int = NULL,
    @IsSubscribed   bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int, @IsHome bit;

    IF @ActionId = 1        -- list: the organisations, then the joined groups
    BEGIN
        SELECT o.OrganizationId, o.OrganizationName, CAST(CASE WHEN ISNULL(o.Logo, '') = '' THEN 0 ELSE 1 END AS bit) AS HasLogo, m.Issubscribed AS IsSubscribed,
               ISNULL(paid.PaidAmount, 0) AS PaidAmount,
               CAST(CASE WHEN o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= CAST(GETDATE() AS date))
                              AND o.DMSEndDate >= CAST(GETDATE() AS date) THEN 1 ELSE 0 END AS bit) AS HasDmsAccess,
               CASE WHEN mm.MMOrganizationId > 0 THEN mm.MMOrganizationId END AS ProviderOrganizationId,
               CASE WHEN u.MM_UserId > 0 THEN u.MM_UserId END AS ProviderUserId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        LEFT JOIN dbo.MattMoneyDetails AS mm ON mm.OrganizationId = o.OrganizationId
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = @UserId
        OUTER APPLY (SELECT SUM(x.Amount) AS PaidAmount
                     FROM Donor.fn_OrganizationDonation(o.OrganizationId) AS x
                     WHERE x.DonorId = @UserId AND x.IsOrgDonation = 1) AS paid
        WHERE m.IsDeleted = 0 AND m.Isaccepted = 1
        ORDER BY o.OrganizationId;

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup, ISNULL(g.Purpose, '') AS Purpose,
               CAST(ISNULL(gm.Issubscribed, 1) AS bit) AS IsSubscribed
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
          AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
        ORDER BY g.GroupName, g.GroupId;
    END
    ELSE IF @ActionId = 2   -- organisation history
        SELECT CASE WHEN m.ReferredById = -1 AND m.CreatedById = -1 THEN 'EDV Super Admin'
                    WHEN rf.UserId IS NOT NULL THEN CONCAT(ISNULL(rf.LastName, ''), ', ', rf.FirstName)
                    ELSE '-' END AS ReferredBy,
               CASE WHEN (m.ReferredById = -1 AND m.CreatedById = -1) OR rf.UserId IS NOT NULL THEN m.ReferredOn END AS ReferredOn,
               m.JoinedOn
        FROM Donor.fn_UserOrganization(@UserId) AS m
        LEFT JOIN dbo.UserDetails AS rf ON rf.UserId <> @UserId
             AND rf.UserId = CASE WHEN m.ReferredById > 0 THEN m.ReferredById WHEN ISNULL(m.ReferredById, 0) = 0 AND m.CreatedById > 0 THEN m.CreatedById END
        WHERE m.OrganizationId = @OrganizationId AND m.IsDeleted = 0 AND m.Isaccepted = 1;
    ELSE IF @ActionId = 3   -- group history
        SELECT TOP (1) CASE WHEN gm.IsSuperAdmin = 1 OR iv.UserId IS NULL THEN '-' ELSE CONCAT(ISNULL(iv.LastName, ''), ', ', iv.FirstName) END AS ReferredBy,
               CASE WHEN gm.IsSuperAdmin = 1 THEN NULL ELSE gm.InvitedDate END AS ReferredOn, gm.AcceptedDate AS JoinedOn
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
        LEFT JOIN dbo.UserDetails AS iv ON iv.UserId = gm.InvitedBy
        WHERE gm.GroupId = @GroupId AND gm.DonorId = @UserId AND gm.StatusId <> 5 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
        ORDER BY CASE gm.StatusId WHEN 2 THEN 0 ELSE 1 END, gm.GMemberId;
    ELSE IF @ActionId = 4   -- set the organisation subscription
    BEGIN
        SELECT @IsHome = m.IsHome FROM Donor.fn_UserOrganization(@UserId) AS m WHERE m.OrganizationId = @OrganizationId AND m.IsDeleted = 0 AND m.Isaccepted = 1;

        IF @IsHome IS NULL
            SET @Outcome = 2;
        ELSE
        BEGIN
            IF @IsHome = 1
                UPDATE dbo.UserDetails SET Issubscribed = @IsSubscribed, ModifiedDate = GETDATE() WHERE UserId = @UserId AND OrgId = @OrganizationId;
            ELSE
                UPDATE Donor.Ref_DonorDetails SET Issubscribed = @IsSubscribed
                WHERE DonorId = @UserId AND OrgId = @OrganizationId AND Isaccepted = 1 AND (IsDeleted = 0 OR IsDeleted IS NULL);

            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@OrganizationId, 0) AS OrganizationId;
    END
    ELSE IF @ActionId = 5   -- set the group subscription
    BEGIN
        UPDATE gm SET gm.Issubscribed = @IsSubscribed
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
        WHERE gm.GroupId = @GroupId AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL);

        SET @Outcome = CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 2 END;
        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE IF @ActionId = 6   -- the logo file of one of the caller's organisations
        SELECT NULLIF(o.Logo, '') AS FileName
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        WHERE m.OrganizationId = @OrganizationId AND m.IsDeleted = 0 AND m.Isaccepted = 1;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
