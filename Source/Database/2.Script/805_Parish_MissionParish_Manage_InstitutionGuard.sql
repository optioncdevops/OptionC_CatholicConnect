-- Institutions, phase IN1 (the switch-over, item IN1-6; Doc/Migration/Institution/README.md decisions IN1, IN24): Parish.usp_MissionParish_Manage version 4 (versions 1 to 3:
-- scripts 062, 067 and 512, applied, not edited). A main parish may no longer delete a mission parish that owns or houses institutions of the register (a mission parish may own
-- kind 2 institutions since IN24).
-- Changed, ActionId 3 (delete) only: after the users (-4) and families (-9) checks, a new answer -10 "the mission parish owns or houses institutions" (C#:
-- MissionParishSaveStatus.HasInstitutions -> 409 ParishMessages.MissionParishHasInstitutions).
-- The guard: a live dbo.Institution row whose SponsorParishId (kind 2, owned) or LocatedInParishId (lies in) is the parish being deleted. A soft delete would otherwise leave
-- the register pointing at a deleted parish (the foreign keys of 620 do not see IsDeleted). A supporting link (dbo.InstitutionParish) does not block the delete.
-- Unchanged: parameters, ActionIds 1 insert, 2 update, 3 delete, 4 get by id, 5 list, 6 form options, every other result code and result set: the text of 512.
-- Depends on: 512_Parish_InstitutionMissionProgramCommunityMinistryMember_SearchAllColumns.sql (replaced), 620_dbo_Institution.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of 512, plus IX_Institution_SponsorParishId and IX_Institution_LocatedInParishId (filtered on the column not NULL).

SET NOCOUNT ON;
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

        -- The register (IN1): the mission parish owns (kind 2) or houses a live institution.
        IF EXISTS (SELECT 1 FROM dbo.Institution WHERE SponsorParishId = @Id AND IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM dbo.Institution WHERE LocatedInParishId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -10 AS Result;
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
