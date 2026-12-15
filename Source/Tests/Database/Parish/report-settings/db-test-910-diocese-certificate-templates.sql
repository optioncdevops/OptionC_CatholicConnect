-- Checks of script 910 (diocese certificate templates: Diocese.usp_CertificateTemplate_Manage, Parish.usp_CertificateTemplate_Manage v4, Parish.DioceseCertificateTemplate,
-- Diocese menu row 76). Run AFTER the script, with
--   sqlcmd -C -I -b -i Source/Tests/Database/Parish/report-settings/db-test-910-diocese-certificate-templates.sql
-- (server, database and login from SQLCMDSERVER / SQLCMDDBNAME / SQLCMDUSER / SQLCMDPASSWORD of the shell; nothing is stored here).
-- Everything runs inside ONE transaction that is rolled back at the end: the templates, choices and banners it makes are never kept. It picks existing rows
-- (a diocese with a parish, and a parish of another diocese); a case without suitable data prints SKIP. Output: one PASS / FAIL / SKIP line per case and the
-- count of failures.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Fail int = 0, @User int = -91010;
DECLARE @Diocese int, @OtherDiocese int, @Parish int, @OtherParish int, @Default int, @Classic int, @Tid int, @Copy int, @Result int, @Code varchar(30), @Banner nvarchar(255);
DECLARE @Create TABLE (Result int, Id int NULL, Code varchar(30) NULL, SourceBannerFileName nvarchar(255) NULL);
DECLARE @Res TABLE (Result int);
DECLARE @BannerRes TABLE (Result int, PreviousBannerFileName nvarchar(255) NULL);
DECLARE @PList TABLE (Id int, SacramentType tinyint, Code varchar(30), Name nvarchar(100), Description nvarchar(300) NULL, IsDefault bit, IsSelected bit, IsCustom bit,
                      IsDiocese bit, IsSetByDiocese bit, HasBanner bit, BaseCode varchar(30) NULL, ModifiedAt datetime2(3) NULL);
DECLARE @DList TABLE (Id int, SacramentType tinyint, Code varchar(30), Name nvarchar(100), Description nvarchar(300) NULL, IsDefault bit, IsCustom bit,
                      IsSetForAllParishes bit, HasBanner bit, BaseCode varchar(30) NULL, ModifiedAt datetime2(3) NULL);
DECLARE @Layout TABLE (Id int, Code varchar(30), BaseCode varchar(30) NULL, Layout varbinary(max) NULL);

BEGIN TRANSACTION;

-- DB-910.1 the objects of the script and the menu row with its default rights
IF COL_LENGTH(N'Parish.CertificateTemplate', N'DioceseId') IS NOT NULL
   AND OBJECT_ID(N'Parish.CK_CertificateTemplate_Owner', N'C') IS NOT NULL
   AND OBJECT_ID(N'Parish.DioceseCertificateTemplate', N'U') IS NOT NULL
   AND OBJECT_ID(N'Diocese.usp_CertificateTemplate_Manage', N'P') IS NOT NULL
   AND EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CertificateTemplate_DioceseId')
   AND EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CertificateTemplate_Diocese_Name')
   AND EXISTS (SELECT 1 FROM Diocese.ModuleFeature WHERE Id = 76 AND ParentId IS NULL AND RoutePath = N'/report-settings' AND IsActive = 1)
   AND EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight WHERE RoleId = 1 AND FeatureId = 76 AND AccessRight = 1)
   AND NOT EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WHERE mr.DioceseId = d.Id AND mr.RoleId = 1 AND mr.FeatureId = 76))
    PRINT 'PASS  DB-910.1  column, constraint, table, indexes, procedure, menu 76 and Admin rights exist';
ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-910.1'; END

-- a live diocese with a live parish, and a live parish of another diocese; the built-in Baptism templates
SELECT TOP (1) @Diocese = d.Id, @Parish = p.Id
FROM dbo.Diocese AS d INNER JOIN dbo.Parish AS p ON p.DioceseId = d.Id AND p.IsDeleted = 0
WHERE d.IsDeleted = 0 ORDER BY d.Id, p.Id;
SELECT TOP (1) @OtherDiocese = p.DioceseId, @OtherParish = p.Id FROM dbo.Parish AS p INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.DioceseId <> ISNULL(@Diocese, 0) ORDER BY p.Id;
SELECT @Default = Id FROM Parish.CertificateTemplate WHERE SacramentType = 1 AND IsDefault = 1 AND IsActive = 1;
SELECT TOP (1) @Classic = Id FROM Parish.CertificateTemplate WHERE SacramentType = 1 AND ParishId IS NULL AND DioceseId IS NULL AND IsDefault = 0 AND IsActive = 1 ORDER BY SortOrder, Id;

