-- Event: currency (test report 2026-11-19, issue 12: "Currency is unclear ... the India organisation defaults to USD; the help text says 'currency of the event' but the event form has no currency field").
-- dbo.Event.CurrencyCode (char(3), default 'USD') already exists and every money read returns it; what was missing is a way to choose it. This script adds:
--   * Event.Currency (Code PK, Name, CountryCode, SortOrder, IsActive): the currencies an organisation can choose, 30 seeded rows (MERGE). CountryCode is the ISO 3166 code of the
--       one country a currency belongs to (NULL for the Euro): it lets an organisation that has not chosen yet start from its own country (dbo.Country.Code).
--   * Event.OrganizationProfile.CurrencyCode char(3) NULL (foreign key to Event.Currency): the default currency of the organisation, chosen on the Organization Profile.
--   * Event.fn_OrganizationCurrency(@OrgId): the currency a new event of the organisation starts with: the profile's choice, else the currency of the profile's country,
--       else the currency of dbo.Organizations.OrgCountry, else 'USD'.
--   * Event.usp_OrganizationProfile_Manage = the text of 142 plus @CurrencyCode. ActionId 1 returns CurrencyCode (the profile's, else the default above, also in the pre-filled
--       row); ActionId 2 saves it (Result -7 when it is not an active currency); ActionId 3 returns the active currencies as a fifth result set. ActionIds unchanged.
--   * Event.usp_Event_Manage = the text of 146 plus @CurrencyCode. ActionId 1 writes the given currency, else the organisation default (Result -10 when it is not an active
--       currency); ActionId 2 changes it only when given (Result -10 as above, Result -11 when the currency would change and the event already has donations, pledges or bookings);
--       ActionId 9 (form options) returns two more result sets after the time zones: the active currencies (Code, Name) and the default (DefaultCurrencyCode).
--       The other ActionIds are unchanged; the event read (ActionId 4) already returned CurrencyCode.
-- Existing events keep the currency they have. Run ONLY against optionccom_ed, after 142 and 146. Re-runnable. Run with sqlcmd -C -I -b -d optionccom_ed.
GO
IF OBJECT_ID(N'Event.Currency', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Currency
    (
        Code        char(3)       NOT NULL,
        Name        nvarchar(60)  NOT NULL,
        CountryCode char(2)       NULL,
        SortOrder   smallint      NOT NULL,
        IsActive    bit           NOT NULL CONSTRAINT DF_Currency_IsActive DEFAULT (1),
        CONSTRAINT PK_Currency PRIMARY KEY (Code),
        CONSTRAINT CK_Currency_Code CHECK (Code = UPPER(Code) AND Code NOT LIKE '%[^A-Z]%')
    );
END;
GO
MERGE Event.Currency AS t
USING (VALUES
        (N'USD', N'US Dollar', N'US', 1),
        (N'EUR', N'Euro', NULL, 2),
        (N'GBP', N'Pound Sterling', N'GB', 3),
        (N'INR', N'Indian Rupee', N'IN', 4),
        (N'CAD', N'Canadian Dollar', N'CA', 5),
        (N'AUD', N'Australian Dollar', N'AU', 6),
        (N'NZD', N'New Zealand Dollar', N'NZ', 7),
        (N'PHP', N'Philippine Peso', N'PH', 8),
        (N'NGN', N'Nigerian Naira', N'NG', 9),
        (N'KES', N'Kenyan Shilling', N'KE', 10),
        (N'GHS', N'Ghanaian Cedi', N'GH', 11),
        (N'ZAR', N'South African Rand', N'ZA', 12),
        (N'MXN', N'Mexican Peso', N'MX', 13),
        (N'BRL', N'Brazilian Real', N'BR', 14),
        (N'SGD', N'Singapore Dollar', N'SG', 15),
        (N'MYR', N'Malaysian Ringgit', N'MY', 16),
        (N'IDR', N'Indonesian Rupiah', N'ID', 17),
        (N'JPY', N'Japanese Yen', N'JP', 18),
        (N'CNY', N'Chinese Yuan', N'CN', 19),
        (N'CHF', N'Swiss Franc', N'CH', 20),
        (N'SEK', N'Swedish Krona', N'SE', 21),
        (N'NOK', N'Norwegian Krone', N'NO', 22),
        (N'DKK', N'Danish Krone', N'DK', 23),
        (N'PLN', N'Polish Zloty', N'PL', 24),
        (N'AED', N'UAE Dirham', N'AE', 25),
        (N'LKR', N'Sri Lankan Rupee', N'LK', 26),
        (N'PKR', N'Pakistani Rupee', N'PK', 27),
        (N'BDT', N'Bangladeshi Taka', N'BD', 28),
        (N'UGX', N'Ugandan Shilling', N'UG', 29),
        (N'TZS', N'Tanzanian Shilling', N'TZ', 30)
) AS s (Code, Name, CountryCode, SortOrder)
ON t.Code = s.Code
WHEN MATCHED AND (t.Name <> s.Name OR ISNULL(t.CountryCode, '') <> ISNULL(s.CountryCode, '') OR t.SortOrder <> s.SortOrder) THEN
    UPDATE SET Name = s.Name, CountryCode = s.CountryCode, SortOrder = s.SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Code, Name, CountryCode, SortOrder) VALUES (s.Code, s.Name, s.CountryCode, s.SortOrder);
