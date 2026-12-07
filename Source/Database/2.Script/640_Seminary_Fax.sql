-- Seminary Fax (owner request 2026-12-02): the seminary forms (Acutis, Diocese and Congregation Seminaries, Seminary Profile) gain an optional Fax next to the Phone.
-- Adds Seminary.Seminary.Fax nvarchar(30) NULL (the size of Phone), then gives each procedure that saves or returns the seminary contact the @Fax parameter and the Fax
-- column. Each procedure below is the full definition of its latest script (639) with only Fax added; the ActionIds and every other parameter and result are unchanged:
--   Seminary.usp_OwnerSeminary_Manage   1 = add, 2 = update, 4 = get
--   Seminary.usp_AcutisSeminary_Manage  2 = get, 3 = add (passes @Fax to usp_OwnerSeminary_Manage), 4 = update
--   Seminary.usp_SeminaryProfile_Manage 1 = get, 2 = update
-- Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.

IF COL_LENGTH(N'Seminary.Seminary', N'Fax') IS NULL
    ALTER TABLE Seminary.Seminary ADD Fax nvarchar(30) NULL;
GO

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
    @Fax                  nvarchar(30)   = NULL,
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
                                           AddressLine1, AddressLine2, City, County, StateId, ZipCode, CountryId, Phone, Fax, Email, Website, AdminUserId, CreatedBy)
            VALUES (@Name, @Abbreviation, @SeminaryType, @OwnerType, CASE WHEN @OwnerType = 1 THEN @OwnerDioceseId END, CASE WHEN @OwnerType = 2 THEN @OwnerCongregationId END,
                    CASE WHEN @OwnerType = 2 THEN @OwnerProvinceId END, @LocatedInDioceseId, @EstablishedOn, @AddressLine1, @AddressLine2, @City, @County, @StateId, @ZipCode,
                    @CountryId, @Phone, @Fax, @Email, @Website, @NewAccountId, @UserId);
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
                Phone = @Phone, Fax = @Fax, Email = @Email, Website = @Website, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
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
               sy.LocatedInDioceseId, ld.Name AS LocatedInDioceseName, sy.EstablishedOn, sy.CreatedAt AS CreatedOn, sy.AddressLine1, sy.AddressLine2, sy.City, sy.County, sy.StateId, sy.ZipCode, sy.CountryId,
               sy.Phone, sy.Fax, sy.Email, sy.Website, sy.IsActive,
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

