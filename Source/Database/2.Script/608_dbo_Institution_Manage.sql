-- Institutions, phase IN0: dbo.usp_Institution_Manage, the institution register as the Diocese portal uses it (Institutions menu; Doc/Migration/Institution/README.md decisions IN3,
-- IN6, IN8, IN16, IN21, IN22, IN26, IN32). @DioceseId always comes from the server (the token); an institution of another diocese answers "not found". The diocese owns kinds
-- 1 Diocese and 4 Independent Catholic (IN3, IN16) and reads kinds 2 Parish and 3 Congregation (IN6): a write on those answers -3. The Parish and Congregation callers come with
-- phase IN1 (a new version of this procedure).
-- Actions (@ActionId, DefaultNumber in C#):
--   1 = insert (One)             the owner fields (@Name, @Code, @InstitutionTypeId, @SponsorKind 1 or 4, @LocatedInParishId, @CatholicRecognitionOn, @EstablishedOn) and the
--                                optional first Admin (@AdminFirstName, @AdminLastName, @AdminEmail), @CreatedBy. One transaction: the institution, its starter job roles
--                                (Institution.JobRoleTemplate of the type, IN32) and, when an Admin e-mail is given, the Admin's staff row (IsPortalAdmin = 1, job role: the
--                                type's Head role; IN8, account and invitation in phase IN2). Result: the new Id, -3 the kind is not 1 or 4, -5 the parish is not a live parish
--                                (main or mission) of the diocese, -6 the type is not active, -7 ClosedOn is not used on insert / dates out of order, -8 an Independent Catholic
--                                institution needs CatholicRecognitionOn, -10 an Admin e-mail without first and last name, -99 a live institution of the diocese has the name.
--   2 = update (Two)             @Id and the owner fields (IN22: the institution's own fields are never touched here), @UpdatedBy. Result: 1, 0 not found, -3 not owned by the diocese
--                                (or the new kind is not 1 or 4), -5, -6, -7 (EstablishedOn after ClosedOn), -8, -99.
--   3 = delete (Three)           @Id, @UpdatedBy. Soft delete. Result: 1, 0, -3, -4 the institution has a current staff row other than its Admin (close it instead: section 9
--                                default). Its job roles, Admin rows and open supporting-parish rows are closed with it.
--   4 = get by id (Four)         @Id. One row: every column, the names (type, owner, parish, state, country), CanEdit, counts (current staff, documents, open supporting parishes).
--   5 = get list (Five)          @SponsorKind (null all), @InstitutionTypeId (null all), @IsActive (null all, 1 open, 0 closed), @Search (prefix of the name or the code),
--                                @SortBy name (default) | type | owner | parish | establishedOn | status, @SortDescending, @PageNumber, @PageSize.
--                                Result 1: the page (with OwnerName, ParishName, CanEdit, StaffCount, AdminName for the page rows only); result 2: TotalCount.
--   6 = options (Six)            Result 1: the active types. Result 2: the live parishes and mission parishes of the diocese (Id, Name, Detail: the main parish of a mission).
--                                Result 3: the job role categories. Result 4: the document types.
--   7 = similar names (Seven)    @Name, @Id (the institution being edited, left out). At most 10 live institutions of the diocese whose name is the same or similar (IN26): the same
--                                key (lower case, no spaces or punctuation, "saint" = "st"), the same key without the letter s (St Marys / St. Mary's), or one key inside the other
--                                when both have 6 characters or more. IsExact = the same name (refused on save).
--   8 = close (Eight)            @Id, @ClosedOn, @ClosedReason, @UpdatedBy. Sets ClosedOn, IsActive = 0 (IN21; switching the logins off joins in phase IN2). Result: 1, 0, -3,
--                                -7 ClosedOn before EstablishedOn, -9 already closed.
--   9 = reopen (Nine)            @Id, @UpdatedBy. Clears ClosedOn and ClosedReason, IsActive = 1 (the logins stay off, IN21). Result: 1, 0, -3, -9 not closed.
--  10 = administrators (Ten)     @Id. The live Admin staff rows of an institution of the diocese (name, e-mail, job role, since, whether the account exists yet).
-- Unknown ActionId: THROW 50001.
-- Depends on: 604 to 607. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: IX_Institution_List (list and count by diocese), UX_Institution_DioceseId_Name (the duplicate check), IX_Institution_DioceseId_NameKey (similar names),
-- IX_InstitutionStaff_List (staff counts, the Admin name, the delete refusal), IX_JobRole_List, PK seeks for the names.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Institution_Manage
    @ActionId              int,
    @DioceseId             int,
    @Id                    int           = NULL,
    @Name                  nvarchar(200) = NULL,
    @Code                  nvarchar(20)  = NULL,
    @InstitutionTypeId     int           = NULL,
    @SponsorKind           tinyint       = NULL,
    @LocatedInParishId     int           = NULL,
    @CatholicRecognitionOn date          = NULL,
    @EstablishedOn         date          = NULL,
    @ClosedOn              date          = NULL,
    @ClosedReason          nvarchar(500) = NULL,
    @AdminFirstName        nvarchar(100) = NULL,
    @AdminLastName         nvarchar(100) = NULL,
    @AdminEmail            nvarchar(255) = NULL,
    @IsActive              bit           = NULL,
    @CreatedBy             int           = NULL,
    @UpdatedBy             int           = NULL,
    @PageNumber            int           = 1,
    @PageSize              int           = 10,
    @Search                nvarchar(100) = NULL,
    @SortBy                nvarchar(50)  = NULL,
    @SortDescending        bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 10
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @RowKind tinyint, @RowEstablishedOn date, @RowClosedOn date;

    -- The row of an update, delete, close, reopen, get or administrators read must be a live institution of the diocese.
    IF @ActionId IN (2, 3, 4, 8, 9, 10)
    BEGIN
        SELECT @RowKind = SponsorKind, @RowEstablishedOn = EstablishedOn, @RowClosedOn = ClosedOn
        FROM dbo.Institution
        WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId IN (4, 10)
                SELECT TOP (0) CAST(0 AS int) AS Id;
            ELSE
                SELECT 0 AS Result;
            RETURN;
        END

        -- The diocese writes only what it owns (IN6, IN22).
        IF @ActionId IN (2, 3, 8, 9) AND @RowKind NOT IN (1, 4)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END
    END

    IF @ActionId IN (1, 2)
    BEGIN
        IF @SponsorKind NOT IN (1, 4)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.InstitutionType WHERE Id = @InstitutionTypeId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @LocatedInParishId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @LocatedInParishId AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @SponsorKind = 4 AND @CatholicRecognitionOn IS NULL
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND @RowClosedOn IS NOT NULL AND @EstablishedOn IS NOT NULL AND @EstablishedOn > @RowClosedOn
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Institution WHERE DioceseId = @DioceseId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert: the institution, its starter job roles, the Admin's staff row
    BEGIN
        IF @AdminEmail IS NOT NULL AND (NULLIF(LTRIM(RTRIM(@AdminFirstName)), N'') IS NULL OR NULLIF(LTRIM(RTRIM(@AdminLastName)), N'') IS NULL)
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        DECLARE @NewId int;

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO dbo.Institution (InstitutionTypeId, Name, Code, SponsorKind, DioceseId, LocatedInParishId, CatholicRecognitionOn, EstablishedOn, CreatedBy)
            VALUES (@InstitutionTypeId, @Name, @Code, @SponsorKind, @DioceseId, @LocatedInParishId, CASE WHEN @SponsorKind = 4 THEN @CatholicRecognitionOn END, @EstablishedOn, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Institution.JobRole (InstitutionId, Name, RoleCategoryId, SystemCode, DisplayOrder, CreatedBy)
            SELECT @NewId, t.Name, t.RoleCategoryId, t.SystemCode, t.DisplayOrder, @CreatedBy
            FROM Institution.JobRoleTemplate AS t
            WHERE t.InstitutionTypeId = @InstitutionTypeId;

            IF @AdminEmail IS NOT NULL
                INSERT INTO dbo.InstitutionStaff (InstitutionId, FirstName, LastName, Email, JobRoleId, DateFrom, IsPortalAdmin, CreatedBy)
                SELECT TOP (1) @NewId, LTRIM(RTRIM(@AdminFirstName)), LTRIM(RTRIM(@AdminLastName)), LTRIM(RTRIM(@AdminEmail)), r.Id, CAST(SYSUTCDATETIME() AS date), 1, @CreatedBy
                FROM Institution.JobRole AS r
                WHERE r.InstitutionId = @NewId AND r.RoleCategoryId = 1 AND r.IsDeleted = 0
                ORDER BY r.DisplayOrder, r.Id;

            COMMIT TRANSACTION;

            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update: the owner fields only (IN22)
    BEGIN
        BEGIN TRY
            UPDATE dbo.Institution
            SET Name = @Name, Code = @Code, InstitutionTypeId = @InstitutionTypeId, SponsorKind = @SponsorKind, LocatedInParishId = @LocatedInParishId,
                CatholicRecognitionOn = CASE WHEN @SponsorKind = 4 THEN @CatholicRecognitionOn END, EstablishedOn = @EstablishedOn,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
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
    ELSE IF @ActionId = 3   -- delete: refused while someone other than the Admin currently works there
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.InstitutionStaff
                   WHERE InstitutionId = @Id AND IsDeleted = 0 AND DateTo IS NULL AND IsPortalAdmin = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        DECLARE @Deleted int;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE dbo.InstitutionStaff
            SET IsDeleted = 1, IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE InstitutionId = @Id AND IsDeleted = 0;

            UPDATE dbo.InstitutionParish
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE InstitutionId = @Id AND IsDeleted = 0;

            UPDATE Institution.JobRole
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE InstitutionId = @Id AND IsDeleted = 0;

            UPDATE dbo.Institution
            SET IsDeleted = 1, IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

            SET @Deleted = @@ROWCOUNT;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH

        SELECT @Deleted AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT i.Id, i.Name, i.Code, i.InstitutionTypeId, t.Name AS InstitutionTypeName, i.SponsorKind, i.DioceseId, i.SponsorParishId, i.SponsorPresenceId,
               CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'Independent Catholic' END AS OwnerName,
               i.LocatedInParishId, lp.Name AS LocatedInParishName, i.CatholicRecognitionOn, i.EstablishedOn, i.ClosedOn, i.ClosedReason, i.IsActive,
               CAST(CASE WHEN i.SponsorKind IN (1, 4) THEN 1 ELSE 0 END AS bit) AS CanEdit,
               i.AddressLine1, i.AddressLine2, i.City, i.StateId, s.Name AS StateName, i.ZipCode, i.CountryId, co.Name AS CountryName, i.Phone, i.Email, i.Website,
               i.Motto, i.Vision, i.Mission, i.LogoFileName,
               (SELECT COUNT(1) FROM dbo.InstitutionStaff AS st WHERE st.InstitutionId = i.Id AND st.IsDeleted = 0 AND st.DateTo IS NULL) AS StaffCount,
               (SELECT COUNT(1) FROM dbo.InstitutionDocument AS doc WHERE doc.InstitutionId = i.Id AND doc.IsDeleted = 0) AS DocumentCount,
               (SELECT COUNT(1) FROM dbo.InstitutionParish AS ip WHERE ip.InstitutionId = i.Id AND ip.IsDeleted = 0 AND ip.EndedOn IS NULL) AS SupportingParishCount
        FROM dbo.Institution AS i
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.Parish AS lp ON lp.Id = i.LocatedInParishId
        LEFT JOIN dbo.State AS s ON s.Id = i.StateId
        LEFT JOIN dbo.Country AS co ON co.Id = i.CountryId
        WHERE i.Id = @Id AND i.DioceseId = @DioceseId AND i.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT i.Id
        FROM dbo.Institution AS i
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.Parish AS lp ON lp.Id = i.LocatedInParishId
        WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0
          AND (@SponsorKind IS NULL OR i.SponsorKind = @SponsorKind)
          AND (@InstitutionTypeId IS NULL OR i.InstitutionTypeId = @InstitutionTypeId)
          AND (@IsActive IS NULL OR i.IsActive = @IsActive)
          AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN t.Name END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN t.Name END DESC,
                 CASE WHEN @SortBy = N'owner' AND @SortDescending = 0 THEN CASE i.SponsorKind WHEN 1 THEN N'' WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'~' END END ASC,
                 CASE WHEN @SortBy = N'owner' AND @SortDescending = 1 THEN CASE i.SponsorKind WHEN 1 THEN N'' WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'~' END END DESC,
                 CASE WHEN @SortBy = N'parish' AND @SortDescending = 0 THEN lp.Name END ASC,
                 CASE WHEN @SortBy = N'parish' AND @SortDescending = 1 THEN lp.Name END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN i.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN i.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN i.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN i.IsActive END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'type', N'owner', N'parish', N'establishedOn', N'status') THEN i.Name END DESC,
                 i.Name ASC, i.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT i.Id, i.Name, i.Code, i.InstitutionTypeId, t.Name AS InstitutionTypeName, i.SponsorKind,
               CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'Independent Catholic' END AS OwnerName,
               i.LocatedInParishId, lp.Name AS LocatedInParishName, i.EstablishedOn, i.ClosedOn, i.IsActive,
               CAST(CASE WHEN i.SponsorKind IN (1, 4) THEN 1 ELSE 0 END AS bit) AS CanEdit,
               (SELECT COUNT(1) FROM dbo.InstitutionStaff AS st WHERE st.InstitutionId = i.Id AND st.IsDeleted = 0 AND st.DateTo IS NULL) AS StaffCount,
               adm.AdminName
        FROM @Page AS pg
        INNER JOIN dbo.Institution AS i ON i.Id = pg.Id
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.Parish AS lp ON lp.Id = i.LocatedInParishId
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(CONCAT(st.FirstName, N' ', st.LastName))) AS AdminName
                     FROM dbo.InstitutionStaff AS st
                     WHERE st.InstitutionId = i.Id AND st.IsDeleted = 0 AND st.DateTo IS NULL AND st.IsPortalAdmin = 1
                     ORDER BY st.DateFrom, st.Id) AS adm
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Institution AS i
        WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0
          AND (@SponsorKind IS NULL OR i.SponsorKind = @SponsorKind)
          AND (@InstitutionTypeId IS NULL OR i.InstitutionTypeId = @InstitutionTypeId)
          AND (@IsActive IS NULL OR i.IsActive = @IsActive)
          AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- options
    BEGIN
        SELECT Id, Name FROM dbo.InstitutionType WHERE IsActive = 1 ORDER BY SortOrder, Id;

        SELECT pa.Id, pa.Name, mp.Name AS Detail
        FROM dbo.Parish AS pa
        LEFT JOIN dbo.Parish AS mp ON mp.Id = pa.MainParishId
        WHERE pa.DioceseId = @DioceseId AND pa.IsDeleted = 0
        ORDER BY pa.Name, pa.Id;

        SELECT Id, Name FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY SortOrder, Id;

        SELECT Id, Name FROM dbo.InstitutionDocumentType WHERE IsActive = 1 ORDER BY SortOrder, Id;
    END
    ELSE IF @ActionId = 7   -- similar names in the diocese (IN26)
    BEGIN
        DECLARE @Key nvarchar(200) = CAST(LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(N' ' + ISNULL(@Name, N'') + N' ', N' saint ', N' st '),
                                     N'.', N''), N',', N''), N'''', N''), NCHAR(8217), N''), N'-', N''), N'&', N''), N' ', N'')) AS nvarchar(200));
        DECLARE @LooseKey nvarchar(200) = REPLACE(@Key, N's', N'');

        IF LEN(@Key) < 3
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id;
            RETURN;
        END

        SELECT TOP (10) i.Id, i.Name, t.Name AS InstitutionTypeName,
               CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'Independent Catholic' END AS OwnerName,
               CAST(CASE WHEN i.Name = @Name THEN 1 ELSE 0 END AS bit) AS IsExact
        FROM dbo.Institution AS i
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0 AND (@Id IS NULL OR i.Id <> @Id)
          AND (i.NameKey = @Key
               OR REPLACE(i.NameKey, N's', N'') = @LooseKey
               OR (LEN(@Key) >= 6 AND LEN(i.NameKey) >= 6 AND (CHARINDEX(@Key, i.NameKey) > 0 OR CHARINDEX(i.NameKey, @Key) > 0)))
        ORDER BY CASE WHEN i.Name = @Name THEN 0 WHEN i.NameKey = @Key THEN 1 ELSE 2 END, i.Name, i.Id
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 8   -- close (IN21)
    BEGIN
        IF @RowClosedOn IS NOT NULL
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END

        IF @ClosedOn IS NULL OR (@RowEstablishedOn IS NOT NULL AND @ClosedOn < @RowEstablishedOn)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE dbo.Institution
        SET ClosedOn = @ClosedOn, ClosedReason = @ClosedReason, IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 9   -- reopen
    BEGIN
        IF @RowClosedOn IS NULL
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END

        UPDATE dbo.Institution
        SET ClosedOn = NULL, ClosedReason = NULL, IsActive = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE                    -- 10 = administrators
    BEGIN
        SELECT st.Id, st.FirstName, st.LastName, st.Email, r.Name AS JobRoleName, st.DateFrom, st.IsActive,
               CAST(CASE WHEN st.AccountUserId IS NULL THEN 0 ELSE 1 END AS bit) AS HasAccount
        FROM dbo.InstitutionStaff AS st
        INNER JOIN Institution.JobRole AS r ON r.Id = st.JobRoleId
        WHERE st.InstitutionId = @Id AND st.IsDeleted = 0 AND st.DateTo IS NULL AND st.IsPortalAdmin = 1
        ORDER BY st.DateFrom, st.Id;
    END
END
GO
