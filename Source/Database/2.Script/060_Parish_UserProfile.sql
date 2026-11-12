-- The My Profile page of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md row 1.4, phase 1): the contact details and the photo of the
-- signed-in parish user, managed by Parish.usp_Profile_Manage. Replaces the legacy [dbo].[GetUserProfile] and [dbo].[UpdateUserProfile] (any user id
-- readable and writable with a token, the photo under the client's file name in the public wwwroot, the constant Donation / Event / Award figures).
-- Table:
--   Parish.UserProfile  one row per parish user (UserId is the key -> dbo.UserDetails): Mobile, the mailing address (line 1 and 2, city, state,
--                       country, zip), IsPhysicalSameAsMailing (the legacy SameasPhysicalAddress), the physical address (the same six columns) and
--                       PhotoFileName (server-chosen, under ApplicationFilePath:Doc_BasePath/Users/Photos). The name, e-mail, role and parish stay in
--                       dbo.UserDetails; the date of birth of the legacy page comes with the member record of phase 3.
-- Parish.usp_Profile_Manage: @ActionId, in ascending order with no gaps; @UserId is always the signed-in user (from the token):
--   1 = get (DefaultNumber.One)        the user (dbo.UserDetails, role, parish) with the profile row (defaults when none) and the state and country names, HasPhoto
--   2 = save contact (Two)             one row: Result 1 done, 0 the user does not exist, -3 mailing country invalid, -4 mailing state not in the country,
--                                      -5 mailing state required, -6 / -7 / -8 the same for the physical address; with IsPhysicalSameAsMailing = 1 the
--                                      mailing address is copied to the physical columns; upsert
--   3 = set photo (Three)              one row: Result 1 done / 0 user gone, PreviousPhotoFileName (the file the service removes)
--   4 = photo file name (Four)         the PhotoFileName of the user, for the image answer
--   5 = options (Five)                 the active countries with HasStates, then the active states with their country (bounded, returned whole)
--   6 = remove photo (Six)             one row: Result 1 done / 0 no photo or user gone, PreviousPhotoFileName
-- Depends on: 005_dbo_UserDetails.sql, 002_dbo_Reference.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: PK_UserProfile (UserId); the state and country reads are by primary key.
-- Plan check: see .claude/phases/Parish/phase-1-administration/TEST.md.

IF OBJECT_ID(N'Parish.UserProfile', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.UserProfile
    (
        UserId                   int           NOT NULL,
        Mobile                   nvarchar(20)  NULL,
        MailingAddressLine1      nvarchar(150) NULL,
        MailingAddressLine2      nvarchar(150) NULL,
        MailingCity              nvarchar(50)  NULL,
        MailingStateId           int           NULL,
        MailingCountryId         int           NULL,
        MailingZipCode           nvarchar(20)  NULL,
        IsPhysicalSameAsMailing  bit           NOT NULL CONSTRAINT DF_UserProfile_IsPhysicalSameAsMailing DEFAULT (1),
        PhysicalAddressLine1     nvarchar(150) NULL,
        PhysicalAddressLine2     nvarchar(150) NULL,
        PhysicalCity             nvarchar(50)  NULL,
        PhysicalStateId          int           NULL,
        PhysicalCountryId        int           NULL,
        PhysicalZipCode          nvarchar(20)  NULL,
        PhotoFileName            nvarchar(255) NULL,
        CreatedBy                int           NULL,
        CreatedAt                datetime2(3)  NOT NULL CONSTRAINT DF_UserProfile_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy                int           NULL,
        UpdatedAt                datetime2(3)  NULL,
        CONSTRAINT PK_UserProfile PRIMARY KEY CLUSTERED (UserId),
        CONSTRAINT FK_UserProfile_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_UserProfile_MailingState FOREIGN KEY (MailingStateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_UserProfile_MailingCountry FOREIGN KEY (MailingCountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT FK_UserProfile_PhysicalState FOREIGN KEY (PhysicalStateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_UserProfile_PhysicalCountry FOREIGN KEY (PhysicalCountryId) REFERENCES dbo.Country (Id)
    );
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Profile_Manage
    @ActionId                int,
    @UserId                  int,
    @Mobile                  nvarchar(20)  = NULL,
    @MailingAddressLine1     nvarchar(150) = NULL,
    @MailingAddressLine2     nvarchar(150) = NULL,
    @MailingCity             nvarchar(50)  = NULL,
    @MailingStateId          int           = NULL,
    @MailingCountryId        int           = NULL,
    @MailingZipCode          nvarchar(20)  = NULL,
    @IsPhysicalSameAsMailing bit           = NULL,
    @PhysicalAddressLine1    nvarchar(150) = NULL,
    @PhysicalAddressLine2    nvarchar(150) = NULL,
    @PhysicalCity            nvarchar(50)  = NULL,
    @PhysicalStateId         int           = NULL,
    @PhysicalCountryId       int           = NULL,
    @PhysicalZipCode         nvarchar(20)  = NULL,
    @PhotoFileName           nvarchar(255) = NULL,
    @UpdatedBy               int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Previous nvarchar(255);

    IF @ActionId = 1
    BEGIN
        SELECT u.Id AS UserId,
               u.FirstName,
               u.LastName,
               u.Email,
               r.Name AS RoleName,
               p.Name AS ParishName,
               up.Mobile,
               up.MailingAddressLine1,
               up.MailingAddressLine2,
               up.MailingCity,
               up.MailingStateId,
               ms.Name AS MailingStateName,
               up.MailingCountryId,
               mc.Name AS MailingCountryName,
               up.MailingZipCode,
               ISNULL(up.IsPhysicalSameAsMailing, CAST(1 AS bit)) AS IsPhysicalSameAsMailing,
               up.PhysicalAddressLine1,
               up.PhysicalAddressLine2,
               up.PhysicalCity,
               up.PhysicalStateId,
               ps.Name AS PhysicalStateName,
               up.PhysicalCountryId,
               pc.Name AS PhysicalCountryName,
               up.PhysicalZipCode,
               CAST(CASE WHEN up.PhotoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasPhoto
        FROM dbo.UserDetails AS u
             INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
             LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId
             LEFT JOIN Parish.UserProfile AS up ON up.UserId = u.Id
             LEFT JOIN dbo.State AS ms ON ms.Id = up.MailingStateId
             LEFT JOIN dbo.Country AS mc ON mc.Id = up.MailingCountryId
             LEFT JOIN dbo.State AS ps ON ps.Id = up.PhysicalStateId
             LEFT JOIN dbo.Country AS pc ON pc.Id = up.PhysicalCountryId
        WHERE u.Id = @UserId AND u.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @UserId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        -- The mailing address: a known country; a state of that country; a state when the country has states.
        IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @MailingCountryId AND IsActive = 1)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @MailingStateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @MailingStateId AND CountryId = @MailingCountryId AND IsActive = 1)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF @MailingStateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @MailingCountryId AND IsActive = 1)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @IsPhysicalSameAsMailing = 1
        BEGIN
            SELECT @PhysicalAddressLine1 = @MailingAddressLine1, @PhysicalAddressLine2 = @MailingAddressLine2, @PhysicalCity = @MailingCity,
                   @PhysicalStateId = @MailingStateId, @PhysicalCountryId = @MailingCountryId, @PhysicalZipCode = @MailingZipCode;
        END
        ELSE
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @PhysicalCountryId AND IsActive = 1)
            BEGIN
                SELECT -6 AS Result;
                RETURN;
            END

            IF @PhysicalStateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @PhysicalStateId AND CountryId = @PhysicalCountryId AND IsActive = 1)
            BEGIN
                SELECT -7 AS Result;
                RETURN;
            END

            IF @PhysicalStateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @PhysicalCountryId AND IsActive = 1)
            BEGIN
                SELECT -8 AS Result;
                RETURN;
            END
        END

        UPDATE Parish.UserProfile
        SET Mobile = @Mobile,
            MailingAddressLine1 = @MailingAddressLine1, MailingAddressLine2 = @MailingAddressLine2, MailingCity = @MailingCity,
            MailingStateId = @MailingStateId, MailingCountryId = @MailingCountryId, MailingZipCode = @MailingZipCode,
            IsPhysicalSameAsMailing = @IsPhysicalSameAsMailing,
            PhysicalAddressLine1 = @PhysicalAddressLine1, PhysicalAddressLine2 = @PhysicalAddressLine2, PhysicalCity = @PhysicalCity,
            PhysicalStateId = @PhysicalStateId, PhysicalCountryId = @PhysicalCountryId, PhysicalZipCode = @PhysicalZipCode,
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE UserId = @UserId;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO Parish.UserProfile (UserId, Mobile, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingCountryId, MailingZipCode,
                                            IsPhysicalSameAsMailing, PhysicalAddressLine1, PhysicalAddressLine2, PhysicalCity, PhysicalStateId, PhysicalCountryId, PhysicalZipCode, CreatedBy)
            VALUES (@UserId, @Mobile, @MailingAddressLine1, @MailingAddressLine2, @MailingCity, @MailingStateId, @MailingCountryId, @MailingZipCode,
                    @IsPhysicalSameAsMailing, @PhysicalAddressLine1, @PhysicalAddressLine2, @PhysicalCity, @PhysicalStateId, @PhysicalCountryId, @PhysicalZipCode, @UpdatedBy);
        END

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @UserId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        SELECT @Previous = PhotoFileName FROM Parish.UserProfile WHERE UserId = @UserId;

        UPDATE Parish.UserProfile SET PhotoFileName = @PhotoFileName, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @UserId;
        IF @@ROWCOUNT = 0
            INSERT INTO Parish.UserProfile (UserId, PhotoFileName, CreatedBy) VALUES (@UserId, @PhotoFileName, @UpdatedBy);

        SELECT 1 AS Result, @Previous AS PreviousPhotoFileName;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT up.PhotoFileName
        FROM Parish.UserProfile AS up
             INNER JOIN dbo.UserDetails AS u ON u.Id = up.UserId AND u.IsDeleted = 0
        WHERE up.UserId = @UserId AND up.PhotoFileName IS NOT NULL;
        RETURN;
    END

    IF @ActionId = 5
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
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT @Previous = up.PhotoFileName
        FROM Parish.UserProfile AS up
             INNER JOIN dbo.UserDetails AS u ON u.Id = up.UserId AND u.IsDeleted = 0
        WHERE up.UserId = @UserId;

        IF @Previous IS NULL
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        UPDATE Parish.UserProfile SET PhotoFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @UserId;
        SELECT 1 AS Result, @Previous AS PreviousPhotoFileName;
        RETURN;
    END
END
GO
