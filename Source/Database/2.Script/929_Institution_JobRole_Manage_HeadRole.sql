-- =============================================================================================================
-- Script      : 929_Institution_JobRole_Manage_HeadRole.sql (re-creates Institution.usp_JobRole_Manage of 825; as 825 plus -8 in action 2)
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN3 (Doc/Migration/Institution/README.md decision IN32, item IN3-2): Institution.usp_JobRole_Manage, the Job Roles page of the
--               Institution portal and the job role list of the staff form. The institution and the user come from the token (the API passes
--               UserContextData.InstitutionId / UserId), never from the request; every row read or written belongs to @InstitutionId, a role of another institution
--               answers "not found". Rules (IN32): the name is unique among the institution's live roles (IsDeleted = 0, active or not; case as the column
--               collation); the category is an active row of dbo.InstitutionRoleCategory; a seeded role keeps its SystemCode (the procedure has no SystemCode
--               parameter: a rename never changes it, a role added here has none); a role held by a current staff row (DateTo NULL) or by an open congregation
--               assignment (EndDate NULL) is never deleted, only deactivated; the staff form offers active roles only.
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = insert (One)        Name, RoleCategoryId, DisplayOrder, IsActive; CreatedBy = @UserId. Result: the new Id, -2 name exists, -3 category unknown or inactive,
--                           0 institution not found.
--   2 = update (Two)        Name, RoleCategoryId, DisplayOrder, IsActive of @Id; UpdatedBy = @UserId. Result: 1 done, 0 not found, -2 name exists, -3 category,
--                           -8 the category is 1 Head while more than one person currently holds the role (one current holder per Head role, script 926).
--   3 = delete (Three)      soft delete (IsDeleted = 1) of @Id; UpdatedBy = @UserId. Result: 1 done, 0 not found, -7 held by a current staff row or an open
--                           congregation assignment (deactivate it instead).
--   4 = get by id (Four)    one row: Id, Name, RoleCategoryId, CategoryName, SystemCode, DisplayOrder, IsActive, CurrentStaffCount; none when not found.
--   5 = list (Five)         one page, then TotalCount. Filter @IsActive (NULL all); search: prefix of the name; sort whitelist name, category, displayOrder
--                           (default), status; tie-breaker Name, Id.
--   6 = options (Six)       the active roles of the institution (Id, Name, RoleCategoryId, CategoryName, SystemCode), DisplayOrder then Name: the staff form.
--                           Bounded (an institution keeps a few dozen roles), returned whole.
--   7 = categories (Seven)  the active categories (Id, Name), SortOrder: the Category select. Ten fixed rows.
--   Any other @ActionId: THROW 50001.
-- Indexes     : UX_JobRole_InstitutionId_Name (actions 1, 2), IX_JobRole_List (InstitutionId, DisplayOrder) INCLUDE (Name, RoleCategoryId, SystemCode, IsActive)
--               (actions 5, 6), PK_JobRole (2, 3, 4), IX_InstitutionStaff_JobRoleId (3, 4, 5), IX_CongregationAssignment_InstitutionJobRoleId (3).
--               An institution keeps a few dozen roles; the list is still paged on the server (backend 0.28).
-- Depends on  : 619 (dbo.InstitutionRoleCategory), 620 (dbo.Institution), 621 (Institution.JobRole), 622 (dbo.InstitutionStaff),
--               799 (dbo.CongregationAssignment.InstitutionJobRoleId).
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : 825 written 2026-12-02 and applied; this script written 2026-12-15, NOT applied.
-- Changes in 929 (owner decision 2026-12-15, one current holder per Head role, script 926): action 2 refuses the category 1 Head for a role that more than one
--   current staff row holds, read WITH (UPDLOCK, HOLDLOCK) inside the transaction (-8: end all but one first); a unique violation of UX_StaffHeadRole that
--   still occurs answers -8 too. Depends also on 926 (Institution.vw_StaffHeadRole).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_JobRole_Manage
    @ActionId       int,
    @InstitutionId  int,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @RoleCategoryId int           = NULL,
    @DisplayOrder   int           = NULL,
    @IsActive       bit           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @CleanName nvarchar(100) = LTRIM(RTRIM(@Name));
    DECLARE @CleanSearch nvarchar(100) = NULLIF(LTRIM(RTRIM(@Search)), N'');

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Institution WHERE Id = @InstitutionId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @RoleCategoryId AND IsActive = 1)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM Institution.JobRole WITH (UPDLOCK, HOLDLOCK) WHERE InstitutionId = @InstitutionId AND Name = @CleanName AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            INSERT INTO Institution.JobRole (InstitutionId, Name, RoleCategoryId, SystemCode, DisplayOrder, IsActive, CreatedBy)
            VALUES (@InstitutionId, @CleanName, @RoleCategoryId, NULL, ISNULL(@DisplayOrder, 0), ISNULL(@IsActive, 1), @UserId);

            DECLARE @NewId int = CAST(SCOPE_IDENTITY() AS int);
            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update (the system code is never a parameter: a rename keeps it)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @RoleCategoryId AND IsActive = 1)
           AND EXISTS (SELECT 1 FROM Institution.JobRole WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM Institution.JobRole WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Institution.JobRole WITH (UPDLOCK, HOLDLOCK) WHERE InstitutionId = @InstitutionId AND Name = @CleanName AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            -- A Head role has one current holder per institution (926): the category Head is refused while more than one current row holds the role (-8).
            IF @RoleCategoryId = 1
               AND (SELECT COUNT(1) FROM dbo.InstitutionStaff WITH (UPDLOCK, HOLDLOCK)
                    WHERE InstitutionId = @InstitutionId AND JobRoleId = @Id AND DateTo IS NULL AND IsDeleted = 0) > 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result;
                RETURN;
            END

            UPDATE Institution.JobRole
            SET Name = @CleanName, RoleCategoryId = @RoleCategoryId, DisplayOrder = ISNULL(@DisplayOrder, DisplayOrder), IsActive = ISNULL(@IsActive, IsActive),
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StaffHeadRole%'
            BEGIN
                SELECT -8 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft); refused while a current staff row or an open assignment holds the role
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM Institution.JobRole WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE JobRoleId = @Id AND DateTo IS NULL AND IsDeleted = 0)
               OR EXISTS (SELECT 1 FROM dbo.CongregationAssignment WHERE InstitutionJobRoleId = @Id AND EndDate IS NULL AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            UPDATE Institution.JobRole
            SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT r.Id, r.Name, r.RoleCategoryId, c.Name AS CategoryName, r.SystemCode, r.DisplayOrder, r.IsActive,
               (SELECT COUNT(1) FROM dbo.InstitutionStaff AS s WHERE s.JobRoleId = r.Id AND s.DateTo IS NULL AND s.IsDeleted = 0) AS CurrentStaffCount
        FROM Institution.JobRole AS r
        INNER JOIN dbo.InstitutionRoleCategory AS c ON c.Id = r.RoleCategoryId
        WHERE r.Id = @Id AND r.InstitutionId = @InstitutionId AND r.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        SELECT r.Id, r.Name, r.RoleCategoryId, c.Name AS CategoryName, r.SystemCode, r.DisplayOrder, r.IsActive,
               (SELECT COUNT(1) FROM dbo.InstitutionStaff AS s WHERE s.JobRoleId = r.Id AND s.DateTo IS NULL AND s.IsDeleted = 0) AS CurrentStaffCount
        FROM Institution.JobRole AS r
        INNER JOIN dbo.InstitutionRoleCategory AS c ON c.Id = r.RoleCategoryId
        WHERE r.InstitutionId = @InstitutionId AND r.IsDeleted = 0
          AND (@IsActive IS NULL OR r.IsActive = @IsActive)
          AND (@CleanSearch IS NULL OR r.Name LIKE @CleanSearch + N'%')
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN r.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN r.Name END DESC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 0 THEN c.SortOrder END ASC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 1 THEN c.SortOrder END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.IsActive END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'displayOrder') NOT IN (N'name', N'category', N'status') THEN r.DisplayOrder END DESC,
                 r.DisplayOrder ASC, r.Name ASC, r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Institution.JobRole AS r
        WHERE r.InstitutionId = @InstitutionId AND r.IsDeleted = 0
          AND (@IsActive IS NULL OR r.IsActive = @IsActive)
          AND (@CleanSearch IS NULL OR r.Name LIKE @CleanSearch + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- options: the active roles (the staff form)
    BEGIN
        SELECT r.Id, r.Name, r.RoleCategoryId, c.Name AS CategoryName, r.SystemCode
        FROM Institution.JobRole AS r
        INNER JOIN dbo.InstitutionRoleCategory AS c ON c.Id = r.RoleCategoryId
        WHERE r.InstitutionId = @InstitutionId AND r.IsDeleted = 0 AND r.IsActive = 1
        ORDER BY r.DisplayOrder, r.Name, r.Id;
    END
    ELSE IF @ActionId = 7   -- categories (the Category select)
    BEGIN
        SELECT Id, Name
        FROM dbo.InstitutionRoleCategory
        WHERE IsActive = 1
        ORDER BY SortOrder, Id;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