IF @Parish IS NULL OR @Default IS NULL OR @Classic IS NULL
    PRINT 'SKIP  DB-910.2 to .14  no live diocese with a parish, or the built-in Baptism templates are missing';
ELSE
BEGIN TRY
    -- DB-910.2 the diocese creates a copy of a built-in template: Result 1, a diocese row (not a parish one), its BaseCode, SortOrder 50
    INSERT INTO @Create EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 2, @DioceseId = @Diocese, @SacramentType = 1, @SourceTemplateId = @Classic, @Name = N'DB910 Diocese Layout', @UpdatedBy = @User;
    SELECT @Result = Result, @Tid = Id, @Code = Code FROM @Create; DELETE FROM @Create;
    IF @Result = 1 AND @Code = CONCAT('Custom', @Tid)
       AND EXISTS (SELECT 1 FROM Parish.CertificateTemplate WHERE Id = @Tid AND DioceseId = @Diocese AND ParishId IS NULL AND SortOrder = 50 AND BaseCode = (SELECT Code FROM Parish.CertificateTemplate WHERE Id = @Classic))
        PRINT 'PASS  DB-910.2  diocese copy of a built-in created as a diocese template';
    ELSE BEGIN SET @Fail += 1; PRINT CONCAT('FAIL  DB-910.2  result=', @Result); END

    -- DB-910.3 the same name again in the diocese: -2; a source of another diocese: -1
    INSERT INTO @Create EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 2, @DioceseId = @Diocese, @SacramentType = 1, @Name = N'DB910 Diocese Layout', @UpdatedBy = @User;
    IF @OtherDiocese IS NOT NULL
        INSERT INTO @Create EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 2, @DioceseId = @OtherDiocese, @SacramentType = 1, @SourceTemplateId = @Tid, @Name = N'DB910 Other', @UpdatedBy = @User;
    IF (SELECT COUNT(1) FROM @Create WHERE Result = -2) = 1 AND (@OtherDiocese IS NULL OR (SELECT COUNT(1) FROM @Create WHERE Result = -1) = 1)
        PRINT 'PASS  DB-910.3  name used -2, source of another diocese -1';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-910.3'; END
    DELETE FROM @Create;

    -- DB-910.4 the diocese list holds it as its own; another diocese does not see it
    INSERT INTO @DList EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 1, @DioceseId = @Diocese;
    IF EXISTS (SELECT 1 FROM @DList WHERE Id = @Tid AND IsCustom = 1 AND IsSetForAllParishes = 0) AND EXISTS (SELECT 1 FROM @DList WHERE Id = @Default AND IsCustom = 0)
        PRINT 'PASS  DB-910.4a diocese list: own template and built-in ones';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-910.4a'; END
    DELETE FROM @DList;
    IF @OtherDiocese IS NULL PRINT 'SKIP  DB-910.4b no second diocese';
    ELSE
    BEGIN
        INSERT INTO @DList EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 1, @DioceseId = @OtherDiocese;
        IF NOT EXISTS (SELECT 1 FROM @DList WHERE Id = @Tid) PRINT 'PASS  DB-910.4b another diocese does not see it';
        ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-910.4b'; END
        DELETE FROM @DList;
    END

    -- DB-910.5 a parish of the diocese sees it as a diocese template (not its own); a parish of another diocese does not
    INSERT INTO @PList EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 1, @ParishId = @Parish;
    IF EXISTS (SELECT 1 FROM @PList WHERE Id = @Tid AND IsDiocese = 1 AND IsCustom = 0 AND IsSetByDiocese = 0) PRINT 'PASS  DB-910.5a parish sees the diocese template, read only';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-910.5a'; END
    DELETE FROM @PList;
    IF @OtherParish IS NULL PRINT 'SKIP  DB-910.5b no parish of another diocese';
    ELSE
    BEGIN
        INSERT INTO @PList EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 1, @ParishId = @OtherParish;
        IF NOT EXISTS (SELECT 1 FROM @PList WHERE Id = @Tid) PRINT 'PASS  DB-910.5b parish of another diocese does not see it';
        ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-910.5b'; END
        DELETE FROM @PList;
    END

    -- DB-910.6 set for all parishes: Result 1, the parish's own Baptism choice is removed, the parish prints it with IsSetByDiocese
    INSERT INTO @Res EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 2, @ParishId = @Parish, @SacramentType = 1, @TemplateId = @Classic, @UpdatedBy = @User;
    DELETE FROM @Res;
    INSERT INTO @Res EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 10, @DioceseId = @Diocese, @TemplateId = @Tid, @UpdatedBy = @User;
    SELECT @Result = Result FROM @Res; DELETE FROM @Res;
    INSERT INTO @PList EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 1, @ParishId = @Parish;
    IF @Result = 1
       AND NOT EXISTS (SELECT 1 FROM Parish.ParishCertificateTemplate WHERE ParishId = @Parish AND SacramentType = 1)
       AND EXISTS (SELECT 1 FROM Parish.DioceseCertificateTemplate WHERE DioceseId = @Diocese AND SacramentType = 1 AND TemplateId = @Tid)
       AND (SELECT COUNT(1) FROM @PList WHERE SacramentType = 1 AND IsSelected = 1) = 1
       AND EXISTS (SELECT 1 FROM @PList WHERE Id = @Tid AND IsSelected = 1 AND IsSetByDiocese = 1)
        PRINT 'PASS  DB-910.6  set for all parishes: own choice removed, selected and marked Set By Diocese';
    ELSE BEGIN SET @Fail += 1; PRINT CONCAT('FAIL  DB-910.6  result=', @Result); END
    DELETE FROM @PList;

    -- DB-910.7 the parish picks another template (no badge any more), then the diocese one again (its own row removed: it follows the diocese)
    INSERT INTO @Res EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 2, @ParishId = @Parish, @SacramentType = 1, @TemplateId = @Default, @UpdatedBy = @User;
    INSERT INTO @PList EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 1, @ParishId = @Parish;
    IF EXISTS (SELECT 1 FROM @PList WHERE Id = @Default AND IsSelected = 1) AND NOT EXISTS (SELECT 1 FROM @PList WHERE IsSetByDiocese = 1 AND SacramentType = 1)
        PRINT 'PASS  DB-910.7a parish can choose another template; no Set By Diocese then';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-910.7a'; END
    DELETE FROM @PList;
    INSERT INTO @Res EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 2, @ParishId = @Parish, @SacramentType = 1, @TemplateId = @Tid, @UpdatedBy = @User;
    IF (SELECT COUNT(1) FROM @Res WHERE Result = 1) = 2 AND NOT EXISTS (SELECT 1 FROM Parish.ParishCertificateTemplate WHERE ParishId = @Parish AND SacramentType = 1)
        PRINT 'PASS  DB-910.7b choosing the diocese template again follows the diocese';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-910.7b'; END
    DELETE FROM @Res;

    -- DB-910.8 the diocese sets a banner; the parish copies the diocese template: a parish row, the diocese BaseCode and layout, SourceBannerFileName returned
    UPDATE Parish.CertificateTemplate SET Layout = 0x0102 WHERE Id = @Tid;
    INSERT INTO @BannerRes EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 8, @DioceseId = @Diocese, @TemplateId = @Tid, @BannerFileName = N'db910.png', @UpdatedBy = @User;
    INSERT INTO @Create EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 4, @ParishId = @Parish, @SacramentType = 1, @SourceTemplateId = @Tid, @Name = N'DB910 Parish Copy', @UpdatedBy = @User;
    SELECT @Result = Result, @Copy = Id, @Banner = SourceBannerFileName FROM @Create; DELETE FROM @Create;
    IF (SELECT Result FROM @BannerRes) = 1 AND @Result = 1 AND @Banner = N'db910.png'
       AND EXISTS (SELECT 1 FROM Parish.CertificateTemplate WHERE Id = @Copy AND ParishId = @Parish AND DioceseId IS NULL AND Layout = 0x0102 AND BannerFileName IS NULL
                     AND BaseCode = (SELECT Code FROM Parish.CertificateTemplate WHERE Id = @Classic))
        PRINT 'PASS  DB-910.8  parish copy of a diocese template: own row, layout and BaseCode, source banner name returned';
    ELSE BEGIN SET @Fail += 1; PRINT CONCAT('FAIL  DB-910.8  result=', @Result, ' banner=', @Banner); END
    DELETE FROM @BannerRes;

    -- DB-910.9 the parish cannot rename, delete, set a banner on or save the layout of the diocese template; it reads its layout and banner
    INSERT INTO @Res EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 7, @ParishId = @Parish, @TemplateId = @Tid, @Name = N'DB910 Hijack', @UpdatedBy = @User;
    INSERT INTO @Res EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 6, @ParishId = @Parish, @SacramentType = 1, @Code = @Code, @Layout = 0x09, @UpdatedBy = @User;
    INSERT INTO @BannerRes EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 8, @ParishId = @Parish, @TemplateId = @Tid, @UpdatedBy = @User;
    INSERT INTO @BannerRes EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 10, @ParishId = @Parish, @TemplateId = @Tid, @BannerFileName = N'x.png', @UpdatedBy = @User;
    INSERT INTO @Layout EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 5, @ParishId = @Parish, @SacramentType = 1, @Code = @Code;
    IF NOT EXISTS (SELECT 1 FROM @Res WHERE Result <> 0) AND NOT EXISTS (SELECT 1 FROM @BannerRes WHERE Result <> 0)
       AND EXISTS (SELECT 1 FROM Parish.CertificateTemplate WHERE Id = @Tid AND IsActive = 1 AND Name = N'DB910 Diocese Layout' AND Layout = 0x0102 AND BannerFileName = N'db910.png')
       AND EXISTS (SELECT 1 FROM @Layout WHERE Id = @Tid AND Layout = 0x0102)
        PRINT 'PASS  DB-910.9  diocese template read only for the parish, its layout readable for printing';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-910.9'; END
    DELETE FROM @Res; DELETE FROM @BannerRes; DELETE FROM @Layout;
    DECLARE @PB TABLE (BannerFileName nvarchar(255) NULL);
    INSERT INTO @PB EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 9, @ParishId = @Parish, @TemplateId = @Tid;
    IF (SELECT BannerFileName FROM @PB) = N'db910.png' PRINT 'PASS  DB-910.9b the parish reads the diocese banner file name';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-910.9b'; END

    -- DB-910.10 the Report API path of the diocese: layout read (3) and save (4) of its own template only
    INSERT INTO @Layout EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 3, @DioceseId = @Diocese, @SacramentType = 1, @Code = @Code;
    INSERT INTO @Res EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 4, @DioceseId = @Diocese, @SacramentType = 1, @Code = @Code, @Layout = 0x0304, @UpdatedBy = @User;
    IF @OtherDiocese IS NOT NULL
        INSERT INTO @Res EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 4, @DioceseId = @OtherDiocese, @SacramentType = 1, @Code = @Code, @Layout = 0x09, @UpdatedBy = @User;
    IF EXISTS (SELECT 1 FROM @Layout WHERE Id = @Tid AND Layout = 0x0102) AND (SELECT COUNT(1) FROM @Res WHERE Result = 1) = 1
       AND EXISTS (SELECT 1 FROM Parish.CertificateTemplate WHERE Id = @Tid AND Layout = 0x0304)
        PRINT 'PASS  DB-910.10 diocese layout read and save; another diocese saves nothing';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-910.10'; END
    DELETE FROM @Res; DELETE FROM @Layout;

    -- DB-910.11 update details (5): done, then a used name -2; banner removal (9): done, then 0 (none left)
    INSERT INTO @Create EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 2, @DioceseId = @Diocese, @SacramentType = 1, @Name = N'DB910 Second', @UpdatedBy = @User;
    INSERT INTO @Res EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 5, @DioceseId = @Diocese, @TemplateId = @Tid, @Name = N'DB910 Renamed', @Description = N'Test', @UpdatedBy = @User;
    INSERT INTO @Res EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 5, @DioceseId = @Diocese, @TemplateId = @Tid, @Name = N'DB910 Second', @UpdatedBy = @User;
    INSERT INTO @BannerRes EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 9, @DioceseId = @Diocese, @TemplateId = @Tid, @UpdatedBy = @User;
    INSERT INTO @BannerRes EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 9, @DioceseId = @Diocese, @TemplateId = @Tid, @UpdatedBy = @User;
    IF (SELECT STRING_AGG(CAST(Result AS varchar(3)), ',') WITHIN GROUP (ORDER BY Result DESC) FROM @Res) = '1,-2'
       AND (SELECT COUNT(1) FROM @BannerRes WHERE Result = 1 AND PreviousBannerFileName = N'db910.png') = 1 AND (SELECT COUNT(1) FROM @BannerRes WHERE Result = 0) = 1
        PRINT 'PASS  DB-910.11 update details and banner removal';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-910.11'; END
    DELETE FROM @Res; DELETE FROM @BannerRes; DELETE FROM @Create;

    -- DB-910.12 clear for all parishes (11): 1, then 0; set again for the delete case
    INSERT INTO @Res EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 11, @DioceseId = @Diocese, @TemplateId = @Tid;
    INSERT INTO @Res EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 11, @DioceseId = @Diocese, @TemplateId = @Tid;
    IF (SELECT STRING_AGG(CAST(Result AS varchar(3)), ',') WITHIN GROUP (ORDER BY Result DESC) FROM @Res) = '1,0'
       AND NOT EXISTS (SELECT 1 FROM Parish.DioceseCertificateTemplate WHERE DioceseId = @Diocese AND SacramentType = 1)
        PRINT 'PASS  DB-910.12 clear for all parishes once';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-910.12'; END
    DELETE FROM @Res;

    -- DB-910.13 delete (6) removes the set-for-all row and every parish's choice of it; a template of another diocese or set for all by another: -1 / 0
    INSERT INTO @Res EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 10, @DioceseId = @Diocese, @TemplateId = @Tid, @UpdatedBy = @User;
    UPDATE Parish.CertificateTemplate SET BannerFileName = N'db910b.png' WHERE Id = @Tid;
    INSERT INTO Parish.ParishCertificateTemplate (ParishId, SacramentType, TemplateId, CreatedBy) SELECT @Parish, 1, @Tid, @User
    WHERE NOT EXISTS (SELECT 1 FROM Parish.ParishCertificateTemplate WHERE ParishId = @Parish AND SacramentType = 1);
    IF @OtherDiocese IS NOT NULL
        INSERT INTO @Res EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 10, @DioceseId = @OtherDiocese, @TemplateId = @Tid, @UpdatedBy = @User;
    INSERT INTO @BannerRes EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 6, @DioceseId = @Diocese, @TemplateId = @Tid, @UpdatedBy = @User;
    IF (SELECT Result FROM @BannerRes) = 1 AND (SELECT PreviousBannerFileName FROM @BannerRes) = N'db910b.png'
       AND (@OtherDiocese IS NULL OR EXISTS (SELECT 1 FROM @Res WHERE Result = -1))
       AND NOT EXISTS (SELECT 1 FROM Parish.DioceseCertificateTemplate WHERE TemplateId = @Tid)
       AND NOT EXISTS (SELECT 1 FROM Parish.ParishCertificateTemplate WHERE TemplateId = @Tid)
       AND EXISTS (SELECT 1 FROM Parish.CertificateTemplate WHERE Id = @Tid AND IsActive = 0 AND BannerFileName IS NULL)
        PRINT 'PASS  DB-910.13 delete removes the set-for-all row and the parish choices, returns the banner file';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-910.13'; END
    DELETE FROM @Res; DELETE FROM @BannerRes;

    -- DB-910.14 the constraint refuses a row of a parish AND a diocese (XACT_ABORT off, so the refusal does not doom the transaction); then an unknown
    -- ActionId of the Diocese procedure raises 50001 (last: the procedure's own XACT_ABORT dooms the transaction, which is rolled back below anyway)
    SET XACT_ABORT OFF;
    BEGIN TRY
        UPDATE Parish.CertificateTemplate SET DioceseId = @Diocese WHERE Id = @Copy;
        SET @Fail += 1; PRINT 'FAIL  DB-910.14a CK_CertificateTemplate_Owner did not refuse';
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() = 547 PRINT 'PASS  DB-910.14a a template cannot belong to a parish and a diocese';
        ELSE BEGIN SET @Fail += 1; PRINT CONCAT('FAIL  DB-910.14a error ', ERROR_NUMBER()); END
    END CATCH
    BEGIN TRY
        EXEC Diocese.usp_CertificateTemplate_Manage @ActionId = 12, @DioceseId = @Diocese;
        SET @Fail += 1; PRINT 'FAIL  DB-910.14b ActionId 12 was not refused';
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() = 50001 PRINT 'PASS  DB-910.14b unknown ActionId raised 50001';
        ELSE BEGIN SET @Fail += 1; PRINT CONCAT('FAIL  DB-910.14b error ', ERROR_NUMBER()); END
    END CATCH
END TRY
BEGIN CATCH
    SET @Fail += 1;
    PRINT CONCAT('FAIL  unexpected error ', ERROR_NUMBER(), ': ', ERROR_MESSAGE());
END CATCH

IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
PRINT CONCAT('Failures: ', @Fail);