GO
IF COL_LENGTH(N'Event.OrganizationProfile', N'CurrencyCode') IS NULL
    ALTER TABLE Event.OrganizationProfile ADD CurrencyCode char(3) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_OrganizationProfile_Currency' AND parent_object_id = OBJECT_ID(N'Event.OrganizationProfile'))
    ALTER TABLE Event.OrganizationProfile ADD CONSTRAINT FK_OrganizationProfile_Currency FOREIGN KEY (CurrencyCode) REFERENCES Event.Currency (Code);
GO
CREATE OR ALTER FUNCTION Event.fn_OrganizationCurrency (@OrgId int)
RETURNS char(3)
AS
BEGIN
    RETURN ISNULL(
        (SELECT p.CurrencyCode FROM Event.OrganizationProfile AS p WHERE p.OrgId = @OrgId),
        ISNULL(
            (SELECT TOP (1) cu.Code
             FROM Event.OrganizationProfile AS p
             INNER JOIN dbo.Country AS c ON c.Id = p.CountryId
             INNER JOIN Event.Currency AS cu ON cu.CountryCode = c.Code AND cu.IsActive = 1
             WHERE p.OrgId = @OrgId
             ORDER BY cu.SortOrder),
            ISNULL(
                (SELECT TOP (1) cu.Code
                 FROM dbo.Organizations AS o
                 INNER JOIN dbo.Country AS c ON c.Name = CAST(o.OrgCountry AS nvarchar(60)) AND c.IsActive = 1
                 INNER JOIN Event.Currency AS cu ON cu.CountryCode = c.Code AND cu.IsActive = 1
                 WHERE o.OrganizationId = @OrgId
                 ORDER BY cu.SortOrder),
                'USD')));
