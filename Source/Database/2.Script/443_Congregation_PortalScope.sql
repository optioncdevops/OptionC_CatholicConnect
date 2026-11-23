-- Religious Congregations, phase RC10 (owner decision 2026-11-23, rule 0.25): Congregation.fn_PortalScope, moved from dbo.fn_CongregationPortalScope because only the Congregation service
-- uses it. The body is the live definition of dbo.fn_CongregationPortalScope on 2026-11-23 (last script 392), unchanged except the schema and the names of the moved objects
-- (dbo.fn_CongregationPortalScope -> Congregation.fn_PortalScope, dbo.usp_CongregationPortal*_Manage -> Congregation.usp_*_Manage). The old dbo copy is dropped by
-- 454_dbo_CongregationPortal_Drop.sql once the Congregation API calls this one.
-- Depends on: 440_Congregation_Schema.sql and the objects named in the original header below. Safe to run more than once. Run with sqlcmd -C -I -b.
--
-- Original header (dbo version):
-- Religious Congregations, phase RC7 (README section 10, decision RC17): Congregation.fn_PortalScope, the presences a Congregation portal account may see, read by every portal
-- procedure of RC7 (scripts 393 to 399). Inline table-valued function (expanded into the caller's plan; no row is materialised).
-- Parameters, always from the token (never from the request): @CongregationId; @ProvinceId (a Provincial of a province, or a Local Superior: the province of the house's presence;
-- NULL = every presence of the congregation); @HouseId (a Local Superior only: the presence of that house; NULL for a Provincial).
-- Columns: PresenceId, DioceseId, DioceseName, DioceseCountryId (the "abroad" test of the absences), CongregationType (1 Men, 2 Women: the @CongregationType every Diocese procedure
-- takes), PresenceStatus (1 Present, 2 Withdrawn). Live presences only.
-- A Local Superior's members are further limited by each procedure to the current residents of @HouseId (an open Residence assignment, kind 1).
-- Indexes relied on: IX_CongregationPresence_CongregationId, PK_Congregation, PK_Diocese, PK_CongregationHouse.
-- Depends on: 460_dbo_Congregation.sql, 467_dbo_CongregationHouse.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER FUNCTION Congregation.fn_PortalScope (@CongregationId int, @ProvinceId int, @HouseId int)
RETURNS TABLE
AS
RETURN
    SELECT p.Id AS PresenceId, p.DioceseId, d.Name AS DioceseName, d.CountryId AS DioceseCountryId, c.CongregationType, p.Status AS PresenceStatus
    FROM dbo.CongregationPresence AS p
    INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
    INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
    WHERE p.CongregationId = @CongregationId AND p.IsDeleted = 0
      AND (@ProvinceId IS NULL OR p.ProvinceId = @ProvinceId)
      AND (@HouseId IS NULL OR EXISTS (SELECT 1 FROM dbo.CongregationHouse AS h WHERE h.Id = @HouseId AND h.PresenceId = p.Id AND h.IsDeleted = 0));
GO
