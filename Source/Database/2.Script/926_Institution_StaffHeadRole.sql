-- =============================================================================================================
-- Script      : 926_Institution_StaffHeadRole.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, one current holder per Head role (owner decision 2026-12-15, QC: "able to select two or more principal role"). A job role of the
--               category 1 Head (dbo.InstitutionRoleCategory: Principal, President, Director, Administrator and any role an institution files under Head, IN32) may
--               have at most ONE current staff row per institution (dbo.InstitutionStaff with DateTo NULL and IsDeleted 0). Two different Head roles may be held at
--               the same time (a President and a Principal, common in US Catholic high schools); the rule is per role, not per category.
--               The guard is an indexed view, so every path that writes a staff row or changes a role's category is held to it, also under concurrency: Add Staff,
--               Edit Staff (role change), Import Staff (827, 829 and their replacements 927, 928), the first Admin of a new institution (823, 625), a new Admin
--               (822), a congregation assignment (800 through 801, 802, 803) and a category change on the Job Roles page (825, replaced by 929). A second current
--               holder raises error 2601 on UX_StaffHeadRole; scripts 927 to 929 check first and answer a code the API turns into a message (the callers that
--               only map 2601, 801 / 802 / 803 and 822, answer their own "already holds" code).
-- Objects     : view Institution.vw_StaffHeadRole (WITH SCHEMABINDING): one row per current staff row whose job role is in category 1 (Id, InstitutionId, JobRoleId).
--               UNIQUE CLUSTERED INDEX UX_StaffHeadRole (InstitutionId, JobRoleId).
-- Before      : the index cannot be created while an institution already has two current holders of one Head role; the check below lists them and stops
--               (checked on optionccom_parish 2026-12-15: none).
-- Settings    : an indexed view needs ANSI_NULLS, QUOTED_IDENTIFIER, ANSI_PADDING, ANSI_WARNINGS, ARITHABORT, CONCAT_NULL_YIELDS_NULL ON and NUMERIC_ROUNDABORT OFF for
--               the sessions that change the base tables. The procedures are created with sqlcmd -I (QUOTED_IDENTIFIER ON) and SqlClient connects with ANSI_WARNINGS
--               ON (ARITHABORT then follows), as the filtered indexes of dbo.InstitutionStaff already require.
-- Depends on  : 621 (Institution.JobRole), 622 (dbo.InstitutionStaff), 620 (dbo.InstitutionRoleCategory).
-- Re-runnable : yes (the view is created only when missing: ALTER VIEW would drop its index; the index only when missing). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-15.
-- =============================================================================================================

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO

IF EXISTS (SELECT 1
           FROM dbo.InstitutionStaff AS s
           INNER JOIN Institution.JobRole AS r ON r.Id = s.JobRoleId
           WHERE r.RoleCategoryId = 1 AND s.DateTo IS NULL AND s.IsDeleted = 0
           GROUP BY s.InstitutionId, s.JobRoleId
           HAVING COUNT(1) > 1)
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Institution.vw_StaffHeadRole') AND name = N'UX_StaffHeadRole')
BEGIN
    SELECT s.InstitutionId, s.JobRoleId, COUNT(1) AS CurrentHolders
    FROM dbo.InstitutionStaff AS s
    INNER JOIN Institution.JobRole AS r ON r.Id = s.JobRoleId
    WHERE r.RoleCategoryId = 1 AND s.DateTo IS NULL AND s.IsDeleted = 0
    GROUP BY s.InstitutionId, s.JobRoleId
    HAVING COUNT(1) > 1;

    THROW 50010, N'An institution has two current holders of one Head role: end all but one (Staff, End) before running this script.', 1;
END
GO

IF OBJECT_ID(N'Institution.vw_StaffHeadRole', N'V') IS NULL
    EXEC (N'CREATE VIEW Institution.vw_StaffHeadRole
WITH SCHEMABINDING
AS
SELECT s.Id, s.InstitutionId, s.JobRoleId
FROM dbo.InstitutionStaff AS s
INNER JOIN Institution.JobRole AS r ON r.Id = s.JobRoleId
WHERE r.RoleCategoryId = 1 AND s.DateTo IS NULL AND s.IsDeleted = 0;');
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Institution.vw_StaffHeadRole') AND name = N'UX_StaffHeadRole')
    CREATE UNIQUE CLUSTERED INDEX UX_StaffHeadRole ON Institution.vw_StaffHeadRole (InstitutionId, JobRoleId);
GO
