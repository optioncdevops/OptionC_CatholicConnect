-- Parish institution, mission parish, program, base community and ministry member lists: the search box matches every column the grid shows, not only the start of the name or the id.
-- Procedures (ActionId 5, list; base community also 6 and 7): usp_Institution_Manage, usp_MissionParish_Manage, usp_ParishProgram_Manage, usp_BaseCommunity_Manage, usp_MinistryMember_Manage.
-- @Search now matches, anywhere in the text and in any case (same method as script 168, wildcards of the typed text escaped):
--   Institution: id, name, managed by (Parish / Institute), establishment date (MM/DD/YYYY), mobile number, city, active member count.
--   Mission parish: id, name, patron, establishment date, city, mobile number.
--   Program: name, establishment date, status text (Pending / In Progress / Completed), vision, mission.
--   Base community: name, area covered, president ("Last, First"), date established, number of families, status text (Active / Inactive).
--   Base community families (ActionId 6): id, family name, head, number of members, status text. Base community members (ActionId 7): family name, member name, member id, gender (Male / Female), marital status (Single / Married).
--   Ministry members (council, association, community): member name ("Last, First" of the member, the religious person or the user), member type, role, date of joining, date of exit, status text (Active / Inactive / Exit).
-- The page and the count use the same predicate. Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in scripts 067, 074, 084 and 486.
-- The parish scope and the IsDeleted filters stay first, so the scan stays bounded to one parish (or one community or ministry).
-- Cost: a contains-match cannot use an index seek; these lists are some tens to some hundreds of rows per parish, so the cost is small. Check the plan on realistic volume.
-- Depends on: 067_Parish_MissionParish_FamilyGuard.sql, 074_Parish_Institution.sql, 084_Parish_BaseCommunityProgram.sql, 486_Parish_PagedFamilyMemberLists.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_Institution_Manage
    @ActionId          int,
    @ParishId          int,
    @Id                int           = NULL,
    @Code              nvarchar(20)  = NULL,
    @Name              nvarchar(200) = NULL,
    @IsManagedByParish bit           = 1,
    @StartedOn         date          = NULL,
    @EstablishedOn     date          = NULL,
    @Motto             nvarchar(200) = NULL,
    @Vision            nvarchar(500) = NULL,
    @Mission           nvarchar(500) = NULL,
    @AddressLine1      nvarchar(255) = NULL,
    @AddressLine2      nvarchar(255) = NULL,
    @City              nvarchar(100) = NULL,
    @StateId           int           = NULL,
    @ZipCode           nvarchar(20)  = NULL,
    @CountryId         int           = NULL,
    @Mobile            nvarchar(20)  = NULL,
    @Landline          nvarchar(20)  = NULL,
    @Email             nvarchar(255) = NULL,
    @Website           nvarchar(255) = NULL,
    @Notes             nvarchar(max) = NULL,
    @CreatedBy         int           = NULL,
    @UpdatedBy         int           = NULL,
    @PageNumber        int           = 1,
    @PageSize          int           = 10,
    @Search            nvarchar(100) = NULL,
    @SortBy            nvarchar(50)  = NULL,
    @SortDescending    bit           = 0
