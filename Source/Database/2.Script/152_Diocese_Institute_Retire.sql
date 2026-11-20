-- Religious Congregations, phase RC1, decision RC10 (README sections 3 and 4, owner decision Q4): the retirement of the legacy per-diocese congregation list Diocese.Institute.
-- A one-time conversion, safe to run more than once:
--   1. Every live Diocese.Institute row (IsDeleted = 0, active or not) becomes a PENDING dbo.CongregationRequest of its diocese: CongregationType = ManageBy (1 Men, 2 Women,
--      the same values), Name = Name, Abbreviation = Code when it fits the column (nvarchar(20); Code is nvarchar(15), so it always does), LegacyInstituteId = Id, Notes naming
--      the source, RequestedBy NULL (no user: the system). Acutis reviews them like any request (approve as new, link to an existing master, or reject).
--      Skipped, and counted in the printed summary:
--        - a row already converted (a request of any status carries its LegacyInstituteId), so a second run inserts nothing;
--        - a row whose diocese already has a PENDING request of the same type and name (UX_CongregationRequest_Pending), or already has a congregation of the same type and name
--          present (the -99 / -98 rules of usp_CongregationRequest_Manage action 1). Such a row keeps its Diocese.Institute row; RC2 maps its pastors by name.
--   2. The Institutes menu (Diocese.ModuleFeature 12) is hidden: IsActive = 0. The menu read (Diocese.usp_Authentication_GetUser, script 043) and the User Rights screen
--      (Diocese.usp_UserRight_Manage, script 094) list active features only; the access check of the API (Diocese.usp_ModuleRight_GetAccess) does not read IsActive, so
--      Diocese.ModuleRight rows of feature 12 are kept and the Institutes API (InstituteController, the reports and the other features that read Diocese.Institute) keeps
--      working. No row is deleted.
-- Not done here: the pastors whose Diocese.Person.InstituteId points at an institute stay as they are. They become members of the congregation when the request is approved
-- and dbo.CongregationMember exists (phase RC2: the approval action 3 of usp_CongregationRequest_Manage moves them in by LegacyInstituteId). Diocese.Person.InstituteId and
-- Diocese.Institute are dropped only after that migration (a later phase).
-- Development database on 2026-11-19: 0 live institutes, so step 1 inserts nothing there; the conversion is proven inside a rolled-back test
-- (Source/Tests/Database/ReligiousCongregation/phase-1-details-houses-parishes-documents/db-test-152-institute-retire.sql).
-- Depends on: 008_Diocese_ModuleFeature.sql, 080_Diocese_Institute.sql, 142_dbo_Congregation.sql. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Live int, @AlreadyConverted int, @Duplicate int, @Inserted int, @MenuHidden int;

BEGIN TRANSACTION;

SELECT @Live = COUNT(1) FROM Diocese.Institute WHERE IsDeleted = 0;

SELECT @AlreadyConverted = COUNT(1)
FROM Diocese.Institute AS i
WHERE i.IsDeleted = 0 AND EXISTS (SELECT 1 FROM dbo.CongregationRequest AS r WHERE r.LegacyInstituteId = i.Id);

SELECT @Duplicate = COUNT(1)
FROM Diocese.Institute AS i
WHERE i.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM dbo.CongregationRequest AS r WHERE r.LegacyInstituteId = i.Id)
  AND (EXISTS (SELECT 1 FROM dbo.CongregationRequest AS r
               WHERE r.DioceseId = i.DioceseId AND r.CongregationType = i.ManageBy AND r.Name = i.Name AND r.Status = 1 AND r.IsDeleted = 0)
       OR EXISTS (SELECT 1 FROM dbo.CongregationPresence AS p
                  INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
                  WHERE p.DioceseId = i.DioceseId AND p.IsDeleted = 0 AND c.CongregationType = i.ManageBy AND c.Name = i.Name AND c.IsDeleted = 0));

INSERT INTO dbo.CongregationRequest (DioceseId, CongregationType, Name, Abbreviation, ProvinceName, Website, Notes, Status, LegacyInstituteId, RequestedBy)
SELECT i.DioceseId, i.ManageBy, i.Name, CASE WHEN LEN(i.Code) <= 20 THEN i.Code END, NULL, NULL,
       N'Converted from the legacy Institutes list (Institute Id ' + i.Code + N').', 1, i.Id, NULL
FROM Diocese.Institute AS i
INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId
WHERE i.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM dbo.CongregationRequest AS r WHERE r.LegacyInstituteId = i.Id)
  AND NOT EXISTS (SELECT 1 FROM dbo.CongregationRequest AS r
                  WHERE r.DioceseId = i.DioceseId AND r.CongregationType = i.ManageBy AND r.Name = i.Name AND r.Status = 1 AND r.IsDeleted = 0)
  AND NOT EXISTS (SELECT 1 FROM dbo.CongregationPresence AS p
                  INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
                  WHERE p.DioceseId = i.DioceseId AND p.IsDeleted = 0 AND c.CongregationType = i.ManageBy AND c.Name = i.Name AND c.IsDeleted = 0);
SET @Inserted = @@ROWCOUNT;

UPDATE Diocese.ModuleFeature SET IsActive = 0 WHERE Id = 12 AND IsActive = 1;
SET @MenuHidden = @@ROWCOUNT;

COMMIT TRANSACTION;

PRINT CONCAT(N'Institute retirement: live institutes ', @Live, N', already converted ', @AlreadyConverted, N', skipped as duplicate or present ', @Duplicate,
             N', requests inserted ', @Inserted, N', Institutes menu hidden now ', @MenuHidden, N'.');
GO