END;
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
    @BusinessTypeId   int           = NULL,
    @CurrencyCode     char(3)       = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- get: the profile, or the one pre-filled from dbo.Organizations
    BEGIN
        -- One result set: the saved row, or (when there is none) the pre-filled one.
        IF EXISTS (SELECT 1 FROM Event.OrganizationProfile WHERE OrgId = @ParishId)
            SELECT p.OrganizationName, p.AddressLine1, p.AddressLine2, p.City, p.StateId, p.ZipCode, p.CountryId, p.Phone, p.Email, p.WebAddress, p.Twitter, p.Facebook,
                   p.IndustryId, p.BusinessTypeId, ISNULL(p.CurrencyCode, Event.fn_OrganizationCurrency(@ParishId)) AS CurrencyCode, CAST(0 AS bit) AS IsPrefilled
            FROM Event.OrganizationProfile AS p
            WHERE p.OrgId = @ParishId;
        ELSE
            SELECT CAST(o.OrganizationName AS nvarchar(250)) AS OrganizationName, CAST(LEFT(o.OrgAddress, 100) AS nvarchar(100)) AS AddressLine1,
                   CAST(NULL AS nvarchar(100)) AS AddressLine2, CAST(LEFT(o.OrgCity, 50) AS nvarchar(50)) AS City, s.Id AS StateId,
                   CAST(LEFT(o.OrgPostalCode, 10) AS nvarchar(10)) AS ZipCode, ISNULL(c.Id, 0) AS CountryId, CAST(LEFT(o.OrgMainPhone, 20) AS nvarchar(20)) AS Phone,
                   CAST(ISNULL(o.SchoolEMail, '') AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(255)) AS WebAddress, CAST(NULL AS nvarchar(255)) AS Twitter,
                   CAST(NULL AS nvarchar(255)) AS Facebook, CAST(NULL AS int) AS IndustryId, CAST(NULL AS int) AS BusinessTypeId, Event.fn_OrganizationCurrency(@ParishId) AS CurrencyCode, CAST(1 AS bit) AS IsPrefilled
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
        SET @CurrencyCode = NULLIF(UPPER(LTRIM(RTRIM(@CurrencyCode))), N'');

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

            IF @CurrencyCode IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.Currency WHERE Code = @CurrencyCode AND IsActive = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            UPDATE Event.OrganizationProfile WITH (UPDLOCK, HOLDLOCK)
            SET OrganizationName = @OrganizationName, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode,
                CountryId = @CountryId, Phone = @Phone, Email = @Email, WebAddress = @WebAddress, Twitter = @Twitter, Facebook = @Facebook,
                IndustryId = @IndustryId, BusinessTypeId = @BusinessTypeId, CurrencyCode = @CurrencyCode, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE OrgId = @ParishId;

            IF @@ROWCOUNT = 0
                INSERT INTO Event.OrganizationProfile (OrgId, OrganizationName, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, Phone, Email, WebAddress, Twitter, Facebook,
                                                       IndustryId, BusinessTypeId, CurrencyCode, CreatedBy)
                VALUES (@ParishId, @OrganizationName, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @Phone, @Email, @WebAddress, @Twitter, @Facebook,
                        @IndustryId, @BusinessTypeId, @CurrencyCode, @UserId);

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- options: the countries (with HasStates), the states of @CountryId, the active industries, the active business types and the active currencies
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

        SELECT cu.Code, cu.Name FROM Event.Currency AS cu WHERE cu.IsActive = 1 ORDER BY cu.SortOrder, cu.Code;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
