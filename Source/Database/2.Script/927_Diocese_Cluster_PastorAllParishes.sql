-- Cluster parish priest of every cluster parish (owner request 2026-12-17, after script 857).
--   1 Diocese.usp_Cluster_PostPastor version 2 (version 1: script 857, applied, not edited). The pastor chosen on the cluster form becomes the parish priest
--     (dbo.Parish.PastorId) of EVERY parish of the cluster (dbo.ClusterParish), not only of the main parish. His account, role, portal access and the open
--     dbo.PriestHistory posting (ParishId = the main parish, ClusterId) are unchanged from 857. On every save the parishes are put in step with the cluster:
--     a parish added to the cluster gets him, a parish taken out of the cluster loses him (PastorId cleared). The early return of 857 now applies only to
--     the posting; the PastorId sync always runs, so an edit that only adds or removes parishes is saved too.
--   Diocese.usp_Cluster_Manage is unchanged: its checks already ignore the cluster's own parish priest (-10, -11), and it calls this procedure after the
--   cluster parishes are saved (ActionIds 1 and 2) and with @PastorId NULL on delete (3), which clears every parish of the leaving priest.
-- Depends on: 848_dbo_Cluster.sql, 850_Diocese_Cluster_Manage.sql, 857_Diocese_Cluster_Pastor.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Cluster_PostPastor
    @ClusterId    int,
    @MainParishId int = NULL,
    @PastorId     int = NULL,
    @ByUserId     int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PastorRoleId int = 6;
    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @CurrentPastorId int, @CurrentParishId int;

    SELECT TOP (1) @CurrentPastorId = h.UserId, @CurrentParishId = h.ParishId
    FROM dbo.PriestHistory AS h
    WHERE h.ClusterId = @ClusterId AND h.DateTo IS NULL AND h.IsParishPriest = 1
    ORDER BY h.DateFrom DESC, h.Id DESC;

    -- The posting changes only when the pastor or the main parish changes.
    IF NOT (ISNULL(@CurrentPastorId, 0) = ISNULL(@PastorId, 0) AND (@PastorId IS NULL OR @CurrentParishId = @MainParishId))
    BEGIN
        -- The current parish priest of the cluster leaves: he keeps his role but no parish, as a displaced parish priest of Pastor Transfer.
        IF @CurrentPastorId IS NOT NULL
        BEGIN
            UPDATE dbo.Parish SET PastorId = NULL, UpdatedBy = @ByUserId, UpdatedAt = @Now WHERE PastorId = @CurrentPastorId;

            UPDATE dbo.PriestHistory SET DateTo = CASE WHEN DateFrom > @Now THEN DateFrom ELSE @Now END
            WHERE UserId = @CurrentPastorId AND DateTo IS NULL;

            UPDATE dbo.UserDetails SET ParishId = NULL, UpdatedBy = @ByUserId, UpdatedAt = @Now WHERE Id = @CurrentPastorId;
        END

        -- The new pastor is posted to the cluster at its main parish.
        IF @PastorId IS NOT NULL
        BEGIN
            UPDATE dbo.PriestHistory SET DateTo = CASE WHEN DateFrom > @Now THEN DateFrom ELSE @Now END
            WHERE UserId = @PastorId AND DateTo IS NULL;

            UPDATE dbo.UserDetails
            SET ParishId = @MainParishId, PrimaryRoleId = @PastorRoleId, HasParishPortalAccess = 1, UpdatedBy = @ByUserId, UpdatedAt = @Now
            WHERE Id = @PastorId;

            IF NOT EXISTS (SELECT 1 FROM dbo.UserRole WHERE UserId = @PastorId AND RoleId = @PastorRoleId)
                INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy) VALUES (@PastorId, @PastorRoleId, @ByUserId);

            INSERT INTO dbo.PriestHistory (UserId, ParishId, RoleId, IsParishPriest, ClusterId, DateFrom, TransferredBy)
            VALUES (@PastorId, @MainParishId, @PastorRoleId, 1, @ClusterId, @Now, @ByUserId);
        END
    END

    -- The pastor is the parish priest of every parish of the cluster, and of no parish outside it.
    IF @PastorId IS NOT NULL
    BEGIN
        UPDATE p SET PastorId = NULL, UpdatedBy = @ByUserId, UpdatedAt = @Now
        FROM dbo.Parish AS p
        WHERE p.PastorId = @PastorId
          AND NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ClusterId = @ClusterId AND cp.ParishId = p.Id);

        UPDATE p SET PastorId = @PastorId, UpdatedBy = @ByUserId, UpdatedAt = @Now
        FROM dbo.Parish AS p
        INNER JOIN dbo.ClusterParish AS cp ON cp.ParishId = p.Id AND cp.ClusterId = @ClusterId
        WHERE ISNULL(p.PastorId, 0) <> @PastorId;
    END
END
GO
