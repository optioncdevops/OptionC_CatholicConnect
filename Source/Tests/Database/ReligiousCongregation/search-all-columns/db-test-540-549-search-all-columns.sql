-- Check of scripts 540 to 549 (read only): every procedure must still exist and no longer use the prefix-only search on its list.
-- Run with sqlcmd -C -I -b after the scripts. Raises an error when a definition still holds "@Search + N'%'" in the list statements it replaced.
SET NOCOUNT ON;
DECLARE @Names TABLE (Name nvarchar(200) NOT NULL);
INSERT INTO @Names VALUES (N'dbo.usp_Congregation_Manage'), (N'dbo.usp_CongregationProvince_Manage'), (N'dbo.usp_CongregationRequest_Manage'), (N'dbo.usp_CongregationUser_Manage'),
    (N'Congregation.usp_Portal_Manage'), (N'Congregation.usp_House_Manage'), (N'Congregation.usp_Work_Manage'), (N'Congregation.usp_Parish_Manage'), (N'Congregation.usp_Member_Manage'),
    (N'Congregation.usp_Formation_Manage'), (N'Congregation.usp_Assignment_Manage'), (N'Congregation.usp_Absence_Manage');
SELECT n.Name, CASE WHEN OBJECT_ID(n.Name) IS NULL THEN N'MISSING' WHEN OBJECT_DEFINITION(OBJECT_ID(n.Name)) LIKE N'%@Pattern%' THEN N'OK' ELSE N'NOT UPDATED' END AS Result
FROM @Names AS n;
IF EXISTS (SELECT 1 FROM @Names AS n WHERE OBJECT_ID(n.Name) IS NULL OR OBJECT_DEFINITION(OBJECT_ID(n.Name)) NOT LIKE N'%@Pattern%')
    THROW 50010, 'A congregation list procedure does not hold the search-all-columns predicate.', 1;
