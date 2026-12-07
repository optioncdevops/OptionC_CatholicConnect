-- Seminary Portal, module 4 (Seminarians): the list of seminarians, the profile, the lists of the Change Status form, Change Status (leave, return, withdrawal, dismissal, readmission,
-- Minor Seminary transition) and the download of a paper of the profile. URD sections 5, 7.4, 7.5, 8.5, 8.8, 9.2, 10.1; Fields and Pages sections 1 and 3.
-- Depends on 612 to 629 and on dbo.Diocese, dbo.Congregation (read only). Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b. Every object is in the Seminary schema.
-- The caller's seminary (@SeminaryId) and account (@UserId, a Seminary.UserAccount id) come from the token; the API checks the menu right (feature 3) and, for Change Status, the Formation
-- Decisions group (checked again here).
--
-- Who sees whom (URD 4.1): an Admin sees every seminarian of the seminary in full; a Formator sees his assigned seminarians (open Seminary.FormatorAssignment) in full; Faculty see every
-- seminarian as a summary (personal summary, current stage, academics). Access: 1 Full, 2 Summary, 0 None (the request is refused and audited).
--
-- Seminary.usp_Seminarian_Manage, @ActionId in order with no gap:
--   1 = list (One)            one page of the seminarians the caller may see (@Status and @StageId filters, NULL for all; search on name and number); sort Name (default), Stage, Status,
--                              EntryDate with Id as tie-breaker; result 2 TotalCount.
--   2 = get (Two)             result 1 the profile with Access (empty when the seminarian is not in the seminary; 0: only Access is returned, and the refusal is audited); result 2 the stage history (Summary: the current stage only);
--                              result 3 the papers (latest version of each, Full only); result 4 the history (the audit rows of the seminarian, Full only); result 5 the Minor Seminary transition.
--   3 = lookups (Three)       result 1 the stages, result 2 the active year levels, result 3 the Formators, result 4 the status change reasons with the change types they apply to, result 5 the
--                              other active seminaries (Minor Seminary transition).
--   4 = change status (Four)  @ChangeType 1 Leave Of Absence, 2 Return From Leave, 3 Withdrawal, 4 Dismissal, 5 Readmission, 6 Minor Seminary Transition. Allowed: Active -> 1, 3, 4 and 6 (Minor
--                              Seminary Pathway only); On Leave -> 2, 3, 4; Withdrawn or Dismissed -> 5. A leave waits for the sponsor's approval (SponsorApproval 1) and the sponsor is notified
--                              (SponsorNotifiedAt); a return adds the days of leave to PausedDays of the current stage; a withdrawal, dismissal or transition closes the current stage and the
--                              Formator assignment; a readmission opens the stage again. Returns Result: 1, -6 not found, -12 the change is not possible now, -13 the date is before the start of
--                              the leave or stage, -14 the reason is not offered for this change, -15 the caller is not an Admin with Formation Decisions.
--   5 = get document (Five)   one paper of a seminarian the caller sees in full: StoredFileName, OriginalFileName, ContentType and Result 1; Result -6 not found, -9 confidential without the
--                              right or no full access (refusal audited). Every view of a confidential paper is audited (Action 5).
--   Any other @ActionId: THROW 50001.
-- Indexes relied on: IX_Seminarian_List, IX_Seminarian_Stage, UX_FormatorAssignment_Current, IX_FormatorAssignment_Staff, UX_StageRecord_Current, IX_StageRecord_Seminarian,
-- IX_StatusChange_OpenLeave, IX_Document_Seminarian, IX_AuditLog_Record, IX_MinorTransition_Seminarian, IX_Staff_Seminary, IX_MasterValue_Order, IX_YearLevel_Order.

CREATE OR ALTER PROCEDURE Seminary.usp_Seminarian_Manage
    @ActionId           int,
    @UserId             int            = NULL,
    @SeminaryId         int            = NULL,
    @Id                 int            = NULL,
    @DocumentId         int            = NULL,
    @Status             tinyint        = NULL,
    @StageId            tinyint        = NULL,
    @ChangeType         tinyint        = NULL,
    @EffectiveDate      date           = NULL,
    @ExpectedReturnDate date           = NULL,
    @ReasonId           int            = NULL,
    @Summary            nvarchar(1000) = NULL,
    @ToSeminaryId       int            = NULL,
    @ToSeminaryName     nvarchar(200)  = NULL,
    @IsCompleted        bit            = NULL,
    @Recommendation     nvarchar(1000) = NULL,
    @NewPath            tinyint        = NULL,
    @NotContinuedReason nvarchar(500)  = NULL,
    @PageNumber         int            = 1,
    @PageSize           int            = 20,
    @Search             nvarchar(100)  = NULL,
    @SortBy             nvarchar(50)   = NULL,
    @SortDescending     bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @StaffId int, @IsAdmin bit = 0, @IsFormator bit = 0, @IsFaculty bit = 0, @HasDecisions bit = 0, @HasConfidential bit = 0;
    SELECT TOP (1) @StaffId = s.Id, @IsAdmin = s.IsAdmin, @IsFormator = s.IsFormator, @IsFaculty = s.IsFaculty, @HasDecisions = CASE WHEN s.IsAdmin = 1 THEN s.HasFormationDecisions ELSE 0 END,
                   @HasConfidential = s.HasConfidentialDocuments
    FROM Seminary.Staff AS s
    WHERE s.UserId = @UserId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today);

    IF @ActionId = 1        -- list
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Rows TABLE (Id int PRIMARY KEY, SeminarianNumber nvarchar(20), Name nvarchar(201), SponsorName nvarchar(200), SponsorType tinyint, Path tinyint, StageId tinyint,
                             StageName nvarchar(60), YearLevel nvarchar(60), FormatorName nvarchar(201), Status tinyint, LeaveAwaitingSponsor bit, EntryDate date, Access tinyint);

        INSERT INTO @Rows
        SELECT m.Id, m.SeminarianNumber, LTRIM(m.FirstName + N' ' + m.LastName), ISNULL(d.Name, c.Name), m.SponsorType, m.Path, m.CurrentStageId, st.Name, y.Name,
               LTRIM(fu.FirstName + N' ' + ISNULL(fu.LastName, N'')), m.Status,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Seminary.StatusChange AS sc WHERE sc.SeminarianId = m.Id AND sc.ChangeType = 1 AND sc.ActualReturnDate IS NULL AND sc.SponsorApproval = 1)
                         THEN 1 ELSE 0 END AS bit),
               m.EntryDate,
               CASE WHEN @IsAdmin = 1 THEN 1 WHEN @IsFormator = 1 AND fa.StaffId = @StaffId THEN 1 WHEN @IsFaculty = 1 THEN 2 ELSE 0 END
        FROM Seminary.Seminarian AS m
        LEFT JOIN dbo.Diocese AS d ON d.Id = m.SponsorDioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = m.SponsorCongregationId
        LEFT JOIN Seminary.Stage AS st ON st.Id = m.CurrentStageId
        LEFT JOIN Seminary.YearLevel AS y ON y.Id = m.CurrentYearLevelId
        LEFT JOIN Seminary.FormatorAssignment AS fa ON fa.SeminarianId = m.Id AND fa.ToDate IS NULL
        LEFT JOIN Seminary.Staff AS fs ON fs.Id = fa.StaffId
        LEFT JOIN Seminary.UserAccount AS fu ON fu.Id = fs.UserId
        WHERE m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND @StaffId IS NOT NULL
          AND (@Status IS NULL OR m.Status = @Status) AND (@StageId IS NULL OR m.CurrentStageId = @StageId)
          AND (@Like IS NULL OR m.FirstName LIKE @Like OR m.LastName LIKE @Like OR m.SeminarianNumber LIKE @Like);

        DELETE FROM @Rows WHERE Access = 0;

        SELECT r.Id, r.SeminarianNumber, r.Name, r.SponsorName, r.SponsorType, r.Path, r.StageId, r.StageName, r.YearLevel, r.FormatorName, r.Status, r.LeaveAwaitingSponsor, r.EntryDate, r.Access
        FROM @Rows AS r
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Stage' THEN r.StageId END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Stage' THEN r.StageId END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Status' THEN r.Status END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Status' THEN r.Status END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'EntryDate' THEN r.EntryDate END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'EntryDate' THEN r.EntryDate END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'Name') NOT IN (N'Stage', N'Status', N'EntryDate') THEN r.Name END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'Name') NOT IN (N'Stage', N'Status', N'EntryDate') THEN r.Name END DESC,
            r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId IN (2, 5)   -- get / get document: the caller's access to the seminarian
    BEGIN
        DECLARE @Name nvarchar(201), @Access tinyint;
        SELECT @Name = LTRIM(m.FirstName + N' ' + m.LastName),
               @Access = CASE WHEN @StaffId IS NULL THEN 0 WHEN @IsAdmin = 1 THEN 1
                              WHEN @IsFormator = 1 AND EXISTS (SELECT 1 FROM Seminary.FormatorAssignment AS fa WHERE fa.SeminarianId = m.Id AND fa.StaffId = @StaffId AND fa.ToDate IS NULL) THEN 1
                              WHEN @IsFaculty = 1 THEN 2 ELSE 0 END
        FROM Seminary.Seminarian AS m
        WHERE m.Id = @Id AND m.SeminaryId = @SeminaryId AND m.IsDeleted = 0;

        IF @ActionId = 2
        BEGIN
            IF @Name IS NULL
            BEGIN
                SELECT CAST(NULL AS tinyint) AS Access WHERE 1 = 0;   -- an empty result set: not found
                RETURN;
            END

            IF @Access = 0
            BEGIN
                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
                VALUES (@SeminaryId, @UserId, N'Seminarians', 2, @Id, 6, N'Refused: the profile of ' + @Name + N' is outside the user''s seminarians.');
                SELECT CAST(0 AS tinyint) AS Access;
                RETURN;
            END

            DECLARE @Full bit = CASE WHEN @Access = 1 THEN 1 ELSE 0 END;

            SELECT m.Id, m.SeminarianNumber, m.FirstName, m.MiddleName, m.LastName, m.ReligiousName, m.DateOfBirth, m.Email, CASE WHEN @Full = 1 THEN m.Mobile END AS Mobile,
                   DATEDIFF(YEAR, m.DateOfBirth, @Today) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, m.DateOfBirth, @Today), m.DateOfBirth) > @Today THEN 1 ELSE 0 END AS Age,
                   m.Path, m.CurrentStageId AS StageId, st.Name AS StageName, m.CurrentYearLevelId AS YearLevelId, y.Name AS YearLevel, m.Status, m.EntryDate, m.IsProfessedReligious,
                   m.SponsorType, ISNULL(d.Name, c.Name) AS SponsorName, m.SponsorContactName AS SponsorContact,
                   LTRIM(fu.FirstName + N' ' + ISNULL(fu.LastName, N'')) AS FormatorName,
                   CASE WHEN @Full = 1 THEN sd.DirectorName END AS SpiritualDirector, CASE WHEN @Full = 1 THEN sd.FromDate END AS SpiritualDirectorFrom,
                   CASE WHEN @Full = 1 THEN a.AddressLine END AS AddressLine, CASE WHEN @Full = 1 THEN a.City END AS City, CASE WHEN @Full = 1 THEN a.StateName END AS StateName,
                   a.HomeParish, CASE WHEN @Full = 1 THEN a.GuardianName END AS GuardianName, CASE WHEN @Full = 1 THEN a.GuardianEmail END AS GuardianEmail,
                   CASE WHEN @Full = 1 THEN a.GuardianPhone END AS GuardianPhone,
                   m.ConsentStatus, m.ConsentSignedOn, m.ConsentRevokedOn,
                   lv.EffectiveDate AS LeaveStart, lv.ExpectedReturnDate AS LeaveExpectedReturn, lv.SponsorApproval AS LeaveSponsorApproval,
                   CASE WHEN sr.StartDate IS NULL THEN NULL
                        ELSE DATEDIFF(DAY, sr.StartDate, @Today) - sr.PausedDays - CASE WHEN lv.EffectiveDate IS NULL OR lv.EffectiveDate > @Today THEN 0 ELSE DATEDIFF(DAY, lv.EffectiveDate, @Today) END END AS DaysInStage,
                   @Access AS Access,
                   CAST(CASE WHEN @Full = 1 AND @HasDecisions = 1 THEN 1 ELSE 0 END AS bit) AS CanChangeStatus,
                   @HasConfidential AS CanSeeRestricted
            FROM Seminary.Seminarian AS m
            LEFT JOIN dbo.Diocese AS d ON d.Id = m.SponsorDioceseId
            LEFT JOIN dbo.Congregation AS c ON c.Id = m.SponsorCongregationId
            LEFT JOIN Seminary.Stage AS st ON st.Id = m.CurrentStageId
            LEFT JOIN Seminary.YearLevel AS y ON y.Id = m.CurrentYearLevelId
            LEFT JOIN Seminary.FormatorAssignment AS fa ON fa.SeminarianId = m.Id AND fa.ToDate IS NULL
            LEFT JOIN Seminary.Staff AS fs ON fs.Id = fa.StaffId
            LEFT JOIN Seminary.UserAccount AS fu ON fu.Id = fs.UserId
            LEFT JOIN Seminary.StageRecord AS sr ON sr.SeminarianId = m.Id AND sr.Status = 2
            OUTER APPLY (SELECT TOP (1) x.DirectorName, x.FromDate FROM Seminary.SpiritualDirector AS x WHERE x.SeminarianId = m.Id AND x.ToDate IS NULL ORDER BY x.FromDate DESC, x.Id DESC) AS sd
            OUTER APPLY (SELECT TOP (1) x.AddressLine, x.City, x.StateName, x.HomeParish, x.GuardianName, x.GuardianEmail, x.GuardianPhone
                         FROM Seminary.Application AS x WHERE x.SeminarianId = m.Id AND x.IsDeleted = 0 ORDER BY x.Id DESC) AS a
            OUTER APPLY (SELECT TOP (1) x.EffectiveDate, x.ExpectedReturnDate, x.SponsorApproval
                         FROM Seminary.StatusChange AS x WHERE x.SeminarianId = m.Id AND x.ChangeType = 1 AND x.ActualReturnDate IS NULL ORDER BY x.EffectiveDate DESC, x.Id DESC) AS lv
            WHERE m.Id = @Id;

            SELECT sr.Id, sr.StageId, st.Name AS StageName, y.Name AS YearLevel, sr.StartDate, sr.EndDate, sr.Status, sr.PausedDays, sr.IsSkip, CASE WHEN @Full = 1 THEN sr.Reason END AS Reason,
                   CASE WHEN sr.StartDate IS NULL THEN 0 ELSE DATEDIFF(DAY, sr.StartDate, ISNULL(sr.EndDate, @Today)) - sr.PausedDays END AS Days
            FROM Seminary.StageRecord AS sr
            JOIN Seminary.Stage AS st ON st.Id = sr.StageId
            LEFT JOIN Seminary.YearLevel AS y ON y.Id = sr.YearLevelId
            WHERE sr.SeminarianId = @Id AND sr.Status IN (2, 3) AND (@Full = 1 OR sr.Status = 2)
            ORDER BY sr.StartDate, sr.Id;

            SELECT doc.Id, doc.DocumentName, doc.OriginalFileName AS FileName, doc.VersionNumber, doc.IsConfidential, doc.VerificationStatus, doc.CreatedAt AS UploadedAt
            FROM Seminary.Document AS doc
            WHERE doc.SeminarianId = @Id AND doc.SeminaryId = @SeminaryId AND doc.IsDeleted = 0 AND @Full = 1
              AND NOT EXISTS (SELECT 1 FROM Seminary.Document AS newer WHERE newer.PreviousDocumentId = doc.Id AND newer.IsDeleted = 0)
            ORDER BY doc.DocumentName, doc.Id;

            SELECT l.CreatedAt AS At, LTRIM(ISNULL(ua.FirstName, N'') + N' ' + ISNULL(ua.LastName, N'')) AS [By], l.Detail AS [Text]
            FROM Seminary.AuditLog AS l
            LEFT JOIN Seminary.UserAccount AS ua ON ua.Id = l.UserId
            WHERE l.RecordType = 2 AND l.RecordId = @Id AND l.SeminaryId = @SeminaryId AND @Full = 1
            ORDER BY l.Id DESC;

            SELECT TOP (1) t.TransitionDate, fsy.Name AS FromSeminary, ISNULL(tsy.Name, t.ToSeminaryName) AS ToSeminary, t.IsCompleted, t.CompletionDate, t.Recommendation, t.NewPath,
                   t.Outcome, t.NotContinuedReason
            FROM Seminary.MinorTransition AS t
            JOIN Seminary.Seminary AS fsy ON fsy.Id = t.FromSeminaryId
            LEFT JOIN Seminary.Seminary AS tsy ON tsy.Id = t.ToSeminaryId
            WHERE t.SeminarianId = @Id
            ORDER BY t.TransitionDate DESC, t.Id DESC;
        END
        ELSE   -- 5: get document
        BEGIN
            DECLARE @DocConfidential bit, @DocName nvarchar(200);
            SELECT @DocConfidential = d.IsConfidential, @DocName = d.DocumentName
            FROM Seminary.Document AS d WHERE d.Id = @DocumentId AND d.SeminarianId = @Id AND d.SeminaryId = @SeminaryId AND d.IsDeleted = 0;

            IF @Name IS NULL OR @DocName IS NULL
                SELECT CAST(NULL AS nvarchar(260)) AS StoredFileName, CAST(NULL AS nvarchar(260)) AS OriginalFileName, CAST(NULL AS nvarchar(100)) AS ContentType, -6 AS Result;
            ELSE IF @Access <> 1 OR (@DocConfidential = 1 AND @HasConfidential = 0)
            BEGIN
                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
                VALUES (@SeminaryId, @UserId, N'Seminarians', 2, @Id, 6,
                        N'Refused: ' + @DocName + CASE WHEN @Access <> 1 THEN N' of a seminarian outside the user''s seminarians.' ELSE N' needs the Confidential Documents right.' END);
                SELECT CAST(NULL AS nvarchar(260)) AS StoredFileName, CAST(NULL AS nvarchar(260)) AS OriginalFileName, CAST(NULL AS nvarchar(100)) AS ContentType, -9 AS Result;
            END
            ELSE
            BEGIN
                IF @DocConfidential = 1
                    INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
                    VALUES (@SeminaryId, @UserId, N'Seminarians', 2, @Id, 5, N'Confidential document viewed: ' + @DocName + N'.');
                SELECT d.StoredFileName, d.OriginalFileName, d.ContentType, 1 AS Result FROM Seminary.Document AS d WHERE d.Id = @DocumentId;
            END
        END
    END
    ELSE IF @ActionId = 3   -- lookups
    BEGIN
        SELECT s.Id, s.Name FROM Seminary.Stage AS s WHERE s.IsActive = 1 ORDER BY s.SortOrder, s.Id;

        SELECT y.Id, y.Name, y.StageId FROM Seminary.YearLevel AS y WHERE y.SeminaryId = @SeminaryId AND y.IsActive = 1 ORDER BY y.SortOrder, y.Id;

        SELECT s.Id, LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')) AS Name
        FROM Seminary.Staff AS s JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.IsFormator = 1 AND (s.EndDate IS NULL OR s.EndDate >= @Today)
        ORDER BY ua.LastName, ua.FirstName, s.Id;

        SELECT m.Id, m.Value AS Name, m.AppliesTo
        FROM Seminary.MasterValue AS m
        WHERE m.SeminaryId = @SeminaryId AND m.MasterType = 3 AND m.IsActive = 1
        ORDER BY m.SortOrder, m.Id;

        SELECT s.Id, s.Name FROM Seminary.Seminary AS s WHERE s.Id <> @SeminaryId AND s.IsActive = 1 AND s.IsDeleted = 0 ORDER BY s.Name, s.Id;
    END
    ELSE IF @ActionId = 4   -- change status
    BEGIN
        IF @IsAdmin = 0 OR @HasDecisions = 0
        BEGIN
            SELECT -15 AS Result;
            RETURN;
        END

        DECLARE @Current tinyint, @Stage tinyint, @YearLevel int, @Who nvarchar(201);
        SELECT @Current = m.Status, @Stage = m.CurrentStageId, @YearLevel = m.CurrentYearLevelId, @Who = LTRIM(m.FirstName + N' ' + m.LastName)
        FROM Seminary.Seminarian AS m WHERE m.Id = @Id AND m.SeminaryId = @SeminaryId AND m.IsDeleted = 0;

        IF @Current IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF NOT ((@Current = 1 AND (@ChangeType IN (1, 3, 4) OR (@ChangeType = 6 AND @Stage = 5)))
             OR (@Current = 2 AND @ChangeType IN (2, 3, 4))
             OR (@Current IN (3, 4) AND @ChangeType = 5))
        BEGIN
            SELECT -12 AS Result;
            RETURN;
        END

        IF @ChangeType IN (1, 3, 4) AND NOT EXISTS (SELECT 1 FROM Seminary.MasterValue AS r
                                                    WHERE r.Id = @ReasonId AND r.SeminaryId = @SeminaryId AND r.MasterType = 3 AND r.IsActive = 1
                                                      AND (r.AppliesTo IS NULL OR N',' + REPLACE(r.AppliesTo, N' ', N'') + N',' LIKE N'%,' + CAST(@ChangeType AS nvarchar(2)) + N',%'))
        BEGIN
            SELECT -14 AS Result;
            RETURN;
        END

        DECLARE @StageRecordId int, @StageStart date, @LeaveId int, @LeaveStart date;
        SELECT @StageRecordId = sr.Id, @StageStart = sr.StartDate FROM Seminary.StageRecord AS sr WHERE sr.SeminarianId = @Id AND sr.Status = 2;
        SELECT TOP (1) @LeaveId = x.Id, @LeaveStart = x.EffectiveDate
        FROM Seminary.StatusChange AS x WHERE x.SeminarianId = @Id AND x.ChangeType = 1 AND x.ActualReturnDate IS NULL ORDER BY x.EffectiveDate DESC, x.Id DESC;

        IF (@ChangeType = 2 AND (@LeaveStart IS NULL OR @EffectiveDate < @LeaveStart))
           OR (@ChangeType IN (1, 3, 4, 6) AND @StageStart IS NOT NULL AND @EffectiveDate < @StageStart)
           OR (@ChangeType IN (3, 4) AND @LeaveStart IS NOT NULL AND @EffectiveDate < @LeaveStart)
           OR (@ChangeType = 1 AND (@ExpectedReturnDate IS NULL OR @ExpectedReturnDate < @EffectiveDate))
        BEGIN
            SELECT -13 AS Result;
            RETURN;
        END

        DECLARE @Text nvarchar(2000);
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ChangeType = 6
            BEGIN
                INSERT INTO Seminary.MinorTransition (SeminarianId, FromSeminaryId, ToSeminaryId, ToSeminaryName, TransitionDate, IsCompleted, CompletionDate, Recommendation, NewPath, Outcome,
                                                      NotContinuedReason, CreatedBy)
                VALUES (@Id, @SeminaryId, CASE WHEN @NotContinuedReason IS NULL THEN @ToSeminaryId END, CASE WHEN @NotContinuedReason IS NULL AND @ToSeminaryId IS NULL THEN @ToSeminaryName END,
                        @EffectiveDate, ISNULL(@IsCompleted, 0), CASE WHEN @IsCompleted = 1 THEN @EffectiveDate END, @Recommendation,
                        CASE WHEN @NotContinuedReason IS NULL THEN @NewPath END, CASE WHEN @NotContinuedReason IS NULL THEN 1 ELSE 2 END, @NotContinuedReason, @UserId);
                SET @Text = CASE WHEN @NotContinuedReason IS NULL
                                 THEN N'Minor Seminary Transition on ' + CONVERT(nvarchar(10), @EffectiveDate, 23) + N' to '
                                      + ISNULL((SELECT Name FROM Seminary.Seminary WHERE Id = @ToSeminaryId), @ToSeminaryName)
                                      + CASE @NewPath WHEN 2 THEN N', new path College.' WHEN 3 THEN N', new path Pre-Theology.' ELSE N'.' END
                                 ELSE N'Minor Seminary Transition on ' + CONVERT(nvarchar(10), @EffectiveDate, 23) + N': not continuing (' + @NotContinuedReason + N'); record closed.' END;
            END
            ELSE
            BEGIN
                IF @ChangeType = 2
                    UPDATE Seminary.StatusChange SET ActualReturnDate = @EffectiveDate, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @LeaveId;
                ELSE IF @ChangeType IN (3, 4) AND @LeaveId IS NOT NULL
                    UPDATE Seminary.StatusChange SET ActualReturnDate = @EffectiveDate, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @LeaveId;

                INSERT INTO Seminary.StatusChange (SeminarianId, ChangeType, EffectiveDate, ExpectedReturnDate, ReasonCategoryId, Summary, SponsorNotifiedAt, SponsorApproval, CreatedBy)
                VALUES (@Id, @ChangeType, @EffectiveDate, CASE WHEN @ChangeType = 1 THEN @ExpectedReturnDate END, CASE WHEN @ChangeType IN (1, 3, 4) THEN @ReasonId END, @Summary,
                        SYSUTCDATETIME(), CASE WHEN @ChangeType = 1 THEN 1 ELSE 0 END, @UserId);

                SET @Text = CASE @ChangeType
                                WHEN 1 THEN N'Leave Of Absence from ' + CONVERT(nvarchar(10), @EffectiveDate, 23) + N'; expected return ' + CONVERT(nvarchar(10), @ExpectedReturnDate, 23)
                                            + N'; waiting for the sponsor''s approval.'
                                WHEN 2 THEN N'Returned from leave on ' + CONVERT(nvarchar(10), @EffectiveDate, 23) + N'; the days of leave do not count in the stage.'
                                WHEN 3 THEN N'Withdrawal effective ' + CONVERT(nvarchar(10), @EffectiveDate, 23) + N'.'
                                WHEN 4 THEN N'Dismissal effective ' + CONVERT(nvarchar(10), @EffectiveDate, 23) + N'.'
                                ELSE N'Readmitted on ' + CONVERT(nvarchar(10), @EffectiveDate, 23) + N'.' END;
            END

            IF @ChangeType = 2 AND @StageRecordId IS NOT NULL
                UPDATE Seminary.StageRecord SET PausedDays = PausedDays + DATEDIFF(DAY, @LeaveStart, @EffectiveDate), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @StageRecordId;

            IF @ChangeType IN (3, 4, 6)
            BEGIN
                UPDATE Seminary.StageRecord SET EndDate = @EffectiveDate, Status = 3, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @StageRecordId;
                UPDATE Seminary.FormatorAssignment SET ToDate = @EffectiveDate, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE SeminarianId = @Id AND ToDate IS NULL AND FromDate <= @EffectiveDate;
            END

            IF @ChangeType = 5 AND @Stage IS NOT NULL
                INSERT INTO Seminary.StageRecord (SeminarianId, StageId, YearLevelId, StartDate, Status, ApprovedBy, ApprovedAt, Reason, CreatedBy)
                VALUES (@Id, @Stage, @YearLevel, @EffectiveDate, 2, @UserId, SYSUTCDATETIME(), N'Readmission.', @UserId);

            UPDATE Seminary.Seminarian
            SET Status = CASE @ChangeType WHEN 1 THEN 2 WHEN 2 THEN 1 WHEN 3 THEN 3 WHEN 4 THEN 4 WHEN 5 THEN 1 ELSE 7 END, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Seminarians', 2, @Id, 8, @Text + ISNULL(N' Summary: ' + NULLIF(LTRIM(RTRIM(@Summary)), N''), N'') + N' Sponsor notified.');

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
