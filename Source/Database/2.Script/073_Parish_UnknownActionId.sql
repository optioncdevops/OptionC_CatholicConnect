-- Unknown @ActionId of three procedures of the Parish service (audit of 2026-11-12, rule 0.25.3 of backend-api-standards: an unknown @ActionId ends in THROW).
-- Parish.usp_ParishSetting_Manage (script 059, ActionId 1 to 5), Parish.usp_Profile_Manage (script 060, ActionId 1 to 6) and Parish.usp_MemberNote_Manage (script 066,
-- ActionId 1 to 5) were written as a row of separate IF @ActionId = n blocks and silently did nothing for any other value. Each is re-created here with its exact text and ONE
-- addition: right after the SET lines, IF @ActionId NOT IN (the actions it handles) THROW 50001, 'Unknown ActionId.', 1; (the error and the text every other procedure uses).
-- Nothing else changes: parameters, results and plans are those of the scripts named above, so the e2e scripts of the Parish phases 1 and 3 must still pass unchanged.
-- Depends on: 059_Parish_ParishSetting.sql, 060_Parish_UserProfile.sql, 066_Parish_Member.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE Parish.usp_ParishSetting_Manage
    @ActionId                    int,
    @ParishId                    int,
    @IsAutomaticCode             bit          = NULL,
    @FamilyCodePrefix            nvarchar(15) = NULL,
    @MemberCodePrefix            nvarchar(15) = NULL,
    @StaffCodePrefix             nvarchar(15) = NULL,
    @BaptismCodePrefix           nvarchar(5)  = NULL,
    @EucharistCodePrefix         nvarchar(5)  = NULL,
    @ConfirmationCodePrefix      nvarchar(5)  = NULL,
    @MatrimonyCodePrefix         nvarchar(5)  = NULL,
    @AnointingCodePrefix         nvarchar(5)  = NULL,
    @BereavementCodePrefix       nvarchar(5)  = NULL,
    @IsMemberRegistrationEnabled bit          = NULL,
    @BannerId                    int          = NULL,
    @OriginalFileName            nvarchar(255) = NULL,
    @StoredFileName              nvarchar(100) = NULL,
    @CreatedBy                   int          = NULL,
    @UpdatedBy                   int          = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT IN (1, 2, 3, 4, 5)
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @MaxBanners int = 10;

    IF @ActionId = 1
    BEGIN
        -- The settings of the parish (a parish without a row has automatic codes and no prefix), then its banners.
        SELECT p.Id AS ParishId,
               p.Code AS ParishCode,
               p.Name AS ParishName,
               ISNULL(s.IsAutomaticCode, CAST(1 AS bit)) AS IsAutomaticCode,
               s.FamilyCodePrefix,
               s.MemberCodePrefix,
               s.StaffCodePrefix,
               s.BaptismCodePrefix,
               s.EucharistCodePrefix,
               s.ConfirmationCodePrefix,
               s.MatrimonyCodePrefix,
               s.AnointingCodePrefix,
               s.BereavementCodePrefix,
               p.IsMemberRegistrationEnabled
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS s ON s.ParishId = p.Id
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;

        SELECT b.Id, b.OriginalFileName, b.SortOrder
        FROM Parish.BannerImage AS b
        WHERE b.ParishId = @ParishId
        ORDER BY b.SortOrder, b.Id;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;

        -- The prefixes are kept only for automatic codes (a manual parish has none to apply).
        UPDATE Parish.ParishSetting
        SET IsAutomaticCode = @IsAutomaticCode,
            FamilyCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @FamilyCodePrefix END,
            MemberCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @MemberCodePrefix END,
            StaffCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @StaffCodePrefix END,
            BaptismCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @BaptismCodePrefix END,
            EucharistCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @EucharistCodePrefix END,
            ConfirmationCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @ConfirmationCodePrefix END,
            MatrimonyCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @MatrimonyCodePrefix END,
            AnointingCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @AnointingCodePrefix END,
            BereavementCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @BereavementCodePrefix END,
            UpdatedBy = @UpdatedBy,
            UpdatedAt = SYSUTCDATETIME()
        WHERE ParishId = @ParishId;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO Parish.ParishSetting (ParishId, IsAutomaticCode, FamilyCodePrefix, MemberCodePrefix, StaffCodePrefix, BaptismCodePrefix, EucharistCodePrefix,
                                              ConfirmationCodePrefix, MatrimonyCodePrefix, AnointingCodePrefix, BereavementCodePrefix, CreatedBy)
            SELECT @ParishId, @IsAutomaticCode,
                   CASE WHEN @IsAutomaticCode = 1 THEN @FamilyCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @MemberCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @StaffCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @BaptismCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @EucharistCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @ConfirmationCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @MatrimonyCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @AnointingCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @BereavementCodePrefix END,
                   @UpdatedBy;
        END

        UPDATE dbo.Parish
        SET IsMemberRegistrationEnabled = @IsMemberRegistrationEnabled,
            UpdatedBy = @UpdatedBy,
            UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @ParishId;

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;

        IF (SELECT COUNT(*) FROM Parish.BannerImage WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId) >= @MaxBanners
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -3 AS Result;
            RETURN;
        END

        INSERT INTO Parish.BannerImage (ParishId, OriginalFileName, StoredFileName, SortOrder, CreatedBy)
        SELECT @ParishId, @OriginalFileName, @StoredFileName, ISNULL(MAX(SortOrder), 0) + 1, @CreatedBy
        FROM Parish.BannerImage
        WHERE ParishId = @ParishId;

        COMMIT TRANSACTION;
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        DECLARE @Removed TABLE (StoredFileName nvarchar(100) NOT NULL);

        DELETE FROM Parish.BannerImage
        OUTPUT DELETED.StoredFileName INTO @Removed (StoredFileName)
        WHERE Id = @BannerId AND ParishId = @ParishId;

        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result,
               (SELECT TOP (1) StoredFileName FROM @Removed) AS StoredFileName;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT b.StoredFileName, b.OriginalFileName
        FROM Parish.BannerImage AS b
        WHERE b.Id = @BannerId AND b.ParishId = @ParishId;
        RETURN;
    END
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

    IF @ActionId NOT IN (1, 2, 3, 4, 5, 6)
        THROW 50001, 'Unknown ActionId.', 1;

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

