-- Seminary Portal, owner side (URD 1.3, 7.1, 8.1; Fields and Pages section 0): Diocese Portal > Seminaries and Congregation Portal > Seminaries. The Diocese Admin or the
-- Congregation Admin (Provincial) adds and edits the seminaries it owns and creates each seminary's first Administrator (owner decision 2026-11-30). The procedure is in the Seminary
-- schema (every seminary object is) and is called by the Diocese and Congregation APIs through the DPCommon library; the owner always comes from the caller's token, never from the form.
-- Depends on 612 to 624 and on dbo.Diocese, dbo.Congregation, dbo.CongregationProvince, dbo.State, dbo.Country and dbo.usp_Password_Encrypt (all read or called, never changed).
-- Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.
--
-- Seminary.usp_OwnerSeminary_Manage, @ActionId in order with no gap (DefaultNumber in C#):
--   1 = add (One)        inserts the seminary, its stages, its settings row, its default year levels, master lists (course areas, placement types, reasons, admissions
--                         checklist items with their Codes, rating scale, document types) and grade scale (A to F and P, no GPA), the Administrator's Seminary.UserAccount (password encrypted by
--                         dbo.usp_Password_Encrypt) and the Administrator's Seminary.Staff row (Admin, both permission groups, IsAdministrator, start today), in one transaction.
--                         Returns Result: the new Seminary.Seminary.Id, or -1 the name is used by another active seminary, -2 the Administrator e-mail is used by a Seminary account,
--                         -3 the stages do not fit the type (a Minor Seminary offers only 5, any other type one or more of 1 to 4).
--   2 = update (Two)     changes the seminary details and stages of a seminary the caller owns (the owner, the Administrator and the status are not changed here).
--                         Returns Result: 1 updated, -1 name used, -3 stages do not fit, -4 not found or not owned by the caller.
--   3 = set status (Three) sets IsActive of a seminary the caller owns (a seminary is never deleted: URD 7.1). Returns Result: 1, or -4.
--   4 = get (Four)       one seminary the caller owns or that stands in the caller's diocese (read only then): result 1 the seminary with owner, located-in, Administrator and IsOwned;
--                         result 2 its stage ids. No rows when the caller may not see it.
--   5 = list (Five)      one page of the seminaries the caller owns and, for a diocese, those located in it (IsOwned 0, read only); result 1 the rows (Id, Name, Abbreviation, SeminaryType,
--                         City, LocatedInDioceseName, OwnerName, SeminarianCount, AdminName, IsActive, IsOwned), result 2 TotalCount. Search on name and city (prefix and contains);
--                         sort whitelist Name, Type, City, Seminarians, Status with Id as tie-breaker.
--   6 = options (Six)    the lists of the form: result 1 the dioceses that are not deleted or closed (Id, Name) for Located In Diocese, result 2 the active states
--                         (Id, CountryId, Name), result 3 the active countries (Id, Name); by name. Reads dbo.Diocese, dbo.State, dbo.Country only.
--   Any other @ActionId: THROW 50001.
-- Caller scope: @OwnerType 1 Diocese with @OwnerDioceseId, or 2 Congregation with @OwnerCongregationId (and @OwnerProvinceId, optional). @UserId is the dbo.UserDetails id of the caller,
-- written to CreatedBy / UpdatedBy only.
-- Indexes relied on: IX_Seminary_OwnerDiocese, IX_Seminary_OwnerCongregation, IX_Seminary_LocatedInDiocese, UX_Seminary_Name_Active, UX_UserAccount_Email, IX_Seminarian_Stage.

