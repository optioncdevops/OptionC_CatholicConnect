-- Institutions, phase IN1 (the switch-over, item IN1-6; Doc/Migration/Institution/README.md decisions IN1, IN5): dbo.usp_CongregationPresence_PortalManaged version 2 (version 1
-- is script 371, applied, not edited; its header describes the read-only switch, the parameters and the answer).
-- Changed: @ItemKind 6 (before: a dbo.CongregationWork row, retired by IN1) is now an institution of the register: @Id = dbo.Institution.Id of a live kind 3 (Congregation)
-- institution; its presence is SponsorPresenceId. Any other institution (another kind, deleted, unknown) gives PresenceId NULL, as an unknown work did.
-- Unchanged: parameters, item kinds 1 Presence, 2 House, 3 Member, 4 Assignment, 5 Absence, the "covers" rule and the one-row answer (PresenceId, IsPortalManaged). No @ActionId.
-- Depends on: 371_dbo_CongregationPresence_PortalManaged.sql (replaced), 620_dbo_Institution.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of 371, PK_Institution instead of the primary key of dbo.CongregationWork.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CongregationPresence_PortalManaged
    @DioceseId        int,
    @CongregationType tinyint,
    @ItemKind         tinyint,
    @Id               int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @PresenceId int;

    IF @ItemKind = 1
        SET @PresenceId = @Id;
    ELSE IF @ItemKind = 2
        SELECT @PresenceId = h.PresenceId FROM dbo.CongregationHouse AS h WHERE h.Id = @Id AND h.IsDeleted = 0;
    ELSE IF @ItemKind = 3
        SELECT @PresenceId = m.PresenceId FROM dbo.CongregationMember AS m WHERE m.Id = @Id AND m.IsDeleted = 0;
    ELSE IF @ItemKind = 4
        SELECT @PresenceId = m.PresenceId
        FROM dbo.CongregationAssignment AS a
        INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
        WHERE a.Id = @Id AND a.IsDeleted = 0 AND m.IsDeleted = 0;
    ELSE IF @ItemKind = 5
        SELECT @PresenceId = m.PresenceId
        FROM dbo.CongregationAbsence AS ab
        INNER JOIN dbo.CongregationMember AS m ON m.Id = ab.MemberId
        WHERE ab.Id = @Id AND ab.IsDeleted = 0 AND m.IsDeleted = 0;
    ELSE IF @ItemKind = 6   -- an institution of the register owned by a presence (kind 3, IN1)
        SELECT @PresenceId = i.SponsorPresenceId FROM dbo.Institution AS i WHERE i.Id = @Id AND i.SponsorKind = 3 AND i.IsDeleted = 0;

    SELECT p.Id AS PresenceId,
           CAST(CASE WHEN EXISTS (SELECT 1
                                  FROM dbo.CongregationUser AS cu
                                  INNER JOIN dbo.UserDetails AS u ON u.Id = cu.UserId AND u.IsDeleted = 0
                                  WHERE cu.CongregationId = p.CongregationId AND cu.IsActive = 1
                                    AND (cu.ProvinceId IS NULL OR cu.ProvinceId = p.ProvinceId)
                                    AND (cu.HouseId IS NULL OR EXISTS (SELECT 1 FROM dbo.CongregationHouse AS h WHERE h.Id = cu.HouseId AND h.PresenceId = p.Id AND h.IsDeleted = 0)))
                     THEN 1 ELSE 0 END AS bit) AS IsPortalManaged
    FROM (SELECT 1 AS One) AS d
    LEFT JOIN (dbo.CongregationPresence AS p
               INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId AND c.CongregationType = @CongregationType)
           ON p.Id = @PresenceId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0;
END
GO
