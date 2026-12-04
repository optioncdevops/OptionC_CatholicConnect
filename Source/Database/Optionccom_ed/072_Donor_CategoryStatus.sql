-- Charitable Organization Donation: a Status per category (owner review 2026-12-01). The page lists every category of the organisation and the
-- global one with its status, Active (IsDeleted 0) or Inactive (IsDeleted 1), and the action column activates or deactivates the organisation's own
-- categories; the "Include Deleted Category" switch is removed. The status is the legacy soft-delete flag Donor.OrgDonationPurposeCategory.IsDeleted
-- (no new column): an Inactive category is left out of the pickers and the donation checks exactly as a deleted one was (015, 020, 021 read
-- IsDeleted), and Deactivate is the former Delete (ActionId 3, unchanged). Activate is new (ActionId 7).
-- Also fixed: 056 re-created the procedure with @CategoryName and @Search varchar(100), undoing the nvarchar(100) of 051 (the column is
-- nvarchar(100) since 051); both parameters are nvarchar(100) again.
--
-- Outcome codes (column Outcome, the Application enum DonationOutcome): 1 done, 2 not found, 3 name in use.
--
-- Objects: Donor.usp_Category_Manage version 3 (text of 056; ActionIds 1, 2, 4 and 6 unchanged), @ActionId in ascending order with no gaps:
--       1 = create (DefaultNumber.One), 2 = update (DefaultNumber.Two): as 014 (only an Active row can be renamed).
--       3 = deactivate (DefaultNumber.Three): IsDeleted 1, LastUpdatedOn of the organisation's own Active row; 2 otherwise. Answer: Outcome, CategoryId.
--       4 = get (DefaultNumber.Four): as 014 (Active rows only).
--       5 = list (DefaultNumber.Five): every row of the organisation and the global one, Active and Inactive (the @IncludeDeleted parameter is
--           gone); columns CategoryId, CategoryName, IsDeleted, IsGlobal; contains-search on the name (056), sort name with CategoryId as tie-breaker,
--           page and total count (second result set).
--       6 = picker (DefaultNumber.Six): as 014 (Active rows only).
--       7 = activate (DefaultNumber.Seven): 2 unless the category is the organisation's own row; 3 when an Active row of the organisation or the
--           global one has the name; else IsDeleted 0, LastUpdatedOn (an Active row stays Active, Outcome 1). One transaction, the names read with
--           UPDLOCK, HOLDLOCK. Answer: Outcome, CategoryId.
--       Any other @ActionId is raised with THROW 50001.
-- Indexes relied on: IX_OrgDonationPurposeCategory_OrgId_IsDeleted (014, 051) for 5 and 6; the primary key for 3 and 7.
-- Plan check: the list reads OrgId IN (@OrgId, -1), a few dozen rows per organisation (51 rows on dev); the 100,000-row check is waived by the owner.
-- Depends on: 014, 051, 056. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Category_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @CategoryId     int           = NULL,
    @CategoryName   nvarchar(100) = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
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
    ELSE IF @ActionId = 3   -- deactivate (own Active row only)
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
    ELSE IF @ActionId = 5   -- list: every row with its status, one page, then the total count
    BEGIN
        SELECT c.CategoryId, c.CategoryName, CAST(ISNULL(c.IsDeleted, 0) AS bit) AS IsDeleted,
               CAST(CASE WHEN c.OrgId = @GlobalOrgId THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId)
          AND (@Pattern IS NULL OR c.CategoryName LIKE @Pattern)
        ORDER BY CASE WHEN @SortDescending = 0 THEN c.CategoryName END ASC,
                 CASE WHEN @SortDescending = 1 THEN c.CategoryName END DESC,
                 c.CategoryId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId)
          AND (@Pattern IS NULL OR c.CategoryName LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- picker
        SELECT c.CategoryId, c.CategoryName, CAST(CASE WHEN c.OrgId = @GlobalOrgId THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL)
        ORDER BY c.CategoryName, c.CategoryId;
    ELSE IF @ActionId = 7   -- activate (own row only; the name must be free among the Active rows)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Name nvarchar(100);
            SELECT @Name = c.CategoryName
            FROM Donor.OrgDonationPurposeCategory AS c WITH (UPDLOCK, HOLDLOCK)
            WHERE c.CategoryId = @CategoryId AND c.OrgId = @OrgId;

            IF @@ROWCOUNT = 0
                SET @Outcome = 2;
            ELSE IF EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c WITH (UPDLOCK, HOLDLOCK)
                            WHERE c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL) AND c.CategoryName = @Name
                              AND c.CategoryId <> @CategoryId)
                SET @Outcome = 3;
            ELSE
            BEGIN
                UPDATE Donor.OrgDonationPurposeCategory SET IsDeleted = 0, LastUpdatedOn = GETDATE() WHERE CategoryId = @CategoryId AND IsDeleted = 1;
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
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO
