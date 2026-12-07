-- Seminary Portal, module 3 (Admissions): the applications of a seminary, their checklist and papers, the duplicate check, Accept (the seminarian record is created) and Return.
-- URD sections 7.3, 8.3, 9.2, 10.1; Fields and Pages section 2. Depends on 612 to 628 and on dbo.Diocese, dbo.Congregation (read only). Safe to run more than once.
-- Run against optionccom_parish with sqlcmd -C -I -b. Every object is in the Seminary schema. The caller's seminary (@SeminaryId) and account (@UserId, a Seminary.UserAccount id)
-- come from the token; the API checks the menu right (feature 2) and, for Accept and Return, the Formation Decisions group. Every change writes a Seminary.AuditLog row
-- (RecordType 1 Application, RecordId = the application): those rows are the activity of the application.
--
-- Seminary.usp_Application_Manage, @ActionId in order with no gap:
--   1 = add (One)            a paper application (Source 2): number APP-{year}-{00000} from Seminary.CodeCounter (CodeType 2), status 1 New, a checklist row (status 1 Missing) for every
--                             active admissions checklist item of the seminary; the guardian is kept only for an applicant under 18. Returns Result: the new id.
--   2 = get (Two)            result 1 the application with SponsorName, Age, IsMinor, CanDecide (the caller is an Admin with Formation Decisions) and CanSeeRestricted (the caller holds
--                             the Confidential Documents right); result 2 the checklist; result 3 the activity (the audit rows of the application, newest first).
--   3 = list (Three)         one page of the applications (@Status filter, NULL for all; search on name and number); sort ReceivedOn (default, newest first), Applicant, Status with Id
--                             as tie-breaker; result 2 TotalCount.
--   4 = lookups (Four)       result 1 the sponsors (dioceses not deleted or closed: SponsorType 1; men's congregations that are active: SponsorType 2), result 2 the Formators whose
--                             access has not ended, result 3 the active year levels, result 4 the current academic year (Name).
--   5 = duplicates (Five)    the seminarians and applications of any seminary with the same first name, last name and date of birth, or the same e-mail: Kind 1 Seminarian, 2 Application.
--   6 = checklist item (Six) sets the status (1 Missing, 2 Received, 3 Waived), note and expiry of one checklist row; the application becomes 2 Missing Items while a required row is
--                             missing, otherwise 3 Ready. Returns Result: the new application status, -6 not found, -9 confidential item without the right (refusal audited),
--                             -10 the application is closed (Accepted or Returned).
--   7 = attach document (Seven) a new Seminary.Document version for one checklist row (the file is saved by the API under Doc_BasePath first): the row becomes Received.
--                             Returns Result: the new document id, -6, -9, -10.
--   8 = get document (Eight) one document of the seminary for a download: StoredFileName, OriginalFileName, ContentType and Result 1; Result -9 for a confidential document without the
--                             right (refusal audited) or -6. Every view of a confidential document is audited (Action 5).
--   9 = accept (Nine)        a Ready application: the Seminary.Seminarian (number SEM-{00000}, CodeType 1), the current stage record, the year level of the current academic year, the
--                             Formator assignment, the papers moved to the seminarian and the consent status (the CONSENT checklist row received = signed). Returns Result: the new
--                             seminarian id, -6, -10, -11 not Ready.
--  10 = return (Ten)         an open application goes back to the sponsor with a reason. Returns Result: 1, -6, -10.
--   Any other @ActionId: THROW 50001.
-- Indexes relied on: UX_Application_Number, IX_Application_List, IX_Application_Identity, IX_Seminarian_Identity, UX_ApplicationItem_Item, IX_Document_Application, PK_CodeCounter,
-- IX_AuditLog_Record, IX_MasterValue_Order, IX_Staff_Seminary, IX_YearLevel_Order, UX_AcademicYear_Current.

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

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.CodeCounter WITH (UPDLOCK, HOLDLOCK) SET @Number = LastNumber = LastNumber + 1 WHERE SeminaryId = @SeminaryId AND CodeType = 2 AND CodeYear = @Year;
            IF @Number IS NULL
            BEGIN
                INSERT INTO Seminary.CodeCounter (SeminaryId, CodeType, CodeYear, LastNumber) VALUES (@SeminaryId, 2, @Year, 1);
                SET @Number = 1;
            END

            INSERT INTO Seminary.Application (SeminaryId, ApplicationNumber, Source, FirstName, MiddleName, LastName, DateOfBirth, Email, Mobile, AddressLine, City, StateName, HomeParish,
                                              SponsorType, SponsorDioceseId, SponsorCongregationId, SponsorContact, StartYear, IntendedStageId, StartStageReason, Path, PriorFormation,
                                              EducationJson, GuardianName, GuardianEmail, GuardianPhone, ApplicationDate, Status, CreatedBy)
            VALUES (@SeminaryId, N'APP-' + CAST(@Year AS nvarchar(4)) + N'-' + RIGHT(N'0000' + CAST(@Number AS nvarchar(10)), 5), 2, @FirstName, @MiddleName, @LastName, @DateOfBirth,
                    @Email, @Mobile, @AddressLine, @City, @StateName, @HomeParish, @SponsorType, CASE WHEN @SponsorType = 1 THEN @SponsorId END,
                    CASE WHEN @SponsorType = 2 THEN @SponsorId END, @SponsorContact, @StartYear, CASE WHEN @Path = 1 THEN 5 ELSE ISNULL(@StageId, 1) END, @StartStageReason, @Path,
                    @PriorFormation, @EducationJson, CASE WHEN @Age < 18 THEN @GuardianName END, CASE WHEN @Age < 18 THEN @GuardianEmail END,
                    CASE WHEN @Age < 18 THEN @GuardianPhone END, @Today, 1, @UserId);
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
               a.HomeParish, a.SponsorType, ISNULL(a.SponsorDioceseId, a.SponsorCongregationId) AS SponsorId, ISNULL(d.Name, c.Name) AS SponsorName, a.SponsorContact, a.StartYear,
               a.IntendedStageId, a.StartStageReason, a.Path, a.PriorFormation, a.EducationJson, a.GuardianName, a.GuardianEmail, a.GuardianPhone, a.ApplicationDate, a.Status,
               a.ReturnReason, a.SeminarianId,
               DATEDIFF(YEAR, a.DateOfBirth, @Today) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, a.DateOfBirth, @Today), a.DateOfBirth) > @Today THEN 1 ELSE 0 END AS Age,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Seminary.Staff AS s WHERE s.UserId = @UserId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsAdmin = 1
                                      AND s.HasFormationDecisions = 1) THEN 1 ELSE 0 END AS bit) AS CanDecide,
               @HasConfidential AS CanSeeRestricted
        FROM Seminary.Application AS a
        LEFT JOIN dbo.Diocese AS d ON d.Id = a.SponsorDioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = a.SponsorCongregationId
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
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'ReceivedOn') NOT IN (N'Applicant', N'Status') THEN r.ReceivedOn END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'ReceivedOn') NOT IN (N'Applicant', N'Status') THEN r.ReceivedOn END DESC,
            r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 4   -- lookups
    BEGIN
        SELECT d.Id, d.Name, CAST(1 AS tinyint) AS SponsorType FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND ISNULL(d.IsClosed, 0) = 0
        UNION ALL
        SELECT c.Id, c.Name, CAST(2 AS tinyint) FROM dbo.Congregation AS c WHERE c.IsDeleted = 0 AND c.IsActive = 1 AND c.CongregationType = 1
        ORDER BY Name, Id;

        SELECT s.Id, LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')) AS Name
        FROM Seminary.Staff AS s JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.IsFormator = 1 AND (s.EndDate IS NULL OR s.EndDate >= @Today)
        ORDER BY ua.LastName, ua.FirstName, s.Id;

        SELECT y.Id, y.Name, y.StageId FROM Seminary.YearLevel AS y WHERE y.SeminaryId = @SeminaryId AND y.IsActive = 1 ORDER BY y.SortOrder, y.Id;

        SELECT TOP (1) ay.Name FROM Seminary.AcademicYear AS ay WHERE ay.SeminaryId = @SeminaryId AND ay.IsCurrent = 1;
    END
    ELSE IF @ActionId = 5   -- duplicates
    BEGIN
        SELECT CAST(1 AS tinyint) AS Kind, m.Id, LTRIM(m.FirstName + N' ' + m.LastName) AS Name, m.DateOfBirth, m.Email, sy.Name + N' · ' + m.SeminarianNumber AS Detail
        FROM Seminary.Seminarian AS m JOIN Seminary.Seminary AS sy ON sy.Id = m.SeminaryId
        WHERE m.IsDeleted = 0 AND ((m.FirstName = @FirstName AND m.LastName = @LastName AND m.DateOfBirth = @DateOfBirth) OR (@Email IS NOT NULL AND m.Email = @Email))
        UNION ALL
        SELECT CAST(2 AS tinyint), a.Id, LTRIM(a.FirstName + N' ' + a.LastName), a.DateOfBirth, a.Email, sy.Name + N' · ' + a.ApplicationNumber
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
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
