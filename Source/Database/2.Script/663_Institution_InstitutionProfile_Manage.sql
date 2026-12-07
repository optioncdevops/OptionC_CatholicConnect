-- =============================================================================================================
-- Script      : 663_Institution_InstitutionProfile_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN3 (Doc/Migration/Institution/README.md decision IN22, item IN3-1): Institution.usp_InstitutionProfile_Manage, the Institution Profile
--               page of the Institution portal. The institution comes from the token (the API passes UserContextData.InstitutionId), never from the request.
--               Who edits which field (IN22): the institution keeps its address, phone, e-mail, website, motto, vision, mission and logo; the owner fields (Name, Code,
--               Type, the owner, Diocese, Located In Parish, Supporting Parishes, Catholic Recognition Date, Established On, Closed On, Active) are read here and never
--               written: the procedure has no parameter for any of them, so a change to an owner field cannot reach the table from the portal.
--               The logo file is stored by the API under a server-chosen name below the service's own ApplicationFilePath:Doc_BasePath; the table keeps the name only.
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = get (One)          two result sets: (1) the profile: Id, the owner fields with their names (InstitutionTypeName, SponsorKind, OwnerName, DioceseName,
--                          LocatedInParishName, CatholicRecognitionOn, EstablishedOn, ClosedOn, IsActive), the institution fields with StateName / CountryName, HasLogo;
--                          no row for a deleted or unknown institution; (2) the open supporting parishes (ParishId, ParishName, StartedOn), name order (a handful per
--                          institution: bounded, not paged).
--   2 = update (Two)       the institution fields of @InstitutionId; @LogoFileName (a new stored file) replaces the logo, @RemoveLogo = 1 clears it, neither keeps it.
--                          UpdatedBy = @UserId. One row: Result (1 done, 0 not found, -4 country unknown or inactive, -5 state not of the country, -6 the country has
--                          states and none was given), PreviousLogoFileName (the replaced or removed file, for the API to delete; NULL when the logo was kept).
--   3 = options (Three)    two result sets: the active countries (CountryId, CountryName, HasStates) and the active states (StateId, CountryId, StateName); reference
--                          lists of a few hundred rows, returned whole (the Parish profile pattern, script 060 action 5).
--   4 = logo (Four)        one row: LogoFileName of the institution (NULL when none); no row for a deleted or unknown institution.
--   Any other @ActionId: THROW 50001.
-- Indexes     : PK_Institution (every action reads one row by Id), IX_InstitutionParish_InstitutionId (action 1), PK_Country / PK_State and FK_State_Country (actions 2, 3).
--               No list of the institution's own rows: no plan check at volume needed.
-- Depends on  : 002_dbo_Reference.sql (dbo.Country, dbo.State), 003 (dbo.Diocese), 013 (dbo.Parish), 460 (dbo.Congregation, dbo.CongregationPresence),
--               619 (dbo.InstitutionType), 620 (dbo.Institution, dbo.InstitutionParish), 621 (schema Institution).
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_InstitutionProfile_Manage
    @ActionId      int,
    @InstitutionId int,
    @UserId        int            = NULL,
    @AddressLine1  nvarchar(255)  = NULL,
    @AddressLine2  nvarchar(255)  = NULL,
    @City          nvarchar(100)  = NULL,
    @StateId       int            = NULL,
    @ZipCode       nvarchar(10)   = NULL,
    @CountryId     int            = NULL,
    @Phone         nvarchar(20)   = NULL,
    @Email         nvarchar(255)  = NULL,
    @Website       nvarchar(255)  = NULL,
    @Motto         nvarchar(250)  = NULL,
    @Vision        nvarchar(1000) = NULL,
    @Mission       nvarchar(1000) = NULL,
    @LogoFileName  nvarchar(255)  = NULL,
    @RemoveLogo    bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- get: the profile, then the open supporting parishes
    BEGIN
        SELECT i.Id, i.Name, i.Code, i.InstitutionTypeId, t.Name AS InstitutionTypeName, i.SponsorKind,
               CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'Independent Catholic' END AS OwnerName,
               i.DioceseId, d.Name AS DioceseName, i.LocatedInParishId, lp.Name AS LocatedInParishName, i.CatholicRecognitionOn, i.EstablishedOn, i.ClosedOn, i.IsActive,
               i.AddressLine1, i.AddressLine2, i.City, i.StateId, s.Name AS StateName, i.ZipCode, i.CountryId, co.Name AS CountryName, i.Phone, i.Email, i.Website,
               i.Motto, i.Vision, i.Mission, CAST(CASE WHEN i.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM dbo.Institution AS i
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.Parish AS lp ON lp.Id = i.LocatedInParishId
        LEFT JOIN dbo.State AS s ON s.Id = i.StateId
        LEFT JOIN dbo.Country AS co ON co.Id = i.CountryId
        WHERE i.Id = @InstitutionId AND i.IsDeleted = 0;

        SELECT ip.ParishId, pa.Name AS ParishName, ip.StartedOn
        FROM dbo.InstitutionParish AS ip
        INNER JOIN dbo.Institution AS i ON i.Id = ip.InstitutionId AND i.IsDeleted = 0
        INNER JOIN dbo.Parish AS pa ON pa.Id = ip.ParishId
        WHERE ip.InstitutionId = @InstitutionId AND ip.IsDeleted = 0 AND ip.EndedOn IS NULL
        ORDER BY pa.Name, ip.ParishId;
    END
    ELSE IF @ActionId = 2   -- update the institution fields (IN22); no owner field is a parameter
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Institution WHERE Id = @InstitutionId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @CountryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -4 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -5 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @StateId IS NULL AND @CountryId IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        DECLARE @Previous TABLE (LogoFileName nvarchar(255) NULL);

        UPDATE dbo.Institution
        SET AddressLine1 = NULLIF(LTRIM(RTRIM(@AddressLine1)), N''),
            AddressLine2 = NULLIF(LTRIM(RTRIM(@AddressLine2)), N''),
            City         = NULLIF(LTRIM(RTRIM(@City)), N''),
            StateId      = @StateId,
            ZipCode      = NULLIF(LTRIM(RTRIM(@ZipCode)), N''),
            CountryId    = @CountryId,
            Phone        = NULLIF(LTRIM(RTRIM(@Phone)), N''),
            Email        = NULLIF(LTRIM(RTRIM(@Email)), N''),
            Website      = NULLIF(LTRIM(RTRIM(@Website)), N''),
            Motto        = NULLIF(LTRIM(RTRIM(@Motto)), N''),
            Vision       = NULLIF(LTRIM(RTRIM(@Vision)), N''),
            Mission      = NULLIF(LTRIM(RTRIM(@Mission)), N''),
            LogoFileName = CASE WHEN @LogoFileName IS NOT NULL THEN @LogoFileName WHEN @RemoveLogo = 1 THEN NULL ELSE LogoFileName END,
            UpdatedBy    = @UserId,
            UpdatedAt    = SYSUTCDATETIME()
        OUTPUT deleted.LogoFileName INTO @Previous (LogoFileName)
        WHERE Id = @InstitutionId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM @Previous)
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
        ELSE
            SELECT 1 AS Result, CASE WHEN @LogoFileName IS NOT NULL OR @RemoveLogo = 1 THEN LogoFileName END AS PreviousLogoFileName
            FROM @Previous;
    END
    ELSE IF @ActionId = 3   -- options: the countries, then the states (reference lists, returned whole)
    BEGIN
        SELECT c.Id AS CountryId, c.Name AS CountryName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName
        FROM dbo.State AS s
        WHERE s.IsActive = 1
        ORDER BY s.Name, s.Id;
    END
    ELSE IF @ActionId = 4   -- the stored logo name
    BEGIN
        SELECT LogoFileName
        FROM dbo.Institution
        WHERE Id = @InstitutionId AND IsDeleted = 0;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
