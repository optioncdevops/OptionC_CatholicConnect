-- NOT RUN by the author (no database secret available): read the expectations printed before each call.
-- Check of scripts 575 to 577: a diocese that a Religious Congregation refers to is in use (575), and the congregation and province delete / type lock are one locked transaction (576, 577).
-- Run with sqlcmd -C -I -b -i against optionccom_parish after 575 to 577 have been applied (twice: the scripts are re-runnable). Every change is rolled back at the end.
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @country int = (SELECT TOP 1 Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @dioceseId int, @congregationId int;

-- A diocese without states in its country is not needed: the row is inserted directly, as the unit under test is the delete and the InUse flag.
INSERT INTO dbo.Diocese (Code, Name, CountryId, CreatedBy) VALUES (N'ZZ575', N'Zz Test Diocese 575', @country, 1);
SET @dioceseId = CAST(SCOPE_IDENTITY() AS int);

PRINT '-- 575 a fresh diocese: InUse = 0 in the list';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 5, @Search = N'Zz Test Diocese 575', @SortBy = N'name', @SortDescending = 0;

INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm, HomeDioceseId, CreatedBy) VALUES (1, N'Zz Test Congregation 575', 2, 1, @dioceseId, 1);
SET @congregationId = CAST(SCOPE_IDENTITY() AS int);

PRINT '-- 575 the diocese is the home diocese of a congregation: InUse = 1, and the delete answers Result -7';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 5, @Search = N'Zz Test Diocese 575', @SortBy = N'name', @SortDescending = 0;
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 3, @Id = @dioceseId, @UpdatedBy = 1;

PRINT '-- 576 a congregation without presence, province or account: delete answers Result 1; a second delete answers 0';
EXEC dbo.usp_Congregation_Manage @ActionId = 3, @Id = @congregationId, @UpdatedBy = 1;
EXEC dbo.usp_Congregation_Manage @ActionId = 3, @Id = @congregationId, @UpdatedBy = 1;

PRINT '-- 575 the congregation is gone: the diocese is no longer in use by it; a not deleted request of the diocese keeps it in use';
INSERT INTO dbo.CongregationRequest (DioceseId, CongregationType, Name, RequestedBy) VALUES (@dioceseId, 1, N'Zz Test Request 575', 1);
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 3, @Id = @dioceseId, @UpdatedBy = 1;

PRINT '-- 577 province delete of an unknown id answers Result 0';
EXEC dbo.usp_CongregationProvince_Manage @ActionId = 3, @Id = 0, @UpdatedBy = 1;

PRINT '-- open transactions after the calls (expect 1: only the one of this script)';
SELECT @@TRANCOUNT AS OpenTransactions;

ROLLBACK TRANSACTION;
