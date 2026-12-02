-- Checks of 076_Donor_CategoryActive.sql (Donor.usp_Category_Manage version 4: Status and Delete separate), inside one transaction that is rolled back.
-- Fictional organisation id 999999901 (no real organisation); nothing is left behind. Run: sqlcmd -C -I -b -d optionccom_ed -i this file.
SET NOCOUNT ON;
BEGIN TRANSACTION;
DECLARE @Org int = 999999901, @Other int = 999999902, @A int, @B int, @C int;
DECLARE @R TABLE (Outcome int, CategoryId int);
DECLARE @Pick TABLE (CategoryId int, CategoryName nvarchar(100), IsGlobal bit);
DECLARE @Get TABLE (CategoryId int, CategoryName nvarchar(100), IsActive bit, IsGlobal bit);

INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 1, @OrgId = @Org, @UserId = 0, @CategoryName = N'E2E Building';
SELECT @A = CategoryId FROM @R; DELETE @R;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 1, @OrgId = @Org, @UserId = 0, @CategoryName = N'E2E Fund';
SELECT @B = CategoryId FROM @R; DELETE @R;
SELECT 'create is Active' AS [case], CASE WHEN (SELECT IsActive FROM Donor.OrgDonationPurposeCategory WHERE CategoryId = @A) = 1 THEN 'Pass' ELSE 'Fail' END AS result;

-- 7 change status: deactivate, deactivate again (still 1, no change), activate; another organisation and the global row = 2
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 7, @OrgId = @Org, @UserId = 0, @CategoryId = @A, @IsActive = 0;
SELECT 'deactivate = 1' AS [case], CASE WHEN Outcome = 1 AND (SELECT IsActive FROM Donor.OrgDonationPurposeCategory WHERE CategoryId = @A) = 0
                                         AND (SELECT IsDeleted FROM Donor.OrgDonationPurposeCategory WHERE CategoryId = @A) = 0 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 7, @OrgId = @Other, @UserId = 0, @CategoryId = @A, @IsActive = 1;
SELECT 'status other org = 2' AS [case], CASE WHEN Outcome = 2 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;
DECLARE @G int = (SELECT TOP (1) CategoryId FROM Donor.OrgDonationPurposeCategory WHERE OrgId = -1);
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 7, @OrgId = @Org, @UserId = 0, @CategoryId = @G, @IsActive = 0;
SELECT 'status global General = 2' AS [case], CASE WHEN Outcome = 2 AND (SELECT IsActive FROM Donor.OrgDonationPurposeCategory WHERE CategoryId = @G) = 1 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;

-- 6 picker leaves the Inactive row out; 4 get still answers it with IsActive 0
INSERT @Pick EXEC Donor.usp_Category_Manage @ActionId = 6, @OrgId = @Org, @UserId = 0;
SELECT 'picker hides inactive' AS [case], CASE WHEN NOT EXISTS (SELECT 1 FROM @Pick WHERE CategoryId = @A) AND EXISTS (SELECT 1 FROM @Pick WHERE CategoryId = @B) THEN 'Pass' ELSE 'Fail' END;
INSERT @Get EXEC Donor.usp_Category_Manage @ActionId = 4, @OrgId = @Org, @UserId = 0, @CategoryId = @A;
SELECT 'get inactive' AS [case], CASE WHEN EXISTS (SELECT 1 FROM @Get WHERE CategoryId = @A AND IsActive = 0) THEN 'Pass' ELSE 'Fail' END; DELETE @Get;

-- 2 update: an Inactive row can be renamed and stays Inactive; a name used by another not-deleted row (Active or Inactive) = 3
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 2, @OrgId = @Org, @UserId = 0, @CategoryId = @A, @CategoryName = N'E2E Building Renamed';
SELECT 'edit inactive = 1' AS [case], CASE WHEN Outcome = 1 AND (SELECT CategoryName FROM Donor.OrgDonationPurposeCategory WHERE CategoryId = @A) = N'E2E Building Renamed'
                                            AND (SELECT IsActive FROM Donor.OrgDonationPurposeCategory WHERE CategoryId = @A) = 0 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 2, @OrgId = @Org, @UserId = 0, @CategoryId = @B, @CategoryName = N'E2E Building Renamed';
