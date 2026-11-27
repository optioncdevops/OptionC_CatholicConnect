-- Phase 11 (Organizations from Donor), database checks of ParishAcutis.usp_Organization_Manage (script Optionccom_ed/062). Read only: nothing is written.
-- Run with sqlcmd -C -I -b -W -s "|" -d optionccom_ed -i db-test-organization.sql (password in SQLCMDPASSWORD).
-- Each case prints a label row, then the procedure's result sets; EXPECT lines are computed here from dbo.Organizations directly, to compare with.
SET NOCOUNT ON;

DECLARE @AnyId int = (SELECT MIN(OrganizationId) FROM dbo.Organizations);
DECLARE @UnknownId int = (SELECT MAX(OrganizationId) + 1000 FROM dbo.Organizations);

SELECT 'DB-1 list page 1 size 5, default sort (name)' AS [Case], (SELECT COUNT(*) FROM dbo.Organizations) AS ExpectTotalCount;
EXEC ParishAcutis.usp_Organization_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 5;

SELECT 'DB-2 list sort id descending, page 1 size 3' AS [Case], (SELECT MAX(OrganizationId) FROM dbo.Organizations) AS ExpectFirstId;
EXEC ParishAcutis.usp_Organization_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 3, @SortBy = 'id', @SortDescending = 1;

SELECT 'DB-3 list search by id (contains)' AS [Case], @AnyId AS SearchedId;
DECLARE @IdText nvarchar(20) = CAST(@AnyId AS nvarchar(20));
EXEC ParishAcutis.usp_Organization_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 3, @Search = @IdText;

SELECT 'DB-4 list search Yes (Donor or Event access)' AS [Case],
       (SELECT COUNT(*) FROM dbo.Organizations WHERE ISNULL(IsDMSAccess, 0) = 1 OR ISNULL(IsEMSAccess, 0) = 1) AS ExpectAtLeast;
EXEC ParishAcutis.usp_Organization_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 1, @Search = N'Yes';

SELECT 'DB-5 list search wildcard is literal (% matches nothing unless a name holds %)' AS [Case],
       (SELECT COUNT(*) FROM dbo.Organizations WHERE CHARINDEX(N'%', OrganizationName) > 0) AS ExpectTotalCount;
EXEC ParishAcutis.usp_Organization_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 1, @Search = N'%';

SELECT 'DB-6 list page past the end: no rows, same total' AS [Case], (SELECT COUNT(*) FROM dbo.Organizations) AS ExpectTotalCount;
EXEC ParishAcutis.usp_Organization_Manage @ActionId = 5, @PageNumber = 1000, @PageSize = 10;

SELECT 'DB-7 get by id: one row' AS [Case], @AnyId AS Id;
EXEC ParishAcutis.usp_Organization_Manage @ActionId = 4, @OrganizationId = @AnyId;

SELECT 'DB-8 get unknown id: no row' AS [Case], @UnknownId AS Id;
EXEC ParishAcutis.usp_Organization_Manage @ActionId = 4, @OrganizationId = @UnknownId;

SELECT 'DB-9 unknown ActionId: error 50001' AS [Case];
BEGIN TRY
    EXEC ParishAcutis.usp_Organization_Manage @ActionId = 99;
    SELECT 'FAIL: no error' AS Result;
END TRY
BEGIN CATCH
    SELECT CASE WHEN ERROR_NUMBER() = 50001 THEN 'PASS' ELSE 'FAIL' END AS Result, ERROR_NUMBER() AS ErrorNumber;
END CATCH;
