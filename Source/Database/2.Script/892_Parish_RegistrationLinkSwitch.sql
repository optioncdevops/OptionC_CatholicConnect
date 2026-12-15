-- Registration link switch on New Registrations and optional id prefixes (owner requests 2026-12-11):
--   "move the Registration Link (Enable Registration Link) to the New Registrations page itself, without Save and Cancel, auto save on toggle on and off";
--   "Id Format: change the labels to something understandable (Family Id Starts With) and make all the fields not mandatory".
--
-- Parish.usp_ParishSetting_Manage  re-created from 885, @ActionId in ascending order with no gaps; @ParishId is the token's:
--   1 = get (One)                    unchanged: the settings (the registration switch still included), then the banners.
--   2 = save (Two)                   the General Settings form. Changed: @IsMemberRegistrationEnabled NULL keeps dbo.Parish.IsMemberRegistrationEnabled (the form
--                                    no longer has the switch); a blank prefix is stored as NULL (every prefix is optional now: the code generators already use
--                                    ISNULL(prefix, N''), so an id without a prefix is the number alone).
--   3 = add banner (Three), 4 = delete banner (Four), 5 = banner file (Five)  unchanged.
--   6 = set registration switch (Six, new)  @IsMemberRegistrationEnabled, @UpdatedBy: only dbo.Parish.IsMemberRegistrationEnabled changes (the New Registrations
--                                    page saves it on every toggle; the API checks the Read/Write right on New Registrations). Result 1 done, 0 the parish is
--                                    gone, is a mission parish (no registration link, as usp_Registration_Manage ActionId 7) or no value was given.
--   Any other value: THROW 50001.
-- Depends on: 033 (dbo.Parish.IsMemberRegistrationEnabled), 059 (Parish.ParishSetting, Parish.BannerImage), 885 (the two Member Portal flags).
-- Order rule: do not run 059, 073 or 885 after this script without running this script again (they re-create this procedure).
-- Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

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
    @AllowFamilyHeadUpdate       bit          = NULL,
    @AllowMemberContactUpdate    bit          = NULL,
    @BannerId                    int          = NULL,
    @OriginalFileName            nvarchar(255) = NULL,
    @StoredFileName              nvarchar(100) = NULL,
    @CreatedBy                   int          = NULL,
    @UpdatedBy                   int          = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT IN (1, 2, 3, 4, 5, 6)
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @MaxBanners int = 10;

    IF @ActionId = 1
    BEGIN
        -- The settings of the parish (a parish without a row has automatic codes, no prefix and both self-service flags off), then its banners.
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
               p.IsMemberRegistrationEnabled,
               ISNULL(s.AllowFamilyHeadUpdate, CAST(0 AS bit)) AS AllowFamilyHeadUpdate,
               ISNULL(s.AllowMemberContactUpdate, CAST(0 AS bit)) AS AllowMemberContactUpdate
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
            FamilyCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@FamilyCodePrefix)), N'') END,
            MemberCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@MemberCodePrefix)), N'') END,
            StaffCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@StaffCodePrefix)), N'') END,
            BaptismCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@BaptismCodePrefix)), N'') END,
            EucharistCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@EucharistCodePrefix)), N'') END,
            ConfirmationCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@ConfirmationCodePrefix)), N'') END,
            MatrimonyCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@MatrimonyCodePrefix)), N'') END,
            AnointingCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@AnointingCodePrefix)), N'') END,
            BereavementCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@BereavementCodePrefix)), N'') END,
            AllowFamilyHeadUpdate = ISNULL(@AllowFamilyHeadUpdate, AllowFamilyHeadUpdate),
            AllowMemberContactUpdate = ISNULL(@AllowMemberContactUpdate, AllowMemberContactUpdate),
            UpdatedBy = @UpdatedBy,
            UpdatedAt = SYSUTCDATETIME()
        WHERE ParishId = @ParishId;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO Parish.ParishSetting (ParishId, IsAutomaticCode, FamilyCodePrefix, MemberCodePrefix, StaffCodePrefix, BaptismCodePrefix, EucharistCodePrefix,
                                              ConfirmationCodePrefix, MatrimonyCodePrefix, AnointingCodePrefix, BereavementCodePrefix, AllowFamilyHeadUpdate,
                                              AllowMemberContactUpdate, CreatedBy)
            SELECT @ParishId, @IsAutomaticCode,
                   CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@FamilyCodePrefix)), N'') END,
                   CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@MemberCodePrefix)), N'') END,
                   CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@StaffCodePrefix)), N'') END,
                   CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@BaptismCodePrefix)), N'') END,
                   CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@EucharistCodePrefix)), N'') END,
                   CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@ConfirmationCodePrefix)), N'') END,
                   CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@MatrimonyCodePrefix)), N'') END,
                   CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@AnointingCodePrefix)), N'') END,
                   CASE WHEN @IsAutomaticCode = 1 THEN NULLIF(LTRIM(RTRIM(@BereavementCodePrefix)), N'') END,
                   ISNULL(@AllowFamilyHeadUpdate, 0),
                   ISNULL(@AllowMemberContactUpdate, 0),
                   @UpdatedBy;
        END

        -- The registration switch moved to New Registrations (ActionId 6, script 892): the General Settings save no longer sends it, and NULL keeps it.
        IF @IsMemberRegistrationEnabled IS NOT NULL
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

    IF @ActionId = 6
    BEGIN
        -- The Enable Registration Link switch of New Registrations: only dbo.Parish.IsMemberRegistrationEnabled changes. 1 done, 0 the parish is gone, is a
        -- mission parish (no registration link, as Parish.usp_Registration_Manage ActionId 7) or no value was given.
        UPDATE dbo.Parish
        SET IsMemberRegistrationEnabled = @IsMemberRegistrationEnabled,
            UpdatedBy = @UpdatedBy,
            UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @ParishId AND MainParishId IS NULL AND IsDeleted = 0 AND @IsMemberRegistrationEnabled IS NOT NULL;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END
END
GO
