-- The Mission Parishes screens of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 2.5 and 2.6, phase 2): the mission parishes of the
-- signed-in parish, managed by Parish.usp_MissionParish_Manage over dbo.Parish (a mission parish is a dbo.Parish row with MainParishId). The same
-- rules as Diocese.usp_MissionParish_Manage (the Diocese portal), scoped to the parish of the token: @ParishId is always the main parish, the diocese
-- is derived from it, the codes come from the diocese's setting and counter (Diocese.DioceseSetting, Diocese.CodeCounter kind 3) so the two portals
-- never collide. Replaces the legacy [Parish].[GetSubStationDetails], [GetSubStationDetailsByParishId] (returned the main parish's state and country),
-- [SaveSubStationDetails] (generated codes from a count that included deleted rows, rejected codes among deleted rows only) and [DeleteSubStationDetails]
-- (no check of the users attached).
-- @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)      Result: the new Id, or -3 code required (manual codes), -5 the parish of the token is not a main parish, -6 state not in
--                                       the country, -8 state required where the country has states, -97 e-mail used by another parish, -99 code exists
--   2 = update (Two)                    Result: 1, 0 not found in the parish, -6, -8, -97 (the code is never changed)
--   3 = delete (Three)                  soft delete; Result: 1, 0 not found, -4 users (or, through a later foreign key, families) are attached
--   4 = get by id (Four)                one row, or none
--   5 = get list (Five)                 one page (search: prefix of name or code; sort code, patron, establishedOn, city, default name), then the total count
--   6 = options (Six)                   1 countries with HasStates, 2 states, 3 the setting row (IsAutoCode, Prefix, the main parish's CountryId and StateId as
--                                       the defaults of a new form)
-- Depends on: 013_dbo_Parish.sql, 007_Diocese_Setting.sql, 037_dbo_Parish_StateOptional.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_Parish_DioceseId_Code, UX_Parish_Email, IX_Parish_MainParishId (the list, the count and the delete), IX_UserDetails_ParishUsers (the delete check).
-- Plan check: see .claude/phases/Parish/phase-2-church-profile/TEST.md.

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
          AND (@Search IS NULL OR m.Name LIKE @Search + N'%' OR m.Code LIKE @Search + N'%')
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
          AND (@Search IS NULL OR m.Name LIKE @Search + N'%' OR m.Code LIKE @Search + N'%')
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
