-- Donor.usp_Category_Manage (text of 014) version 2: the Donation Categories grid (ActionId 5) matches the typed text anywhere in the Category Name, in any case, not only at its start (owner request, same approach as
-- ../2.Script/168). The grid shows the name only, so that is the one column searched. The wildcards of the typed text are escaped. The page and the TotalCount use the same predicate.
-- Nothing else changes: same parameters, result sets, sorting, paging and every other ActionId as in 014.
-- Cost: contains-match is not SARGable; the list is limited to the organisation's own categories and the global ones (OrgId IN (@OrgId, @GlobalOrgId)), a few dozen rows.
-- Depends on: 014_Donor_Category.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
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
          AND (@Pattern IS NULL OR c.CategoryName LIKE @Pattern)
        ORDER BY CASE WHEN @SortDescending = 0 THEN c.CategoryName END ASC,
                 CASE WHEN @SortDescending = 1 THEN c.CategoryName END DESC,
                 c.CategoryId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId)
          AND (@IncludeDeleted = 1 OR c.IsDeleted = 0 OR c.IsDeleted IS NULL)
          AND (@Pattern IS NULL OR c.CategoryName LIKE @Pattern)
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