CREATE OR ALTER PROCEDURE Event.usp_Event_Manage
    @ActionId            int,
    @ParishId            int            = NULL,
    @UserId              int            = NULL,
    @Id                  int            = NULL,
    @Name                nvarchar(50)   = NULL,
    @Description         nvarchar(500)  = NULL,
    @ModeOfEvent         tinyint        = NULL,
    @NumberOfParticipants int           = NULL,
    @StartsAtLocal       datetime2(0)   = NULL,
    @EndsAtLocal         datetime2(0)   = NULL,
    @TimeZoneId          nvarchar(50)   = NULL,
    @LocationId          int            = NULL,
    @CategoryId          int            = NULL,
    @EventTypeId         int            = NULL,
    @StatusId            int            = NULL,
    @CoordinatorUserId   int            = NULL,
    @Tags                nvarchar(200)  = NULL,
    @IsFundRaising       bit            = NULL,
    @TargetAmount        decimal(18, 2) = NULL,
    @CurrencyCode        char(3)        = NULL,
    @IsGlobalShare       bit            = NULL,
    @Greeting1           nvarchar(200)  = NULL,
    @Greeting2           nvarchar(200)  = NULL,
    @Tab                 tinyint        = 0,
    @PageNumber          int            = 1,
    @PageSize            int            = 10,
    @Search              nvarchar(100)  = NULL,
    @SortBy              nvarchar(50)   = NULL,
    @SortDescending      bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @StartsUtc datetime2(0), @EndsUtc datetime2(0), @NewId int, @CurrentStartsUtc datetime2(0), @CurrentCompleted bit, @NewIsCompleted bit;

    SET @Name = LTRIM(RTRIM(@Name));
    SET @Description = LTRIM(RTRIM(@Description));
    SET @Tags = NULLIF(LTRIM(RTRIM(@Tags)), N'');
    SET @Greeting1 = NULLIF(LTRIM(RTRIM(@Greeting1)), N'');
    SET @Greeting2 = NULLIF(LTRIM(RTRIM(@Greeting2)), N'');
    SET @CurrencyCode = NULLIF(UPPER(LTRIM(RTRIM(@CurrencyCode))), N'');

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM dbo.Event WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND Name = @Name AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @LocationId AND OrgId = @ParishId AND NodeId = 1)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 2)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND OrgId = @ParishId AND NodeId = 4)
               OR (@EventTypeId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @EventTypeId AND OrgId = @ParishId AND NodeId = 3))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @CoordinatorUserId AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM sys.time_zone_info WHERE name = @TimeZoneId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            SET @StartsUtc = CAST(@StartsAtLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            SET @EndsUtc = CAST(@EndsAtLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            IF @EndsUtc < @StartsUtc OR @StartsUtc < @Now
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            -- A new event starts in the future, so it cannot be created as Completed (it has not started).
            IF EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND SystemKey = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            IF @CurrencyCode IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.Currency WHERE Code = @CurrencyCode AND IsActive = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -10 AS Result;
                RETURN;
            END

            INSERT INTO dbo.Event (OrgId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, EventTypeId, StatusId, CoordinatorUserId, IsFundRaising, TargetAmount, CurrencyCode, IsGlobalShare, CreatedBy)
            VALUES (@ParishId, @Name, @Description, @ModeOfEvent, @StartsUtc, @EndsUtc, @TimeZoneId, @LocationId, @CategoryId, @EventTypeId, @StatusId, @CoordinatorUserId, @IsFundRaising, CASE WHEN @IsFundRaising = 1 THEN @TargetAmount END, ISNULL(@CurrencyCode, Event.fn_OrganizationCurrency(@ParishId)), @IsGlobalShare, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, Tags, CreatedBy)
            VALUES (@NewId, @NumberOfParticipants, @Tags, @UserId);

            INSERT INTO Event.EventSetting (EventId) VALUES (@NewId);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentStartsUtc = e.StartsAtUtc, @CurrentCompleted = CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
            WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @CurrentCompleted = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Event WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND Name = @Name AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @LocationId AND OrgId = @ParishId AND NodeId = 1)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 2)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND OrgId = @ParishId AND NodeId = 4)
               OR (@EventTypeId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @EventTypeId AND OrgId = @ParishId AND NodeId = 3))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @CoordinatorUserId AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM sys.time_zone_info WHERE name = @TimeZoneId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            SET @StartsUtc = CAST(@StartsAtLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            SET @EndsUtc = CAST(@EndsAtLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            -- The start must not be in the past when it is created or when it changes; an unchanged start of a running event stays valid.
            IF @EndsUtc < @StartsUtc OR (@StartsUtc <> @CurrentStartsUtc AND @StartsUtc < @Now)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF @StartsUtc > @Now AND EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND SystemKey = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            IF @CurrencyCode IS NOT NULL
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Event.Currency WHERE Code = @CurrencyCode AND IsActive = 1)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -10 AS Result;
                    RETURN;
                END

                -- The currency of an event cannot change once it has donations, pledges or bookings: the amounts already taken would change meaning.
                IF @CurrencyCode <> (SELECT CurrencyCode FROM dbo.Event WHERE Id = @Id)
                   AND (EXISTS (SELECT 1 FROM Event.Donation WHERE EventId = @Id)
                        OR EXISTS (SELECT 1 FROM Event.DonationPledge WHERE EventId = @Id)
                        OR EXISTS (SELECT 1 FROM Event.Booking WHERE EventId = @Id))
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -11 AS Result;
                    RETURN;
                END
            END

            UPDATE dbo.Event
            SET Name = @Name, Description = @Description, ModeOfEvent = @ModeOfEvent, StartsAtUtc = @StartsUtc, EndsAtUtc = @EndsUtc, TimeZoneId = @TimeZoneId,
                LocationId = @LocationId, CategoryId = @CategoryId, EventTypeId = @EventTypeId, StatusId = @StatusId, CoordinatorUserId = @CoordinatorUserId,
                IsFundRaising = @IsFundRaising, TargetAmount = CASE WHEN @IsFundRaising = 1 THEN @TargetAmount END, CurrencyCode = ISNULL(@CurrencyCode, CurrencyCode), IsGlobalShare = @IsGlobalShare,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND OrgId = @ParishId;

            UPDATE Event.EventDetail
            SET NumberOfParticipants = @NumberOfParticipants, Tags = @Tags,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE EventId = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentCompleted = CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
            WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @CurrentCompleted = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            -- Later phases add their own "in use" checks here (tickets sold, bookings, donations): each answers -4 and is added by its own CREATE OR ALTER script.
            UPDATE dbo.Event SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND OrgId = @ParishId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() = 547
            BEGIN
                SELECT -4 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id: the event row, then its images
    BEGIN
        SELECT e.Id, e.Name,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS StartDate, CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EndDate, CONVERT(char(5), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EndTime,
               e.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, st.Name AS StatusName,
               CAST(CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CASE WHEN e.EndsAtUtc < @Now THEN N'Past' WHEN e.StartsAtUtc > @Now THEN N'Upcoming' ELSE N'Ongoing' END AS Phase,
               e.Description, CAST(e.ModeOfEvent AS int) AS ModeOfEvent, d.NumberOfParticipants, d.Tags, e.IsFundRaising, e.TargetAmount, e.CurrencyCode,
               e.IsGlobalShare, e.CoordinatorUserId,
               LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS CoordinatorName,
               e.LocationId, e.CategoryId, e.EventTypeId, t.Name AS EventTypeName, e.StatusId, d.Greeting1, d.Greeting2,
               d.OrganizerLogoFileName
        FROM dbo.Event AS e
        INNER JOIN Event.EventDetail AS d ON d.EventId = e.Id
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN Event.SupportData AS c ON c.Id = e.CategoryId
        INNER JOIN Event.SupportData AS st ON st.Id = e.StatusId
        LEFT JOIN Event.SupportData AS t ON t.Id = e.EventTypeId
        INNER JOIN dbo.UserDetails AS u ON u.UserId = e.CoordinatorUserId
        WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT i.Id, i.FileName, i.SortOrder
        FROM Event.EventImage AS i
        WHERE i.EventId = @Id AND EXISTS (SELECT 1 FROM dbo.Event AS e WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0)
        ORDER BY i.SortOrder;
    END
    ELSE IF @ActionId = 5   -- list: one page of a tab, then the total count (two result sets, one round trip)
    BEGIN
        -- The statement text is chosen from fixed fragments (the tab and the sort whitelist); every value is a parameter. Each distinct text has its own plan, so a
        -- default sort reads one index in its order (no sort operator) and a prefix search is a range seek on UX_Event_OrgId_Name.
        DECLARE @Where nvarchar(max) = N'e.OrgId = @ParishId AND e.IsDeleted = 0';
        DECLARE @Order nvarchar(200), @Direction nvarchar(5), @SortKey nvarchar(20), @Sql nvarchar(max), @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

        IF @Tab = 1 SET @Where = @Where + N' AND e.StartsAtUtc <= @Now AND e.EndsAtUtc >= @Now';
        ELSE IF @Tab = 2 SET @Where = @Where + N' AND e.StartsAtUtc > @Now';
        ELSE IF @Tab = 3 SET @Where = @Where + N' AND e.EndsAtUtc < @Now';

        IF @Search IS NOT NULL SET @Where = @Where + N' AND e.Name LIKE @Search + N''%''';

        SET @SortKey = CASE WHEN @SortBy IN (N'name', N'startsAt', N'endsAt', N'location', N'status') THEN @SortBy ELSE N'startsAt' END;
        -- No sort sent: the start date, newest first for All and Past, soonest first for Ongoing and Upcoming; a sort sent uses @SortDescending.
        SET @Direction = CASE WHEN @SortBy IN (N'name', N'startsAt', N'endsAt', N'location', N'status') THEN CASE WHEN @SortDescending = 1 THEN N'DESC' ELSE N'ASC' END
                              WHEN @Tab IN (1, 2) THEN N'ASC' ELSE N'DESC' END;
        SET @Order = CASE @SortKey WHEN N'name' THEN N'e.Name ' + @Direction + N', e.Id ' + @Direction
                                   WHEN N'endsAt' THEN N'e.EndsAtUtc ' + @Direction + N', e.Id ' + @Direction
                                   WHEN N'location' THEN N'l.Name ' + @Direction + N', e.Id ' + @Direction
                                   WHEN N'status' THEN N'st.Name ' + @Direction + N', e.Id ' + @Direction
                                   ELSE N'e.StartsAtUtc ' + @Direction + N', e.Id ' + @Direction END;

        -- The sort by name, start or end reads dbo.Event alone in index order (page first), then looks up the three names of the page rows by primary key and puts
        -- the page rows in order again (a sort of at most one page). The sort by location or status needs the lookup names first, so it joins before the page.
        IF @SortKey IN (N'location', N'status')
            SET @Sql = N'SELECT e.Id, e.Name,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS StartDate, CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EndDate, CONVERT(char(5), CAST(e.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EndTime,
               e.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, st.Name AS StatusName,
               CAST(CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CASE WHEN e.EndsAtUtc < @Now THEN N''Past'' WHEN e.StartsAtUtc > @Now THEN N''Upcoming'' ELSE N''Ongoing'' END AS Phase,
               ci.Id AS CoverImageId, CAST(ISNULL(ck.Total, 0) AS int) AS ChecklistTotal, CAST(ISNULL(ck.Done, 0) AS int) AS ChecklistDone, CAST(ISNULL(pc.Cnt, 0) AS int) AS ParticipantCount
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN Event.SupportData AS c ON c.Id = e.CategoryId
        INNER JOIN Event.SupportData AS st ON st.Id = e.StatusId
        OUTER APPLY (SELECT TOP (1) i.Id FROM Event.EventImage AS i WHERE i.EventId = e.Id ORDER BY i.SortOrder) AS ci
        OUTER APPLY (SELECT COUNT_BIG(*) AS Total, SUM(CASE WHEN k.IsCompleted = 1 THEN 1 ELSE 0 END) AS Done FROM Event.ChecklistTask AS k WHERE k.EventId = e.Id) AS ck
        OUTER APPLY (SELECT COUNT_BIG(*) AS Cnt FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = e.Id AND b.Status <> 3) AS pc
        WHERE ' + @Where + N'
        ORDER BY ' + @Order + N'
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY OPTION (FORCE ORDER);';
        ELSE
            SET @Sql = N'SELECT p.Id, p.Name,
               CONVERT(char(10), CAST(p.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 23) AS StartDate, CONVERT(char(5), CAST(p.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(p.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 23) AS EndDate, CONVERT(char(5), CAST(p.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 108) AS EndTime,
               p.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, st.Name AS StatusName,
               CAST(CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CASE WHEN p.EndsAtUtc < @Now THEN N''Past'' WHEN p.StartsAtUtc > @Now THEN N''Upcoming'' ELSE N''Ongoing'' END AS Phase,
               ci.Id AS CoverImageId, CAST(ISNULL(ck.Total, 0) AS int) AS ChecklistTotal, CAST(ISNULL(ck.Done, 0) AS int) AS ChecklistDone, CAST(ISNULL(pc.Cnt, 0) AS int) AS ParticipantCount
        FROM (SELECT e.Id, e.Name, e.StartsAtUtc, e.EndsAtUtc, e.TimeZoneId, e.LocationId, e.CategoryId, e.StatusId
              FROM dbo.Event AS e
              WHERE ' + @Where + N'
              ORDER BY ' + @Order + N'
              OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
        INNER JOIN Event.SupportData AS l ON l.Id = p.LocationId
        INNER JOIN Event.SupportData AS c ON c.Id = p.CategoryId
        INNER JOIN Event.SupportData AS st ON st.Id = p.StatusId
        OUTER APPLY (SELECT TOP (1) i.Id FROM Event.EventImage AS i WHERE i.EventId = p.Id ORDER BY i.SortOrder) AS ci
        OUTER APPLY (SELECT COUNT_BIG(*) AS Total, SUM(CASE WHEN k.IsCompleted = 1 THEN 1 ELSE 0 END) AS Done FROM Event.ChecklistTask AS k WHERE k.EventId = p.Id) AS ck
        OUTER APPLY (SELECT COUNT_BIG(*) AS Cnt FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = p.Id AND b.Status <> 3) AS pc
        ORDER BY ' + REPLACE(@Order, N'e.', N'p.') + N'
        OPTION (FORCE ORDER);';

        SET @Sql = @Sql + N'
        SELECT COUNT(1) AS TotalCount FROM dbo.Event AS e WHERE ' + @Where + N';';
        EXEC sys.sp_executesql @Sql, N'@ParishId int, @Now datetime2(0), @Search nvarchar(100), @Offset bigint, @PageSize int', @ParishId = @ParishId, @Now = @Now, @Search = @Search, @Offset = @Offset, @PageSize = @PageSize;
    END
    ELSE IF @ActionId = 6   -- set status: the one write a Completed event accepts (reopen)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentStartsUtc = e.StartsAtUtc
            FROM dbo.Event AS e WITH (UPDLOCK)
            WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND OrgId = @ParishId AND NodeId = 4)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF @CurrentStartsUtc > @Now AND EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND SystemKey = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            UPDATE dbo.Event SET StatusId = @StatusId, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND OrgId = @ParishId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- update greetings
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentCompleted = CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
            WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @CurrentCompleted = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            UPDATE Event.EventDetail SET Greeting1 = @Greeting1, Greeting2 = @Greeting2, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE EventId = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- coordinators: active users of the parish, one page, then the total count
    BEGIN
        -- IX_UserDetails_OrgId_LastName (OrgId, LastName, FirstName, UserId), created by this script, gives the order; an organisation has a bounded number of users.
        IF @SortDescending = 0
            SELECT u.UserId AS Id, LTRIM(RTRIM(u.FirstName + ' ' + ISNULL(u.LastName, ''))) AS Name, u.Email
            FROM dbo.UserDetails AS u
            WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
            ORDER BY u.LastName ASC, u.FirstName ASC, u.UserId ASC
            OFFSET (CAST(@PageNumber AS bigint) - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT u.UserId AS Id, LTRIM(RTRIM(u.FirstName + ' ' + ISNULL(u.LastName, ''))) AS Name, u.Email
            FROM dbo.UserDetails AS u
            WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
            ORDER BY u.LastName DESC, u.FirstName DESC, u.UserId DESC
            OFFSET (CAST(@PageNumber AS bigint) - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 9   -- form options: seed nodes 1 to 4 once, ensure the Completed status, then the five lists
    BEGIN
        IF EXISTS (SELECT 1 FROM (VALUES (1), (2), (3), (4)) AS n (NodeId) WHERE NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed AS m WHERE m.OrgId = @ParishId AND m.NodeId = n.NodeId))
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                DECLARE @Marked TABLE (NodeId tinyint NOT NULL);

                INSERT INTO Event.SupportDataSeed (OrgId, NodeId)
                OUTPUT inserted.NodeId INTO @Marked (NodeId)
                SELECT @ParishId, n.NodeId
                FROM (VALUES (1), (2), (3), (4)) AS n (NodeId)
                WHERE NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed AS m WITH (UPDLOCK, HOLDLOCK) WHERE m.OrgId = @ParishId AND m.NodeId = n.NodeId);

                INSERT INTO Event.SupportData (OrgId, NodeId, Name, SystemKey)
                SELECT @ParishId, d.NodeId, d.Name, CASE WHEN d.NodeId = 4 AND d.Name = N'Completed' THEN CAST(1 AS tinyint) END
                FROM (VALUES
                    (1, N'Church'), (1, N'Parish Hall'), (1, N'Online'),
                    (2, N'Fundraiser'), (2, N'Retreat'), (2, N'Festival'), (2, N'Conference'),
                    (3, N'Mass'), (3, N'Retreat'), (3, N'Fundraiser'), (3, N'Conference'), (3, N'Social Gathering'),
                    (4, N'Planned'), (4, N'Ongoing'), (4, N'Completed'), (4, N'Cancelled')
                ) AS d (NodeId, Name)
                WHERE d.NodeId IN (SELECT NodeId FROM @Marked)
                  AND NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = d.NodeId AND s.Name = d.Name);

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                -- The unique indexes make a second copy harmless: only another error is real.
                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH
        END

        -- A parish that removed "Completed" before script 081 (or never had it) gets the keyed row again: an existing row of that name is keyed, otherwise it is added.
        IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE OrgId = @ParishId AND NodeId = 4 AND SystemKey = 1)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                UPDATE Event.SupportData SET SystemKey = 1 WHERE OrgId = @ParishId AND NodeId = 4 AND Name = N'Completed' AND SystemKey IS NULL;
                IF @@ROWCOUNT = 0 AND NOT EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 4 AND SystemKey = 1)
                    INSERT INTO Event.SupportData (OrgId, NodeId, Name, SystemKey) VALUES (@ParishId, 4, N'Completed', 1);

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH
        END

        SELECT TOP (500) s.Id, s.Name FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 1 ORDER BY s.Name, s.Id;
        SELECT TOP (500) s.Id, s.Name FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 2 ORDER BY s.Name, s.Id;
        SELECT TOP (500) s.Id, s.Name FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 3 ORDER BY s.Name, s.Id;
        SELECT TOP (500) s.Id, s.Name, CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 4 ORDER BY s.Name, s.Id;
        SELECT z.name AS TimeZoneId FROM sys.time_zone_info AS z ORDER BY z.name;

        SELECT cu.Code, cu.Name FROM Event.Currency AS cu WHERE cu.IsActive = 1 ORDER BY cu.SortOrder, cu.Code;

        SELECT Event.fn_OrganizationCurrency(@ParishId) AS DefaultCurrencyCode;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
