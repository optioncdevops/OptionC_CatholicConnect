-- Event phase 2 (Event Core), part 4: the organisation profile of the Event portal (E-B.78, E-B.81, E-B.82; decision P2-14).
-- One row per parish (ParishId is the key): the legacy page could not load an existing profile and always saved with OrganizationId = 0. Industry and Business
-- Type are dropped (decision P2-14, owner question 4); Twitter and Facebook are kept. The first read of a parish that has no profile is pre-filled from
-- dbo.Parish (name, address, phone, e-mail, website), cut to the column sizes; the first save creates the row.
-- Limits are the legacy lengths (address 100, city 50, zip 10, phone 15); the legacy had none for the e-mail, the web address and the social links (255 assumed).
-- StateId is NULL when the country has no states (as dbo.Parish since script 037): the procedure requires a state only when the country has active states.
-- Event.usp_OrganizationProfile_Manage: @ParishId is always the signed-in user's (from the token), @UserId the signed-in user.
-- @ActionId, in ascending order with no gaps:
--   1 = get (DefaultNumber.One)    one row: the profile, or the pre-filled one (IsPrefilled = 1); no row when the parish does not exist
--   2 = save (Two)                 upsert by ParishId in one transaction: Result 1 done, -2 the state does not belong to the country, -3 a state is required
--                                  (the country has states), -4 the country is not valid
--   3 = options (Three)            two result sets: the active countries (Id, Name, Code, HasStates; by name) and the active states of @CountryId (Id, Name, Code)
--                                  (small global lists returned whole, as the Parish options are)
-- Indexes: PK_OrganizationProfile (ParishId), IX_OrganizationProfile_CountryId and IX_OrganizationProfile_StateId (the foreign keys, so deleting a country or
-- a state is not a scan). Depends on: 002_dbo_Reference.sql (dbo.Country, dbo.State), 013_dbo_Parish.sql. Safe to run more than once. Run with sqlcmd -I.

IF OBJECT_ID(N'Event.OrganizationProfile', N'U') IS NULL
BEGIN
    CREATE TABLE Event.OrganizationProfile
    (
        ParishId         int           NOT NULL,
        OrganizationName nvarchar(250) NOT NULL,
        AddressLine1     nvarchar(100) NULL,
        AddressLine2     nvarchar(100) NULL,
        City             nvarchar(50)  NULL,
        StateId          int           NULL,
        ZipCode          nvarchar(10)  NULL,
        CountryId        int           NOT NULL,
        Phone            nvarchar(15)  NOT NULL,
        Email            nvarchar(255) NOT NULL,
        WebAddress       nvarchar(255) NULL,
        Twitter          nvarchar(255) NULL,
        Facebook         nvarchar(255) NULL,
        CreatedBy        int           NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_OrganizationProfile_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy        int           NULL,
        UpdatedAt        datetime2(3)  NULL,
        CONSTRAINT PK_OrganizationProfile PRIMARY KEY CLUSTERED (ParishId),
        CONSTRAINT FK_OrganizationProfile_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_OrganizationProfile_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_OrganizationProfile_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id)
    );
    CREATE INDEX IX_OrganizationProfile_CountryId ON Event.OrganizationProfile (CountryId);
    CREATE INDEX IX_OrganizationProfile_StateId ON Event.OrganizationProfile (StateId) WHERE StateId IS NOT NULL;
END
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
    @Phone            nvarchar(15)  = NULL,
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
        IF EXISTS (SELECT 1 FROM Event.OrganizationProfile WHERE ParishId = @ParishId)
            SELECT p.OrganizationName, p.AddressLine1, p.AddressLine2, p.City, p.StateId, p.ZipCode, p.CountryId, p.Phone, p.Email, p.WebAddress, p.Twitter, p.Facebook,
                   CAST(0 AS bit) AS IsPrefilled
            FROM Event.OrganizationProfile AS p
            WHERE p.ParishId = @ParishId;
        ELSE
            SELECT pa.Name AS OrganizationName, LEFT(pa.AddressLine1, 100) AS AddressLine1, LEFT(pa.AddressLine2, 100) AS AddressLine2, LEFT(pa.City, 50) AS City,
                   pa.StateId, pa.ZipCode, pa.CountryId, LEFT(pa.Mobile, 15) AS Phone, pa.Email, pa.Website AS WebAddress, CAST(NULL AS nvarchar(255)) AS Twitter,
                   CAST(NULL AS nvarchar(255)) AS Facebook, CAST(1 AS bit) AS IsPrefilled
            FROM dbo.Parish AS pa
            WHERE pa.Id = @ParishId AND pa.IsDeleted = 0;
    END
    ELSE IF @ActionId = 2   -- save (insert or update by ParishId)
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
            WHERE ParishId = @ParishId;

            IF @@ROWCOUNT = 0
                INSERT INTO Event.OrganizationProfile (ParishId, OrganizationName, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, Phone, Email, WebAddress, Twitter, Facebook, CreatedBy)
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