SELECT 'rename to inactive name = 3' AS [case], CASE WHEN Outcome = 3 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 1, @OrgId = @Org, @UserId = 0, @CategoryName = N'E2E Fund';
SELECT 'create duplicate = 3' AS [case], CASE WHEN Outcome = 3 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;

INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 7, @OrgId = @Org, @UserId = 0, @CategoryId = @A, @IsActive = 1;
SELECT 'activate = 1' AS [case], CASE WHEN Outcome = 1 AND (SELECT IsActive FROM Donor.OrgDonationPurposeCategory WHERE CategoryId = @A) = 1 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;

-- 3 delete: done, deleted row gone from get and from the list, delete again = 2, status of a deleted row = 2, edit of a deleted row = 2
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 3, @OrgId = @Org, @UserId = 0, @CategoryId = @B;
SELECT 'delete = 1' AS [case], CASE WHEN Outcome = 1 AND (SELECT IsDeleted FROM Donor.OrgDonationPurposeCategory WHERE CategoryId = @B) = 1 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 3, @OrgId = @Org, @UserId = 0, @CategoryId = @B;
SELECT 'delete twice = 2' AS [case], CASE WHEN Outcome = 2 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 7, @OrgId = @Org, @UserId = 0, @CategoryId = @B, @IsActive = 1;
SELECT 'status of deleted = 2' AS [case], CASE WHEN Outcome = 2 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 2, @OrgId = @Org, @UserId = 0, @CategoryId = @B, @CategoryName = N'E2E Fund Again';
SELECT 'edit deleted = 2' AS [case], CASE WHEN Outcome = 2 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 3, @OrgId = @Org, @UserId = 0, @CategoryId = @G;
SELECT 'delete global General = 2' AS [case], CASE WHEN Outcome = 2 THEN 'Pass' ELSE 'Fail' END FROM @R; DELETE @R;
INSERT @Get EXEC Donor.usp_Category_Manage @ActionId = 4, @OrgId = @Org, @UserId = 0, @CategoryId = @B;
SELECT 'get deleted = none' AS [case], CASE WHEN NOT EXISTS (SELECT 1 FROM @Get) THEN 'Pass' ELSE 'Fail' END;
INSERT @R EXEC Donor.usp_Category_Manage @ActionId = 1, @OrgId = @Org, @UserId = 0, @CategoryName = N'E2E Fund';
SELECT 'deleted name is free = 1' AS [case], CASE WHEN Outcome = 1 THEN 'Pass' ELSE 'Fail' END FROM @R; SELECT @C = CategoryId FROM @R; DELETE @R;

-- 5 list: two result sets (page, TotalCount), so it cannot be read by INSERT ... EXEC; printed. Expected: 'E2E Building Renamed' (IsActive 1) and the new
-- 'E2E Fund' (IsActive 1), not the deleted 'E2E Fund' (id @B); TotalCount 2.
SELECT 'list hides deleted: read the next two result sets' AS [case], 'Check' AS result;
EXEC Donor.usp_Category_Manage @ActionId = 5, @OrgId = @Org, @UserId = 0, @PageSize = 100, @Search = N'E2E';

-- In-Hand and Giving accept and offer Active categories only
SELECT 'InHand checks IsActive' AS [case], CASE WHEN OBJECT_DEFINITION(OBJECT_ID('Donor.usp_InHand_Manage')) LIKE '%c.IsDeleted IS NULL) AND c.IsActive = 1)%' THEN 'Pass' ELSE 'Fail' END;
SELECT 'Giving checks and picks IsActive' AS [case], CASE WHEN (LEN(OBJECT_DEFINITION(OBJECT_ID('Donor.usp_Giving_Manage'))) - LEN(REPLACE(OBJECT_DEFINITION(OBJECT_ID('Donor.usp_Giving_Manage')), 'c.IsActive = 1', ''))) / LEN('c.IsActive = 1') = 2 THEN 'Pass' ELSE 'Fail' END;

-- unknown ActionId
BEGIN TRY EXEC Donor.usp_Category_Manage @ActionId = 8, @OrgId = @Org, @UserId = 0; SELECT 'unknown ActionId' AS [case], 'Fail' AS result; END TRY
BEGIN CATCH SELECT 'unknown ActionId' AS [case], CASE WHEN ERROR_NUMBER() = 50001 THEN 'Pass' ELSE 'Fail' END AS result; END CATCH
ROLLBACK TRANSACTION;
