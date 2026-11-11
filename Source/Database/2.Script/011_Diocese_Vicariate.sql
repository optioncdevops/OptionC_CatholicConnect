-- Diocese.usp_Vicariate_Manage: the Vicariate screens (Doc/Migration/DiocesePortal/MAPPING.md rows 2.4 and 2.5). Replaces the legacy
-- [Diocese].[GetvicariatesProfile], [Diocese].[SaveVicariateDetails], [Diocese].[DeletevicariatesProfile] and the vicar list of
-- [Diocese].[GetParishSupportDetails]. Every action is limited to @DioceseId, the signed-in user's diocese (never a value from the browser).
-- @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)      Result: new Id, or -99 code exists, -98 name exists, -97 e-mail exists, -2 invalid vicar, -3 code required
--   2 = update (DefaultNumber.Two)      Result: 1 updated, 0 not found, -98 / -97 / -2 as above (the code is not changed by an update)
--   3 = delete (DefaultNumber.Three)    Result: 1 deleted (soft delete), 0 not found. The check "no parish uses it" is added with dbo.Parish (phase 2)
--   4 = get by id (DefaultNumber.Four)  one row, or none
--   5 = get list (DefaultNumber.Five)   one page (search: prefix of name or code; sort: code, name, vicarName, establishedOn, email; default name),
--                                       then the total count. Code, name and e-mail are unique per diocese (filtered unique indexes), so they
--                                       are their own tie-breaker; establishedOn and vicarName end with Id. Plan checked 2026-11-09 on 100,000
--                                       rows of one diocese (test rows inserted and rolled back): code, name, e-mail and establishedOn read the
--                                       page with an ordered index seek (10 rows read, no sort); search is two prefix seeks; vicarName joins
--                                       and sorts the diocese's vicariates (about 100 ms at 100,000 rows, a few dozen rows in practice)
--   6 = form lists (DefaultNumber.Six)  result 1: the possible vicars (active Pastor 6, Associate Pastor 11 or Assistant Pastor 12 of the diocese);
--                                       result 2: IsAutoCode and the vicariate prefix of the diocese settings
-- Code: when the diocese settings say IsAutoCode = 1 the code is the vicariate prefix + the next number of Diocese.CodeCounter (never reused);
-- otherwise @Code is required. Duplicates of code, name and e-mail are checked among the diocese's vicariates that are not deleted.
-- Fixed against the legacy: the start date is saved (the legacy saved the establishment date), the prefix is not cut to 3 characters,
-- an update cannot move a vicariate to another diocese or undelete it, hidden address fields are no longer overwritten.
-- Depends on: 006_dbo_Vicariate.sql, 007_Diocese_Setting.sql. Safe to run more than once. Run against the CatholicConnect database.
-- Indexes: UX_Vicariate_DioceseId_Code / _Name / _Email, IX_Vicariate_DioceseId_EstablishedOn, PK_UserDetails,
-- IX_UserDetails_DioceseId_PrimaryRoleId, IX_UserRole_RoleId.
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
    ELSE IF @ActionId = 3   -- delete
    BEGIN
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
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'code'
            INSERT INTO @Page (Id)
            SELECT v.Id
            FROM dbo.Vicariate AS v
            WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0
              AND (@Search IS NULL OR v.Name LIKE @Search + N'%' OR v.Code LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN v.Code END ASC, CASE WHEN @SortDescending = 1 THEN v.Code END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'establishedOn'
            INSERT INTO @Page (Id)
            SELECT v.Id
            FROM dbo.Vicariate AS v
            WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0
              AND (@Search IS NULL OR v.Name LIKE @Search + N'%' OR v.Code LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN v.EstablishedOn END ASC, CASE WHEN @SortDescending = 1 THEN v.EstablishedOn END DESC,
                     CASE WHEN @SortDescending = 0 THEN v.Id END ASC, CASE WHEN @SortDescending = 1 THEN v.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'email'
            INSERT INTO @Page (Id)
            SELECT v.Id
            FROM dbo.Vicariate AS v
            WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0
              AND (@Search IS NULL OR v.Name LIKE @Search + N'%' OR v.Code LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN v.Email END ASC, CASE WHEN @SortDescending = 1 THEN v.Email END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'vicarName'
            INSERT INTO @Page (Id)
            SELECT v.Id
            FROM dbo.Vicariate AS v
            LEFT JOIN dbo.UserDetails AS u ON u.Id = v.VicarId
            WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0
              AND (@Search IS NULL OR v.Name LIKE @Search + N'%' OR v.Code LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC, CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC, v.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT v.Id
            FROM dbo.Vicariate AS v
            WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0
              AND (@Search IS NULL OR v.Name LIKE @Search + N'%' OR v.Code LIKE @Search + N'%')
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
        WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0
          AND (@Search IS NULL OR v.Name LIKE @Search + N'%' OR v.Code LIKE @Search + N'%')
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
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
