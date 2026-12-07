-- Seminary Portal, module 2 (Administration): the seminary's Administrator always holds the Confidential Documents right (owner request 2026-12-04: it was off by default, so the
-- Administrator could not open the restricted papers and the Staff Rights matrix showed that cell empty and fixed). Depends on 614, 641 (usp_OwnerSeminary_Manage restated here)
-- and 650 (usp_Staff_Manage restated here). Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b. Every object is in the Seminary schema.
--
--   Seminary.Staff       every existing Administrator (IsAdministrator = 1) gets HasConfidentialDocuments = 1, and CK_Staff_AdministratorConfidential keeps it so
--                        (IsAdministrator = 0 OR HasConfidentialDocuments = 1), like CK_Staff_Administrator does for the two permission groups.
--   Seminary.usp_OwnerSeminary_Manage  restated from 641 with one change: the Administrator's Staff row is created with HasConfidentialDocuments = 1 (ActionIds as in 641).
--   Seminary.usp_Staff_Manage          restated from 650 with one change: ActionId 2 (update) keeps HasConfidentialDocuments = 1 for the Administrator whatever the caller sends.
-- Indexes relied on: as 641 and 650.

UPDATE Seminary.Staff SET HasConfidentialDocuments = 1 WHERE IsAdministrator = 1 AND HasConfidentialDocuments = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Staff_AdministratorConfidential' AND parent_object_id = OBJECT_ID(N'Seminary.Staff'))
    ALTER TABLE Seminary.Staff ADD CONSTRAINT CK_Staff_AdministratorConfidential CHECK (IsAdministrator = 0 OR HasConfidentialDocuments = 1);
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

            INSERT INTO Seminary.Staff (SeminaryId, UserId, IsAdmin, HasAdministration, HasFormationDecisions, HasConfidentialDocuments, IsAdministrator, StartDate, CreatedBy)
            VALUES (@NewSeminaryId, @NewAccountId, 1, 1, 1, 1, 1, @Today, @UserId);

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
        SELECT c.Id, c.Name, c.Code FROM dbo.Country AS c WHERE c.IsActive = 1 ORDER BY c.Name, c.Id;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Seminary.usp_Staff_Manage
    @ActionId                 int,
    @UserId                   int            = NULL,
    @SeminaryId               int            = NULL,
    @Id                       int            = NULL,
    @FirstName                nvarchar(100)  = NULL,
    @LastName                 nvarchar(100)  = NULL,
    @Email                    nvarchar(255)  = NULL,
    @Mobile                   nvarchar(30)   = NULL,
    @Password                 nvarchar(40)   = NULL,
    @RoleIds                  nvarchar(100)  = NULL,
    @PrefixId                 int            = NULL,
    @MiddleName               nvarchar(100)  = NULL,
    @Gender                   tinyint        = NULL,
    @DateOfBirth              date           = NULL,
    @ContactEmail             nvarchar(255)  = NULL,
    @AddressLine1             nvarchar(200)  = NULL,
    @AddressLine2             nvarchar(200)  = NULL,
    @City                     nvarchar(100)  = NULL,
    @StateId                  int            = NULL,
    @ZipCode                  nvarchar(20)   = NULL,
    @CountryId                int            = NULL,
    @MailingSameAsAddress     bit            = NULL,
    @MailingAddressLine1      nvarchar(200)  = NULL,
    @MailingAddressLine2      nvarchar(200)  = NULL,
    @MailingCity              nvarchar(100)  = NULL,
    @MailingStateId           int            = NULL,
    @MailingZipCode           nvarchar(20)   = NULL,
    @MailingCountryId         int            = NULL,
    @Notes                    nvarchar(1000) = NULL,
    @IsActive                 bit            = NULL,
    @IsLocked                 bit            = NULL,
    @PhotoFileName            nvarchar(255)  = NULL,    @HasAdministration        bit            = NULL,
    @HasFormationDecisions    bit            = NULL,
    @HasConfidentialDocuments bit            = NULL,
    @StartDate                date           = NULL,
    @EndDate                  date           = NULL,
    @RightsJson               nvarchar(max)  = NULL,
    @PageNumber               int            = 1,
    @PageSize                 int            = 20,
    @Search                   nvarchar(100)  = NULL,
    @SortBy                   nvarchar(50)   = NULL,
    @SortDescending           bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @GivenPassword nvarchar(40) = @Password;
    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @PasswordEncrypted varbinary(512);
    -- The roles of the staff (the one place they are defined): Id is the role number the API and the form use; the Staff row keeps one flag per role.
    DECLARE @Roles TABLE (Id tinyint PRIMARY KEY, Name nvarchar(50) NOT NULL);
    INSERT INTO @Roles (Id, Name) VALUES (1, N'Admin'), (2, N'Formator'), (3, N'Faculty');
    -- @RoleIds is a JSON array of role numbers, e.g. [1,3] (a person may hold several); the flags below are derived from it.
    DECLARE @IsAdmin bit = CASE WHEN EXISTS (SELECT 1 FROM OPENJSON(@RoleIds) AS j WHERE TRY_CAST(j.value AS int) = 1) THEN 1 ELSE 0 END;
    DECLARE @IsFormator bit = CASE WHEN EXISTS (SELECT 1 FROM OPENJSON(@RoleIds) AS j WHERE TRY_CAST(j.value AS int) = 2) THEN 1 ELSE 0 END;
    DECLARE @IsFaculty bit = CASE WHEN EXISTS (SELECT 1 FROM OPENJSON(@RoleIds) AS j WHERE TRY_CAST(j.value AS int) = 3) THEN 1 ELSE 0 END;
    -- The address the form sends is checked here: a state belongs to its country (the same for the mailing address when it is separate). 1 = refused.
    DECLARE @Same bit = ISNULL(@MailingSameAsAddress, 1);
    DECLARE @AddressInvalid bit = CASE
        WHEN (@CountryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1))
          OR (@StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1))
          OR (@Same = 0 AND @MailingCountryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @MailingCountryId AND IsActive = 1))
          OR (@Same = 0 AND @MailingStateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @MailingStateId AND CountryId = @MailingCountryId AND IsActive = 1))
        THEN 1 ELSE 0 END;
    DECLARE @Defaults TABLE (Role tinyint, FeatureId int, AccessRight tinyint);
    INSERT INTO @Defaults (Role, FeatureId, AccessRight)
    VALUES (1, 1, 1), (1, 2, 1), (1, 3, 1), (1, 4, 1), (1, 5, 1), (1, 6, 1), (1, 7, 1), (1, 8, 1), (1, 9, 1),
           (2, 1, 1), (2, 3, 1), (2, 4, 1), (2, 5, 1), (2, 7, 2), (2, 8, 1), (2, 9, 1),
           (3, 1, 1), (3, 3, 2), (3, 5, 1), (3, 6, 1), (3, 8, 1);

    IF @ActionId = 1        -- add
    BEGIN
        DECLARE @AccountId int = (SELECT Id FROM Seminary.UserAccount WHERE Email = @Email AND IsDeleted = 0);

        IF @AccountId IS NOT NULL AND EXISTS (SELECT 1 FROM Seminary.Staff WHERE SeminaryId = @SeminaryId AND UserId = @AccountId AND IsDeleted = 0)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF @AccountId IS NULL AND NULLIF(@GivenPassword, N'') IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @AddressInvalid = 1
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        IF @AccountId IS NULL
            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

        DECLARE @NewStaffId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @AccountId IS NULL
            BEGIN
                INSERT INTO Seminary.UserAccount (Email, PasswordEncrypted, FirstName, LastName, Mobile, PrefixId, MiddleName, Gender, DateOfBirth, ContactEmail, AddressLine1, AddressLine2, City, StateId,
                                                  ZipCode, CountryId, MailingSameAsAddress, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId,
                                                  IsActive, IsLocked, CreatedBy)
                VALUES (@Email, @PasswordEncrypted, @FirstName, @LastName, @Mobile, @PrefixId, @MiddleName, @Gender, @DateOfBirth, @ContactEmail, @AddressLine1, @AddressLine2, @City, @StateId,
                        @ZipCode, @CountryId, @Same, CASE WHEN @Same = 0 THEN @MailingAddressLine1 END, CASE WHEN @Same = 0 THEN @MailingAddressLine2 END, CASE WHEN @Same = 0 THEN @MailingCity END,
                        CASE WHEN @Same = 0 THEN @MailingStateId END, CASE WHEN @Same = 0 THEN @MailingZipCode END, CASE WHEN @Same = 0 THEN @MailingCountryId END,
                        ISNULL(@IsActive, 1), ISNULL(@IsLocked, 0), @UserId);
                SET @AccountId = SCOPE_IDENTITY();
            END

            INSERT INTO Seminary.Staff (SeminaryId, UserId, IsAdmin, IsFormator, IsFaculty, HasAdministration, HasFormationDecisions, HasConfidentialDocuments, StartDate, EndDate, Notes, CreatedBy)
            VALUES (@SeminaryId, @AccountId, @IsAdmin, @IsFormator, @IsFaculty, CASE WHEN @IsAdmin = 1 THEN @HasAdministration ELSE 0 END,
                    CASE WHEN @IsAdmin = 1 THEN @HasFormationDecisions ELSE 0 END, @HasConfidentialDocuments, @StartDate, @EndDate, @Notes, @UserId);
            SET @NewStaffId = SCOPE_IDENTITY();

            INSERT INTO Seminary.ModuleRight (StaffId, FeatureId, AccessRight, CreatedBy)
            SELECT @NewStaffId, d.FeatureId, MIN(d.AccessRight), @UserId
            FROM @Defaults AS d
            WHERE (d.Role = 1 AND @IsAdmin = 1) OR (d.Role = 2 AND @IsFormator = 1) OR (d.Role = 3 AND @IsFaculty = 1)
            GROUP BY d.FeatureId;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @NewStaffId, 1, N'Staff member added.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewStaffId AS Result;
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        DECLARE @Old TABLE (UserId int, IsAdmin bit, IsFormator bit, IsFaculty bit, IsAdministrator bit);
        INSERT INTO @Old SELECT UserId, IsAdmin, IsFormator, IsFaculty, IsAdministrator FROM Seminary.Staff WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM @Old)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Old WHERE IsAdministrator = 1) AND (@IsAdmin = 0 OR @HasAdministration = 0 OR @HasFormationDecisions = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Old WHERE UserId = @UserId) AND (@IsAdmin = 0 OR @HasAdministration = 0)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @AddressInvalid = 1
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        IF NULLIF(LTRIM(RTRIM(@Email)), N'') IS NOT NULL
           AND EXISTS (SELECT 1 FROM Seminary.UserAccount AS other JOIN @Old AS o ON o.UserId <> other.Id WHERE other.Email = @Email AND other.IsDeleted = 0)
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END

        IF (@IsActive = 0 OR @IsLocked = 1) AND EXISTS (SELECT 1 FROM @Old WHERE IsAdministrator = 1 OR UserId = @UserId)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        DECLARE @RolesChanged bit = CASE WHEN EXISTS (SELECT 1 FROM @Old WHERE IsAdmin = @IsAdmin AND IsFormator = @IsFormator AND IsFaculty = @IsFaculty) THEN 0 ELSE 1 END;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Staff
            SET IsAdmin = @IsAdmin, IsFormator = @IsFormator, IsFaculty = @IsFaculty, HasAdministration = CASE WHEN @IsAdmin = 1 THEN @HasAdministration ELSE 0 END,
                HasFormationDecisions = CASE WHEN @IsAdmin = 1 THEN @HasFormationDecisions ELSE 0 END, HasConfidentialDocuments = CASE WHEN EXISTS (SELECT 1 FROM @Old WHERE IsAdministrator = 1) THEN 1 ELSE @HasConfidentialDocuments END,
                StartDate = @StartDate, EndDate = @EndDate, Notes = @Notes, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            UPDATE ua
            SET Email = ISNULL(NULLIF(LTRIM(RTRIM(@Email)), N''), ua.Email), FirstName = @FirstName, LastName = @LastName, Mobile = @Mobile, PrefixId = @PrefixId, MiddleName = @MiddleName, Gender = @Gender, DateOfBirth = @DateOfBirth,
                ContactEmail = @ContactEmail, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId,
                MailingSameAsAddress = @Same, MailingAddressLine1 = CASE WHEN @Same = 0 THEN @MailingAddressLine1 END, MailingAddressLine2 = CASE WHEN @Same = 0 THEN @MailingAddressLine2 END,
                MailingCity = CASE WHEN @Same = 0 THEN @MailingCity END, MailingStateId = CASE WHEN @Same = 0 THEN @MailingStateId END,
                MailingZipCode = CASE WHEN @Same = 0 THEN @MailingZipCode END, MailingCountryId = CASE WHEN @Same = 0 THEN @MailingCountryId END,
                IsActive = ISNULL(@IsActive, ua.IsActive), IsLocked = ISNULL(@IsLocked, ua.IsLocked), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            FROM Seminary.UserAccount AS ua
            JOIN @Old AS o ON o.UserId = ua.Id;

            IF @RolesChanged = 1
            BEGIN
                DELETE FROM Seminary.ModuleRight WHERE StaffId = @Id;
                INSERT INTO Seminary.ModuleRight (StaffId, FeatureId, AccessRight, CreatedBy)
                SELECT @Id, d.FeatureId, MIN(d.AccessRight), @UserId
                FROM @Defaults AS d
                WHERE (d.Role = 1 AND @IsAdmin = 1) OR (d.Role = 2 AND @IsFormator = 1) OR (d.Role = 3 AND @IsFaculty = 1)
                GROUP BY d.FeatureId;
            END

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @Id, 2, CASE WHEN @RolesChanged = 1 THEN N'Roles changed; User Rights reset to the defaults of the roles.' ELSE N'Staff details changed.' END);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3   -- end access
    BEGIN
        DECLARE @Target TABLE (UserId int, IsAdministrator bit);
        INSERT INTO @Target SELECT UserId, IsAdministrator FROM Seminary.Staff WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM @Target)
            SELECT -6 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM @Target WHERE IsAdministrator = 1)
            SELECT -4 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM @Target WHERE UserId = @UserId)
            SELECT -5 AS Result;
        ELSE
        BEGIN
            UPDATE Seminary.Staff SET EndDate = @Today, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @Id, 2, N'Access ended today.');
            SELECT 1 AS Result;
        END
    END
    ELSE IF @ActionId = 4   -- get
    BEGIN
        SELECT s.Id, ua.FirstName, ISNULL(ua.LastName, N'') AS LastName, ua.Email, ua.Mobile, s.IsAdmin, s.IsFormator, s.IsFaculty, s.HasAdministration, s.HasFormationDecisions,
               s.HasConfidentialDocuments, s.IsAdministrator, s.StartDate, s.EndDate, s.IsActive, rl.RoleIds, rl.RoleNames,
               ua.PrefixId, ua.MiddleName, ua.Gender, ua.DateOfBirth, ua.ContactEmail, ua.AddressLine1, ua.AddressLine2, ua.City, ua.StateId, ua.ZipCode, ua.CountryId, ua.MailingSameAsAddress,
               ua.MailingAddressLine1, ua.MailingAddressLine2, ua.MailingCity, ua.MailingStateId, ua.MailingZipCode, ua.MailingCountryId, s.Notes, ua.IsActive AS AccountIsActive, ua.IsLocked,
               CAST(CASE WHEN ua.PhotoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasPhoto
        FROM Seminary.Staff AS s
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        OUTER APPLY (SELECT STRING_AGG(CAST(r.Id AS nvarchar(3)), N',') WITHIN GROUP (ORDER BY r.Id) AS RoleIds, STRING_AGG(r.Name, N', ') WITHIN GROUP (ORDER BY r.Id) AS RoleNames
                     FROM @Roles AS r WHERE (r.Id = 1 AND s.IsAdmin = 1) OR (r.Id = 2 AND s.IsFormator = 1) OR (r.Id = 3 AND s.IsFaculty = 1)) AS rl
        WHERE s.Id = @Id AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- list
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Rows TABLE (Id int PRIMARY KEY, Name nvarchar(201), Email nvarchar(255), IsAdmin bit, IsFormator bit, IsFaculty bit, HasAdministration bit, HasFormationDecisions bit,
                             IsAdministrator bit, StartDate date, EndDate date, Status tinyint, RoleIds nvarchar(10), RoleNames nvarchar(100), AccountIsActive bit);

        INSERT INTO @Rows
        SELECT s.Id, LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')), ua.Email, s.IsAdmin, s.IsFormator, s.IsFaculty, s.HasAdministration, s.HasFormationDecisions,
               s.IsAdministrator, s.StartDate, s.EndDate,
               CAST(CASE WHEN s.StartDate > @Today THEN 3 WHEN s.EndDate IS NOT NULL AND s.EndDate < @Today THEN 2 ELSE 1 END AS tinyint), rl.RoleIds, rl.RoleNames, ua.IsActive
        FROM Seminary.Staff AS s
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        OUTER APPLY (SELECT STRING_AGG(CAST(r.Id AS nvarchar(3)), N',') WITHIN GROUP (ORDER BY r.Id) AS RoleIds, STRING_AGG(r.Name, N', ') WITHIN GROUP (ORDER BY r.Id) AS RoleNames
                     FROM @Roles AS r WHERE (r.Id = 1 AND s.IsAdmin = 1) OR (r.Id = 2 AND s.IsFormator = 1) OR (r.Id = 3 AND s.IsFaculty = 1)) AS rl
        WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0
          AND (@Like IS NULL OR ua.FirstName LIKE @Like OR ua.LastName LIKE @Like OR ua.Email LIKE @Like);

        SELECT r.Id, r.Name, r.Email, r.IsAdmin, r.IsFormator, r.IsFaculty, r.HasAdministration, r.HasFormationDecisions, r.IsAdministrator, r.StartDate, r.EndDate, r.Status, r.RoleIds, r.RoleNames, r.AccountIsActive
        FROM @Rows AS r
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'StartDate' THEN r.StartDate END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'StartDate' THEN r.StartDate END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Status' THEN r.Status END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Status' THEN r.Status END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'Name') NOT IN (N'StartDate', N'Status') THEN r.Name END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'Name') NOT IN (N'StartDate', N'Status') THEN r.Name END DESC,
            r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 6   -- rights
    BEGIN
        SELECT s.Id AS StaffId, LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')) AS Name, s.IsAdmin, s.IsFormator, s.IsFaculty, s.IsAdministrator, s.HasConfidentialDocuments,
               CASE WHEN s.IsAdministrator = 1 THEN N'1,2,3,4,5,6,7,8,9'
                    ELSE ISNULL((SELECT STRING_AGG(CAST(r.FeatureId AS nvarchar(10)), N',') WITHIN GROUP (ORDER BY r.FeatureId) FROM Seminary.ModuleRight AS r WHERE r.StaffId = s.Id), N'') END AS FeatureIds,
               CASE WHEN s.IsAdministrator = 1 THEN N''
                    ELSE ISNULL((SELECT STRING_AGG(CAST(r.FeatureId AS nvarchar(10)), N',') WITHIN GROUP (ORDER BY r.FeatureId) FROM Seminary.ModuleRight AS r WHERE r.StaffId = s.Id AND r.AccessRight = 2), N'') END AS ReadOnlyFeatureIds
        FROM Seminary.Staff AS s
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND (s.EndDate IS NULL OR s.EndDate >= @Today)
        ORDER BY ua.LastName, ua.FirstName, s.Id;
    END
    ELSE IF @ActionId = 7   -- save rights
    BEGIN
        DECLARE @Input TABLE (StaffId int PRIMARY KEY, Confidential bit, FeatureIds nvarchar(max), ReadOnlyFeatureIds nvarchar(max));
        INSERT INTO @Input (StaffId, Confidential, FeatureIds, ReadOnlyFeatureIds)
        SELECT j.StaffId, ISNULL(j.Confidential, 0), j.FeatureIds, j.ReadOnlyFeatureIds
        FROM OPENJSON(@RightsJson) WITH (StaffId int '$.StaffId', Confidential bit '$.Confidential', FeatureIds nvarchar(max) '$.FeatureIds' AS JSON, ReadOnlyFeatureIds nvarchar(max) '$.ReadOnlyFeatureIds' AS JSON) AS j
        JOIN Seminary.Staff AS s ON s.Id = j.StaffId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsAdministrator = 0;

        DECLARE @NewRights TABLE (StaffId int, FeatureId int, AccessRight tinyint, PRIMARY KEY (StaffId, FeatureId));
        INSERT INTO @NewRights (StaffId, FeatureId, AccessRight)
        SELECT DISTINCT i.StaffId, CAST(f.value AS int), CASE WHEN EXISTS (SELECT 1 FROM OPENJSON(i.ReadOnlyFeatureIds) AS ro WHERE CAST(ro.value AS int) = CAST(f.value AS int)) THEN 2 ELSE 1 END
        FROM @Input AS i
        CROSS APPLY OPENJSON(i.FeatureIds) AS f
        WHERE CAST(f.value AS int) BETWEEN 1 AND 9;

        BEGIN TRY
            BEGIN TRANSACTION;

            DELETE r FROM Seminary.ModuleRight AS r JOIN @Input AS i ON i.StaffId = r.StaffId;
            INSERT INTO Seminary.ModuleRight (StaffId, FeatureId, AccessRight, CreatedBy) SELECT StaffId, FeatureId, AccessRight, @UserId FROM @NewRights;
            UPDATE s SET HasConfidentialDocuments = i.Confidential, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() FROM Seminary.Staff AS s JOIN @Input AS i ON i.StaffId = s.Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, NULL, 2, N'User Rights saved; they apply at the next sign-in.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT COUNT(*) AS Result FROM @Input;
    END
    ELSE IF @ActionId = 8   -- set password
    BEGIN
        DECLARE @Account int = (SELECT UserId FROM Seminary.Staff WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0);
        IF @Account IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;
        UPDATE Seminary.UserAccount SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Account;
        INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
        VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @Id, 2, N'Password set by the Admin.');
        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 9   -- options
    BEGIN
        SELECT r.Id, r.Name FROM @Roles AS r ORDER BY r.Id;
        SELECT p.Id, p.Name FROM dbo.Prefix AS p WHERE p.IsActive = 1 ORDER BY p.Name, p.Id;
        SELECT co.Id, co.Name FROM dbo.Country AS co WHERE co.IsActive = 1 ORDER BY co.Name, co.Id;
        SELECT st.Id, st.CountryId, st.Name FROM dbo.State AS st WHERE st.IsActive = 1 ORDER BY st.Name, st.Id;
    END
    ELSE IF @ActionId = 10  -- get photo
    BEGIN
        SELECT ua.PhotoFileName AS FileName
        FROM Seminary.Staff AS s
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE s.Id = @Id AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND ua.PhotoFileName IS NOT NULL;
    END
    ELSE IF @ActionId = 11  -- set photo
    BEGIN
        DECLARE @PhotoAccount int = (SELECT UserId FROM Seminary.Staff WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0);
        IF @PhotoAccount IS NULL
        BEGIN
            SELECT CAST(-6 AS int) AS Result, CAST(NULL AS nvarchar(255)) AS PreviousFileName;
            RETURN;
        END

        DECLARE @PreviousPhoto nvarchar(255) = (SELECT PhotoFileName FROM Seminary.UserAccount WHERE Id = @PhotoAccount);
        UPDATE Seminary.UserAccount SET PhotoFileName = @PhotoFileName, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @PhotoAccount;
        INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
        VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @Id, 2, CASE WHEN @PhotoFileName IS NULL THEN N'Photo removed.' ELSE N'Photo saved.' END);
        SELECT CAST(1 AS int) AS Result, @PreviousPhoto AS PreviousFileName;
    END
    ELSE IF @ActionId = 12  -- set active
    BEGIN
        DECLARE @ActiveTarget TABLE (UserId int, IsAdministrator bit);
        INSERT INTO @ActiveTarget SELECT UserId, IsAdministrator FROM Seminary.Staff WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM @ActiveTarget)
            SELECT -6 AS Result;
        ELSE IF @IsActive = 0 AND EXISTS (SELECT 1 FROM @ActiveTarget WHERE IsAdministrator = 1 OR UserId = @UserId)
            SELECT -7 AS Result;
        ELSE
        BEGIN
            UPDATE ua SET IsActive = ISNULL(@IsActive, ua.IsActive), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            FROM Seminary.UserAccount AS ua
            JOIN @ActiveTarget AS t ON t.UserId = ua.Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @Id, 2, CASE WHEN @IsActive = 0 THEN N'Account made inactive.' ELSE N'Account made active.' END);
            SELECT 1 AS Result;
        END
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
