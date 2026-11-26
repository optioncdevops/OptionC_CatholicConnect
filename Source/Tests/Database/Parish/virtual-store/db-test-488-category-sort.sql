-- Database test of script 488 (Parish.usp_StoreCategory_Manage ActionId 5, the category list sorted by Display Order: the categories WITHOUT a display order come last, in both
-- directions, and categories with the same display order follow in name order). Fictional data in ONE transaction that is rolled back at the end; nothing is left behind.
-- Status of this file: written and run on the development database on 2026-11-25 (see the phase TEST.md); the three result sets are checked against the MUST notes by eye.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-488-category-sort.sql      (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

DECLARE @d int, @p int;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Store Sort Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZSSP1', N'ZZ Store Sort Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office@zz.test', 0); SET @p = SCOPE_IDENTITY();

INSERT INTO Parish.StoreCategory (ParishId, Name, DisplayOrder, IsInUse) VALUES
 (@p, N'Alpha No Order', NULL, 1), (@p, N'Bravo Second', 2, 1), (@p, N'Charlie First', 1, 1), (@p, N'Delta Second Too', 2, 1), (@p, N'Echo No Order', NULL, 1);

SELECT N'order ascending MUST be: Charlie First (1), Bravo Second (2), Delta Second Too (2), Alpha No Order (NULL), Echo No Order (NULL)' AS Note;
EXEC Parish.usp_StoreCategory_Manage @ActionId = 5, @ParishId = @p, @PageNumber = 1, @PageSize = 10, @SortBy = N'order', @SortDescending = 0;

SELECT N'order descending MUST be: the larger display order first and the blank ones last: Bravo Second (2), Delta Second Too (2, name order), Charlie First (1), Alpha No Order (NULL), Echo No Order (NULL)' AS Note;
EXEC Parish.usp_StoreCategory_Manage @ActionId = 5, @ParishId = @p, @PageNumber = 1, @PageSize = 10, @SortBy = N'order', @SortDescending = 1;

SELECT N'name ascending (unchanged) MUST be: Alpha No Order, Bravo Second, Charlie First, Delta Second Too, Echo No Order' AS Note;
EXEC Parish.usp_StoreCategory_Manage @ActionId = 5, @ParishId = @p, @PageNumber = 1, @PageSize = 10, @SortBy = N'name', @SortDescending = 0;

ROLLBACK TRANSACTION;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Name = N'ZZ Store Sort Diocese') + (SELECT COUNT(*) FROM Parish.StoreCategory WHERE Name LIKE N'%No Order') AS varchar(12)) AS LeftBehind;
