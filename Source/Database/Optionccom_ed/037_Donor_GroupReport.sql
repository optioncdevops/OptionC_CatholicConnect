-- Donor Groups report (Donor phase 6 slice C, PHASE.md 1.1 "Donor Groups (D-B.27)"; item D-B.27). Legacy re-specified (read with OBJECT_DEFINITION
-- and the page, analysis Doc/Migration/Donor/Inventory/H_phase6_reports_recheck.md 1.7): Donor.GetGroupReport over Donor.GetDonorsByOrganization.
-- Not carried over (defects 1, 4, 8, 14): the organisation from the query string (the token's @OrgId); groups of other organisations listed when
-- one member belongs to this one (the organisation's own groups now, the phase-1 group scope); no paging (paged, sorted and searched in SQL); the
-- unreachable members modal (the members are on /donors Group Donors, phase 1).
-- Kept from the legacy: the picker "All" + Family Groups / Friends Groups; Family groups first, then Friends groups; Purpose; Active Members =
-- joined (status 2), not exited, not deleted, DonorId <> 0; Inactive Members = any other status, not deleted, DonorId <> 0.
--
-- Objects:
--   Donor.usp_GroupReport_Manage (Admin; @OrgId and @UserId of the token; read only, no transaction), @ActionId in ascending order with no gaps:
--       1 = group picker (DefaultNumber.One): the organisation's not-deleted, not-OptionC groups (GroupId, GroupName, IsFamilyGroup) by name.
--           Bounded by one organisation (at most 7 groups today), returned whole as the phase-1 pickers.
--       2 = Donor Groups (DefaultNumber.Two; @GroupId NULL = all, else one of the picker's groups): result set 1 Found (0 when @GroupId is not one
--           of them); result set 2 the page (GroupId, GroupName, Purpose ("" when none), IsFamilyGroup, ActiveCount, InactiveCount); search =
--           group name prefix; sort Family first, then name (default) / active / inactive with GroupId as tie-breaker; result set 3 TotalCount.
--           Paged (@PageNumber, @PageSize) as given; an export asks for page 1 with the export cap (10,000) and reads TotalCount.
--       Any other @ActionId is raised with THROW 50001.
-- Indexes relied on: IX_GroupsDetails_OrgId_IsDeleted, IX_DonorGroupMembers_GroupId_StatusId (008), the primary keys. No index is added.
-- Plan check (2026-11-19, SET STATISTICS IO ON, real data, organisation 1030): see the phase 6 LOG.md. The 100,000-row seed of rule 0.28 is
-- waived by the owner.
-- Depends on: 008 (indexes). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_GroupReport_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @GroupId        int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- group picker
        SELECT g.GroupId, ISNULL(g.GroupName, '') AS GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.GroupsDetails AS g
        WHERE g.OrgId = @OrgId AND ISNULL(g.IsDeleted, 0) = 0 AND ISNULL(g.IsOptionCGroup, 0) = 0
        ORDER BY g.GroupName, g.GroupId;
    ELSE IF @ActionId = 2   -- Donor Groups
    BEGIN
        DECLARE @Found bit = CASE WHEN @GroupId IS NULL OR EXISTS (SELECT 1 FROM Donor.GroupsDetails AS g
                                                                    WHERE g.GroupId = @GroupId AND g.OrgId = @OrgId AND ISNULL(g.IsDeleted, 0) = 0
                                                                      AND ISNULL(g.IsOptionCGroup, 0) = 0) THEN 1 ELSE 0 END;

        SELECT @Found AS Found;

        SELECT g.GroupId, ISNULL(g.GroupName, '') AS GroupName, ISNULL(g.Purpose, '') AS Purpose, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup,
               ISNULL(c.ActiveCount, 0) AS ActiveCount, ISNULL(c.InactiveCount, 0) AS InactiveCount
        INTO #Groups
        FROM Donor.GroupsDetails AS g
        OUTER APPLY (SELECT SUM(CASE WHEN gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 THEN 1 ELSE 0 END) AS ActiveCount,
                            SUM(CASE WHEN gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 THEN 0 ELSE 1 END) AS InactiveCount
                     FROM Donor.DonorGroupMembers AS gm
                     WHERE gm.GroupId = g.GroupId AND ISNULL(gm.IsDeleted, 0) = 0 AND gm.DonorId <> 0) AS c
        WHERE @Found = 1 AND g.OrgId = @OrgId AND ISNULL(g.IsDeleted, 0) = 0 AND ISNULL(g.IsOptionCGroup, 0) = 0
          AND (@GroupId IS NULL OR g.GroupId = @GroupId)
          AND (@Search IS NULL OR g.GroupName LIKE @Search + '%')
        OPTION (RECOMPILE);

        SELECT r.GroupId, r.GroupName, r.Purpose, r.IsFamilyGroup, r.ActiveCount, r.InactiveCount
        FROM #Groups AS r
        ORDER BY r.IsFamilyGroup DESC,
                 CASE WHEN @SortBy = 'active' AND @SortDescending = 0 THEN r.ActiveCount END ASC,
                 CASE WHEN @SortBy = 'active' AND @SortDescending = 1 THEN r.ActiveCount END DESC,
                 CASE WHEN @SortBy = 'inactive' AND @SortDescending = 0 THEN r.InactiveCount END ASC,
                 CASE WHEN @SortBy = 'inactive' AND @SortDescending = 1 THEN r.InactiveCount END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('active', 'inactive') AND @SortDescending = 0 THEN r.GroupName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('active', 'inactive') AND @SortDescending = 1 THEN r.GroupName END DESC,
                 r.GroupId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Groups AS r;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
