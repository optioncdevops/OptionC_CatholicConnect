-- Checks of 072_Donor_CategoryStatus.sql (Donor.usp_Category_Manage ActionIds 3, 5, 7), inside one transaction that is rolled back.
-- Fictional organisation id 999999901 (no real organisation); nothing is left behind. Run: sqlcmd -C -I -b -d optionccom_ed -i this file.
SET NOCOUNT ON;
BEGIN TRANSACTION;
DECLARE @Org int = 999999901, @Other int = 999999902, @A int, @B int;
DECLARE @R TABLE (Outcome int, CategoryId int);
DECLARE @U nvarchar(100) = N'E2E Ksi' + NCHAR(0x0105) + N'zki', @UUpper nvarchar(100) = N'e2e KSI' + NCHAR(0x0104) + N'ZKI', @USearch nvarchar(100) = N'Ksi' + NCHAR(0x0105);

INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 1, @OrgId = @Org, @UserId = 0, @CategoryName = @U;
SELECT @A = CategoryId FROM @R; DELETE @R;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 1, @OrgId = @Org, @UserId = 0, @CategoryName = N'E2E Fund';
SELECT @B = CategoryId FROM @R; DELETE @R;

-- 3 deactivate: done, then again = not found; another organisation = not found
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 3, @OrgId = @Org, @UserId = 0, @CategoryId = @A;
SELECT 'deactivate' AS [case], CASE WHEN Outcome = 1 THEN 'Pass' ELSE 'Fail' END AS result FROM @R; DELETE @R;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 3, @OrgId = @Org, @UserId = 0, @CategoryId = @A;
SELECT 'deactivate twice = 2' AS [case], CASE WHEN Outcome = 2 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 7, @OrgId = @Other, @UserId = 0, @CategoryId = @A;
SELECT 'activate other org = 2' AS [case], CASE WHEN Outcome = 2 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;

-- 5 list: inactive rows are listed with IsDeleted 1, Unicode name kept; 6 picker leaves them out
-- ActionId 5 returns two result sets (page, TotalCount), so it cannot be read by INSERT ... EXEC: it is printed; expected one row, IsDeleted 1, and TotalCount 1.
SELECT 'list shows inactive (unicode search): read the next two result sets' AS [case], 'Check' AS result;
EXEC Donor.usp_Category_Manage @ActionId = 5, @OrgId = @Org, @UserId = 0, @PageSize = 100, @Search = @USearch;
DECLARE @Pick TABLE (CategoryId int, CategoryName nvarchar(100), IsGlobal bit);
INSERT @Pick EXEC Donor.usp_Category_Manage @ActionId = 6, @OrgId = @Org, @UserId = 0;
SELECT 'picker hides inactive' AS [case], CASE WHEN NOT EXISTS (SELECT 1 FROM @Pick WHERE CategoryId = @A) AND EXISTS (SELECT 1 FROM @Pick WHERE CategoryId = @B) THEN 'Pass' ELSE 'Fail' END;

-- 7 activate: name taken by an Active row = 3; free = 1; an Active row = 1 (no change)
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 1, @OrgId = @Org, @UserId = 0, @CategoryName = @UUpper;
DECLARE @C int = (SELECT CategoryId FROM @R); DELETE @R;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 7, @OrgId = @Org, @UserId = 0, @CategoryId = @A;
SELECT 'activate name in use = 3' AS [case], CASE WHEN Outcome = 3 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 3, @OrgId = @Org, @UserId = 0, @CategoryId = @C; DELETE @R;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 7, @OrgId = @Org, @UserId = 0, @CategoryId = @A;
SELECT 'activate = 1' AS [case], CASE WHEN Outcome = 1 AND (SELECT IsDeleted FROM Donor.OrgDonationPurposeCategory WHERE CategoryId = @A) = 0 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 7, @OrgId = @Org, @UserId = 0, @CategoryId = @B;
SELECT 'activate active row = 1' AS [case], CASE WHEN Outcome = 1 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;
DECLARE @G int = (SELECT TOP (1) CategoryId FROM Donor.OrgDonationPurposeCategory WHERE OrgId = -1);
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 7, @OrgId = @Org, @UserId = 0, @CategoryId = @G;
SELECT 'activate global = 2' AS [case], CASE WHEN Outcome = 2 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;

-- unknown ActionId
BEGIN TRY EXEC Donor.usp_Category_Manage @ActionId = 8, @OrgId = @Org, @UserId = 0; SELECT 'unknown ActionId' AS [case], 'Fail' AS result; END TRY
BEGIN CATCH SELECT 'unknown ActionId' AS [case], CASE WHEN ERROR_NUMBER() = 50001 THEN 'Pass' ELSE 'Fail' END AS result; END CATCH

-- 073: the Donor Rights menu row is hidden
SELECT '073 menu 223 hidden' AS [case], CASE WHEN EXISTS (SELECT 1 FROM Donor.Menu_List WHERE RoleId = 2 AND Menu_Id = 223 AND IsDeleted = 1) THEN 'Pass' ELSE 'Fail' END;
ROLLBACK TRANSACTION;
