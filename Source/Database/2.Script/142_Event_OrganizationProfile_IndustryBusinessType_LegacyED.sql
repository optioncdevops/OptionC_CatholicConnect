-- Event parity re-check 2026-11-19, owner-approved safe fix: the Organization Profile gets the two legacy fields Industry and Business Type (they were dropped by decision
-- P2-14; the owner asked for them back). Both are OPTIONAL: the legacy form had them as drop-downs and nothing depended on them.
-- New lookup tables (small global lists, returned whole by the options call, like the countries):
--   Event.OrganizationIndustry (Id, Name, SortOrder, IsActive)    seeded with a default list (MERGE by name)
--   Event.OrganizationBusinessType (Id, Name, SortOrder, IsActive) seeded with a default list (MERGE by name)
-- Event.OrganizationProfile gets IndustryId and BusinessTypeId (int NULL, foreign keys, indexes on both so deleting a lookup row is not a scan).
-- Event.usp_OrganizationProfile_Manage = the text of 129_Event_OrganizationProfile_Phone_LegacyED.sql plus @IndustryId and @BusinessTypeId. Same ActionIds, 1, 2, 3, no gap:
--   1 = get      the row now also returns IndustryId and BusinessTypeId (NULL when not chosen; NULL in the pre-filled row)
--   2 = save     Result 1 done, -2 the state does not belong to the country, -3 a state is required, -4 the country is not valid (unchanged),
--                NEW -5 the industry is not an active industry, -6 the business type is not an active business type (only checked when a value is sent)
--   3 = options  four result sets in this order: countries, states of @CountryId (unchanged), NEW the active industries (Id, Name), NEW the active business types (Id, Name)
-- Run ONLY against optionccom_ed after 129. Re-runnable: tables and columns are guarded, the seed is a MERGE, CREATE OR ALTER replaces the procedure. No secrets, no personal data.
GO

IF OBJECT_ID(N'Event.OrganizationIndustry', N'U') IS NULL
BEGIN
    CREATE TABLE Event.OrganizationIndustry
    (
        Id        int IDENTITY(1, 1) NOT NULL,
        Name      nvarchar(100)      NOT NULL,
        SortOrder int                NOT NULL CONSTRAINT DF_OrganizationIndustry_SortOrder DEFAULT (0),
        IsActive  bit                NOT NULL CONSTRAINT DF_OrganizationIndustry_IsActive DEFAULT (1),
        CONSTRAINT PK_OrganizationIndustry PRIMARY KEY CLUSTERED (Id)
    );
    CREATE UNIQUE INDEX UX_OrganizationIndustry_Name ON Event.OrganizationIndustry (Name);
END
GO

IF OBJECT_ID(N'Event.OrganizationBusinessType', N'U') IS NULL
BEGIN
    CREATE TABLE Event.OrganizationBusinessType
    (
        Id        int IDENTITY(1, 1) NOT NULL,
        Name      nvarchar(100)      NOT NULL,
        SortOrder int                NOT NULL CONSTRAINT DF_OrganizationBusinessType_SortOrder DEFAULT (0),
        IsActive  bit                NOT NULL CONSTRAINT DF_OrganizationBusinessType_IsActive DEFAULT (1),
        CONSTRAINT PK_OrganizationBusinessType PRIMARY KEY CLUSTERED (Id)
    );
    CREATE UNIQUE INDEX UX_OrganizationBusinessType_Name ON Event.OrganizationBusinessType (Name);
END
GO

MERGE Event.OrganizationIndustry AS target
USING (VALUES (N'Education', 1), (N'Healthcare', 2), (N'Religious Organization', 3), (N'Non-Profit', 4), (N'Finance', 5), (N'Technology', 6), (N'Retail', 7),
              (N'Hospitality', 8), (N'Manufacturing', 9), (N'Government', 10), (N'Other', 11)) AS source (Name, SortOrder)
ON target.Name = source.Name
WHEN NOT MATCHED THEN INSERT (Name, SortOrder) VALUES (source.Name, source.SortOrder);
GO

