-- Religious Congregations, phase RC8 (Doc/Migration/ReligiousCongregation/README.md section 10, decisions RC14 and RC20): the read-only switch. Once a congregation has an active portal
-- user whose scope covers a presence, the Diocese side only reads that presence's houses, members, formation, assignments, absences and works (the congregation manages them in its
-- portal); the diocese keeps writing its own items (the presence and agreement, the parish links, the documents, the approvals).
-- dbo.usp_CongregationPresence_PortalManaged is called by the DPCommon services before each of those writes (and by the Diocese app, through CongregationApproval/GetPortalManaged, to
-- hide the write buttons). It is a new object, so the RC0 to RC7 procedures stay unchanged (no new version of a procedure of RC7).
-- Parameters: @DioceseId and @CongregationType from the server (RC3); @ItemKind: 1 Presence, 2 House, 3 Member, 4 Assignment, 5 Absence, 6 Work; @Id: the row of that table.
-- Answer (one row, always): PresenceId (NULL when the item is not found in the diocese and type; the caller then lets its own procedure answer "not found"), IsPortalManaged bit.
-- "Covers": a dbo.CongregationUser with IsActive = 1, of a dbo.UserDetails row not deleted, of the presence's congregation, whose ProvinceId is NULL or the presence's province, and
-- (a Local Superior) whose house belongs to the presence.
-- Indexes relied on: PK of each item table, PK_CongregationMember, PK_CongregationPresence, IX_CongregationUser_CongregationId, PK_UserDetails, PK_CongregationHouse.
-- Depends on: 351_dbo_CongregationUser.sql, 302_dbo_CongregationAssignment.sql, 330_dbo_CongregationWork.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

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
    ELSE IF @ItemKind = 6
        SELECT @PresenceId = w.PresenceId FROM dbo.CongregationWork AS w WHERE w.Id = @Id AND w.IsDeleted = 0;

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
