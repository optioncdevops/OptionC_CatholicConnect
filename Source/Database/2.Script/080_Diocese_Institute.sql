-- The Institute Details page of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md row 4.8, phase 3): the religious institutes of a diocese, managed by
-- Diocese.usp_Institute_Manage. Replaces the legacy Diocese.InstituteNames, [Diocese].[GetInstituteNames], [SaveInstituteName] and [DeleteInstituteName]
-- (an anonymous save that overwrote CreatedBy on update, a delete with no reference check, a by-id read that threw when the row was missing).
-- Diocese.Institute: one row per institute of a diocese. Code and Name are unique among the live institutes of the diocese (filtered unique indexes, the legacy rules).
-- ManageBy: 1 = Religious Men, 2 = Religious Women (the legacy dropdown). IsActive: 1 = Active, 0 = Inactive.
-- Diocese.usp_Institute_Manage: @ActionId, in ascending order with no gaps; every action is limited to @DioceseId, the signed-in user's diocese:
--   1 = insert (DefaultNumber.One)      Result: new Id, or -99 code exists, -98 name exists
--   2 = update (Two)                    Result: 1 updated, 0 not found, -99 / -98 as above (the code may be changed; it stays unique)
--   3 = delete (Three)                  Result: 1 deleted (soft delete), 0 not found. The check "a member belongs to it" (-4) is added with the member link (script 084)
--   4 = get by id (Four)                one row, or none
--   5 = get list (Five)                 one page (search: prefix of name or code; sort: code, name, manageBy, isActive; default name), then the total count
-- Depends on: 003_dbo_Diocese.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: UX_Institute_DioceseId_Code and UX_Institute_DioceseId_Name (duplicate checks, list sort and search), IX_Institute_DioceseId_ManageBy_IsActive (the other two sorts).
-- Plan check: code and name read the page with an ordered index seek; manageBy and isActive sort the institutes of one diocese (a few dozen rows in practice).

IF OBJECT_ID(N'Diocese.Institute', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.Institute
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        DioceseId int           NOT NULL,
        Code      nvarchar(15)  NOT NULL,
        Name      nvarchar(250) NOT NULL,
        ManageBy  tinyint       NOT NULL,
        IsActive  bit           NOT NULL CONSTRAINT DF_Institute_IsActive DEFAULT (1),
        IsDeleted bit           NOT NULL CONSTRAINT DF_Institute_IsDeleted DEFAULT (0),
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_Institute_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_Institute PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Institute_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT CK_Institute_ManageBy CHECK (ManageBy IN (1, 2))
    );
    CREATE UNIQUE INDEX UX_Institute_DioceseId_Code ON Diocese.Institute (DioceseId, Code) INCLUDE (Name, ManageBy, IsActive) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Institute_DioceseId_Name ON Diocese.Institute (DioceseId, Name) INCLUDE (Code, ManageBy, IsActive) WHERE IsDeleted = 0;
    CREATE INDEX IX_Institute_DioceseId_ManageBy_IsActive ON Diocese.Institute (DioceseId, ManageBy, IsActive) INCLUDE (Code, Name) WHERE IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Institute_Manage
    @ActionId       int,
    @DioceseId      int,
    @Id             int           = NULL,
    @Code           nvarchar(15)  = NULL,
    @Name           nvarchar(250) = NULL,
    @ManageBy       tinyint       = NULL,
    @IsActive       bit           = NULL,
    @CreatedBy      int           = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Diocese.Institute WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Diocese.Institute WHERE DioceseId = @DioceseId AND Code = @Code AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Diocese.Institute WHERE DioceseId = @DioceseId AND Name = @Name AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            INSERT INTO Diocese.Institute (DioceseId, Code, Name, ManageBy, IsActive, CreatedBy)
            VALUES (@DioceseId, @Code, @Name, @ManageBy, ISNULL(@IsActive, 1), @CreatedBy);

            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END TRY
        BEGIN CATCH
            -- A unique index refused a row that appeared after the check (a parallel writer).
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            UPDATE Diocese.Institute
            SET Code = @Code, Name = @Name, ManageBy = @ManageBy, IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

            SELECT @@ROWCOUNT AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        UPDATE Diocese.Institute
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT i.Id, i.Code, i.Name, i.ManageBy, i.IsActive
        FROM Diocese.Institute AS i
        WHERE i.Id = @Id AND i.DioceseId = @DioceseId AND i.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'code'
            INSERT INTO @Page (Id)
            SELECT i.Id
            FROM Diocese.Institute AS i
            WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0
              AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN i.Code END ASC, CASE WHEN @SortDescending = 1 THEN i.Code END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy IN (N'manageBy', N'isActive')
            INSERT INTO @Page (Id)
            SELECT i.Id
            FROM Diocese.Institute AS i
            WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0
              AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'manageBy' AND @SortDescending = 0 THEN i.ManageBy END ASC,
                     CASE WHEN @SortBy = N'manageBy' AND @SortDescending = 1 THEN i.ManageBy END DESC,
                     CASE WHEN @SortBy = N'isActive' AND @SortDescending = 0 THEN i.IsActive END ASC,
                     CASE WHEN @SortBy = N'isActive' AND @SortDescending = 1 THEN i.IsActive END DESC,
                     i.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT i.Id
            FROM Diocese.Institute AS i
            WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0
              AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN i.Name END ASC, CASE WHEN @SortDescending = 1 THEN i.Name END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT i.Id, i.Code, i.Name, i.ManageBy, i.IsActive
        FROM @Page AS p
        INNER JOIN Diocese.Institute AS i ON i.Id = p.Id
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Institute AS i
        WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0
          AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
