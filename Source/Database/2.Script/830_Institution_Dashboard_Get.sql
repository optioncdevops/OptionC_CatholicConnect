-- =============================================================================================================
-- Script      : 830_Institution_Dashboard_Get.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN3 item IN3-7 (Doc/Migration/Institution/README.md section 9, the dashboard content): Institution.usp_Dashboard_Get, the counts of the
--               Dashboard of the Institution portal (feature 1) in one call. The institution (@InstitutionId) comes from the token. One purpose, so no @ActionId.
--               One row: CurrentStaff (live staff rows with no Date To), SignInStaff (current rows whose login is active here), Documents (live documents),
--               DocumentsExpiring (live documents whose Valid To falls from today to today + 90 days), JobRoles (live, active job roles).
--               The Compliance Renewals card is a placeholder until IN5 (no table yet).
-- Indexes     : IX_InstitutionStaff_List, UX_InstitutionUser_UserId_InstitutionId, IX_InstitutionDocument_List, IX_InstitutionDocument_ValidTo, IX_JobRole_List. Every count
--               is a range seek on one institution.
-- Depends on  : 621, 622, 814.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_Dashboard_Get
    @InstitutionId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @Until date = DATEADD(DAY, 90, @Today);

    SELECT (SELECT COUNT(1) FROM dbo.InstitutionStaff AS s WHERE s.InstitutionId = @InstitutionId AND s.IsDeleted = 0 AND s.DateTo IS NULL) AS CurrentStaff,
           (SELECT COUNT(1) FROM dbo.InstitutionStaff AS s
            INNER JOIN Institution.InstitutionUser AS iu ON iu.UserId = s.AccountUserId AND iu.InstitutionId = s.InstitutionId AND iu.IsActive = 1
            WHERE s.InstitutionId = @InstitutionId AND s.IsDeleted = 0 AND s.DateTo IS NULL) AS SignInStaff,
           (SELECT COUNT(1) FROM dbo.InstitutionDocument AS d WHERE d.InstitutionId = @InstitutionId AND d.IsDeleted = 0) AS Documents,
           (SELECT COUNT(1) FROM dbo.InstitutionDocument AS d
            WHERE d.InstitutionId = @InstitutionId AND d.IsDeleted = 0 AND d.ValidTo >= @Today AND d.ValidTo <= @Until) AS DocumentsExpiring,
           (SELECT COUNT(1) FROM Institution.JobRole AS r WHERE r.InstitutionId = @InstitutionId AND r.IsDeleted = 0 AND r.IsActive = 1) AS JobRoles;
END
GO