CREATE OR ALTER PROCEDURE Parish.usp_MemberNote_Manage
    @ActionId  int,
    @ParishId  int,
    @MemberId  int           = NULL,
    @Id        int           = NULL,
    @NoteDate  date          = NULL,
    @Title     nvarchar(100) = NULL,
    @Notes     nvarchar(max) = NULL,
    @CreatedBy int           = NULL,
    @UpdatedBy int           = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId NOT IN (1, 2, 3, 4, 5)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @MemberId AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.MemberNote WHERE MemberId = @MemberId AND NoteDate = @NoteDate AND Notes = @Notes AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        INSERT INTO Parish.MemberNote (MemberId, NoteDate, Title, Notes, CreatedBy)
        VALUES (@MemberId, @NoteDate, NULLIF(@Title, N''), @Notes, @CreatedBy);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2 OR @ActionId = 3
    BEGIN
        SELECT @MemberId = n.MemberId
        FROM Parish.MemberNote AS n
             INNER JOIN Parish.Member AS m ON m.Id = n.MemberId
        WHERE n.Id = @Id AND m.ParishId = @ParishId AND n.IsDeleted = 0 AND m.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND EXISTS (SELECT 1 FROM Parish.MemberNote WHERE MemberId = @MemberId AND NoteDate = @NoteDate AND Notes = @Notes AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF @ActionId = 2
            UPDATE Parish.MemberNote SET NoteDate = @NoteDate, Title = NULLIF(@Title, N''), Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        ELSE
            UPDATE Parish.MemberNote SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT n.Id, n.MemberId, n.NoteDate, n.Title, n.Notes, n.CreatedAt
        FROM Parish.MemberNote AS n
             INNER JOIN Parish.Member AS m ON m.Id = n.MemberId
        WHERE n.Id = @Id AND m.ParishId = @ParishId AND n.IsDeleted = 0 AND m.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT n.Id, n.MemberId, n.NoteDate, n.Title, n.Notes, n.CreatedAt
        FROM Parish.MemberNote AS n
             INNER JOIN Parish.Member AS m ON m.Id = n.MemberId
        WHERE n.MemberId = @MemberId AND m.ParishId = @ParishId AND n.IsDeleted = 0 AND m.IsDeleted = 0
        ORDER BY n.NoteDate DESC, n.Id DESC;
        RETURN;
    END
END
GO