CREATE OR ALTER PROCEDURE Seminary.usp_OwnerSeminary_Manage
    @ActionId             int,
    @UserId               int            = NULL,
    @OwnerType            tinyint        = NULL,
    @OwnerDioceseId       int            = NULL,
    @OwnerCongregationId  int            = NULL,
    @OwnerProvinceId      int            = NULL,
    @Id                   int            = NULL,
    @Name                 nvarchar(200)  = NULL,
    @Abbreviation         nvarchar(30)   = NULL,
    @SeminaryType         tinyint        = NULL,
    @StageIds             nvarchar(50)   = NULL,
    @LocatedInDioceseId   int            = NULL,
    @EstablishedOn        date           = NULL,
    @AddressLine1         nvarchar(200)  = NULL,
    @AddressLine2         nvarchar(200)  = NULL,
    @City                 nvarchar(100)  = NULL,
    @County               nvarchar(100)  = NULL,
    @StateId              int            = NULL,
    @ZipCode              nvarchar(20)   = NULL,
    @CountryId            int            = NULL,
    @Phone                nvarchar(30)   = NULL,
    @Email                nvarchar(256)  = NULL,
    @Website              nvarchar(256)  = NULL,
    @IsActive             bit            = NULL,
    @AdminFirstName       nvarchar(100)  = NULL,
    @AdminLastName        nvarchar(100)  = NULL,
    @AdminEmail           nvarchar(255)  = NULL,
    @AdminMobile          nvarchar(30)   = NULL,
    @AdminPassword        nvarchar(40)   = NULL,
    @PageNumber           int            = 1,
    @PageSize             int            = 20,
    @Search               nvarchar(100)  = NULL,
    @SortBy               nvarchar(50)   = NULL,
    @SortDescending       bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @GivenPassword nvarchar(40) = @AdminPassword;
    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @Stages TABLE (StageId tinyint PRIMARY KEY);

    IF @ActionId IN (1, 2)
    BEGIN
        INSERT INTO @Stages (StageId)
        SELECT DISTINCT TRY_CAST(LTRIM(RTRIM(value)) AS tinyint) FROM STRING_SPLIT(ISNULL(@StageIds, N''), N',')
        WHERE TRY_CAST(LTRIM(RTRIM(value)) AS tinyint) IS NOT NULL;
    END

    IF @ActionId = 1        -- add
    BEGIN
        IF EXISTS (SELECT 1 FROM Seminary.Seminary WHERE Name = @Name AND IsActive = 1 AND IsDeleted = 0)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Seminary.UserAccount WHERE Email = @AdminEmail AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Stages)
           OR (@SeminaryType = 1 AND EXISTS (SELECT 1 FROM @Stages WHERE StageId <> 5))
           OR (@SeminaryType <> 1 AND EXISTS (SELECT 1 FROM @Stages WHERE StageId NOT BETWEEN 1 AND 4))
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        DECLARE @PasswordEncrypted varbinary(512), @NewSeminaryId int, @NewAccountId int;
        EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Seminary.UserAccount (Email, PasswordEncrypted, FirstName, LastName, Mobile, CreatedBy)
            VALUES (@AdminEmail, @PasswordEncrypted, @AdminFirstName, @AdminLastName, @AdminMobile, @UserId);
            SET @NewAccountId = SCOPE_IDENTITY();

            INSERT INTO Seminary.Seminary (Name, Abbreviation, SeminaryType, OwnerType, OwnerDioceseId, OwnerCongregationId, OwnerProvinceId, LocatedInDioceseId, EstablishedOn,
                                           AddressLine1, AddressLine2, City, County, StateId, ZipCode, CountryId, Phone, Email, Website, AdminUserId, CreatedBy)
            VALUES (@Name, @Abbreviation, @SeminaryType, @OwnerType, CASE WHEN @OwnerType = 1 THEN @OwnerDioceseId END, CASE WHEN @OwnerType = 2 THEN @OwnerCongregationId END,
                    CASE WHEN @OwnerType = 2 THEN @OwnerProvinceId END, @LocatedInDioceseId, @EstablishedOn, @AddressLine1, @AddressLine2, @City, @County, @StateId, @ZipCode,
                    @CountryId, @Phone, @Email, @Website, @NewAccountId, @UserId);
            SET @NewSeminaryId = SCOPE_IDENTITY();

            INSERT INTO Seminary.SeminaryStage (SeminaryId, StageId) SELECT @NewSeminaryId, StageId FROM @Stages;
            INSERT INTO Seminary.Setting (SeminaryId) VALUES (@NewSeminaryId);

            -- The default master lists and grade scale (Fields and Pages sections 2 to 8); the seminary's Admin edits them in Settings. A Code marks a value the system recognises.
            INSERT INTO Seminary.MasterValue (SeminaryId, MasterType, Value, Code, SortOrder, CreditCategory, IsRequired, IsConfidential, HasExpiry, CreatedBy)
            SELECT @NewSeminaryId, v.MasterType, v.Value, v.Code, v.SortOrder, v.CreditCategory, v.IsRequired, v.IsConfidential, v.HasExpiry, @UserId
            FROM (VALUES (CAST(1 AS tinyint), N'Philosophy', CAST(NULL AS nvarchar(30)), 1, CAST(1 AS tinyint), CAST(0 AS bit), CAST(0 AS bit), CAST(0 AS bit)),
                         (1, N'Undergraduate Theology', NULL, 2, 2, 0, 0, 0), (1, N'Systematic Theology', NULL, 3, NULL, 0, 0, 0), (1, N'Sacred Scripture', NULL, 4, NULL, 0, 0, 0),
                         (1, N'Moral Theology', NULL, 5, NULL, 0, 0, 0), (1, N'Church History', NULL, 6, NULL, 0, 0, 0), (1, N'Liturgy', NULL, 7, NULL, 0, 0, 0),
                         (1, N'Canon Law', NULL, 8, NULL, 0, 0, 0), (1, N'Pastoral Theology', NULL, 9, NULL, 0, 0, 0), (1, N'Homiletics', NULL, 10, NULL, 0, 0, 0),
                         (1, N'Languages', NULL, 11, NULL, 0, 0, 0),
                         (2, N'Parish', NULL, 1, NULL, 0, 0, 0), (2, N'Hospital / CPE', NULL, 2, NULL, 0, 0, 0), (2, N'School', NULL, 3, NULL, 0, 0, 0), (2, N'Prison', NULL, 4, NULL, 0, 0, 0),
                         (2, N'Campus Ministry', NULL, 5, NULL, 0, 0, 0), (2, N'Pastoral Year', NULL, 6, NULL, 0, 0, 0), (2, N'Other', NULL, 7, NULL, 0, 0, 0),
                         (3, N'Health', NULL, 1, NULL, 0, 0, 0), (3, N'Family', NULL, 2, NULL, 0, 0, 0), (3, N'Discernment', NULL, 3, NULL, 0, 0, 0), (3, N'Academic', NULL, 4, NULL, 0, 0, 0),
                         (3, N'Formation', NULL, 5, NULL, 0, 0, 0), (3, N'Other', NULL, 6, NULL, 0, 0, 0),
                         (4, N'Sponsor Letter Of Recommendation', N'SPONSOR_LETTER', 1, NULL, 1, 0, 0), (4, N'Baptism Certificate', N'BAPTISM', 2, NULL, 1, 0, 0),
                         (4, N'Confirmation Certificate', N'CONFIRMATION', 3, NULL, 1, 0, 0), (4, N'High School And College Transcripts', N'TRANSCRIPTS', 4, NULL, 1, 0, 0),
                         (4, N'Background Check', N'BACKGROUND_CHECK', 5, NULL, 1, 0, 0), (4, N'Safe Environment Training Certificate', N'SAFE_ENVIRONMENT', 6, NULL, 1, 0, 1),
                         (4, N'Medical Report', N'MEDICAL', 7, NULL, 1, 1, 0), (4, N'Psychological Evaluation', N'PSYCHOLOGICAL', 8, NULL, 1, 1, 0),
                         (4, N'Signed Consent Form For Release Of Information', N'CONSENT', 9, NULL, 1, 0, 0), (4, N'Letters Of Reference', N'REFERENCES', 10, NULL, 1, 0, 0),
                         (4, N'Autobiography', N'AUTOBIOGRAPHY', 11, NULL, 1, 0, 0),
                         (5, N'Exceeds', NULL, 1, NULL, 0, 0, 0), (5, N'Meets', NULL, 2, NULL, 0, 0, 0), (5, N'Developing', NULL, 3, NULL, 0, 0, 0), (5, N'Concern', NULL, 4, NULL, 0, 0, 0),
                         (6, N'Certificate', NULL, 1, NULL, 0, 0, 0), (6, N'Transcript', NULL, 2, NULL, 0, 0, 0), (6, N'Report', NULL, 3, NULL, 0, 0, 0), (6, N'Letter', NULL, 4, NULL, 0, 0, 0),
                         (6, N'Other', NULL, 5, NULL, 0, 0, 0))
                 AS v (MasterType, Value, Code, SortOrder, CreditCategory, IsRequired, IsConfidential, HasExpiry);

            INSERT INTO Seminary.GradeScale (SeminaryId, SortOrder, Grade, Description, IsPassing, CreatedBy)
            SELECT @NewSeminaryId, g.SortOrder, g.Grade, g.Description, g.IsPassing, @UserId
            FROM (VALUES (1, N'A', N'Excellent', CAST(1 AS bit)), (2, N'A-', N'Excellent', 1), (3, N'B+', N'Very Good', 1), (4, N'B', N'Good', 1), (5, N'B-', N'Good', 1),
                         (6, N'C+', N'Satisfactory', 1), (7, N'C', N'Satisfactory', 1), (8, N'C-', N'Passing', 1), (9, N'D', N'Poor', 1), (10, N'F', N'Failing', 0),
                         (11, N'P', N'Pass (Pass/Fail course)', 1)) AS g (SortOrder, Grade, Description, IsPassing);

            -- The default year levels of the stages offered (URD 5.4); the seminary's Admin edits them in Settings.
            INSERT INTO Seminary.YearLevel (SeminaryId, Name, StageId, SortOrder, CreatedBy)
            SELECT @NewSeminaryId, y.Name, y.StageId, y.SortOrder, @UserId
            FROM (VALUES (N'Minor Seminary (Grades 9-12)', CAST(5 AS tinyint), 1), (N'Propaedeutic Year', 1, 2), (N'College I', 2, 3), (N'College II', 2, 4), (N'College III', 2, 5),
                         (N'College IV', 2, 6), (N'Pre-Theology I', 2, 7), (N'Pre-Theology II', 2, 8), (N'Theology I', 3, 9), (N'Theology II', 3, 10), (N'Theology III', 3, 11),
                         (N'Pastoral Year', 3, 12), (N'Theology IV (Deacon Year)', 4, 13)) AS y (Name, StageId, SortOrder)
            WHERE y.StageId IN (SELECT StageId FROM @Stages);

            INSERT INTO Seminary.Staff (SeminaryId, UserId, IsAdmin, HasAdministration, HasFormationDecisions, IsAdministrator, StartDate, CreatedBy)
            VALUES (@NewSeminaryId, @NewAccountId, 1, 1, 1, 1, @Today, @UserId);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewSeminaryId AS Result;
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Seminary.Seminary WHERE Id = @Id AND IsDeleted = 0
                       AND ((@OwnerType = 1 AND OwnerDioceseId = @OwnerDioceseId) OR (@OwnerType = 2 AND OwnerCongregationId = @OwnerCongregationId)))
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Seminary.Seminary WHERE Name = @Name AND Id <> @Id AND IsActive = 1 AND IsDeleted = 0)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Stages)
           OR (@SeminaryType = 1 AND EXISTS (SELECT 1 FROM @Stages WHERE StageId <> 5))
           OR (@SeminaryType <> 1 AND EXISTS (SELECT 1 FROM @Stages WHERE StageId NOT BETWEEN 1 AND 4))
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Seminary
            SET Name = @Name, Abbreviation = @Abbreviation, SeminaryType = @SeminaryType, LocatedInDioceseId = @LocatedInDioceseId, EstablishedOn = @EstablishedOn,
                AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, County = @County, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId,
                Phone = @Phone, Email = @Email, Website = @Website, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            DELETE FROM Seminary.SeminaryStage WHERE SeminaryId = @Id AND StageId NOT IN (SELECT StageId FROM @Stages);
            INSERT INTO Seminary.SeminaryStage (SeminaryId, StageId)
            SELECT @Id, s.StageId FROM @Stages AS s WHERE NOT EXISTS (SELECT 1 FROM Seminary.SeminaryStage AS ss WHERE ss.SeminaryId = @Id AND ss.StageId = s.StageId);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3   -- set status
    BEGIN
        UPDATE Seminary.Seminary
        SET IsActive = @IsActive, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND IsDeleted = 0
          AND ((@OwnerType = 1 AND OwnerDioceseId = @OwnerDioceseId) OR (@OwnerType = 2 AND OwnerCongregationId = @OwnerCongregationId));

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -4 END AS Result;
    END
    ELSE IF @ActionId = 4   -- get
    BEGIN
        SELECT sy.Id, sy.Name, sy.Abbreviation, sy.SeminaryType, sy.OwnerType, sy.OwnerDioceseId, sy.OwnerCongregationId, sy.OwnerProvinceId,
               ISNULL(CASE WHEN sy.OwnerType = 1 THEN od.Name ELSE c.Name END, N'') AS OwnerName, p.Name AS OwnerProvinceName,
               sy.LocatedInDioceseId, ld.Name AS LocatedInDioceseName, sy.EstablishedOn, sy.AddressLine1, sy.AddressLine2, sy.City, sy.County, sy.StateId, sy.ZipCode, sy.CountryId,
               sy.Phone, sy.Email, sy.Website, sy.IsActive,
               ua.FirstName AS AdminFirstName, ISNULL(ua.LastName, N'') AS AdminLastName, ua.Email AS AdminEmail, ua.Mobile AS AdminMobile,
               CAST(CASE WHEN (@OwnerType = 1 AND sy.OwnerDioceseId = @OwnerDioceseId) OR (@OwnerType = 2 AND sy.OwnerCongregationId = @OwnerCongregationId) THEN 1 ELSE 0 END AS bit) AS IsOwned
        FROM Seminary.Seminary AS sy
        LEFT JOIN dbo.Diocese AS od ON od.Id = sy.OwnerDioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = sy.OwnerCongregationId
        LEFT JOIN dbo.CongregationProvince AS p ON p.Id = sy.OwnerProvinceId
        LEFT JOIN dbo.Diocese AS ld ON ld.Id = sy.LocatedInDioceseId
        LEFT JOIN Seminary.UserAccount AS ua ON ua.Id = sy.AdminUserId
        WHERE sy.Id = @Id AND sy.IsDeleted = 0
          AND ((@OwnerType = 1 AND (sy.OwnerDioceseId = @OwnerDioceseId OR sy.LocatedInDioceseId = @OwnerDioceseId))
            OR (@OwnerType = 2 AND sy.OwnerCongregationId = @OwnerCongregationId));

        SELECT ss.StageId
        FROM Seminary.SeminaryStage AS ss
        JOIN Seminary.Seminary AS sy ON sy.Id = ss.SeminaryId AND sy.IsDeleted = 0
        WHERE ss.SeminaryId = @Id
          AND ((@OwnerType = 1 AND (sy.OwnerDioceseId = @OwnerDioceseId OR sy.LocatedInDioceseId = @OwnerDioceseId))
            OR (@OwnerType = 2 AND sy.OwnerCongregationId = @OwnerCongregationId))
        ORDER BY ss.StageId;
    END
    ELSE IF @ActionId = 5   -- list
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Rows TABLE (Id int PRIMARY KEY, Name nvarchar(200), Abbreviation nvarchar(30), SeminaryType tinyint, City nvarchar(100), LocatedInDioceseName nvarchar(200),
                             OwnerName nvarchar(200), SeminarianCount int, AdminName nvarchar(201), IsActive bit, IsOwned bit);

        INSERT INTO @Rows
        SELECT sy.Id, sy.Name, sy.Abbreviation, sy.SeminaryType, sy.City, ld.Name, ISNULL(CASE WHEN sy.OwnerType = 1 THEN od.Name ELSE c.Name END, N''),
               (SELECT COUNT(*) FROM Seminary.Seminarian AS m WHERE m.SeminaryId = sy.Id AND m.IsDeleted = 0 AND m.Status IN (1, 2, 5)),
               LTRIM(ISNULL(ua.FirstName, N'') + N' ' + ISNULL(ua.LastName, N'')), sy.IsActive,
               CAST(CASE WHEN (@OwnerType = 1 AND sy.OwnerDioceseId = @OwnerDioceseId) OR (@OwnerType = 2 AND sy.OwnerCongregationId = @OwnerCongregationId) THEN 1 ELSE 0 END AS bit)
        FROM Seminary.Seminary AS sy
        LEFT JOIN dbo.Diocese AS od ON od.Id = sy.OwnerDioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = sy.OwnerCongregationId
        LEFT JOIN dbo.Diocese AS ld ON ld.Id = sy.LocatedInDioceseId
        LEFT JOIN Seminary.UserAccount AS ua ON ua.Id = sy.AdminUserId
        WHERE sy.IsDeleted = 0
          AND ((@OwnerType = 1 AND (sy.OwnerDioceseId = @OwnerDioceseId OR sy.LocatedInDioceseId = @OwnerDioceseId))
            OR (@OwnerType = 2 AND sy.OwnerCongregationId = @OwnerCongregationId))
          AND (@Like IS NULL OR sy.Name LIKE @Like OR sy.City LIKE @Like);

        SELECT r.Id, r.Name, r.Abbreviation, r.SeminaryType, r.City, r.LocatedInDioceseName, r.OwnerName, r.SeminarianCount, r.AdminName, r.IsActive, r.IsOwned
        FROM @Rows AS r
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Type' THEN r.SeminaryType END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Type' THEN r.SeminaryType END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'City' THEN r.City END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'City' THEN r.City END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Seminarians' THEN r.SeminarianCount END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Seminarians' THEN r.SeminarianCount END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Status' THEN r.IsActive END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Status' THEN r.IsActive END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'Name') NOT IN (N'Type', N'City', N'Seminarians', N'Status') THEN r.Name END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'Name') NOT IN (N'Type', N'City', N'Seminarians', N'Status') THEN r.Name END DESC,
            r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 6   -- options
    BEGIN
        SELECT d.Id, d.Name FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND ISNULL(d.IsClosed, 0) = 0 ORDER BY d.Name, d.Id;
        SELECT s.Id, s.CountryId, s.Name FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;
        SELECT c.Id, c.Name FROM dbo.Country AS c WHERE c.IsActive = 1 ORDER BY c.Name, c.Id;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
