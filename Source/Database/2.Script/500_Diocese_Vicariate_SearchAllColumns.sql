-- Diocese.usp_Vicariate_Manage version 3: the Vicariates grid is searched on every column it shows, not only the start of the name or the id.
-- ActionId 5 (list): @Search now matches, anywhere in the text and in any case, the id (code), name, vicar general name, establishment date as the grid shows it (MM/DD/YYYY) and email.
-- The wildcards of the typed text are escaped (same approach as 168_Diocese_Parish_SearchAllColumns.sql). The page and the count use the same predicate. Nothing else changes: the same
-- parameters, result sets, sorting, paging and every other ActionId as in script 015.
-- Cost: a contains-match cannot use an index seek; the list is always limited to one diocese's vicariates (a few tens of rows), so the scan is bounded.
-- Depends on: 015_Diocese_Vicariate_InUse.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

-- Merged with 486_Diocese_Vicariate_AddParish.sql (ActionIds 7 and 8 and @ParishIds are kept): this script is the final text of the procedure, so run it after 486.

CREATE OR ALTER PROCEDURE Diocese.usp_Vicariate_Manage
    @ActionId       int,
    @DioceseId      int,
    @Id             int           = NULL,
    @Code           nvarchar(20)  = NULL,
    @Name           nvarchar(100) = NULL,
    @VicarId        int           = NULL,
    @StartedOn      date          = NULL,
    @EstablishedOn  date          = NULL,
    @Mobile         nvarchar(20)  = NULL,
    @Landline       nvarchar(20)  = NULL,
    @Email          nvarchar(50)  = NULL,
    @Notes          nvarchar(max) = NULL,
    @ParishIds      nvarchar(max) = NULL,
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

    DECLARE @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12, @VicariateCodeKind tinyint = 1;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        DECLARE @CurrentVicarId int;

        IF @ActionId = 2
        BEGIN
            SELECT @CurrentVicarId = VicarId FROM dbo.Vicariate WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;
            IF @@ROWCOUNT = 0
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END
        END

        IF @VicarId IS NOT NULL AND (@CurrentVicarId IS NULL OR @VicarId <> @CurrentVicarId)
           AND NOT EXISTS (SELECT 1
                           FROM dbo.UserDetails AS u
                           WHERE u.Id = @VicarId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                             AND (u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
                                  OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId))))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Vicariate WHERE DioceseId = @DioceseId AND Name = @Name AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Vicariate WHERE DioceseId = @DioceseId AND Email = @Email AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        DECLARE @IsAutoCode bit = 0, @Prefix nvarchar(15), @NextNumber int;
        SELECT @IsAutoCode = IsAutoCode, @Prefix = VicariatePrefix FROM Diocese.DioceseSetting WHERE DioceseId = @DioceseId;

        IF @IsAutoCode = 0 AND (@Code IS NULL OR LTRIM(RTRIM(@Code)) = N'')
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Diocese.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE DioceseId = @DioceseId AND CodeKind = @VicariateCodeKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Diocese.CodeCounter (DioceseId, CodeKind, LastNumber) VALUES (@DioceseId, @VicariateCodeKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));
            END

            IF EXISTS (SELECT 1 FROM dbo.Vicariate WHERE DioceseId = @DioceseId AND Code = @Code AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -99 AS Result;
                RETURN;
            END

            INSERT INTO dbo.Vicariate (DioceseId, Code, Name, VicarId, StartedOn, EstablishedOn, Mobile, Landline, Email, Notes, CreatedBy)
            VALUES (@DioceseId, @Code, @Name, @VicarId, @StartedOn, @EstablishedOn, @Mobile, @Landline, @Email, @Notes, @CreatedBy);

            DECLARE @NewId int = CAST(SCOPE_IDENTITY() AS int);
            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        UPDATE dbo.Vicariate
        SET Name = @Name, VicarId = @VicarId, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, Mobile = @Mobile, Landline = @Landline,
            Email = @Email, Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 3   -- delete (refused while a parish or mission parish that is not deleted uses the vicariate)
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Parish WHERE VicariateId = @Id AND IsDeleted = 0)
           AND EXISTS (SELECT 1 FROM dbo.Vicariate WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE dbo.Vicariate
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT v.Id, v.Code, v.Name, v.VicarId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS VicarName, v.StartedOn, v.EstablishedOn,
               v.Mobile, v.Landline, v.Email, v.Notes
        FROM dbo.Vicariate AS v
        LEFT JOIN dbo.UserDetails AS u ON u.Id = v.VicarId
        WHERE v.Id = @Id AND v.DioceseId = @DioceseId AND v.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- The page is chosen on the narrow index of the sort column (one branch per column, so the index order is used), then its rows are read by key.
        DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'code'
            INSERT INTO @Page (Id)
            SELECT v.Id
            FROM dbo.Vicariate AS v
            LEFT JOIN dbo.UserDetails AS u ON u.Id = v.VicarId
            WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0
              AND (@Pattern IS NULL OR v.Code LIKE @Pattern OR v.Name LIKE @Pattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @Pattern OR CONVERT(varchar(10), v.EstablishedOn, 101) LIKE @Pattern OR v.Email LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN v.Code END ASC, CASE WHEN @SortDescending = 1 THEN v.Code END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'establishedOn'
            INSERT INTO @Page (Id)
            SELECT v.Id
            FROM dbo.Vicariate AS v
            LEFT JOIN dbo.UserDetails AS u ON u.Id = v.VicarId
            WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0
              AND (@Pattern IS NULL OR v.Code LIKE @Pattern OR v.Name LIKE @Pattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @Pattern OR CONVERT(varchar(10), v.EstablishedOn, 101) LIKE @Pattern OR v.Email LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN v.EstablishedOn END ASC, CASE WHEN @SortDescending = 1 THEN v.EstablishedOn END DESC,
                     CASE WHEN @SortDescending = 0 THEN v.Id END ASC, CASE WHEN @SortDescending = 1 THEN v.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'email'
            INSERT INTO @Page (Id)
            SELECT v.Id
            FROM dbo.Vicariate AS v
            LEFT JOIN dbo.UserDetails AS u ON u.Id = v.VicarId
            WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0
              AND (@Pattern IS NULL OR v.Code LIKE @Pattern OR v.Name LIKE @Pattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @Pattern OR CONVERT(varchar(10), v.EstablishedOn, 101) LIKE @Pattern OR v.Email LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN v.Email END ASC, CASE WHEN @SortDescending = 1 THEN v.Email END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'vicarName'
            INSERT INTO @Page (Id)
            SELECT v.Id
            FROM dbo.Vicariate AS v
            LEFT JOIN dbo.UserDetails AS u ON u.Id = v.VicarId
            WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0
              AND (@Pattern IS NULL OR v.Code LIKE @Pattern OR v.Name LIKE @Pattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @Pattern OR CONVERT(varchar(10), v.EstablishedOn, 101) LIKE @Pattern OR v.Email LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC, CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC, v.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT v.Id
            FROM dbo.Vicariate AS v
            LEFT JOIN dbo.UserDetails AS u ON u.Id = v.VicarId
            WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0
              AND (@Pattern IS NULL OR v.Code LIKE @Pattern OR v.Name LIKE @Pattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @Pattern OR CONVERT(varchar(10), v.EstablishedOn, 101) LIKE @Pattern OR v.Email LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN v.Name END ASC, CASE WHEN @SortDescending = 1 THEN v.Name END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT v.Id, v.Code, v.Name, v.VicarId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS VicarName, v.EstablishedOn, v.Email, v.Mobile
        FROM @Page AS p
        INNER JOIN dbo.Vicariate AS v ON v.Id = p.Id
        LEFT JOIN dbo.UserDetails AS u ON u.Id = v.VicarId
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Vicariate AS v
        LEFT JOIN dbo.UserDetails AS u ON u.Id = v.VicarId
        WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0
          AND (@Pattern IS NULL OR v.Code LIKE @Pattern OR v.Name LIKE @Pattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @Pattern OR CONVERT(varchar(10), v.EstablishedOn, 101) LIKE @Pattern OR v.Email LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- form lists
    BEGIN
        SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name
        FROM dbo.UserDetails AS u
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
               OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)))
        ORDER BY Name, u.Id;

        SELECT ISNULL(s.IsAutoCode, CAST(0 AS bit)) AS IsAutoCode, s.VicariatePrefix
        FROM (SELECT @DioceseId AS DioceseId) AS d
        LEFT JOIN Diocese.DioceseSetting AS s ON s.DioceseId = d.DioceseId;
    END
    ELSE IF @ActionId = 7   -- the parishes that can be added to the vicariate (main parishes of the diocese that have no vicariate)
    BEGIN
        SELECT p.Id, p.Name, p.Code, LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS PastorName, p.City
        FROM dbo.Parish AS p
        LEFT JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
          AND p.VicariateId IS NULL
          AND EXISTS (SELECT 1 FROM dbo.Vicariate AS t WHERE t.Id = @Id AND t.DioceseId = @DioceseId AND t.IsDeleted = 0)
        ORDER BY p.Name, p.Id;
    END
    ELSE IF @ActionId = 8   -- add parishes to the vicariate
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Vicariate WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        DECLARE @Chosen TABLE (ParishId int NULL);
        INSERT INTO @Chosen (ParishId)
        SELECT TRY_CAST(j.value AS int) FROM OPENJSON(ISNULL(@ParishIds, N'[]')) AS j;

        IF NOT EXISTS (SELECT 1 FROM @Chosen)
           OR EXISTS (SELECT 1
                      FROM @Chosen AS c
                      WHERE c.ParishId IS NULL
                         OR NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = c.ParishId AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0))
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id IN (SELECT c.ParishId FROM @Chosen AS c) AND p.VicariateId IS NOT NULL AND p.VicariateId <> @Id)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        UPDATE p
        SET VicariateId = @Id, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        FROM dbo.Parish AS p
        WHERE p.Id IN (SELECT c.ParishId FROM @Chosen AS c)
          AND p.VicariateId IS NULL;

        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
