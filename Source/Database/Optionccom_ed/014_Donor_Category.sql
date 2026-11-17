-- Charitable organisation donation categories of the Admin (Donor phase 2 slice A, PHASE.md 2.1, item D-A.25). Legacy re-specified (read with
-- OBJECT_DEFINITION): Donor.GetOrganizationDonationCategory (ActionId 1 add, 2 rename / delete, other list) and Donor.GetOrganizationCategory
-- (edit load), page AREA\Views\DonationDetails\OrgDonationPurposeView.cshtml (analysis 1.4).
-- Not carried over (PHASE.md 1.1, defects 1, 2, 20, 26): the organisation and category id from the browser without a check (a category is changed
-- only when it is the token organisation's own, not deleted row; the global row OrgId -1 "General" and other organisations' rows answer not found,
-- so the global row is read-only, legacy grid); the duplicate check that counted deleted rows (now among the not-deleted rows of the organisation
-- and the global row only, so a deleted name can be added again); the letters-only rule of the browser (never enforced on the data: names with
-- spaces, digits and symbols exist); the whole list returned to the browser on every write (now a paged list in SQL).
-- Kept from the legacy: the table Donor.OrgDonationPurposeCategory and its rows as they are (51, 22 deleted; 43 of organisations not in
-- dbo.Organizations); case-insensitive names (database collation SQL_Latin1_General_CP1_CI_AS; trailing spaces do not count); soft delete
-- (IsDeleted 1, LastUpdatedOn); a category used by donations can be deleted and old rows keep its id; the list = organisation + global, sorted by
-- name, deleted rows only with "Include Deleted Category".
--
-- Outcome codes (column Outcome, the Application enum DonationOutcome): 1 done, 2 not found (unknown, deleted, global or another organisation's
-- category), 3 name in use (a not-deleted category of the organisation or the global one has the name).
--
-- Objects:
--   IX_OrgDonationPurposeCategory_OrgId_IsDeleted  Donor.OrgDonationPurposeCategory (OrgId, IsDeleted) INCLUDE (CategoryName) (legacy table, reused;
--       created only when missing): the categories of one organisation and the global row.
--   Donor.usp_Category_Manage (Admin; @OrgId and @UserId of the token), @ActionId in ascending order with no gaps:
--       1 = create (DefaultNumber.One): 3 when the name is in use; else the row (OrgId the token's, IsDeleted 0, CreatedOn now). The names are read
--           with UPDLOCK, HOLDLOCK in one transaction. Answer: Outcome, CategoryId.
--       2 = update (DefaultNumber.Two): 2 unless the category is the organisation's own, not-deleted row; 3 when another not-deleted row of the
--           organisation or the global row has the name (its own name, in any case, is allowed); else CategoryName, LastUpdatedOn. One transaction.
--           Answer: Outcome, CategoryId.
--       3 = delete (DefaultNumber.Three): soft delete (IsDeleted 1, LastUpdatedOn) of the organisation's own, not-deleted row; 2 otherwise.
--           Answer: Outcome, CategoryId.
--       4 = get (DefaultNumber.Four): CategoryId, CategoryName, IsDeleted, IsGlobal of the organisation's own or the global row, not deleted
--           (legacy Donor.GetOrganizationCategory read IsDeleted = 0); no row otherwise.
--       5 = list (DefaultNumber.Five): the organisation's and the global rows, deleted ones only with @IncludeDeleted = 1; search = name prefix;
--           sort name (the only sort, legacy) ascending or descending, CategoryId as tie-breaker; columns CategoryId, CategoryName, IsDeleted,
--           IsGlobal; page and total count (second result set).
--       6 = picker (DefaultNumber.Six): CategoryId, CategoryName, IsGlobal of the organisation's and the global rows, not deleted, by name (the
--           in-hand form and the donation filters; bounded by the organisation, returned whole).
--       Any other @ActionId is raised with THROW 50001.
-- Plan check (2026-11-16, SET STATISTICS IO ON, real data: 51 rows; the 100,000-row seed of rule 0.28 was not run, PHASE.md 3 open): see LOG.md
-- for the numbers of 5 (page of 10) and 6.
-- Depends on: nothing of the earlier scripts. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OrgDonationPurposeCategory_OrgId_IsDeleted' AND object_id = OBJECT_ID(N'Donor.OrgDonationPurposeCategory'))
    CREATE INDEX IX_OrgDonationPurposeCategory_OrgId_IsDeleted ON Donor.OrgDonationPurposeCategory (OrgId, IsDeleted) INCLUDE (CategoryName);
