-- My Wishlist: add, remove, list and count (Donor phase 3 slice C, PHASE.md 1.1 Q10 and 2.2; items D-A.30, D-A.41). Legacy re-specified
-- (read with OBJECT_DEFINITION and the page script, analysis Doc/Migration/Donor/Inventory/E_phase3_online_giving_recheck.md 1.4):
-- Donor.SaveWishList (AddWishList), Donor.GetDonorWishList (donor-wishlist), the inline UPDATE of remove-donor-wishlist and the inline COUNT of
-- check-wishlist-exists.
-- Not carried over (defects 4, 5, 15, 17, 21): the donor id and the wishlist id from the browser without an owner check (the caller is @UserId
-- of the token; a remove names a row of the caller only); state changes through GET; inline SQL built by concatenation; "Raised" counting
-- cheques of any status and no gifts (now the one counting rule of the service, Donor.fn_OrganizationDonation of 016, for the rows of the
-- event); the provider set-up sent to the browser (it is read by IPaymentGateway.CanPay in the service). The payment of the wishlist (legacy
-- update-wishlist: a $ / , delimited string, float amounts, the donation saved with OrgId 0) is not in this procedure: the API saves each row as
-- a one-time donation through Donor.usp_Giving_Manage ActionId 1 and applies the gateway answer through Donor.usp_Payment_Manage ActionId 1.
-- Kept from the legacy: one row per (donor, event) in the legacy table Donor.MyWishlist (WishlistId, DonorId, EventId, IsDeleted); an add of a
-- pair that is already listed answers AlreadyAdded ("Already Added To Wishlist."), an add of a removed pair restores its row; a remove sets
-- IsDeleted = 1; the amount typed on the page is not stored; the list shows the event, its organisation, its description, Goal (the target
-- amount) and Raised, the caller's joined groups (Donate As Group) and what the payment check needs.
--
-- Data (2026-11-17): 43 legacy rows, 21 removed; no (donor, event) pair appears twice, so the filtered unique index is created without any change
-- to a legacy row. A legacy row with IsDeleted NULL counts as listed (as the legacy read it).
--
-- Objects:
--   UX_MyWishlist_DonorId_EventId  Donor.MyWishlist (DonorId, EventId) UNIQUE WHERE IsDeleted = 0 (writers need QUOTED_IDENTIFIER ON).
--   IX_MyWishlist_DonorId_IsDeleted  Donor.MyWishlist (DonorId, IsDeleted) INCLUDE (EventId): the caller's rows of the list and the count.
--   Donor.usp_Wishlist_Manage (@UserId of the token), @ActionId in ascending order with no gaps:
--       1 = add (DefaultNumber.One; @EventId): the event must be a fund-raising, not-deleted event of one of the caller's organisations (home or
--           accepted membership; outcome 2 otherwise). One transaction, the caller's rows of the event read under UPDLOCK, HOLDLOCK: a listed
--           row answers outcome 3 (AlreadyAdded); a removed row is restored (IsDeleted = 0, the newest one); otherwise a row is inserted.
--           Answer: Outcome, WishlistId, EventId.
--       2 = remove (DefaultNumber.Two; @WishlistId): a listed row of the caller gets IsDeleted = 1 (outcome 2 for any other row). Answer:
--           Outcome, WishlistId, EventId.
--       3 = list (DefaultNumber.Three; paged; @Search = prefix of the event or organisation name; sort added (default, newest first), event,
--           organization): result set 1 one page (WishlistId, EventId, EventName, Description, OrganizationId, OrganizationName, GoalAmount (the
--           event's TargetAmount), RaisedAmount (the sum of Donor.fn_OrganizationDonation(event organisation) rows of the event: paid online,
--           cash, gift estimates, approved cheques), IsAvailable (the event is still fund-raising, not deleted and of one of the caller's
--           organisations), ProviderOrganizationId (dbo.MattMoneyDetails.MMOrganizationId of the event's organisation when above 0),
--           ProviderUserId (the caller's dbo.UserDetails.MM_UserId when above 0)); result set 2 TotalCount; result set 3 the caller's joined
--           groups (GroupId, GroupName, IsFamilyGroup), as Donor.usp_Giving_Manage 4. CanPay is decided by the service (IsAvailable and
--           IPaymentGateway.CanPay).
--       4 = count (DefaultNumber.Four): the number of listed rows of the caller (legacy check-wishlist-exists).
--       Any other @ActionId is raised with THROW 50001.
--   Outcome codes (the Application enum WishlistOutcome): 1 done, 2 not found, 3 already added.
-- Indexes relied on: the two above, IX_Event_OrgId_IsDeleted_StartDate (013), the indexes of 016 used by Donor.fn_OrganizationDonation,
-- IX_DonorGroupMembers_DonorId_StatusId (008), the primary keys.
-- Plan check (2026-11-17, SET STATISTICS IO ON, real data): see LOG.md. The 100,000-row seed of rule 0.28 is open as for the earlier scripts.
-- Depends on: 012 (Donor.fn_UserOrganization), 013 (Donor.Event), 016 (Donor.fn_OrganizationDonation). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_MyWishlist_DonorId_EventId' AND object_id = OBJECT_ID(N'Donor.MyWishlist'))
    CREATE UNIQUE INDEX UX_MyWishlist_DonorId_EventId ON Donor.MyWishlist (DonorId, EventId) WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MyWishlist_DonorId_IsDeleted' AND object_id = OBJECT_ID(N'Donor.MyWishlist'))
    CREATE INDEX IX_MyWishlist_DonorId_IsDeleted ON Donor.MyWishlist (DonorId, IsDeleted) INCLUDE (EventId);
GO

CREATE OR ALTER PROCEDURE Donor.usp_Wishlist_Manage
    @ActionId       int,
    @UserId         int,
    @EventId        int          = NULL,
    @WishlistId     int          = NULL,
    @PageNumber     int          = 1,
    @PageSize       int          = 10,
    @Search         varchar(100) = NULL,
    @SortBy         varchar(50)  = NULL,
    @SortDescending bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @RowId int, @RowEventId int, @IsListed bit;

    IF @ActionId = 1        -- add an event of the caller's organisations (restore a removed row; AlreadyAdded for a listed one)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1
                           FROM Donor.Event AS e
                           WHERE e.EventId = @EventId AND e.IsFundRaising = 1 AND e.IsDeleted = 0
                             AND e.OrgId IN (SELECT m.OrganizationId FROM Donor.fn_UserOrganization(@UserId) AS m WHERE m.IsDeleted = 0 AND m.Isaccepted = 1))
                SET @Outcome = 2;
            ELSE
            BEGIN
                SELECT TOP (1) @RowId = w.WishlistId, @IsListed = CASE WHEN ISNULL(w.IsDeleted, 0) = 0 THEN 1 ELSE 0 END
                FROM Donor.MyWishlist AS w WITH (UPDLOCK, HOLDLOCK)
                WHERE w.DonorId = @UserId AND w.EventId = @EventId
                ORDER BY CASE WHEN ISNULL(w.IsDeleted, 0) = 0 THEN 0 ELSE 1 END, w.WishlistId DESC;

                IF @RowId IS NOT NULL AND @IsListed = 1
                    SET @Outcome = 3;
                ELSE IF @RowId IS NOT NULL
                    UPDATE Donor.MyWishlist SET IsDeleted = 0 WHERE WishlistId = @RowId;
                ELSE
                BEGIN
                    INSERT INTO Donor.MyWishlist (DonorId, EventId, IsDeleted) VALUES (@UserId, @EventId, 0);
                    SET @RowId = CAST(SCOPE_IDENTITY() AS int);
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@RowId, 0) AS WishlistId, ISNULL(@EventId, 0) AS EventId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- remove a listed row of the caller
    BEGIN
        UPDATE w
        SET w.IsDeleted = 1, @RowId = w.WishlistId, @RowEventId = w.EventId
        FROM Donor.MyWishlist AS w
        WHERE w.WishlistId = @WishlistId AND w.DonorId = @UserId AND ISNULL(w.IsDeleted, 0) = 0;

        IF @RowId IS NULL
            SET @Outcome = 2;

        SELECT @Outcome AS Outcome, ISNULL(@RowId, 0) AS WishlistId, ISNULL(@RowEventId, 0) AS EventId;
    END
    ELSE IF @ActionId = 3   -- list: the caller's listed rows with Goal, Raised, the payment check data, and the caller's joined groups
    BEGIN
        CREATE TABLE #Mine (WishlistId int NOT NULL PRIMARY KEY, EventId int NOT NULL, EventName nvarchar(50) NOT NULL, OrganizationId int NOT NULL,
                            OrganizationName varchar(300) NOT NULL);

        INSERT INTO #Mine (WishlistId, EventId, EventName, OrganizationId, OrganizationName)
        SELECT w.WishlistId, w.EventId, e.EventName, e.OrgId, ISNULL(o.OrganizationName, '')
        FROM Donor.MyWishlist AS w
        INNER JOIN Donor.Event AS e ON e.EventId = w.EventId
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
        WHERE w.DonorId = @UserId AND (w.IsDeleted = 0 OR w.IsDeleted IS NULL)
          AND (@Search IS NULL OR e.EventName LIKE @Search + '%' OR o.OrganizationName LIKE @Search + '%');

        CREATE TABLE #Page (WishlistId int NOT NULL PRIMARY KEY);

        INSERT INTO #Page (WishlistId)
        SELECT m.WishlistId
        FROM #Mine AS m
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN m.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN m.EventName END DESC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 0 THEN m.OrganizationName END ASC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 1 THEN m.OrganizationName END DESC,
                 CASE WHEN @SortBy = 'added' AND @SortDescending = 0 THEN m.WishlistId END ASC,
                 m.WishlistId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT m.WishlistId, m.EventId, m.EventName, ISNULL(e.Description, '') AS Description, m.OrganizationId, m.OrganizationName,
               ISNULL(e.TargetAmount, 0) AS GoalAmount, ISNULL(r.RaisedAmount, 0) AS RaisedAmount,
               CAST(CASE WHEN e.IsFundRaising = 1 AND e.IsDeleted = 0
                              AND e.OrgId IN (SELECT u.OrganizationId FROM Donor.fn_UserOrganization(@UserId) AS u WHERE u.IsDeleted = 0 AND u.Isaccepted = 1)
                         THEN 1 ELSE 0 END AS bit) AS IsAvailable,
               CASE WHEN mm.MMOrganizationId > 0 THEN mm.MMOrganizationId END AS ProviderOrganizationId,
               CASE WHEN ud.MM_UserId > 0 THEN ud.MM_UserId END AS ProviderUserId
        FROM #Page AS p
        INNER JOIN #Mine AS m ON m.WishlistId = p.WishlistId
        INNER JOIN Donor.Event AS e ON e.EventId = m.EventId
        LEFT JOIN dbo.MattMoneyDetails AS mm ON mm.OrganizationId = e.OrgId
        LEFT JOIN dbo.UserDetails AS ud ON ud.UserId = @UserId
        OUTER APPLY (SELECT SUM(f.Amount) AS RaisedAmount
                     FROM Donor.fn_OrganizationDonation(e.OrgId) AS f
                     WHERE f.EventId = e.EventId AND f.IsOrgDonation = 0) AS r
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN m.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN m.EventName END DESC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 0 THEN m.OrganizationName END ASC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 1 THEN m.OrganizationName END DESC,
                 CASE WHEN @SortBy = 'added' AND @SortDescending = 0 THEN m.WishlistId END ASC,
                 m.WishlistId DESC
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM #Mine;

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
          AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
        ORDER BY g.GroupName, g.GroupId;
    END
    ELSE IF @ActionId = 4   -- count of the caller's listed rows
        SELECT COUNT(1) AS WishlistCount
        FROM Donor.MyWishlist AS w
        WHERE w.DonorId = @UserId AND (w.IsDeleted = 0 OR w.IsDeleted IS NULL);
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
