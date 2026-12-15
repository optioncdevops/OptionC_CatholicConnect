-- Seminary Portal, module 3 (Admissions): more applicant fields and Edit Application (defects TSL-Seminarians 2026-12-12: "Parish Details, Family Details (Father Info,
-- Mother Info) are missing"; "Are you a United States Citizen? If no, what is your country of origin? Ethnicity"; "Edit Application is not available").
-- Depends on 616 (Seminary.Application), 864 (the procedure restated here) and on dbo.Country (read only). Safe to run more than once. Run against optionccom_parish with
-- sqlcmd -C -I -b. Every object is in the Seminary schema.
--
-- Seminary.Application, fourteen nullable columns (rows saved before this script keep NULL):
--   Parish details: ParishCity nvarchar(100), ParishPastor nvarchar(150), ParishPhone nvarchar(30) (the parish name stays in HomeParish).
--   Father: FatherName nvarchar(150), FatherOccupation nvarchar(100), FatherPhone nvarchar(30), FatherEmail nvarchar(256); Mother: the same four columns.
--   IsUsCitizen bit; OriginCountryId int (FK dbo.Country, kept only when IsUsCitizen = 0); Ethnicity nvarchar(100).
--
-- Seminary.usp_Application_Manage is restated from 864 with these changes only (every other line is as in 864):
--   parameters  the fourteen columns above.
--   1 = add     stores them.
--   2 = get     result 1 also returns them and OriginCountryName.
--  11 = update (Eleven, new)  Edit Application: every field of the add form of an open application (New, Missing Items or Ready) of the caller's seminary; the checklist,
--               status and number are not changed; an Edit audit row (Action 2). Returns Result: 1, -6 not found, -10 closed (Accepted or Returned), -12 the state is not an
--               active state of the country (nothing saved).
-- Indexes relied on: as 864, plus the primary key of dbo.Country.

IF COL_LENGTH(N'Seminary.Application', N'ParishCity') IS NULL
    ALTER TABLE Seminary.Application ADD ParishCity nvarchar(100) NULL;
GO
IF COL_LENGTH(N'Seminary.Application', N'ParishPastor') IS NULL
    ALTER TABLE Seminary.Application ADD ParishPastor nvarchar(150) NULL;
GO
IF COL_LENGTH(N'Seminary.Application', N'ParishPhone') IS NULL
    ALTER TABLE Seminary.Application ADD ParishPhone nvarchar(30) NULL;
GO
IF COL_LENGTH(N'Seminary.Application', N'FatherName') IS NULL
    ALTER TABLE Seminary.Application ADD FatherName nvarchar(150) NULL;
GO
IF COL_LENGTH(N'Seminary.Application', N'FatherOccupation') IS NULL
    ALTER TABLE Seminary.Application ADD FatherOccupation nvarchar(100) NULL;
GO
IF COL_LENGTH(N'Seminary.Application', N'FatherPhone') IS NULL
    ALTER TABLE Seminary.Application ADD FatherPhone nvarchar(30) NULL;
GO
IF COL_LENGTH(N'Seminary.Application', N'FatherEmail') IS NULL
    ALTER TABLE Seminary.Application ADD FatherEmail nvarchar(256) NULL;
GO
IF COL_LENGTH(N'Seminary.Application', N'MotherName') IS NULL
    ALTER TABLE Seminary.Application ADD MotherName nvarchar(150) NULL;
GO
IF COL_LENGTH(N'Seminary.Application', N'MotherOccupation') IS NULL
    ALTER TABLE Seminary.Application ADD MotherOccupation nvarchar(100) NULL;
GO
IF COL_LENGTH(N'Seminary.Application', N'MotherPhone') IS NULL
    ALTER TABLE Seminary.Application ADD MotherPhone nvarchar(30) NULL;
GO
IF COL_LENGTH(N'Seminary.Application', N'MotherEmail') IS NULL
    ALTER TABLE Seminary.Application ADD MotherEmail nvarchar(256) NULL;
GO
IF COL_LENGTH(N'Seminary.Application', N'IsUsCitizen') IS NULL
    ALTER TABLE Seminary.Application ADD IsUsCitizen bit NULL;
GO
IF COL_LENGTH(N'Seminary.Application', N'OriginCountryId') IS NULL
    ALTER TABLE Seminary.Application ADD OriginCountryId int NULL;
GO
IF COL_LENGTH(N'Seminary.Application', N'Ethnicity') IS NULL
    ALTER TABLE Seminary.Application ADD Ethnicity nvarchar(100) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Application_OriginCountry' AND parent_object_id = OBJECT_ID(N'Seminary.Application'))
    ALTER TABLE Seminary.Application ADD CONSTRAINT FK_Application_OriginCountry FOREIGN KEY (OriginCountryId) REFERENCES dbo.Country (Id);