GO

CREATE OR ALTER PROCEDURE Donor.usp_Category_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @CategoryId     int          = NULL,
    @CategoryName   varchar(100) = NULL,
    @IncludeDeleted bit          = 0,
    @PageNumber     int          = 1,
    @PageSize       int          = 10,
    @Search         varchar(100) = NULL,
    @SortBy         varchar(50)  = NULL,
    @SortDescending bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int;
    DECLARE @GlobalOrgId int = -1;

    IF @ActionId IN (1, 2)   -- create, update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c WITH (UPDLOCK, HOLDLOCK)
                                             WHERE c.CategoryId = @CategoryId AND c.OrgId = @OrgId AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL))
                SET @Outcome = 2;
            ELSE IF EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c WITH (UPDLOCK, HOLDLOCK)
                            WHERE c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL) AND c.CategoryName = @CategoryName
                              AND (@ActionId = 1 OR c.CategoryId <> @CategoryId))
                SET @Outcome = 3;
            ELSE IF @ActionId = 1
            BEGIN
                INSERT INTO Donor.OrgDonationPurposeCategory (CategoryName, OrgId, IsDeleted, CreatedOn)
                VALUES (@CategoryName, @OrgId, 0, GETDATE());

                SET @CategoryId = CAST(SCOPE_IDENTITY() AS int);
                SET @Outcome = 1;
            END
            ELSE
            BEGIN
                UPDATE Donor.OrgDonationPurposeCategory SET CategoryName = @CategoryName, LastUpdatedOn = GETDATE() WHERE CategoryId = @CategoryId;
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @CategoryId ELSE 0 END AS CategoryId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft, own row only)
    BEGIN
        UPDATE Donor.OrgDonationPurposeCategory
        SET IsDeleted = 1, LastUpdatedOn = GETDATE()
        WHERE CategoryId = @CategoryId AND OrgId = @OrgId AND (IsDeleted = 0 OR IsDeleted IS NULL);

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 2 END AS Outcome, @CategoryId AS CategoryId;
    END
    ELSE IF @ActionId = 4   -- get
        SELECT c.CategoryId, c.CategoryName, CAST(ISNULL(c.IsDeleted, 0) AS bit) AS IsDeleted,
               CAST(CASE WHEN c.OrgId = @GlobalOrgId THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.CategoryId = @CategoryId AND c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL);
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        SELECT c.CategoryId, c.CategoryName, CAST(ISNULL(c.IsDeleted, 0) AS bit) AS IsDeleted,
               CAST(CASE WHEN c.OrgId = @GlobalOrgId THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId)
          AND (@IncludeDeleted = 1 OR c.IsDeleted = 0 OR c.IsDeleted IS NULL)
          AND (@Search IS NULL OR c.CategoryName LIKE @Search + '%')
        ORDER BY CASE WHEN @SortDescending = 0 THEN c.CategoryName END ASC,
                 CASE WHEN @SortDescending = 1 THEN c.CategoryName END DESC,
                 c.CategoryId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId)
          AND (@IncludeDeleted = 1 OR c.IsDeleted = 0 OR c.IsDeleted IS NULL)
          AND (@Search IS NULL OR c.CategoryName LIKE @Search + '%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- picker
        SELECT c.CategoryId, c.CategoryName, CAST(CASE WHEN c.OrgId = @GlobalOrgId THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL)
        ORDER BY c.CategoryName, c.CategoryId;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
