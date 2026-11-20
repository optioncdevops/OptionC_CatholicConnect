-- Event staff-app review 2026-11-18, item 2: one phone rule for the Event app. The Contact form accepts a phone of 10 to 15 digits with spaces, parentheses, hyphens, dots and
-- a leading plus, at most 20 characters as typed (ContactLimits); the Organization Profile accepted at most 15 characters (column nvarchar(15)). The Organization Profile
-- now follows the contact rule, so a number typed as "+1 (555) 123-4567" (17 characters) fits: Event.OrganizationProfile.Phone is widened to nvarchar(20), and
-- Event.usp_OrganizationProfile_Manage takes @Phone nvarchar(20) and pre-fills it from dbo.Organizations with LEFT(..., 20). The digit count and the characters are the
-- validator's rules (OrganizationProfileDTOValidator); the procedure only stores the trimmed value. The rest of the procedure is the text of 107_Event_EventCore_LegacyED.sql
-- unchanged (same ActionIds, result sets and codes). Widening a column is safe for the existing values; the table has no index on Phone.
-- Run ONLY against optionccom_ed after 107. Re-runnable: the ALTER runs only while the column is shorter than 20 and CREATE OR ALTER replaces the procedure.
GO

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Event.OrganizationProfile') AND name = N'Phone' AND max_length < 40)
    ALTER TABLE Event.OrganizationProfile ALTER COLUMN Phone nvarchar(20) NOT NULL;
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
    @Facebook         nvarchar(255) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- get: the profile, or the one pre-filled from dbo.Parish
    BEGIN
        -- One result set: the saved row, or (when there is none) the pre-filled one.
        IF EXISTS (SELECT 1 FROM Event.OrganizationProfile WHERE OrgId = @ParishId)
            SELECT p.OrganizationName, p.AddressLine1, p.AddressLine2, p.City, p.StateId, p.ZipCode, p.CountryId, p.Phone, p.Email, p.WebAddress, p.Twitter, p.Facebook,
                   CAST(0 AS bit) AS IsPrefilled
            FROM Event.OrganizationProfile AS p
            WHERE p.OrgId = @ParishId;
        ELSE
            -- optionccom_ed: pre-filled from the legacy dbo.Organizations; the country is matched by name and the state by its code in that country
            -- (0 / NULL when there is no match, so the form asks for them).
            SELECT CAST(o.OrganizationName AS nvarchar(250)) AS OrganizationName, CAST(LEFT(o.OrgAddress, 100) AS nvarchar(100)) AS AddressLine1,
                   CAST(NULL AS nvarchar(100)) AS AddressLine2, CAST(LEFT(o.OrgCity, 50) AS nvarchar(50)) AS City, s.Id AS StateId,
                   CAST(LEFT(o.OrgPostalCode, 10) AS nvarchar(10)) AS ZipCode, ISNULL(c.Id, 0) AS CountryId, CAST(LEFT(o.OrgMainPhone, 20) AS nvarchar(20)) AS Phone,
                   CAST(ISNULL(o.SchoolEMail, '') AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(255)) AS WebAddress, CAST(NULL AS nvarchar(255)) AS Twitter,
                   CAST(NULL AS nvarchar(255)) AS Facebook, CAST(1 AS bit) AS IsPrefilled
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

            UPDATE Event.OrganizationProfile WITH (UPDLOCK, HOLDLOCK)
            SET OrganizationName = @OrganizationName, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode,
                CountryId = @CountryId, Phone = @Phone, Email = @Email, WebAddress = @WebAddress, Twitter = @Twitter, Facebook = @Facebook,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE OrgId = @ParishId;

            IF @@ROWCOUNT = 0
                INSERT INTO Event.OrganizationProfile (OrgId, OrganizationName, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, Phone, Email, WebAddress, Twitter, Facebook, CreatedBy)
                VALUES (@ParishId, @OrganizationName, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @Phone, @Email, @WebAddress, @Twitter, @Facebook, @UserId);

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- options: the countries (with HasStates) and the states of @CountryId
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
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