CREATE OR ALTER PROCEDURE Seminary.usp_AcutisSeminary_Manage
    @ActionId             int,
    @UserId               int            = NULL,
    @Id                   int            = NULL,
    @OwnerType            tinyint        = NULL,
    @OwnerDioceseId       int            = NULL,
    @OwnerCongregationId  int            = NULL,
    @OwnerProvinceId      int            = NULL,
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
    @Fax                  nvarchar(30)   = NULL,
    @Email                nvarchar(256)  = NULL,
    @Website              nvarchar(256)  = NULL,
    @IsActive             bit            = NULL,
    @AdminFirstName       nvarchar(100)  = NULL,
    @AdminLastName        nvarchar(100)  = NULL,
    @AdminEmail           nvarchar(255)  = NULL,
    @AdminMobile          nvarchar(30)   = NULL,
    @AdminPassword        nvarchar(40)   = NULL,
    @Reason               nvarchar(500)  = NULL,
    @EffectiveDate        date           = NULL,
    @PageNumber           int            = 1,
    @PageSize             int            = 20,
    @Search               nvarchar(100)  = NULL,
    @SortBy               nvarchar(50)   = NULL,
    @SortDescending       bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The owner given by the form (actions 3 and 6) is valid: an open diocese, or an active congregation with, optionally, one of its active provinces.
    DECLARE @OwnerValid bit = 0;
    IF @ActionId IN (3, 6)
       AND ((@OwnerType = 1 AND EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @OwnerDioceseId AND IsDeleted = 0 AND ISNULL(IsClosed, 0) = 0))
         OR (@OwnerType = 2 AND EXISTS (SELECT 1 FROM dbo.Congregation WHERE Id = @OwnerCongregationId AND IsDeleted = 0 AND IsActive = 1)
                            AND (@OwnerProvinceId IS NULL OR EXISTS (SELECT 1 FROM dbo.CongregationProvince WHERE Id = @OwnerProvinceId AND CongregationId = @OwnerCongregationId
                                                                                                         AND IsDeleted = 0 AND IsActive = 1))))
        SET @OwnerValid = 1;

    IF @ActionId = 1        -- list
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Rows TABLE (Id int PRIMARY KEY, Name nvarchar(200), Abbreviation nvarchar(30), SeminaryType tinyint, OwnerType tinyint, OwnerName nvarchar(200), City nvarchar(100),
                             LocatedInDioceseName nvarchar(200), SeminarianCount int, AdminName nvarchar(201), IsActive bit);

        INSERT INTO @Rows
        SELECT sy.Id, sy.Name, sy.Abbreviation, sy.SeminaryType, sy.OwnerType, ISNULL(CASE WHEN sy.OwnerType = 1 THEN od.Name ELSE c.Name END, N''), sy.City, ld.Name,
               (SELECT COUNT(*) FROM Seminary.Seminarian AS m WHERE m.SeminaryId = sy.Id AND m.IsDeleted = 0 AND m.Status IN (1, 2, 5)),
               LTRIM(ISNULL(ua.FirstName, N'') + N' ' + ISNULL(ua.LastName, N'')), sy.IsActive
        FROM Seminary.Seminary AS sy
        LEFT JOIN dbo.Diocese AS od ON od.Id = sy.OwnerDioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = sy.OwnerCongregationId
        LEFT JOIN dbo.Diocese AS ld ON ld.Id = sy.LocatedInDioceseId
        LEFT JOIN Seminary.UserAccount AS ua ON ua.Id = sy.AdminUserId
        WHERE sy.IsDeleted = 0
          AND (@OwnerType IS NULL OR sy.OwnerType = @OwnerType)
          AND (@IsActive IS NULL OR sy.IsActive = @IsActive)
          AND (@Like IS NULL OR sy.Name LIKE @Like OR sy.City LIKE @Like OR od.Name LIKE @Like OR c.Name LIKE @Like);

        SELECT r.Id, r.Name, r.Abbreviation, r.SeminaryType, r.OwnerType, r.OwnerName, r.City, r.LocatedInDioceseName, r.SeminarianCount, r.AdminName, r.IsActive
        FROM @Rows AS r
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Type' THEN r.SeminaryType END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Type' THEN r.SeminaryType END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'OwnerType' THEN r.OwnerType END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'OwnerType' THEN r.OwnerType END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Owner' THEN r.OwnerName END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Owner' THEN r.OwnerName END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'City' THEN r.City END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'City' THEN r.City END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Diocese' THEN r.LocatedInDioceseName END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Diocese' THEN r.LocatedInDioceseName END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Seminarians' THEN r.SeminarianCount END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Seminarians' THEN r.SeminarianCount END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Status' THEN r.IsActive END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Status' THEN r.IsActive END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'Name') NOT IN (N'Type', N'OwnerType', N'Owner', N'City', N'Diocese', N'Seminarians', N'Status') THEN r.Name END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'Name') NOT IN (N'Type', N'OwnerType', N'Owner', N'City', N'Diocese', N'Seminarians', N'Status') THEN r.Name END DESC,
            r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 2   -- get
    BEGIN
        SELECT sy.Id, sy.Name, sy.Abbreviation, sy.SeminaryType, sy.OwnerType, sy.OwnerDioceseId, sy.OwnerCongregationId, sy.OwnerProvinceId,
               ISNULL(CASE WHEN sy.OwnerType = 1 THEN od.Name ELSE c.Name END, N'') AS OwnerName, p.Name AS OwnerProvinceName,
               sy.LocatedInDioceseId, ld.Name AS LocatedInDioceseName, sy.EstablishedOn, sy.CreatedAt AS CreatedOn, sy.AddressLine1, sy.AddressLine2, sy.City, sy.County, sy.StateId, sy.ZipCode, sy.CountryId,
               sy.Phone, sy.Fax, sy.Email, sy.Website, sy.IsActive,
               ua.FirstName AS AdminFirstName, ISNULL(ua.LastName, N'') AS AdminLastName, ua.Email AS AdminEmail, ua.Mobile AS AdminMobile,
               (SELECT COUNT(*) FROM Seminary.Seminarian AS m WHERE m.SeminaryId = sy.Id AND m.IsDeleted = 0 AND m.Status IN (1, 2, 5)) AS SeminarianCount
        FROM Seminary.Seminary AS sy
        LEFT JOIN dbo.Diocese AS od ON od.Id = sy.OwnerDioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = sy.OwnerCongregationId
        LEFT JOIN dbo.CongregationProvince AS p ON p.Id = sy.OwnerProvinceId
        LEFT JOIN dbo.Diocese AS ld ON ld.Id = sy.LocatedInDioceseId
        LEFT JOIN Seminary.UserAccount AS ua ON ua.Id = sy.AdminUserId
        WHERE sy.Id = @Id AND sy.IsDeleted = 0;

        SELECT ss.StageId
        FROM Seminary.SeminaryStage AS ss
        JOIN Seminary.Seminary AS sy ON sy.Id = ss.SeminaryId AND sy.IsDeleted = 0
        WHERE ss.SeminaryId = @Id
        ORDER BY ss.StageId;

        SELECT t.Id, t.EffectiveDate, t.FromOwnerType, ISNULL(CASE WHEN t.FromOwnerType = 1 THEN fd.Name ELSE fc.Name END, N'') AS FromOwnerName,
               t.ToOwnerType, ISNULL(CASE WHEN t.ToOwnerType = 1 THEN td.Name ELSE tc.Name END, N'') AS ToOwnerName, t.Reason, t.CreatedAt
        FROM Seminary.OwnershipTransfer AS t
        JOIN Seminary.Seminary AS sy ON sy.Id = t.SeminaryId AND sy.IsDeleted = 0
        LEFT JOIN dbo.Diocese AS fd ON fd.Id = t.FromDioceseId
        LEFT JOIN dbo.Congregation AS fc ON fc.Id = t.FromCongregationId
        LEFT JOIN dbo.Diocese AS td ON td.Id = t.ToDioceseId
        LEFT JOIN dbo.Congregation AS tc ON tc.Id = t.ToCongregationId
        WHERE t.SeminaryId = @Id
        ORDER BY t.EffectiveDate DESC, t.Id DESC;
    END
    ELSE IF @ActionId = 3   -- add
    BEGIN
        IF @OwnerValid = 0
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        EXEC Seminary.usp_OwnerSeminary_Manage
            @ActionId = 1, @UserId = @UserId, @OwnerType = @OwnerType,
            @OwnerDioceseId = @OwnerDioceseId, @OwnerCongregationId = @OwnerCongregationId, @OwnerProvinceId = @OwnerProvinceId,
            @Name = @Name, @Abbreviation = @Abbreviation, @SeminaryType = @SeminaryType, @StageIds = @StageIds, @LocatedInDioceseId = @LocatedInDioceseId,
            @EstablishedOn = @EstablishedOn, @AddressLine1 = @AddressLine1, @AddressLine2 = @AddressLine2, @City = @City, @County = @County, @StateId = @StateId,
            @ZipCode = @ZipCode, @CountryId = @CountryId, @Phone = @Phone, @Fax = @Fax, @Email = @Email, @Website = @Website,
            @AdminFirstName = @AdminFirstName, @AdminLastName = @AdminLastName, @AdminEmail = @AdminEmail, @AdminMobile = @AdminMobile, @AdminPassword = @AdminPassword;
    END
    ELSE IF @ActionId = 4   -- update
    BEGIN
        DECLARE @Stages TABLE (StageId tinyint PRIMARY KEY);
        INSERT INTO @Stages (StageId)
        SELECT DISTINCT TRY_CAST(LTRIM(RTRIM(value)) AS tinyint) FROM STRING_SPLIT(ISNULL(@StageIds, N''), N',')
        WHERE TRY_CAST(LTRIM(RTRIM(value)) AS tinyint) IS NOT NULL;

        IF NOT EXISTS (SELECT 1 FROM Seminary.Seminary WHERE Id = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF @SeminaryType = 3 AND EXISTS (SELECT 1 FROM Seminary.Seminary WHERE Id = @Id AND IsDeleted = 0 AND OwnerType = 1)   -- a Religious Seminary is owned only by a Congregation
        BEGIN
            SELECT -7 AS Result;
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
                Phone = @Phone, Fax = @Fax, Email = @Email, Website = @Website, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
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
    ELSE IF @ActionId = 5   -- set status
    BEGIN
        UPDATE Seminary.Seminary
        SET IsActive = @IsActive, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -4 END AS Result;
    END
    ELSE IF @ActionId = 6   -- transfer ownership
    BEGIN
        DECLARE @FromType tinyint, @FromDiocese int, @FromCongregation int, @FromProvince int, @FromSeminaryType tinyint;
        SELECT @FromType = OwnerType, @FromDiocese = OwnerDioceseId, @FromCongregation = OwnerCongregationId, @FromProvince = OwnerProvinceId, @FromSeminaryType = SeminaryType
        FROM Seminary.Seminary WHERE Id = @Id AND IsDeleted = 0;

        IF @FromType IS NULL
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF @OwnerValid = 0
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @OwnerType = 1 AND @FromSeminaryType = 3   -- a Religious Seminary is owned only by a Congregation
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF @FromType = @OwnerType
           AND ((@OwnerType = 1 AND @FromDiocese = @OwnerDioceseId)
             OR (@OwnerType = 2 AND @FromCongregation = @OwnerCongregationId AND ISNULL(@FromProvince, 0) = ISNULL(@OwnerProvinceId, 0)))
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Seminary.OwnershipTransfer (SeminaryId, FromOwnerType, FromDioceseId, FromCongregationId, FromProvinceId, ToOwnerType, ToDioceseId, ToCongregationId, ToProvinceId,
                                                    Reason, EffectiveDate, CreatedBy)
            VALUES (@Id, @FromType, @FromDiocese, @FromCongregation, @FromProvince, @OwnerType, CASE WHEN @OwnerType = 1 THEN @OwnerDioceseId END,
                    CASE WHEN @OwnerType = 2 THEN @OwnerCongregationId END, CASE WHEN @OwnerType = 2 THEN @OwnerProvinceId END, @Reason, @EffectiveDate, @UserId);

            UPDATE Seminary.Seminary
            SET OwnerType = @OwnerType, OwnerDioceseId = CASE WHEN @OwnerType = 1 THEN @OwnerDioceseId END, OwnerCongregationId = CASE WHEN @OwnerType = 2 THEN @OwnerCongregationId END,
                OwnerProvinceId = CASE WHEN @OwnerType = 2 THEN @OwnerProvinceId END, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 7   -- options
    BEGIN
        SELECT d.Id, d.Name FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND ISNULL(d.IsClosed, 0) = 0 ORDER BY d.Name, d.Id;
        SELECT c.Id, c.Name FROM dbo.Congregation AS c WHERE c.IsDeleted = 0 AND c.IsActive = 1 ORDER BY c.Name, c.Id;
        SELECT p.Id, p.CongregationId, p.Name FROM dbo.CongregationProvince AS p WHERE p.IsDeleted = 0 AND p.IsActive = 1 ORDER BY p.Name, p.Id;
        SELECT s.Id, s.CountryId, s.Name FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;
        SELECT c.Id, c.Name FROM dbo.Country AS c WHERE c.IsActive = 1 ORDER BY c.Name, c.Id;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Seminary.usp_SeminaryProfile_Manage
    @ActionId               int,
    @UserId                 int           = NULL,
    @SeminaryId             int           = NULL,
    @Name                   nvarchar(200) = NULL,
    @Abbreviation           nvarchar(30)  = NULL,
    @SeminaryType           tinyint       = NULL,
    @StageIds               nvarchar(50)  = NULL,
    @EstablishedOn          date          = NULL,
    @AddressLine1           nvarchar(200) = NULL,
    @AddressLine2           nvarchar(200) = NULL,
    @City                   nvarchar(100) = NULL,
    @County                 nvarchar(100) = NULL,
    @StateId                int           = NULL,
    @ZipCode                nvarchar(20)  = NULL,
    @CountryId              int           = NULL,
    @Phone                  nvarchar(30)  = NULL,
    @Fax                    nvarchar(30)  = NULL,
    @Email                  nvarchar(256) = NULL,
    @Website                nvarchar(256) = NULL,
    @AcademicYearStartMonth tinyint       = NULL,
    @CurrentAcademicYear    nvarchar(20)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- get
    BEGIN
        SELECT sy.Id, sy.Name, sy.Abbreviation, sy.SeminaryType, sy.OwnerType, ISNULL(CASE WHEN sy.OwnerType = 1 THEN od.Name ELSE c.Name END, N'') AS OwnerName,
               p.Name AS OwnerProvinceName, ld.Name AS LocatedInDioceseName, sy.EstablishedOn, sy.CreatedAt AS CreatedOn, sy.AddressLine1, sy.AddressLine2, sy.City, sy.County, sy.StateId, st.Name AS StateName,
               sy.ZipCode, sy.CountryId, co.Name AS CountryName, sy.Phone, sy.Fax, sy.Email, sy.Website, sy.AcademicYearStartMonth, sy.IsActive,
               (SELECT TOP (1) ay.Name FROM Seminary.AcademicYear AS ay WHERE ay.SeminaryId = sy.Id AND ay.IsCurrent = 1) AS CurrentAcademicYear
        FROM Seminary.Seminary AS sy
        LEFT JOIN dbo.Diocese AS od ON od.Id = sy.OwnerDioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = sy.OwnerCongregationId
        LEFT JOIN dbo.CongregationProvince AS p ON p.Id = sy.OwnerProvinceId
        LEFT JOIN dbo.Diocese AS ld ON ld.Id = sy.LocatedInDioceseId
        LEFT JOIN dbo.State AS st ON st.Id = sy.StateId
        LEFT JOIN dbo.Country AS co ON co.Id = sy.CountryId
        WHERE sy.Id = @SeminaryId AND sy.IsDeleted = 0;

        SELECT ss.StageId FROM Seminary.SeminaryStage AS ss WHERE ss.SeminaryId = @SeminaryId ORDER BY ss.StageId;
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        DECLARE @Stages TABLE (StageId tinyint PRIMARY KEY);
        INSERT INTO @Stages (StageId)
        SELECT DISTINCT TRY_CAST(LTRIM(RTRIM(value)) AS tinyint) FROM STRING_SPLIT(ISNULL(@StageIds, N''), N',') WHERE TRY_CAST(LTRIM(RTRIM(value)) AS tinyint) IS NOT NULL;

        IF NOT EXISTS (SELECT 1 FROM Seminary.Seminary WHERE Id = @SeminaryId AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF @SeminaryType = 3 AND EXISTS (SELECT 1 FROM Seminary.Seminary WHERE Id = @SeminaryId AND IsDeleted = 0 AND OwnerType = 1)   -- a Religious Seminary is owned only by a Congregation
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Seminary.Seminary WHERE Name = @Name AND Id <> @SeminaryId AND IsActive = 1 AND IsDeleted = 0)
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

        DECLARE @StartYear int = TRY_CAST(LEFT(@CurrentAcademicYear, 4) AS int);

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Seminary
            SET Name = @Name, Abbreviation = @Abbreviation, SeminaryType = @SeminaryType, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2,
                City = @City, County = @County, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Phone = @Phone, Fax = @Fax, Email = @Email, Website = @Website,
                AcademicYearStartMonth = @AcademicYearStartMonth, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @SeminaryId;

            DELETE FROM Seminary.SeminaryStage WHERE SeminaryId = @SeminaryId AND StageId NOT IN (SELECT StageId FROM @Stages);
            INSERT INTO Seminary.SeminaryStage (SeminaryId, StageId)
            SELECT @SeminaryId, s.StageId FROM @Stages AS s WHERE NOT EXISTS (SELECT 1 FROM Seminary.SeminaryStage AS x WHERE x.SeminaryId = @SeminaryId AND x.StageId = s.StageId);

            IF @StartYear IS NOT NULL
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Seminary.AcademicYear WHERE SeminaryId = @SeminaryId AND Name = @CurrentAcademicYear)
                    INSERT INTO Seminary.AcademicYear (SeminaryId, Name, StartDate, EndDate, CreatedBy)
                    VALUES (@SeminaryId, @CurrentAcademicYear, DATEFROMPARTS(@StartYear, @AcademicYearStartMonth, 1),
                            DATEADD(DAY, -1, DATEADD(YEAR, 1, DATEFROMPARTS(@StartYear, @AcademicYearStartMonth, 1))), @UserId);

                UPDATE Seminary.AcademicYear SET IsCurrent = 0, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE SeminaryId = @SeminaryId AND IsCurrent = 1 AND Name <> @CurrentAcademicYear;
                UPDATE Seminary.AcademicYear SET IsCurrent = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE SeminaryId = @SeminaryId AND Name = @CurrentAcademicYear AND IsCurrent = 0;
            END

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Seminary Profile', 8, @SeminaryId, 2, N'Seminary details changed.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