MERGE Event.OrganizationBusinessType AS target
USING (VALUES (N'Church Or Parish', 1), (N'Diocese', 2), (N'School', 3), (N'Charity', 4), (N'Non-Profit Organization', 5), (N'Corporation', 6), (N'Partnership', 7),
              (N'Sole Proprietorship', 8), (N'Other', 9)) AS source (Name, SortOrder)
ON target.Name = source.Name
WHEN NOT MATCHED THEN INSERT (Name, SortOrder) VALUES (source.Name, source.SortOrder);
GO

IF COL_LENGTH(N'Event.OrganizationProfile', N'IndustryId') IS NULL
    ALTER TABLE Event.OrganizationProfile ADD IndustryId int NULL;
GO

IF COL_LENGTH(N'Event.OrganizationProfile', N'BusinessTypeId') IS NULL
    ALTER TABLE Event.OrganizationProfile ADD BusinessTypeId int NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_OrganizationProfile_Industry')
    ALTER TABLE Event.OrganizationProfile ADD CONSTRAINT FK_OrganizationProfile_Industry FOREIGN KEY (IndustryId) REFERENCES Event.OrganizationIndustry (Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_OrganizationProfile_BusinessType')
    ALTER TABLE Event.OrganizationProfile ADD CONSTRAINT FK_OrganizationProfile_BusinessType FOREIGN KEY (BusinessTypeId) REFERENCES Event.OrganizationBusinessType (Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.OrganizationProfile') AND name = N'IX_OrganizationProfile_IndustryId')
    CREATE INDEX IX_OrganizationProfile_IndustryId ON Event.OrganizationProfile (IndustryId) WHERE IndustryId IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.OrganizationProfile') AND name = N'IX_OrganizationProfile_BusinessTypeId')
    CREATE INDEX IX_OrganizationProfile_BusinessTypeId ON Event.OrganizationProfile (BusinessTypeId) WHERE BusinessTypeId IS NOT NULL;
GO

CREATE OR ALTER PROCEDURE Event.usp_OrganizationProfile_Manage
    @ActionId         int,
    @ParishId         int           = NULL,
    @UserId           int           = NULL,
    @OrganizationName nvarchar(250) = NULL,
    @AddressLine1     nvarchar(100) = NULL,
    @AddressLine2     nvarchar(100) = NULL,
    @City             nvarchar(50)  = NULL,
    @StateId          int           = NULL,
    @ZipCode          nvarchar(10)  = NULL,
    @CountryId        int           = NULL,
    @Phone            nvarchar(20)  = NULL,
    @Email            nvarchar(255) = NULL,
    @WebAddress       nvarchar(255) = NULL,
    @Twitter          nvarchar(255) = NULL,
    @Facebook         nvarchar(255) = NULL,
    @IndustryId       int           = NULL,
    @BusinessTypeId   int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- get: the profile, or the one pre-filled from dbo.Organizations
    BEGIN
        -- One result set: the saved row, or (when there is none) the pre-filled one.
        IF EXISTS (SELECT 1 FROM Event.OrganizationProfile WHERE OrgId = @ParishId)
            SELECT p.OrganizationName, p.AddressLine1, p.AddressLine2, p.City, p.StateId, p.ZipCode, p.CountryId, p.Phone, p.Email, p.WebAddress, p.Twitter, p.Facebook,
                   p.IndustryId, p.BusinessTypeId, CAST(0 AS bit) AS IsPrefilled
            FROM Event.OrganizationProfile AS p
            WHERE p.OrgId = @ParishId;
        ELSE
            SELECT CAST(o.OrganizationName AS nvarchar(250)) AS OrganizationName, CAST(LEFT(o.OrgAddress, 100) AS nvarchar(100)) AS AddressLine1,
                   CAST(NULL AS nvarchar(100)) AS AddressLine2, CAST(LEFT(o.OrgCity, 50) AS nvarchar(50)) AS City, s.Id AS StateId,
                   CAST(LEFT(o.OrgPostalCode, 10) AS nvarchar(10)) AS ZipCode, ISNULL(c.Id, 0) AS CountryId, CAST(LEFT(o.OrgMainPhone, 20) AS nvarchar(20)) AS Phone,
                   CAST(ISNULL(o.SchoolEMail, '') AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(255)) AS WebAddress, CAST(NULL AS nvarchar(255)) AS Twitter,
                   CAST(NULL AS nvarchar(255)) AS Facebook, CAST(NULL AS int) AS IndustryId, CAST(NULL AS int) AS BusinessTypeId, CAST(1 AS bit) AS IsPrefilled
            FROM dbo.Organizations AS o
            LEFT JOIN dbo.Country AS c ON c.Name = CAST(o.OrgCountry AS nvarchar(60)) AND c.IsActive = 1
            LEFT JOIN dbo.State AS s ON s.CountryId = c.Id AND s.Code = CAST(o.OrgState AS nvarchar(4)) AND s.IsActive = 1
            WHERE o.OrganizationId = @ParishId;
    END
    ELSE IF @ActionId = 2   -- save (insert or update by OrgId)
    BEGIN
        SET @OrganizationName = LTRIM(RTRIM(@OrganizationName));
        SET @AddressLine1 = NULLIF(LTRIM(RTRIM(@AddressLine1)), N'');
        SET @AddressLine2 = NULLIF(LTRIM(RTRIM(@AddressLine2)), N'');
        SET @City = NULLIF(LTRIM(RTRIM(@City)), N'');
        SET @ZipCode = NULLIF(LTRIM(RTRIM(@ZipCode)), N'');
        SET @Phone = LTRIM(RTRIM(@Phone));
        SET @Email = LTRIM(RTRIM(@Email));
        SET @WebAddress = NULLIF(LTRIM(RTRIM(@WebAddress)), N'');
        SET @Twitter = NULLIF(LTRIM(RTRIM(@Twitter)), N'');
        SET @Facebook = NULLIF(LTRIM(RTRIM(@Facebook)), N'');

        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -4 AS Result;
                RETURN;
            END

            IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            IF @IndustryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.OrganizationIndustry WHERE Id = @IndustryId AND IsActive = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF @BusinessTypeId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.OrganizationBusinessType WHERE Id = @BusinessTypeId AND IsActive = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            UPDATE Event.OrganizationProfile WITH (UPDLOCK, HOLDLOCK)
            SET OrganizationName = @OrganizationName, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode,
                CountryId = @CountryId, Phone = @Phone, Email = @Email, WebAddress = @WebAddress, Twitter = @Twitter, Facebook = @Facebook,
                IndustryId = @IndustryId, BusinessTypeId = @BusinessTypeId, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE OrgId = @ParishId;

            IF @@ROWCOUNT = 0
                INSERT INTO Event.OrganizationProfile (OrgId, OrganizationName, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, Phone, Email, WebAddress, Twitter, Facebook,
                                                       IndustryId, BusinessTypeId, CreatedBy)
                VALUES (@ParishId, @OrganizationName, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @Phone, @Email, @WebAddress, @Twitter, @Facebook,
                        @IndustryId, @BusinessTypeId, @UserId);

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- options: the countries (with HasStates), the states of @CountryId, the active industries and the active business types
    BEGIN
        SELECT c.Id, c.Name, c.Code,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.CountryId = c.Id AND st.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id, s.Name, s.Code
        FROM dbo.State AS s
        WHERE s.CountryId = @CountryId AND s.IsActive = 1
        ORDER BY s.Name, s.Id;

        SELECT i.Id, i.Name
        FROM Event.OrganizationIndustry AS i
        WHERE i.IsActive = 1
        ORDER BY i.SortOrder, i.Name, i.Id;

        SELECT b.Id, b.Name
        FROM Event.OrganizationBusinessType AS b
        WHERE b.IsActive = 1
        ORDER BY b.SortOrder, b.Name, b.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