GO

CREATE OR ALTER PROCEDURE Seminary.usp_Application_Manage
    @ActionId           int,
    @UserId             int            = NULL,
    @SeminaryId         int            = NULL,
    @Id                 int            = NULL,
    @ItemId             int            = NULL,
    @DocumentId         int            = NULL,
    @FirstName          nvarchar(100)  = NULL,
    @MiddleName         nvarchar(100)  = NULL,
    @LastName           nvarchar(100)  = NULL,
    @DateOfBirth        date           = NULL,
    @Email              nvarchar(256)  = NULL,
    @Mobile             nvarchar(30)   = NULL,
    @AddressLine        nvarchar(200)  = NULL,
    @City               nvarchar(100)  = NULL,
    @StateName          nvarchar(100)  = NULL,
    @StateId            int            = NULL,
    @ZipCode            nvarchar(20)   = NULL,
    @CountryId          int            = NULL,
    @HomeParish         nvarchar(200)  = NULL,
    @SponsorType        tinyint        = NULL,
    @SponsorId          int            = NULL,
    @SponsorContact     nvarchar(150)  = NULL,
    @Path               tinyint        = NULL,
    @StartYear          nvarchar(20)   = NULL,
    @StartStageReason   nvarchar(500)  = NULL,
    @PriorFormation     nvarchar(1000) = NULL,
    @EducationJson      nvarchar(max)  = NULL,
    @GuardianName       nvarchar(150)  = NULL,
    @GuardianEmail      nvarchar(256)  = NULL,
    @GuardianPhone      nvarchar(30)   = NULL,
    @ParishCity         nvarchar(100)  = NULL,
    @ParishPastor       nvarchar(150)  = NULL,
    @ParishPhone        nvarchar(30)   = NULL,
    @FatherName         nvarchar(150)  = NULL,
    @FatherOccupation   nvarchar(100)  = NULL,
    @FatherPhone        nvarchar(30)   = NULL,
    @FatherEmail        nvarchar(256)  = NULL,
    @MotherName         nvarchar(150)  = NULL,
    @MotherOccupation   nvarchar(100)  = NULL,
    @MotherPhone        nvarchar(30)   = NULL,
    @MotherEmail        nvarchar(256)  = NULL,
    @IsUsCitizen        bit            = NULL,
    @OriginCountryId    int            = NULL,
    @Ethnicity          nvarchar(100)  = NULL,
    @Detail             nvarchar(1000) = NULL,
    @Status             tinyint        = NULL,
    @Note               nvarchar(500)  = NULL,
    @ExpiresOn          date           = NULL,
    @StoredFileName     nvarchar(260)  = NULL,
    @OriginalFileName   nvarchar(260)  = NULL,
    @ContentType        nvarchar(100)  = NULL,
    @FileSize           bigint         = NULL,
    @StartDate          date           = NULL,
    @StageId            tinyint        = NULL,
    @YearLevelId        int            = NULL,
    @FormatorStaffId    int            = NULL,
    @Reason             nvarchar(1000) = NULL,
    @PageNumber         int            = 1,
    @PageSize           int            = 20,
    @Search             nvarchar(100)  = NULL,
    @SortBy             nvarchar(50)   = NULL,
    @SortDescending     bit            = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @HasConfidential bit = ISNULL((SELECT TOP (1) s.HasConfidentialDocuments FROM Seminary.Staff AS s
                                           WHERE s.UserId = @UserId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1), 0);

    IF @ActionId = 1        -- add a paper application
    BEGIN
        DECLARE @Year smallint = YEAR(@Today), @Number int, @NewId int;
        DECLARE @Age int = DATEDIFF(YEAR, @DateOfBirth, @Today) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, @DateOfBirth, @Today), @DateOfBirth) > @Today THEN 1 ELSE 0 END;
        DECLARE @ChosenState nvarchar(100) = NULL;

        IF @StateId IS NOT NULL
        BEGIN
            SELECT @ChosenState = st.Name FROM dbo.State AS st WHERE st.Id = @StateId AND st.CountryId = @CountryId AND st.IsActive = 1;
            IF @ChosenState IS NULL
            BEGIN
                SELECT -12 AS Result;   -- the state is not an active state of the country: nothing saved
                RETURN;
            END
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.CodeCounter WITH (UPDLOCK, HOLDLOCK) SET @Number = LastNumber = LastNumber + 1 WHERE SeminaryId = @SeminaryId AND CodeType = 2 AND CodeYear = @Year;
            IF @Number IS NULL
            BEGIN
                INSERT INTO Seminary.CodeCounter (SeminaryId, CodeType, CodeYear, LastNumber) VALUES (@SeminaryId, 2, @Year, 1);
                SET @Number = 1;
            END

            INSERT INTO Seminary.Application (SeminaryId, ApplicationNumber, Source, FirstName, MiddleName, LastName, DateOfBirth, Email, Mobile, AddressLine, City, StateName, StateId, ZipCode, CountryId, HomeParish,
                                              SponsorType, SponsorDioceseId, SponsorCongregationId, SponsorContact, StartYear, IntendedStageId, StartStageReason, Path, PriorFormation,
                                              EducationJson, GuardianName, GuardianEmail, GuardianPhone, ParishCity, ParishPastor, ParishPhone, FatherName, FatherOccupation, FatherPhone, FatherEmail,
                                              MotherName, MotherOccupation, MotherPhone, MotherEmail, IsUsCitizen, OriginCountryId, Ethnicity, ApplicationDate, Status, CreatedBy)
            VALUES (@SeminaryId, N'APP-' + CAST(@Year AS nvarchar(4)) + N'-' + RIGHT(N'0000' + CAST(@Number AS nvarchar(10)), 5), 2, @FirstName, @MiddleName, @LastName, @DateOfBirth,
                    @Email, @Mobile, @AddressLine, @City, ISNULL(@ChosenState, @StateName), @StateId, @ZipCode, @CountryId, @HomeParish, @SponsorType, CASE WHEN @SponsorType = 1 THEN @SponsorId END,
                    CASE WHEN @SponsorType = 2 THEN @SponsorId END, @SponsorContact, @StartYear, CASE WHEN @Path = 1 THEN 5 ELSE ISNULL(@StageId, 1) END, @StartStageReason, @Path,
                    @PriorFormation, @EducationJson, CASE WHEN @Age < 18 THEN @GuardianName END, CASE WHEN @Age < 18 THEN @GuardianEmail END,
                    CASE WHEN @Age < 18 THEN @GuardianPhone END, @ParishCity, @ParishPastor, @ParishPhone, @FatherName, @FatherOccupation, @FatherPhone, @FatherEmail,
                    @MotherName, @MotherOccupation, @MotherPhone, @MotherEmail, @IsUsCitizen, CASE WHEN @IsUsCitizen = 0 THEN @OriginCountryId END, @Ethnicity, @Today, 1, @UserId);
            SET @NewId = SCOPE_IDENTITY();

            INSERT INTO Seminary.ApplicationItem (ApplicationId, ChecklistItemId, Status, CreatedBy)
            SELECT @NewId, m.Id, 1, @UserId FROM Seminary.MasterValue AS m WHERE m.SeminaryId = @SeminaryId AND m.MasterType = 4 AND m.IsActive = 1;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, N'Admissions', 1, @NewId, 1, ISNULL(@Detail, N'Paper application added.')
                    + CASE WHEN @Age < 18 THEN N' Under 18: parent or guardian recorded and informed (Safe Environment).' ELSE N'' END);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2   -- get
    BEGIN
        SELECT a.Id, a.ApplicationNumber, a.Source, a.SentByName, a.SentOn, a.FirstName, a.MiddleName, a.LastName, a.DateOfBirth, a.Email, a.Mobile, a.AddressLine, a.City, a.StateName,
               a.StateId, a.ZipCode, a.CountryId, co.Name AS CountryName,
               a.HomeParish, a.SponsorType, ISNULL(a.SponsorDioceseId, a.SponsorCongregationId) AS SponsorId, ISNULL(d.Name, c.Name) AS SponsorName, a.SponsorContact, a.StartYear,
               a.IntendedStageId, a.StartStageReason, a.Path, a.PriorFormation, a.EducationJson, a.GuardianName, a.GuardianEmail, a.GuardianPhone, a.ApplicationDate, a.Status,
               a.ReturnReason, a.SeminarianId,
               a.ParishCity, a.ParishPastor, a.ParishPhone, a.FatherName, a.FatherOccupation, a.FatherPhone, a.FatherEmail, a.MotherName, a.MotherOccupation, a.MotherPhone, a.MotherEmail,
               a.IsUsCitizen, a.OriginCountryId, oc.Name AS OriginCountryName, a.Ethnicity,
               DATEDIFF(YEAR, a.DateOfBirth, @Today) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, a.DateOfBirth, @Today), a.DateOfBirth) > @Today THEN 1 ELSE 0 END AS Age,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Seminary.Staff AS s WHERE s.UserId = @UserId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsAdmin = 1
                                      AND s.HasFormationDecisions = 1) THEN 1 ELSE 0 END AS bit) AS CanDecide,
               @HasConfidential AS CanSeeRestricted
        FROM Seminary.Application AS a
        LEFT JOIN dbo.Diocese AS d ON d.Id = a.SponsorDioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = a.SponsorCongregationId
        LEFT JOIN dbo.Country AS co ON co.Id = a.CountryId
        LEFT JOIN dbo.Country AS oc ON oc.Id = a.OriginCountryId
        WHERE a.Id = @Id AND a.SeminaryId = @SeminaryId AND a.IsDeleted = 0;

        SELECT i.Id, i.ChecklistItemId, m.Value AS Label, m.Code, m.IsRequired, m.IsConfidential, m.HasExpiry, i.Status, i.ReceivedOn, i.ExpiresOn, i.DocumentId,
               doc.OriginalFileName AS FileName, i.Note
        FROM Seminary.ApplicationItem AS i
        JOIN Seminary.Application AS a ON a.Id = i.ApplicationId AND a.SeminaryId = @SeminaryId AND a.IsDeleted = 0
        JOIN Seminary.MasterValue AS m ON m.Id = i.ChecklistItemId
        LEFT JOIN Seminary.Document AS doc ON doc.Id = i.DocumentId
        WHERE i.ApplicationId = @Id
        ORDER BY m.SortOrder, i.Id;

        SELECT l.CreatedAt AS At, LTRIM(ISNULL(ua.FirstName, N'') + N' ' + ISNULL(ua.LastName, N'')) AS [By], l.Detail AS [Text]
        FROM Seminary.AuditLog AS l
        LEFT JOIN Seminary.UserAccount AS ua ON ua.Id = l.UserId
        WHERE l.RecordType = 1 AND l.RecordId = @Id AND l.SeminaryId = @SeminaryId
        ORDER BY l.Id DESC;
    END
    ELSE IF @ActionId = 3   -- list
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Rows TABLE (Id int PRIMARY KEY, ApplicationNumber nvarchar(20), Applicant nvarchar(201), SponsorName nvarchar(200), SponsorType tinyint, Path tinyint,
                             StartYear nvarchar(20), Source tinyint, ReceivedOn date, MissingCount int, Status tinyint);

        INSERT INTO @Rows
        SELECT a.Id, a.ApplicationNumber, LTRIM(a.FirstName + N' ' + a.LastName), ISNULL(d.Name, c.Name), a.SponsorType, a.Path, a.StartYear, a.Source, a.ApplicationDate,
               (SELECT COUNT(*) FROM Seminary.ApplicationItem AS i JOIN Seminary.MasterValue AS m ON m.Id = i.ChecklistItemId WHERE i.ApplicationId = a.Id AND i.Status = 1 AND m.IsRequired = 1),
               a.Status
        FROM Seminary.Application AS a
        LEFT JOIN dbo.Diocese AS d ON d.Id = a.SponsorDioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = a.SponsorCongregationId
        WHERE a.SeminaryId = @SeminaryId AND a.IsDeleted = 0 AND (@Status IS NULL OR a.Status = @Status)
          AND (@Like IS NULL OR a.FirstName LIKE @Like OR a.LastName LIKE @Like OR a.ApplicationNumber LIKE @Like);

        SELECT r.Id, r.ApplicationNumber, r.Applicant, r.SponsorName, r.SponsorType, r.Path, r.StartYear, r.Source, r.ReceivedOn, r.MissingCount, r.Status
        FROM @Rows AS r
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Applicant' THEN r.Applicant END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Applicant' THEN r.Applicant END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Status' THEN r.Status END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Status' THEN r.Status END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Sponsor' THEN r.SponsorName END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Sponsor' THEN r.SponsorName END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'SponsorType' THEN r.SponsorType END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'SponsorType' THEN r.SponsorType END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Path' THEN r.Path END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Path' THEN r.Path END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'StartYear' THEN r.StartYear END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'StartYear' THEN r.StartYear END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Source' THEN r.Source END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Source' THEN r.Source END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'MissingCount' THEN r.MissingCount END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'MissingCount' THEN r.MissingCount END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'ReceivedOn') NOT IN (N'Applicant', N'Status', N'Sponsor', N'SponsorType', N'Path', N'StartYear', N'Source', N'MissingCount') THEN r.ReceivedOn END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'ReceivedOn') NOT IN (N'Applicant', N'Status', N'Sponsor', N'SponsorType', N'Path', N'StartYear', N'Source', N'MissingCount') THEN r.ReceivedOn END DESC,
            r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 4   -- lookups
    BEGIN
        DECLARE @OwnerType tinyint, @OwnerDioceseId int, @OwnerCongregationId int, @OwnerProvinceId int;
        SELECT @OwnerType = s.OwnerType, @OwnerDioceseId = s.OwnerDioceseId, @OwnerCongregationId = s.OwnerCongregationId, @OwnerProvinceId = s.OwnerProvinceId
        FROM Seminary.Seminary AS s WHERE s.Id = @SeminaryId;

        SELECT d.Id, d.Name, CAST(1 AS tinyint) AS SponsorType, CAST(CASE WHEN @OwnerType = 1 AND d.Id = @OwnerDioceseId THEN 1 ELSE 0 END AS bit) AS IsOwner,
               NULLIF(LEFT(CONCAT_WS(N', ', NULLIF(LTRIM(RTRIM(ISNULL(NULLIF(LTRIM(RTRIM(d.Phone)), N''), d.Mobile))), N''), NULLIF(LTRIM(RTRIM(d.Email)), N'')), 150), N'') AS Contact
        FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND ISNULL(d.IsClosed, 0) = 0
        UNION ALL
        SELECT c.Id, c.Name, CAST(2 AS tinyint), CAST(CASE WHEN @OwnerType = 2 AND c.Id = @OwnerCongregationId THEN 1 ELSE 0 END AS bit),
               NULLIF(LEFT(CONCAT_WS(N', ', NULLIF(LTRIM(RTRIM(p.ProvincialSuperior)), N''), NULLIF(LTRIM(RTRIM(p.Phone)), N''), NULLIF(LTRIM(RTRIM(p.Email)), N'')), 150), N'')
        FROM dbo.Congregation AS c
        LEFT JOIN dbo.CongregationProvince AS p ON @OwnerType = 2 AND c.Id = @OwnerCongregationId AND p.Id = @OwnerProvinceId AND p.CongregationId = c.Id AND p.IsDeleted = 0
        WHERE c.IsDeleted = 0 AND c.IsActive = 1 AND c.CongregationType = 1
        ORDER BY Name, Id;

        SELECT s.Id, LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')) AS Name
        FROM Seminary.Staff AS s JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.IsFormator = 1 AND (s.EndDate IS NULL OR s.EndDate >= @Today)
        ORDER BY ua.LastName, ua.FirstName, s.Id;

        SELECT y.Id, y.Name, y.StageId FROM Seminary.YearLevel AS y WHERE y.SeminaryId = @SeminaryId AND y.IsActive = 1 ORDER BY y.SortOrder, y.Id;

        SELECT TOP (1) ay.Name FROM Seminary.AcademicYear AS ay WHERE ay.SeminaryId = @SeminaryId AND ay.IsCurrent = 1;

        SELECT co.Id, co.Name FROM dbo.Country AS co WHERE co.IsActive = 1 ORDER BY co.Name, co.Id;

        SELECT st.Id, st.CountryId, st.Name FROM dbo.State AS st WHERE st.IsActive = 1 ORDER BY st.Name, st.Id;
    END
    ELSE IF @ActionId = 5   -- duplicates
    BEGIN
        SELECT CAST(1 AS tinyint) AS Kind, m.Id, LTRIM(m.FirstName + N' ' + m.LastName) AS Name, m.DateOfBirth, m.Email, sy.Name + N' Â· ' + m.SeminarianNumber AS Detail
        FROM Seminary.Seminarian AS m JOIN Seminary.Seminary AS sy ON sy.Id = m.SeminaryId
        WHERE m.IsDeleted = 0 AND ((m.FirstName = @FirstName AND m.LastName = @LastName AND m.DateOfBirth = @DateOfBirth) OR (@Email IS NOT NULL AND m.Email = @Email))
        UNION ALL
        SELECT CAST(2 AS tinyint), a.Id, LTRIM(a.FirstName + N' ' + a.LastName), a.DateOfBirth, a.Email, sy.Name + N' Â· ' + a.ApplicationNumber
        FROM Seminary.Application AS a JOIN Seminary.Seminary AS sy ON sy.Id = a.SeminaryId
        WHERE a.IsDeleted = 0 AND ((a.FirstName = @FirstName AND a.LastName = @LastName AND a.DateOfBirth = @DateOfBirth) OR (@Email IS NOT NULL AND a.Email = @Email));
    END
    ELSE IF @ActionId IN (6, 7)   -- checklist item / attach document
    BEGIN
        DECLARE @AppId int, @AppStatus tinyint, @ItemConfidential bit, @Label nvarchar(150);
        SELECT @AppId = a.Id, @AppStatus = a.Status, @ItemConfidential = m.IsConfidential, @Label = m.Value
        FROM Seminary.ApplicationItem AS i
        JOIN Seminary.Application AS a ON a.Id = i.ApplicationId AND a.SeminaryId = @SeminaryId AND a.IsDeleted = 0
        JOIN Seminary.MasterValue AS m ON m.Id = i.ChecklistItemId
        WHERE i.Id = @ItemId;

        IF @AppId IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @ItemConfidential = 1 AND @HasConfidential = 0
        BEGIN
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, N'Admissions', 1, @AppId, 6, N'Refused: ' + @Label + N' needs the Confidential Documents right.');
            SELECT -9 AS Result;
            RETURN;
        END

        IF @AppStatus IN (4, 5)
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        DECLARE @NewDocumentId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 6
                UPDATE Seminary.ApplicationItem
                SET Status = @Status, ReceivedOn = CASE WHEN @Status = 2 THEN ISNULL(ReceivedOn, @Today) END, ExpiresOn = @ExpiresOn, Note = @Note, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @ItemId;
            ELSE
            BEGIN
                DECLARE @Previous int = (SELECT DocumentId FROM Seminary.ApplicationItem WHERE Id = @ItemId);
                INSERT INTO Seminary.Document (SeminaryId, ApplicationId, RecordType, RecordId, DocumentName, StoredFileName, OriginalFileName, ContentType, FileSize, VersionNumber,
                                               PreviousDocumentId, IsConfidential, CreatedBy)
                SELECT @SeminaryId, @AppId, 1, @AppId, @Label, @StoredFileName, @OriginalFileName, @ContentType, @FileSize,
                       ISNULL((SELECT VersionNumber FROM Seminary.Document WHERE Id = @Previous), 0) + 1, @Previous, @ItemConfidential, @UserId;
                SET @NewDocumentId = SCOPE_IDENTITY();
                UPDATE Seminary.ApplicationItem
                SET DocumentId = @NewDocumentId, Status = 2, ReceivedOn = @Today, ExpiresOn = ISNULL(@ExpiresOn, ExpiresOn), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @ItemId;
            END

            DECLARE @NewStatus tinyint = CASE WHEN EXISTS (SELECT 1 FROM Seminary.ApplicationItem AS i JOIN Seminary.MasterValue AS m ON m.Id = i.ChecklistItemId
                                                           WHERE i.ApplicationId = @AppId AND i.Status = 1 AND m.IsRequired = 1) THEN 2 ELSE 3 END;
            UPDATE Seminary.Application SET Status = @NewStatus, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @AppId;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, N'Admissions', 1, @AppId, 2,
                    CASE WHEN @ActionId = 7 THEN @Label + N': document attached (' + @OriginalFileName + N').'
                         ELSE @Label + N': ' + CASE @Status WHEN 2 THEN N'Received' WHEN 3 THEN N'Waived' ELSE N'Missing' END + N'.' + ISNULL(N' Note: ' + @Note, N'') END);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT CASE WHEN @ActionId = 7 THEN @NewDocumentId ELSE @NewStatus END AS Result;
    END
    ELSE IF @ActionId = 8   -- get document
    BEGIN
        DECLARE @DocConfidential bit, @DocRecord int, @DocRecordType tinyint, @DocName nvarchar(200);
        SELECT @DocConfidential = d.IsConfidential, @DocRecord = d.RecordId, @DocRecordType = d.RecordType, @DocName = d.DocumentName
        FROM Seminary.Document AS d WHERE d.Id = @DocumentId AND d.SeminaryId = @SeminaryId AND d.IsDeleted = 0;

        IF @DocName IS NULL
            SELECT CAST(NULL AS nvarchar(260)) AS StoredFileName, CAST(NULL AS nvarchar(260)) AS OriginalFileName, CAST(NULL AS nvarchar(100)) AS ContentType, -6 AS Result;
        ELSE IF @DocConfidential = 1 AND @HasConfidential = 0
        BEGIN
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, N'Documents', @DocRecordType, @DocRecord, 6, N'Refused: ' + @DocName + N' needs the Confidential Documents right.');
            SELECT CAST(NULL AS nvarchar(260)) AS StoredFileName, CAST(NULL AS nvarchar(260)) AS OriginalFileName, CAST(NULL AS nvarchar(100)) AS ContentType, -9 AS Result;
        END
        ELSE
        BEGIN
            IF @DocConfidential = 1
                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
                VALUES (@SeminaryId, @UserId, N'Documents', @DocRecordType, @DocRecord, 5, N'Confidential document viewed: ' + @DocName + N'.');
            SELECT d.StoredFileName, d.OriginalFileName, d.ContentType, 1 AS Result FROM Seminary.Document AS d WHERE d.Id = @DocumentId;
        END
    END
    ELSE IF @ActionId = 9   -- accept
    BEGIN
        DECLARE @A TABLE (Status tinyint, FirstName nvarchar(100), MiddleName nvarchar(100), LastName nvarchar(100), DateOfBirth date, Email nvarchar(256), Mobile nvarchar(30),
                          SponsorType tinyint, SponsorDioceseId int, SponsorCongregationId int, SponsorProvinceId int, SponsorContact nvarchar(150), Path tinyint, PersonUserId int,
                          ReligiousPersonId int, ApplicationNumber nvarchar(20));
        INSERT INTO @A SELECT Status, FirstName, MiddleName, LastName, DateOfBirth, Email, Mobile, SponsorType, SponsorDioceseId, SponsorCongregationId, SponsorProvinceId, SponsorContact,
                              Path, PersonUserId, ReligiousPersonId, ApplicationNumber
                       FROM Seminary.Application WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM @A)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
        IF EXISTS (SELECT 1 FROM @A WHERE Status IN (4, 5))
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END
        IF NOT EXISTS (SELECT 1 FROM @A WHERE Status = 3)
        BEGIN
            SELECT -11 AS Result;
            RETURN;
        END

        DECLARE @SemNumber int, @SeminarianId int;
        DECLARE @ConsentSigned bit = CASE WHEN EXISTS (SELECT 1 FROM Seminary.ApplicationItem AS i JOIN Seminary.MasterValue AS m ON m.Id = i.ChecklistItemId
                                                      WHERE i.ApplicationId = @Id AND m.Code = N'CONSENT' AND i.Status = 2) THEN 1 ELSE 0 END;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.CodeCounter WITH (UPDLOCK, HOLDLOCK) SET @SemNumber = LastNumber = LastNumber + 1 WHERE SeminaryId = @SeminaryId AND CodeType = 1 AND CodeYear = 0;
            IF @SemNumber IS NULL
            BEGIN
                INSERT INTO Seminary.CodeCounter (SeminaryId, CodeType, CodeYear, LastNumber) VALUES (@SeminaryId, 1, 0, 1);
                SET @SemNumber = 1;
            END

            INSERT INTO Seminary.Seminarian (SeminaryId, SeminarianNumber, PersonUserId, ReligiousPersonId, FirstName, MiddleName, LastName, DateOfBirth, Email, Mobile, SponsorType,
                                             SponsorDioceseId, SponsorCongregationId, SponsorProvinceId, SponsorContactName, Path, EntryDate, CurrentStageId, CurrentYearLevelId, Status,
                                             ConsentStatus, ConsentSignedOn, CreatedBy)
            SELECT @SeminaryId, N'SEM-' + RIGHT(N'0000' + CAST(@SemNumber AS nvarchar(10)), 5), PersonUserId, ReligiousPersonId, FirstName, MiddleName, LastName, DateOfBirth, Email,
                   Mobile, SponsorType, SponsorDioceseId, SponsorCongregationId, SponsorProvinceId, SponsorContact, Path, @StartDate, @StageId, @YearLevelId, 1,
                   CASE WHEN @ConsentSigned = 1 THEN 1 ELSE 0 END, CASE WHEN @ConsentSigned = 1 THEN @Today END, @UserId
            FROM @A;
            SET @SeminarianId = SCOPE_IDENTITY();

            INSERT INTO Seminary.StageRecord (SeminarianId, StageId, YearLevelId, StartDate, Status, ApprovedBy, ApprovedAt, Reason, CreatedBy)
            SELECT @SeminarianId, @StageId, @YearLevelId, @StartDate, 2, @UserId, SYSUTCDATETIME(),
                   CASE WHEN @StageId NOT IN (1, 5) THEN (SELECT StartStageReason FROM Seminary.Application WHERE Id = @Id) END, @UserId;

            INSERT INTO Seminary.SeminarianYearLevel (SeminarianId, AcademicYearId, YearLevelId, CreatedBy)
            SELECT @SeminarianId, ay.Id, @YearLevelId, @UserId FROM Seminary.AcademicYear AS ay WHERE ay.SeminaryId = @SeminaryId AND ay.IsCurrent = 1 AND @YearLevelId IS NOT NULL;

            IF @FormatorStaffId IS NOT NULL AND EXISTS (SELECT 1 FROM Seminary.Staff WHERE Id = @FormatorStaffId AND SeminaryId = @SeminaryId AND IsFormator = 1 AND IsDeleted = 0)
                INSERT INTO Seminary.FormatorAssignment (SeminarianId, StaffId, FromDate, CreatedBy) VALUES (@SeminarianId, @FormatorStaffId, @StartDate, @UserId);

            UPDATE Seminary.Document SET SeminarianId = @SeminarianId, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE ApplicationId = @Id;
            UPDATE Seminary.Application SET Status = 4, SeminarianId = @SeminarianId, DecidedBy = @UserId, DecidedAt = SYSUTCDATETIME(), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Admissions', 1, @Id, 8, N'Accepted; the seminarian record was created and starts on ' + CONVERT(nvarchar(10), @StartDate, 23) + N'.'),
                   (@SeminaryId, @UserId, 2, N'Seminarians', 2, @SeminarianId, 1, N'Admitted from ' + (SELECT ApplicationNumber FROM @A) + N'.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @SeminarianId AS Result;
    END
    ELSE IF @ActionId = 10  -- return
    BEGIN
        DECLARE @Current tinyint = (SELECT Status FROM Seminary.Application WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0);
        IF @Current IS NULL
            SELECT -6 AS Result;
        ELSE IF @Current IN (4, 5)
            SELECT -10 AS Result;
        ELSE
        BEGIN
            UPDATE Seminary.Application SET Status = 5, ReturnReason = @Reason, DecidedBy = @UserId, DecidedAt = SYSUTCDATETIME(), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Admissions', 1, @Id, 8, N'Returned to the sponsor: ' + @Reason);
            SELECT 1 AS Result;
        END
    END
    ELSE IF @ActionId = 11  -- update an open application (Edit Application)
    BEGIN
        DECLARE @EditStatus tinyint = (SELECT Status FROM Seminary.Application WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0);
        DECLARE @EditAge int = DATEDIFF(YEAR, @DateOfBirth, @Today) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, @DateOfBirth, @Today), @DateOfBirth) > @Today THEN 1 ELSE 0 END;
        DECLARE @EditState nvarchar(100) = NULL;
        IF @EditStatus IS NULL
        BEGIN
            SELECT -6 AS Result;    -- not found in the caller's seminary
            RETURN;
        END
        IF @EditStatus IN (4, 5)
        BEGIN
            SELECT -10 AS Result;   -- Accepted or Returned: closed
            RETURN;
        END
        IF @StateId IS NOT NULL
        BEGIN
            SELECT @EditState = st.Name FROM dbo.State AS st WHERE st.Id = @StateId AND st.CountryId = @CountryId AND st.IsActive = 1;
            IF @EditState IS NULL
            BEGIN
                SELECT -12 AS Result;   -- the state is not an active state of the country: nothing saved
                RETURN;
            END
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Application
            SET FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName, DateOfBirth = @DateOfBirth, Email = @Email, Mobile = @Mobile, AddressLine = @AddressLine,
                City = @City, StateName = ISNULL(@EditState, @StateName), StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, HomeParish = @HomeParish,
                SponsorType = @SponsorType, SponsorDioceseId = CASE WHEN @SponsorType = 1 THEN @SponsorId END, SponsorCongregationId = CASE WHEN @SponsorType = 2 THEN @SponsorId END,
                SponsorContact = @SponsorContact, StartYear = @StartYear, IntendedStageId = CASE WHEN @Path = 1 THEN 5 ELSE ISNULL(@StageId, 1) END, StartStageReason = @StartStageReason,
                Path = @Path, PriorFormation = @PriorFormation, EducationJson = @EducationJson,
                GuardianName = CASE WHEN @EditAge < 18 THEN @GuardianName END, GuardianEmail = CASE WHEN @EditAge < 18 THEN @GuardianEmail END,
                GuardianPhone = CASE WHEN @EditAge < 18 THEN @GuardianPhone END,
                ParishCity = @ParishCity, ParishPastor = @ParishPastor, ParishPhone = @ParishPhone, FatherName = @FatherName, FatherOccupation = @FatherOccupation, FatherPhone = @FatherPhone,
                FatherEmail = @FatherEmail, MotherName = @MotherName, MotherOccupation = @MotherOccupation, MotherPhone = @MotherPhone, MotherEmail = @MotherEmail,
                IsUsCitizen = @IsUsCitizen, OriginCountryId = CASE WHEN @IsUsCitizen = 0 THEN @OriginCountryId END, Ethnicity = @Ethnicity,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, N'Admissions', 1, @Id, 2, N'Application details updated.');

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
