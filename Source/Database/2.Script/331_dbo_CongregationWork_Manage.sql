-- Religious Congregations, phase RC5: dbo.usp_CongregationWork_Manage, the works of a congregation present in the signed-in user's diocese (Works tab of the Congregation Details
-- page of the Religious Men / Women Congregations menus; README sections 5.3 and 5.4). @DioceseId and @CongregationType always come from the server (the token and the calling
-- menu); a work or presence of another diocese or of the other type answers "not found".
-- Actions (@ActionId, DefaultNumber in C#):
--   1 = insert (One)                  @PresenceId, the work columns, @CreatedBy. Result: the new Id, 0 presence not found, -5 the parish or the parish institution is not a live one of
--                                     the diocese (or the institution is not of the given parish), -6 the work type is not active, -7 EndedOn before StartedOn, -99 a live work of
--                                     the presence has the name. When only the institution is given, the parish is set to the institution's parish (the work is located there).
--   2 = update (Two)                  @Id, the work columns, @UpdatedBy. Result: 1 updated, 0 not found, -5, -6, -7, -99 as the insert. The presence of a work never changes.
--   3 = delete (Three)                @Id, @UpdatedBy. Result: 1 deleted (soft delete), 0 not found, -4 the work has current assignments (a live member with an open assignment of
--                                     kind 2 to the work; README 5.4). Ended assignments (history) do not block the delete; their rows keep the WorkId.
--   4 = get by id (Four)              @Id. One row with every column and the names (type, parish, institution, state, country, head), or no row.
--   5 = get list (Five)               @PresenceId, @IsActive (null both), @WorkTypeId (null all), @Search (prefix of the name), @SortBy name (default) | type | parish | city |
--                                     startedOn | active, @SortDescending, @PageNumber, @PageSize. Result 1: the page with HeadName (the member of the latest open kind 2
--                                     assignment to the work with the role 11 Principal or 13 Administrator, computed for the page rows only); result 2: TotalCount.
--   6 = options (Six)                 Result 1: the active work types. Result 2: the active works of every live presence of the diocese, of both types (an assignment of kind 2
--                                     may point at a work of any congregation in the diocese, RC7): Id, Name, Detail (the congregation's abbreviation, else its name), filtered by
--                                     @Search (prefix of the work name), at most @PageSize rows.
-- Unknown ActionId: THROW 50001.
-- Depends on: 330_dbo_CongregationWork.sql, 302_dbo_CongregationAssignment.sql, 153_dbo_CongregationMember.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: UX_CongregationWork_PresenceId_Name (list, uniqueness, options per presence), IX_CongregationPresence_List (options: the presences of the diocese),
-- IX_CongregationAssignment_WorkId (the delete refusal, the head), PK seeks for the names.

CREATE OR ALTER PROCEDURE dbo.usp_CongregationWork_Manage
    @ActionId            int,
    @DioceseId           int,
    @CongregationType    tinyint,
    @Id                  int            = NULL,
    @PresenceId          int            = NULL,
    @Name                nvarchar(200)  = NULL,
    @WorkTypeId          int            = NULL,
    @ParishId            int            = NULL,
    @ParishInstitutionId int            = NULL,
    @StartedOn           date           = NULL,
    @EndedOn             date           = NULL,
    @AddressLine1        nvarchar(255)  = NULL,
    @AddressLine2        nvarchar(255)  = NULL,
    @City                nvarchar(100)  = NULL,
    @StateId             int            = NULL,
    @ZipCode             nvarchar(10)   = NULL,
    @CountryId           int            = NULL,
    @Phone               nvarchar(20)   = NULL,
    @Email               nvarchar(255)  = NULL,
    @Website             nvarchar(255)  = NULL,
    @Notes               nvarchar(1000) = NULL,
    @IsActive            bit            = NULL,
    @CreatedBy           int            = NULL,
    @UpdatedBy           int            = NULL,
    @PageNumber          int            = 1,
    @PageSize            int            = 10,
    @Search              nvarchar(100)  = NULL,
    @SortBy              nvarchar(50)   = NULL,
    @SortDescending      bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 6
        THROW 50001, 'Unknown ActionId.', 1;

    -- The row of an update, delete or get must belong to a live presence of the diocese and type; its presence is taken from the row.
    IF @ActionId IN (2, 3, 4)
    BEGIN
        SELECT @PresenceId = w.PresenceId
        FROM dbo.CongregationWork AS w
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = w.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE w.Id = @Id AND w.IsDeleted = 0 AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;
        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId IN (2, 3)
                SELECT 0 AS Result;
            ELSE
                SELECT TOP (0) CAST(0 AS int) AS Id;
            RETURN;
        END
    END
    ELSE IF @ActionId IN (1, 5)
    BEGIN
        IF NOT EXISTS (SELECT 1
                       FROM dbo.CongregationPresence AS p
                       INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
                       WHERE p.Id = @PresenceId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType)
        BEGIN
            IF @ActionId = 1
                SELECT 0 AS Result;
            ELSE
            BEGIN
                SELECT TOP (0) CAST(0 AS int) AS Id;
                SELECT 0 AS TotalCount;
            END
            RETURN;
        END
    END

    IF @ActionId IN (1, 2)
    BEGIN
        DECLARE @InstitutionParishId int = NULL;

        IF @ParishInstitutionId IS NOT NULL
        BEGIN
            SELECT @InstitutionParishId = i.ParishId
            FROM Parish.Institution AS i
            INNER JOIN dbo.Parish AS pa ON pa.Id = i.ParishId
            WHERE i.Id = @ParishInstitutionId AND i.IsDeleted = 0 AND pa.DioceseId = @DioceseId AND pa.IsDeleted = 0;

            IF @InstitutionParishId IS NULL OR (@ParishId IS NOT NULL AND @ParishId <> @InstitutionParishId)
            BEGIN
                SELECT -5 AS Result;
                RETURN;
            END

            SET @ParishId = @InstitutionParishId;
        END

        IF @ParishId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.CongregationWorkType WHERE Id = @WorkTypeId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @EndedOn IS NOT NULL AND @StartedOn IS NOT NULL AND @EndedOn < @StartedOn
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.CongregationWork WHERE PresenceId = @PresenceId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            INSERT INTO dbo.CongregationWork (PresenceId, WorkTypeId, Name, ParishId, ParishInstitutionId, StartedOn, EndedOn, AddressLine1, AddressLine2, City, StateId, ZipCode,
                                              CountryId, Phone, Email, Website, Notes, IsActive, CreatedBy)
            VALUES (@PresenceId, @WorkTypeId, @Name, @ParishId, @ParishInstitutionId, @StartedOn, @EndedOn, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId,
                    @Phone, @Email, @Website, @Notes, ISNULL(@IsActive, 1), @CreatedBy);

            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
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
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            UPDATE dbo.CongregationWork
            SET Name = @Name, WorkTypeId = @WorkTypeId, ParishId = @ParishId, ParishInstitutionId = @ParishInstitutionId, StartedOn = @StartedOn, EndedOn = @EndedOn,
                AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Phone = @Phone,
                Email = @Email, Website = @Website, Notes = @Notes, IsActive = ISNULL(@IsActive, 1), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND PresenceId = @PresenceId AND IsDeleted = 0;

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
    ELSE IF @ActionId = 3   -- delete: refused while the work has current assignments
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS a
                   INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
                   WHERE a.WorkId = @Id AND a.AssignmentKind = 2 AND a.EndDate IS NULL AND a.IsDeleted = 0 AND m.IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE dbo.CongregationWork
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND PresenceId = @PresenceId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT w.Id, w.PresenceId, w.Name, w.WorkTypeId, t.Name AS WorkTypeName, w.ParishId, pa.Name AS ParishName, w.ParishInstitutionId, i.Name AS ParishInstitutionName,
               w.City, w.StartedOn, w.EndedOn, w.IsActive, hd.HeadName,
               w.AddressLine1, w.AddressLine2, w.StateId, s.Name AS StateName, w.ZipCode, w.CountryId, co.Name AS CountryName, w.Phone, w.Email, w.Website, w.Notes
        FROM dbo.CongregationWork AS w
        INNER JOIN dbo.CongregationWorkType AS t ON t.Id = w.WorkTypeId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = w.ParishId
        LEFT JOIN Parish.Institution AS i ON i.Id = w.ParishInstitutionId
        LEFT JOIN dbo.State AS s ON s.Id = w.StateId
        LEFT JOIN dbo.Country AS co ON co.Id = w.CountryId
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(CONCAT(COALESCE(rp.FirstName, u.FirstName), N' ', COALESCE(rp.LastName, u.LastName)))) AS HeadName
                     FROM dbo.CongregationAssignment AS a
                     INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId AND m.IsDeleted = 0
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                     WHERE a.WorkId = w.Id AND a.AssignmentKind = 2 AND a.RoleId IN (11, 13) AND a.EndDate IS NULL AND a.IsDeleted = 0
                     ORDER BY a.StartDate DESC, a.Id DESC) AS hd
        WHERE w.Id = @Id AND w.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT w.Id
        FROM dbo.CongregationWork AS w
        INNER JOIN dbo.CongregationWorkType AS t ON t.Id = w.WorkTypeId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = w.ParishId
        WHERE w.PresenceId = @PresenceId AND w.IsDeleted = 0
          AND (@IsActive IS NULL OR w.IsActive = @IsActive)
          AND (@WorkTypeId IS NULL OR w.WorkTypeId = @WorkTypeId)
          AND (@Search IS NULL OR w.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN t.Name END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN t.Name END DESC,
                 CASE WHEN @SortBy = N'parish' AND @SortDescending = 0 THEN pa.Name END ASC,
                 CASE WHEN @SortBy = N'parish' AND @SortDescending = 1 THEN pa.Name END DESC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN w.City END ASC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN w.City END DESC,
                 CASE WHEN @SortBy = N'startedOn' AND @SortDescending = 0 THEN w.StartedOn END ASC,
                 CASE WHEN @SortBy = N'startedOn' AND @SortDescending = 1 THEN w.StartedOn END DESC,
                 CASE WHEN @SortBy = N'active' AND @SortDescending = 0 THEN w.IsActive END ASC,
                 CASE WHEN @SortBy = N'active' AND @SortDescending = 1 THEN w.IsActive END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'type', N'parish', N'city', N'startedOn', N'active') THEN w.Name END DESC,
                 w.Name ASC, w.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT w.Id, w.PresenceId, w.Name, w.WorkTypeId, t.Name AS WorkTypeName, w.ParishId, pa.Name AS ParishName, w.ParishInstitutionId, i.Name AS ParishInstitutionName,
               w.City, w.StartedOn, w.EndedOn, w.IsActive, hd.HeadName
        FROM @Page AS pg
        INNER JOIN dbo.CongregationWork AS w ON w.Id = pg.Id
        INNER JOIN dbo.CongregationWorkType AS t ON t.Id = w.WorkTypeId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = w.ParishId
        LEFT JOIN Parish.Institution AS i ON i.Id = w.ParishInstitutionId
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(CONCAT(COALESCE(rp.FirstName, u.FirstName), N' ', COALESCE(rp.LastName, u.LastName)))) AS HeadName
                     FROM dbo.CongregationAssignment AS a
                     INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId AND m.IsDeleted = 0
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                     WHERE a.WorkId = w.Id AND a.AssignmentKind = 2 AND a.RoleId IN (11, 13) AND a.EndDate IS NULL AND a.IsDeleted = 0
                     ORDER BY a.StartDate DESC, a.Id DESC) AS hd
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.CongregationWork AS w
        WHERE w.PresenceId = @PresenceId AND w.IsDeleted = 0
          AND (@IsActive IS NULL OR w.IsActive = @IsActive)
          AND (@WorkTypeId IS NULL OR w.WorkTypeId = @WorkTypeId)
          AND (@Search IS NULL OR w.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- options: the work types, then the active works of every congregation in the diocese
    BEGIN
        SELECT Id, Name FROM dbo.CongregationWorkType WHERE IsActive = 1 ORDER BY Id;

        SELECT TOP (@PageSize) w.Id, w.Name, ISNULL(c.Abbreviation, c.Name) AS Detail
        FROM dbo.CongregationPresence AS p
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        INNER JOIN dbo.CongregationWork AS w ON w.PresenceId = p.Id
        WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND w.IsDeleted = 0 AND w.IsActive = 1
          AND (@Search IS NULL OR w.Name LIKE @Search + N'%')
        ORDER BY w.Name, w.Id
        OPTION (RECOMPILE);
    END
END
GO