AS
BEGIN
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Institution WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Institution WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Institution WHERE ParishId = @ParishId AND Email = @Email AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        INSERT INTO Parish.Institution (ParishId, Code, Name, IsManagedByParish, StartedOn, EstablishedOn, Motto, Vision, Mission, AddressLine1, AddressLine2, City, StateId,
                                        ZipCode, CountryId, Mobile, Landline, Email, Website, Notes, CreatedBy)
        VALUES (@ParishId, @Code, @Name, @IsManagedByParish, @StartedOn, @EstablishedOn, @Motto, @Vision, @Mission, @AddressLine1, @AddressLine2, @City, @StateId,
                @ZipCode, @CountryId, @Mobile, @Landline, @Email, @Website, @Notes, @CreatedBy);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        UPDATE Parish.Institution
        SET Code = @Code, Name = @Name, IsManagedByParish = @IsManagedByParish, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, Motto = @Motto, Vision = @Vision,
            Mission = @Mission, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId,
            Mobile = @Mobile, Landline = @Landline, Email = @Email, Website = @Website, Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Institution WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Parish.InstitutionMember
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE InstitutionId = @Id AND IsDeleted = 0;

            UPDATE Parish.Institution
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT i.Id, i.Code, i.Name, i.IsManagedByParish, i.StartedOn, i.EstablishedOn, i.Motto, i.Vision, i.Mission, i.AddressLine1, i.AddressLine2, i.City, i.StateId,
               s.Name AS StateName, i.ZipCode, i.CountryId, c.Name AS CountryName, i.Mobile, i.Landline, i.Email, i.Website, i.Notes
        FROM Parish.Institution AS i
             LEFT JOIN dbo.State AS s ON s.Id = i.StateId
             INNER JOIN dbo.Country AS c ON c.Id = i.CountryId
        WHERE i.Id = @Id AND i.ParishId = @ParishId AND i.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT i.Id
        FROM Parish.Institution AS i
        WHERE i.ParishId = @ParishId AND i.IsDeleted = 0
          AND (@SearchPattern IS NULL OR i.Code LIKE @SearchPattern OR i.Name LIKE @SearchPattern OR i.Mobile LIKE @SearchPattern OR i.City LIKE @SearchPattern OR CASE WHEN i.IsManagedByParish = 1 THEN N'Parish' ELSE N'Institute' END LIKE @SearchPattern OR CONVERT(varchar(10), i.EstablishedOn, 101) LIKE @SearchPattern
               OR CAST((SELECT COUNT(1) FROM Parish.InstitutionMember AS sm WHERE sm.InstitutionId = i.Id AND sm.IsDeleted = 0 AND sm.IsActive = 1) AS nvarchar(20)) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN i.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN i.Code END DESC,
                 CASE WHEN @SortBy = N'managedBy' AND @SortDescending = 0 THEN i.IsManagedByParish END ASC,
                 CASE WHEN @SortBy = N'managedBy' AND @SortDescending = 1 THEN i.IsManagedByParish END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN i.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN i.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN i.City END ASC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN i.City END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN i.Name END DESC,
                 i.Name ASC,
                 i.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT i.Id, i.Code, i.Name, i.IsManagedByParish, i.EstablishedOn, i.City, i.Mobile,
               (SELECT COUNT(1) FROM Parish.InstitutionMember AS m WHERE m.InstitutionId = i.Id AND m.IsDeleted = 0 AND m.IsActive = 1) AS ActiveMemberCount
        FROM @Page AS pg
             INNER JOIN Parish.Institution AS i ON i.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Institution AS i
        WHERE i.ParishId = @ParishId AND i.IsDeleted = 0
          AND (@SearchPattern IS NULL OR i.Code LIKE @SearchPattern OR i.Name LIKE @SearchPattern OR i.Mobile LIKE @SearchPattern OR i.City LIKE @SearchPattern OR CASE WHEN i.IsManagedByParish = 1 THEN N'Parish' ELSE N'Institute' END LIKE @SearchPattern OR CONVERT(varchar(10), i.EstablishedOn, 101) LIKE @SearchPattern
               OR CAST((SELECT COUNT(1) FROM Parish.InstitutionMember AS sm WHERE sm.InstitutionId = i.Id AND sm.IsDeleted = 0 AND sm.IsActive = 1) AS nvarchar(20)) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT c.Id AS CountryId, c.Name AS CountryName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;

        SELECT Id, Name FROM dbo.ManagementRole WHERE IsActive = 1 ORDER BY SortOrder, Id;

        SELECT r.Id, r.Name FROM dbo.Role AS r WHERE r.Id IN (6, 8, 9, 10) ORDER BY CASE r.Id WHEN 10 THEN 1 WHEN 6 THEN 2 WHEN 8 THEN 3 ELSE 4 END;

        SELECT p.CountryId AS ParishCountryId, p.StateId AS ParishStateId FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Institution_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_MissionParish_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int           = NULL,
    @Code           nvarchar(20)  = NULL,
    @Name           nvarchar(250) = NULL,
    @Patron         nvarchar(250) = NULL,
    @StartedOn      date          = NULL,
    @EstablishedOn  date          = NULL,
    @AddressLine1   nvarchar(255) = NULL,
    @AddressLine2   nvarchar(255) = NULL,
    @City           nvarchar(100) = NULL,
    @StateId        int           = NULL,
    @ZipCode        nvarchar(10)  = NULL,
    @CountryId      int           = NULL,
    @Mobile         nvarchar(20)  = NULL,
    @Landline       nvarchar(20)  = NULL,
    @Email          nvarchar(255) = NULL,
    @Website        nvarchar(255) = NULL,
    @History        nvarchar(max) = NULL,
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
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MissionParishCodeKind tinyint = 3;
    DECLARE @DioceseId int;

    SELECT @DioceseId = DioceseId FROM dbo.Parish WHERE Id = @ParishId AND MainParishId IS NULL AND IsDeleted = 0;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT CASE WHEN @ActionId = 1 THEN -5 ELSE 0 END AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @Id AND MainParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Parish WHERE Email = @Email AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @IsAutoCode bit = 0, @Prefix nvarchar(15), @NextNumber int;
        SELECT @IsAutoCode = IsAutoCode, @Prefix = MissionParishPrefix FROM Diocese.DioceseSetting WHERE DioceseId = @DioceseId;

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
                WHERE DioceseId = @DioceseId AND CodeKind = @MissionParishCodeKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Diocese.CodeCounter (DioceseId, CodeKind, LastNumber) VALUES (@DioceseId, @MissionParishCodeKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));
            END

            IF EXISTS (SELECT 1 FROM dbo.Parish WHERE DioceseId = @DioceseId AND Code = @Code AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -99 AS Result;
                RETURN;
            END

            INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
                                    Mobile, Landline, Email, Website, History, Notes, CreatedBy)
            VALUES (@DioceseId, @ParishId, @Code, @Name, @Patron, @StartedOn, @EstablishedOn, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId,
                    @Mobile, @Landline, @Email, @Website, @History, @Notes, @CreatedBy);

            DECLARE @NewId int = CAST(SCOPE_IDENTITY() AS int);
            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        UPDATE dbo.Parish
        SET Name = @Name, Patron = @Patron, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2,
            City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Mobile = @Mobile, Landline = @Landline, Email = @Email, Website = @Website,
            History = @History, Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND MainParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @Id AND MainParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE ParishId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Family WHERE MissionParishId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END

        UPDATE dbo.Parish
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND MainParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT m.Id, m.Code, m.Name, m.Patron, m.StartedOn, m.EstablishedOn, m.AddressLine1, m.AddressLine2, m.City, m.StateId, s.Name AS StateName,
               m.ZipCode, m.CountryId, c.Name AS CountryName, m.Mobile, m.Landline, m.Email, m.Website, m.History, m.Notes
        FROM dbo.Parish AS m
             LEFT JOIN dbo.State AS s ON s.Id = m.StateId
             INNER JOIN dbo.Country AS c ON c.Id = m.CountryId
        WHERE m.Id = @Id AND m.MainParishId = @ParishId AND m.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM dbo.Parish AS m
        WHERE m.MainParishId = @ParishId AND m.IsDeleted = 0
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR m.Name LIKE @SearchPattern OR m.Patron LIKE @SearchPattern OR m.City LIKE @SearchPattern OR m.Mobile LIKE @SearchPattern OR CONVERT(varchar(10), m.EstablishedOn, 101) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN m.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN m.Code END DESC,
                 CASE WHEN @SortBy = N'patron' AND @SortDescending = 0 THEN m.Patron END ASC,
                 CASE WHEN @SortBy = N'patron' AND @SortDescending = 1 THEN m.Patron END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN m.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN m.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN m.City END ASC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN m.City END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.Name END DESC,
                 m.Name ASC,
                 m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, m.Code, m.Name, m.Patron, m.EstablishedOn, m.City, m.Mobile
        FROM @Page AS pg
             INNER JOIN dbo.Parish AS m ON m.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS m
        WHERE m.MainParishId = @ParishId AND m.IsDeleted = 0
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR m.Name LIKE @SearchPattern OR m.Patron LIKE @SearchPattern OR m.City LIKE @SearchPattern OR m.Mobile LIKE @SearchPattern OR CONVERT(varchar(10), m.EstablishedOn, 101) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT c.Id AS CountryId, c.Name AS CountryName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;

        SELECT ISNULL(ds.IsAutoCode, CAST(0 AS bit)) AS IsAutoCode, ds.MissionParishPrefix AS Prefix, p.CountryId AS MainParishCountryId, p.StateId AS MainParishStateId
        FROM dbo.Parish AS p
             LEFT JOIN Diocese.DioceseSetting AS ds ON ds.DioceseId = p.DioceseId
        WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;
        RETURN;
    END
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_ParishProgram_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @EstablishedOn  date          = NULL,
    @Status         tinyint       = 1,
    @Vision         nvarchar(500) = NULL,
    @Mission        nvarchar(500) = NULL,
    @Description    nvarchar(500) = NULL,
    @CreatedBy      int           = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.ParishProgram WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.ParishProgram WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        INSERT INTO Parish.ParishProgram (ParishId, Name, EstablishedOn, Status, Vision, Mission, Description, CreatedBy)
        VALUES (@ParishId, @Name, @EstablishedOn, @Status, @Vision, @Mission, @Description, @CreatedBy);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        UPDATE Parish.ParishProgram
        SET Name = @Name, EstablishedOn = @EstablishedOn, Status = @Status, Vision = @Vision, Mission = @Mission, Description = @Description,
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.ParishProgram
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT p.Id, p.Name, p.EstablishedOn, p.Status, p.Vision, p.Mission, p.Description
        FROM Parish.ParishProgram AS p
        WHERE p.Id = @Id AND p.ParishId = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT p.Id
        FROM Parish.ParishProgram AS p
        WHERE p.ParishId = @ParishId AND p.IsDeleted = 0
          AND (@SearchPattern IS NULL OR p.Name LIKE @SearchPattern OR p.Vision LIKE @SearchPattern OR p.Mission LIKE @SearchPattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @SearchPattern
               OR CASE p.Status WHEN 1 THEN N'Pending' WHEN 2 THEN N'In Progress' WHEN 3 THEN N'Completed' END LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN p.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN p.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN p.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN p.Status END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN p.Name END DESC,
                 p.Name ASC,
                 p.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT p.Id, p.Name, p.EstablishedOn, p.Status, p.Vision, p.Mission
        FROM @Page AS pg
             INNER JOIN Parish.ParishProgram AS p ON p.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.ParishProgram AS p
        WHERE p.ParishId = @ParishId AND p.IsDeleted = 0
          AND (@SearchPattern IS NULL OR p.Name LIKE @SearchPattern OR p.Vision LIKE @SearchPattern OR p.Mission LIKE @SearchPattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @SearchPattern
               OR CASE p.Status WHEN 1 THEN N'Pending' WHEN 2 THEN N'In Progress' WHEN 3 THEN N'Completed' END LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_ParishProgram_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_BaseCommunity_Manage
    @ActionId          int,
    @ParishId          int,
    @Id                int           = NULL,
    @Name              nvarchar(100) = NULL,
    @AreaCovered       nvarchar(250) = NULL,
    @PresidentMemberId int           = NULL,
    @EstablishedOn     date          = NULL,
    @IsActive          bit           = 1,
    @Description       nvarchar(500) = NULL,
    @CreatedBy         int           = NULL,
    @UpdatedBy         int           = NULL,
    @PageNumber        int           = 1,
    @PageSize          int           = 10,
    @Search            nvarchar(100) = NULL,
    @SortBy            nvarchar(50)  = NULL,
    @SortDescending    bit           = 0
AS
BEGIN
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.BaseCommunity WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.BaseCommunity WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        -- The president is the head of a live family of the community and a live, not archived member (a new community has no family yet).
        IF @PresidentMemberId IS NOT NULL
           AND (@ActionId = 1
                OR NOT EXISTS (SELECT 1
                               FROM Parish.Family AS f
                                    INNER JOIN Parish.Member AS m ON m.Id = f.HeadMemberId
                               WHERE f.BaseCommunityId = @Id AND f.IsDeleted = 0 AND f.HeadMemberId = @PresidentMemberId AND m.IsDeleted = 0 AND m.IsArchived = 0))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        INSERT INTO Parish.BaseCommunity (ParishId, Name, AreaCovered, PresidentMemberId, EstablishedOn, IsActive, Description, CreatedBy)
        VALUES (@ParishId, @Name, @AreaCovered, NULL, @EstablishedOn, @IsActive, @Description, @CreatedBy);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        UPDATE Parish.BaseCommunity
        SET Name = @Name, AreaCovered = @AreaCovered, PresidentMemberId = @PresidentMemberId, EstablishedOn = @EstablishedOn, IsActive = @IsActive,
            Description = @Description, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.BaseCommunity WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Family WHERE BaseCommunityId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE Parish.BaseCommunity
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT b.Id, b.Name, b.AreaCovered, b.PresidentMemberId, p.LastName + N', ' + p.FirstName AS PresidentName, b.EstablishedOn, b.IsActive, b.Description,
               (SELECT COUNT(1) FROM Parish.Family AS f WHERE f.BaseCommunityId = b.Id AND f.IsDeleted = 0) AS FamilyCount,
               (SELECT COUNT(1)
                FROM Parish.Family AS f
                     INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id
                WHERE f.BaseCommunityId = b.Id AND f.IsDeleted = 0 AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount
        FROM Parish.BaseCommunity AS b
             LEFT JOIN Parish.Member AS p ON p.Id = b.PresidentMemberId AND p.IsDeleted = 0 AND p.IsArchived = 0
        WHERE b.Id = @Id AND b.ParishId = @ParishId AND b.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT b.Id
        FROM Parish.BaseCommunity AS b
        WHERE b.ParishId = @ParishId AND b.IsDeleted = 0
          AND (@SearchPattern IS NULL OR b.Name LIKE @SearchPattern OR b.AreaCovered LIKE @SearchPattern OR CONVERT(varchar(10), b.EstablishedOn, 101) LIKE @SearchPattern OR CASE WHEN b.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.Member AS sp WHERE sp.Id = b.PresidentMemberId AND sp.IsDeleted = 0 AND sp.IsArchived = 0 AND sp.LastName + N', ' + sp.FirstName LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.Family AS sf WHERE sf.BaseCommunityId = b.Id AND sf.IsDeleted = 0) AS nvarchar(20)) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'areaCovered' AND @SortDescending = 0 THEN b.AreaCovered END ASC,
                 CASE WHEN @SortBy = N'areaCovered' AND @SortDescending = 1 THEN b.AreaCovered END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN b.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN b.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN b.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN b.IsActive END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN b.Name END DESC,
                 b.Name ASC,
                 b.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT b.Id, b.Name, b.AreaCovered, p.LastName + N', ' + p.FirstName AS PresidentName, b.EstablishedOn, b.IsActive,
               (SELECT COUNT(1) FROM Parish.Family AS f WHERE f.BaseCommunityId = b.Id AND f.IsDeleted = 0) AS FamilyCount
        FROM @Page AS pg
             INNER JOIN Parish.BaseCommunity AS b ON b.Id = pg.Id
             LEFT JOIN Parish.Member AS p ON p.Id = b.PresidentMemberId AND p.IsDeleted = 0 AND p.IsArchived = 0
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.BaseCommunity AS b
        WHERE b.ParishId = @ParishId AND b.IsDeleted = 0
          AND (@SearchPattern IS NULL OR b.Name LIKE @SearchPattern OR b.AreaCovered LIKE @SearchPattern OR CONVERT(varchar(10), b.EstablishedOn, 101) LIKE @SearchPattern OR CASE WHEN b.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.Member AS sp WHERE sp.Id = b.PresidentMemberId AND sp.IsDeleted = 0 AND sp.IsArchived = 0 AND sp.LastName + N', ' + sp.FirstName LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.Family AS sf WHERE sf.BaseCommunityId = b.Id AND sf.IsDeleted = 0) AS nvarchar(20)) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    -- A community that is not a live one of the parish has no family: the lists below answer empty, in their usual shape.
    IF (@ActionId = 6 OR @ActionId = 7 OR @ActionId = 8)
       AND NOT EXISTS (SELECT 1 FROM Parish.BaseCommunity WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
    BEGIN
        SET @Id = NULL;
    END

    IF @ActionId = 6
    BEGIN
        DECLARE @FamilyPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @FamilyPage (Id)
        SELECT f.Id
        FROM Parish.Family AS f
        WHERE f.BaseCommunityId = @Id AND f.IsDeleted = 0
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR CASE WHEN f.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.Member AS sh WHERE sh.Id = f.HeadMemberId AND LTRIM(RTRIM(ISNULL(sh.LastName, N'') + N', ' + ISNULL(sh.FirstName, N''))) LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.Member AS sm WHERE sm.FamilyId = f.Id AND sm.IsDeleted = 0 AND sm.IsArchived = 0) AS nvarchar(20)) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN f.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN f.Code END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN f.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN f.IsActive END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy = N'name') AND @SortDescending = 1 THEN f.Name END DESC,
                 f.Name ASC,
                 f.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT f.Id, f.Code, f.Name, LTRIM(RTRIM(ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N''))) AS HeadName,
               (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount, f.IsActive
        FROM @FamilyPage AS pg
             INNER JOIN Parish.Family AS f ON f.Id = pg.Id
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
        WHERE f.BaseCommunityId = @Id AND f.IsDeleted = 0
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR CASE WHEN f.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.Member AS sh WHERE sh.Id = f.HeadMemberId AND LTRIM(RTRIM(ISNULL(sh.LastName, N'') + N', ' + ISNULL(sh.FirstName, N''))) LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.Member AS sm WHERE sm.FamilyId = f.Id AND sm.IsDeleted = 0 AND sm.IsArchived = 0) AS nvarchar(20)) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        DECLARE @MemberPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @MemberPage (Id)
        SELECT m.Id
        FROM Parish.Family AS f
             INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id
        WHERE f.BaseCommunityId = @Id AND f.IsDeleted = 0 AND m.IsDeleted = 0 AND m.IsArchived = 0
          AND (@SearchPattern IS NULL OR f.Name LIKE @SearchPattern OR m.Code LIKE @SearchPattern OR m.LastName + N', ' + m.FirstName LIKE @SearchPattern
               OR CASE WHEN m.Gender = 1 THEN N'Female' ELSE N'Male' END LIKE @SearchPattern OR CASE m.MaritalStatus WHEN 1 THEN N'Single' WHEN 2 THEN N'Married' END LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'familyName' AND @SortDescending = 0 THEN f.Name END ASC,
                 CASE WHEN @SortBy = N'familyName' AND @SortDescending = 1 THEN f.Name END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy = N'name') AND @SortDescending = 1 THEN m.LastName END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy = N'name') AND @SortDescending = 1 THEN m.FirstName END DESC,
                 m.LastName ASC,
                 m.FirstName ASC,
                 m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, m.Code, m.LastName + N', ' + m.FirstName AS Name, f.Id AS FamilyId, f.Name AS FamilyName, m.Gender, m.MaritalStatus
        FROM @MemberPage AS pg
             INNER JOIN Parish.Member AS m ON m.Id = pg.Id
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
             INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id
        WHERE f.BaseCommunityId = @Id AND f.IsDeleted = 0 AND m.IsDeleted = 0 AND m.IsArchived = 0
          AND (@SearchPattern IS NULL OR f.Name LIKE @SearchPattern OR m.Code LIKE @SearchPattern OR m.LastName + N', ' + m.FirstName LIKE @SearchPattern
               OR CASE WHEN m.Gender = 1 THEN N'Female' ELSE N'Male' END LIKE @SearchPattern OR CASE m.MaritalStatus WHEN 1 THEN N'Single' WHEN 2 THEN N'Married' END LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        SELECT h.Id, h.LastName + N', ' + h.FirstName AS Name, f.Name AS Detail
        FROM Parish.Family AS f
             INNER JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
        WHERE f.BaseCommunityId = @Id AND f.IsDeleted = 0 AND h.IsDeleted = 0 AND h.IsArchived = 0
        ORDER BY h.LastName, h.FirstName, h.Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_BaseCommunity_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_MinistryMember_Manage
    @ActionId         int,
    @ParishId         int,
    @Kind             tinyint,
    @MinistryId       int     = NULL,
    @Id               int     = NULL,
    @PersonType       int     = NULL,
    @PersonId         int     = NULL,
    @ManagementRoleId int     = NULL,
    @DateFrom         date    = NULL,
    @DateTo           date    = NULL,
    @Status           tinyint = 1,
    @CreatedBy        int     = NULL,
    @UpdatedBy        int     = NULL,
    @PageNumber       int     = 1,
    @PageSize         int     = 10,
    @Search           nvarchar(100) = NULL,
    @SortBy           nvarchar(50)  = NULL,
    @SortDescending   bit     = 0
AS
BEGIN
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DioceseId int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0);

    IF @ActionId = 2 OR @ActionId = 3 OR @ActionId = 4
    BEGIN
        -- The row must belong to a live ministry of the parish and the kind; its ministry is taken from the row, never from the request.
        SELECT @MinistryId = m.MinistryId
        FROM Parish.vw_MinistryMember AS m
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId
        WHERE m.Id = @Id AND m.IsDeleted = 0 AND g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId <> 4
                SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2 OR @ActionId = 3
    BEGIN
        DECLARE @EstablishedOn date, @MinistryActive bit;
        SELECT @EstablishedOn = EstablishedOn, @MinistryActive = IsActive
        FROM Parish.vw_Ministry
        WHERE Id = @MinistryId AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MinistryActive = 0
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT (   (@PersonType = 10 AND EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @PersonId AND ParishId = @ParishId AND IsDeleted = 0 AND IsArchived = 0))
                OR (@PersonType IN (8, 9) AND EXISTS (SELECT 1 FROM dbo.ReligiousPerson WHERE Id = @PersonId AND RoleId = @PersonType AND ParishId = @ParishId AND IsDeleted = 0))
                OR (@PersonType = 6 AND EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                                                WHERE u.Id = @PersonId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                                                  AND (u.PrimaryRoleId = 6 OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = 6)))))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.ManagementRole WHERE Id = @ManagementRoleId AND IsActive = 1)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @DateFrom < @EstablishedOn
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF @DateTo IS NOT NULL AND @DateTo < @DateFrom
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF (@Status = 3 AND @DateTo IS NULL) OR (@Status <> 3 AND @DateTo IS NOT NULL) OR @Status NOT IN (1, 2, 3)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.vw_MinistryMember
                   WHERE MinistryId = @MinistryId AND ManagementRoleId = @ManagementRoleId AND PersonType = @PersonType AND PersonId = @PersonId AND IsDeleted = 0
                     AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @NewMemberId int;
        DECLARE @Member int = CASE WHEN @PersonType = 10 THEN @PersonId END, @User int = CASE WHEN @PersonType = 6 THEN @PersonId END,
                @Religious int = CASE WHEN @PersonType IN (8, 9) THEN @PersonId END;
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The id comes from the key table of the three member tables, so a ministry member id names one row.
            INSERT INTO Parish.MinistryMemberKey (Kind) VALUES (@Kind);
            SET @NewMemberId = CAST(SCOPE_IDENTITY() AS int);

            IF @Kind = 1
                INSERT INTO Parish.AssociationMember (Id, AssociationId, PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
                VALUES (@NewMemberId, @MinistryId, @PersonType, @Member, @User, @Religious, @ManagementRoleId, @DateFrom, @DateTo, @Status, @CreatedBy);
            ELSE IF @Kind = 2
                INSERT INTO Parish.CouncilMember (Id, CouncilId, PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
                VALUES (@NewMemberId, @MinistryId, @PersonType, @Member, @User, @Religious, @ManagementRoleId, @DateFrom, @DateTo, @Status, @CreatedBy);
            ELSE
                INSERT INTO Parish.CommunityMember (Id, CommunityId, PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
                VALUES (@NewMemberId, @MinistryId, @PersonType, @Member, @User, @Religious, @ManagementRoleId, @DateFrom, @DateTo, @Status, @CreatedBy);

            COMMIT TRANSACTION;
            SELECT @NewMemberId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @Changed int = 0;
        IF @Kind = 1
        BEGIN
            UPDATE Parish.AssociationMember
            SET PersonType = @PersonType, MemberId = CASE WHEN @PersonType = 10 THEN @PersonId END, UserId = CASE WHEN @PersonType = 6 THEN @PersonId END,
                ReligiousPersonId = CASE WHEN @PersonType IN (8, 9) THEN @PersonId END, ManagementRoleId = @ManagementRoleId, DateFrom = @DateFrom, DateTo = @DateTo,
                Status = @Status, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND IsDeleted = 0;
            SET @Changed = @@ROWCOUNT;
        END
        ELSE IF @Kind = 2
        BEGIN
            UPDATE Parish.CouncilMember
            SET PersonType = @PersonType, MemberId = CASE WHEN @PersonType = 10 THEN @PersonId END, UserId = CASE WHEN @PersonType = 6 THEN @PersonId END,
                ReligiousPersonId = CASE WHEN @PersonType IN (8, 9) THEN @PersonId END, ManagementRoleId = @ManagementRoleId, DateFrom = @DateFrom, DateTo = @DateTo,
                Status = @Status, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND IsDeleted = 0;
            SET @Changed = @@ROWCOUNT;
        END
        ELSE IF @Kind = 4
        BEGIN
            UPDATE Parish.CommunityMember
            SET PersonType = @PersonType, MemberId = CASE WHEN @PersonType = 10 THEN @PersonId END, UserId = CASE WHEN @PersonType = 6 THEN @PersonId END,
                ReligiousPersonId = CASE WHEN @PersonType IN (8, 9) THEN @PersonId END, ManagementRoleId = @ManagementRoleId, DateFrom = @DateFrom, DateTo = @DateTo,
                Status = @Status, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND IsDeleted = 0;
            SET @Changed = @@ROWCOUNT;
        END

        SELECT @Changed AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DECLARE @Removed int = 0;
        IF @Kind = 1
        BEGIN
            UPDATE Parish.AssociationMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
            SET @Removed = @@ROWCOUNT;
        END
        ELSE IF @Kind = 2
        BEGIN
            UPDATE Parish.CouncilMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
            SET @Removed = @@ROWCOUNT;
        END
        ELSE IF @Kind = 4
        BEGIN
            UPDATE Parish.CommunityMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
            SET @Removed = @@ROWCOUNT;
        END

        SELECT @Removed AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT m.Id, m.MinistryId, m.PersonType, r.Name AS PersonTypeName, m.PersonId,
               COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS PersonName,
               m.ManagementRoleId, mr.Name AS ManagementRoleName, m.DateFrom, m.DateTo, m.Status
        FROM Parish.vw_MinistryMember AS m
             INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             INNER JOIN dbo.Role AS r ON r.Id = m.PersonType
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE m.IsDeleted = 0 AND m.Id = @Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        -- A ministry that is not a live one of the parish and the kind has no member: the page and the count answer empty, in their usual shape.
        IF NOT EXISTS (SELECT 1 FROM Parish.vw_Ministry WHERE Id = @MinistryId AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0)
            SET @MinistryId = NULL;

        DECLARE @MemberPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @MemberPage (Id)
        SELECT m.Id
        FROM Parish.vw_MinistryMember AS m
             INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             INNER JOIN dbo.Role AS r ON r.Id = m.PersonType
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
             CROSS APPLY (SELECT COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS PersonName) AS n
        WHERE m.IsDeleted = 0 AND m.MinistryId = @MinistryId
          AND (@SearchPattern IS NULL OR COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM dbo.Role AS sr WHERE sr.Id = m.PersonType AND sr.Name LIKE @SearchPattern)
               OR EXISTS (SELECT 1 FROM dbo.ManagementRole AS smr WHERE smr.Id = m.ManagementRoleId AND smr.Name LIKE @SearchPattern)
               OR CONVERT(varchar(10), m.DateFrom, 101) LIKE @SearchPattern OR CONVERT(varchar(10), m.DateTo, 101) LIKE @SearchPattern
               OR CASE m.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Inactive' WHEN 3 THEN N'Exit' END LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN n.PersonName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN n.PersonName END DESC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 0 THEN mr.Name END ASC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 1 THEN mr.Name END DESC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN r.Name END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN r.Name END DESC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN m.DateFrom END ASC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 1 THEN m.DateFrom END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN m.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN m.Status END DESC,
                 CASE WHEN @SortBy IS NULL THEN CASE m.Status WHEN 1 THEN 1 WHEN 2 THEN 2 ELSE 3 END END ASC,
                 CASE WHEN @SortBy IS NULL THEN mr.SortOrder END ASC,
                 n.PersonName ASC,
                 m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, m.MinistryId, m.PersonType, r.Name AS PersonTypeName, m.PersonId,
               COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS PersonName,
               m.ManagementRoleId, mr.Name AS ManagementRoleName, m.DateFrom, m.DateTo, m.Status
        FROM @MemberPage AS pg
             INNER JOIN Parish.vw_MinistryMember AS m ON m.Id = pg.Id
             INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             INNER JOIN dbo.Role AS r ON r.Id = m.PersonType
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.vw_MinistryMember AS m
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE m.IsDeleted = 0 AND m.MinistryId = @MinistryId
          AND (@SearchPattern IS NULL OR COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM dbo.Role AS sr WHERE sr.Id = m.PersonType AND sr.Name LIKE @SearchPattern)
               OR EXISTS (SELECT 1 FROM dbo.ManagementRole AS smr WHERE smr.Id = m.ManagementRoleId AND smr.Name LIKE @SearchPattern)
               OR CONVERT(varchar(10), m.DateFrom, 101) LIKE @SearchPattern OR CONVERT(varchar(10), m.DateTo, 101) LIKE @SearchPattern
               OR CASE m.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Inactive' WHEN 3 THEN N'Exit' END LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_MinistryMember_Manage: unknown @ActionId.', 1;
END
GO

