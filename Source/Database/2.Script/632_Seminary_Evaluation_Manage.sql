-- Seminary Portal, module 6 (Evaluations): the list of evaluations, one evaluation with its form, votes, versions and history, the lists of the pages, open a cycle, the Formator's draft
-- (save, submit), waive a self-evaluation, the faculty vote, close the review, send back, the Admin's recommendation and signature, release to the sponsor and a correction (new
-- version). URD sections 6, 7.6, 8.4, 9.2; Fields and Pages section 4. Depends on 612 to 631 and on dbo.Diocese, dbo.Congregation (read only). Safe to run more than once.
-- Run against optionccom_parish with sqlcmd -C -I -b. Every object is in the Seminary schema. The caller's seminary (@SeminaryId) and account (@UserId, a Seminary.UserAccount id) come from
-- the token; the API checks the menu right (feature 5) and, for open cycle, waive, close review, send back, sign, release and correction, the Formation Decisions group (checked again here).
--
-- Who sees what: an Admin sees every evaluation of the seminary; a Formator the evaluations of his assigned seminarians and every evaluation in Faculty Review; Faculty only those in Faculty
-- Review. A staff member recorded as the seminarian's spiritual director (open Seminary.SpiritualDirector.StaffId) is excluded: the row shows locked and every attempt to open or act on the
-- evaluation is refused and audited (Action 6). The draft is written by the seminarian's Formator, its author, or an Admin with Formation Decisions; the voters are the active Formators and
-- Faculty, without his spiritual director; the vote comments are never shown to the seminarian or the sponsor. The staff member who submitted the draft cannot sign it as Admin. A release
-- needs the Admin signature, the seminarian's reading (or his recorded refusal; module 10, My Evaluations) and a signed consent form. A released evaluation is locked: a correction is a new
-- version that the sponsor sees beside the first.
--
-- Seminary.usp_Evaluation_Manage, @ActionId in order with no gap:
--   1 = list (One)              one page of the evaluations the caller sees (@CycleId, @Status filters; search on the seminarian's name and number); sort DueDate (default, newest first),
--                                Seminarian, Status with Id as tie-breaker; result 2 TotalCount.
--   2 = get (Two)               result 1 Result (1, -6 not found or not visible, -23 excluded: only this result set); then 2 the evaluation with the caller's permissions, 3 the template
--                                criteria (Formator and self templates), 4 the narratives per dimension, 5 the answers and ratings, 6 the votes, 7 the versions, 8 the history (audit rows),
--                                9 the completed courses (locked credits), 10 the attached supervisor evaluations (pastoral).
--   3 = lookups (Three)         result 1 the caller (IsAdmin, CanDecide), 2 the cycles, 3 the active templates, 4 the rating scale, 5 the academic years, 6 the stages, 7 the active year levels,
--                                8 the active seminarians (open cycle), 9 the active seminarians with no evaluation in the newest open cycle (Admin with Formation Decisions only).
--   4 = open cycle (Four)       @Name, @AcademicYearId, @CycleType, @TemplateId, @SelfTemplateId, the four due dates and @Scope (1 all Active, 2 @StageId, 3 @YearLevelId, 4 @SeminarianIdsJson):
--                                creates the cycle (or adds to the open cycle of that name) and one Draft per chosen Active seminarian without one. Returns Result: the number of drafts
--                                created, -6 the academic year is not of the seminary, -15, -24 the cycle of that name is closed, -29 no Active seminarian matches, -31 a template is not of
--                                the seminary or of the right kind.
--   5 = save draft (Five)       @Id, @DimensionsJson [{"Dimension":1,"Strengths":"..","GrowthAreas":".."}], @AnswersJson [{"CriterionId":1,"RatingId":2,"AnswerText":".."}], @Goals.
--   6 = submit (Six)            the same, then Faculty Review (the caller becomes the draft's author; the voters are notified). Returns Result (5 and 6): 1, -6, -23, -24 not Draft or Sent
--                                Back, -25 the self-evaluation is still pending (6 only), -28 not a writer of the draft.
--   7 = waive self (Seven)      @Id, @Reason. Returns Result: 1, -6, -15, -23, -24 not Draft or Sent Back, or the self-evaluation is not pending.
--   8 = vote (Eight)            @Id, @Vote (1 Advance, 2 Advance With Conditions, 3 Do Not Advance, 4 Abstain), @Comment; one vote per staff member, replaced on a new vote. Returns Result:
--                                1, -6, -23, -24 not in an open Faculty Review, -30 not a voter.
--   9 = close review (Nine)     @Id. Returns Result: 1, -6, -15, -23, -24 not in an open Faculty Review.
--   10 = send back (Ten)        @Id, @Reason (the note to the Formator): Sent Back, the review opens again. Returns Result: 1, -6, -15, -23, -24 the review is not closed.
--   11 = sign (Eleven)          @Id, @Recommendation (1 to 6), @Conditions (2 only): Admin Signed; the seminarian is notified. Returns Result: 1, -6, -15, -23, -24 the review is not closed,
--                                -26 the caller submitted the draft.
--   12 = release (Twelve)       @Id: Released and locked. Returns Result: 1, -6, -15, -23, -24 not Seminarian Read, -27 the consent form is not signed or the reading is not recorded.
--   13 = correction (Thirteen)  @Id: a new Draft version with the Formator's narratives, answers and goals of the released one. Returns Result: the new evaluation id, -6, -15, -23, -24 not
--                                Released or Acknowledged, or a newer version exists.
--   Any other @ActionId: THROW 50001.
-- Indexes relied on: IX_Evaluation_Cycle, IX_Evaluation_Seminarian, IX_Evaluation_Formator, UX_Evaluation_Version, UX_EvaluationDimension_Key, UX_EvaluationAnswer_Key, UX_ReviewVote_Staff,
-- IX_EvaluationCycle_Year, IX_TemplateCriterion_Template, UX_FormatorAssignment_Current, IX_SpiritualDirector_Staff, IX_Seminarian_List, IX_CourseEnrollment_Transcript, IX_AuditLog_Record.

CREATE OR ALTER PROCEDURE Seminary.usp_Evaluation_Manage
    @ActionId          int,
    @UserId            int            = NULL,
    @SeminaryId        int            = NULL,
    @Id                int            = NULL,
    @CycleId           int            = NULL,
    @Status            tinyint        = NULL,
    @Name              nvarchar(150)  = NULL,
    @AcademicYearId    int            = NULL,
    @CycleType         tinyint        = NULL,
    @TemplateId        int            = NULL,
    @SelfTemplateId    int            = NULL,
    @SelfEvaluationDue date           = NULL,
    @DraftDue          date           = NULL,
    @FacultyReviewDue  date           = NULL,
    @ReleaseDue        date           = NULL,
    @Scope             tinyint        = NULL,
    @StageId           tinyint        = NULL,
    @YearLevelId       int            = NULL,
    @SeminarianIdsJson nvarchar(max)  = NULL,
    @DimensionsJson    nvarchar(max)  = NULL,
    @AnswersJson       nvarchar(max)  = NULL,
    @Goals             nvarchar(max)  = NULL,
    @Reason            nvarchar(1000) = NULL,
    @Vote              tinyint        = NULL,
    @Comment           nvarchar(2000) = NULL,
    @Recommendation    tinyint        = NULL,
    @Conditions        nvarchar(1000) = NULL,
    @PageNumber        int            = 1,
    @PageSize          int            = 20,
    @Search            nvarchar(100)  = NULL,
    @SortBy            nvarchar(50)   = NULL,
    @SortDescending    bit            = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @CallerStaffId int, @IsAdmin bit = 0, @IsFormator bit = 0, @IsFaculty bit = 0, @HasDecisions bit = 0;
    SELECT TOP (1) @CallerStaffId = s.Id, @IsAdmin = s.IsAdmin, @IsFormator = s.IsFormator, @IsFaculty = s.IsFaculty, @HasDecisions = CASE WHEN s.IsAdmin = 1 THEN s.HasFormationDecisions ELSE 0 END
    FROM Seminary.Staff AS s
    WHERE s.UserId = @UserId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today);

    -- the evaluation of actions 2 and 5 to 13, and the caller's place in it
    DECLARE @Outcome int = 1, @ESeminarianId int, @EStatus tinyint, @ESelf tinyint, @EAuthor int, @EClosed bit = 0, @EVersion int, @ECycleId int, @ETemplateId int, @EWho nvarchar(201),
            @EUser int, @EConsent tinyint, @EAssigned int, @EIsDirector bit = 0, @ERecord nvarchar(400), @EWriter bit = 0, @EVoter bit = 0, @ENewer bit = 0;
    IF @ActionId = 2 OR @ActionId BETWEEN 5 AND 13
    BEGIN
        SELECT @ESeminarianId = m.Id, @EStatus = e.Status, @ESelf = e.SelfEvaluationStatus, @EAuthor = e.FormatorStaffId,
               @EClosed = CASE WHEN e.ReviewClosedAt IS NULL THEN 0 ELSE 1 END, @EVersion = e.VersionNumber, @ECycleId = e.CycleId, @ETemplateId = c.TemplateId,
               @EWho = LTRIM(m.FirstName + N' ' + m.LastName), @EUser = m.UserId, @EConsent = m.ConsentStatus, @EAssigned = fa.StaffId,
               @EIsDirector = CASE WHEN EXISTS (SELECT 1 FROM Seminary.SpiritualDirector AS sd WHERE sd.SeminarianId = m.Id AND sd.StaffId = @CallerStaffId AND sd.ToDate IS NULL) THEN 1 ELSE 0 END,
               @ERecord = c.Name + N' - ' + LTRIM(m.FirstName + N' ' + m.LastName) + N' (version ' + CAST(e.VersionNumber AS nvarchar(10)) + N')',
               @ENewer = CASE WHEN EXISTS (SELECT 1 FROM Seminary.Evaluation AS n WHERE n.PreviousEvaluationId = e.Id) THEN 1 ELSE 0 END
        FROM Seminary.Evaluation AS e
        JOIN Seminary.EvaluationCycle AS c ON c.Id = e.CycleId
        JOIN Seminary.Seminarian AS m ON m.Id = e.SeminarianId
        LEFT JOIN Seminary.FormatorAssignment AS fa ON fa.SeminarianId = m.Id AND fa.ToDate IS NULL
        WHERE e.Id = @Id AND c.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND @CallerStaffId IS NOT NULL;

        IF @ESeminarianId IS NULL
           OR NOT (@IsAdmin = 1 OR (@EStatus = 2 AND (@IsFormator = 1 OR @IsFaculty = 1)) OR (@IsFormator = 1 AND @EAssigned = @CallerStaffId))
            SET @Outcome = -6;
        ELSE IF @EIsDirector = 1
        BEGIN
            SET @Outcome = -23;
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, N'Evaluations', 3, @Id, 6, LEFT(N'Refused: the spiritual director attempted to open or act on the evaluation ' + @ERecord + N'.', 1000));
        END
        ELSE
        BEGIN
            SET @EWriter = CASE WHEN @EStatus IN (1, 3) AND (@CallerStaffId = @EAuthor OR @CallerStaffId = @EAssigned OR @HasDecisions = 1) THEN 1 ELSE 0 END;
            SET @EVoter = CASE WHEN @IsFormator = 1 OR @IsFaculty = 1 THEN 1 ELSE 0 END;
        END

        IF @ActionId <> 2 AND @Outcome < 0
        BEGIN
            SELECT @Outcome AS Result;
            RETURN;
        END
    END

    IF @ActionId IN (4, 7, 9, 10, 11, 12, 13) AND (@IsAdmin = 0 OR @HasDecisions = 0)
    BEGIN
        SELECT -15 AS Result;
        RETURN;
    END

    IF @ActionId = 1        -- list
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Rows TABLE (Id int PRIMARY KEY, SeminarianId int, SeminarianName nvarchar(201), SponsorName nvarchar(200), StageName nvarchar(60), CycleId int, CycleName nvarchar(150),
                             CycleType tinyint, FormatorName nvarchar(201), SelfEvaluationStatus tinyint, Status tinyint, DueDate date, ReleasedAt datetime2(3), AcknowledgedByName nvarchar(150),
                             AcknowledgedAt datetime2(3), HasReply bit, VersionNumber int, Locked bit);

        INSERT INTO @Rows
        SELECT e.Id, m.Id, LTRIM(m.FirstName + N' ' + m.LastName), ISNULL(d.Name, cg.Name), st.Name, c.Id, c.Name, c.CycleType,
               LTRIM(fu.FirstName + N' ' + ISNULL(fu.LastName, N'')), e.SelfEvaluationStatus, e.Status, c.DraftDue, e.ReleasedAt, e.AcknowledgedByName, e.AcknowledgedAt,
               CAST(CASE WHEN e.SponsorReply IS NULL THEN 0 ELSE 1 END AS bit), e.VersionNumber,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Seminary.SpiritualDirector AS sd WHERE sd.SeminarianId = m.Id AND sd.StaffId = @CallerStaffId AND sd.ToDate IS NULL) THEN 1 ELSE 0 END AS bit)
        FROM Seminary.Evaluation AS e
        JOIN Seminary.EvaluationCycle AS c ON c.Id = e.CycleId
        JOIN Seminary.Seminarian AS m ON m.Id = e.SeminarianId
        LEFT JOIN dbo.Diocese AS d ON d.Id = m.SponsorDioceseId
        LEFT JOIN dbo.Congregation AS cg ON cg.Id = m.SponsorCongregationId
        LEFT JOIN Seminary.Stage AS st ON st.Id = m.CurrentStageId
        LEFT JOIN Seminary.FormatorAssignment AS fa ON fa.SeminarianId = m.Id AND fa.ToDate IS NULL
        LEFT JOIN Seminary.Staff AS fs ON fs.Id = fa.StaffId
        LEFT JOIN Seminary.UserAccount AS fu ON fu.Id = fs.UserId
        WHERE c.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND @CallerStaffId IS NOT NULL
          AND (@IsAdmin = 1 OR (e.Status = 2 AND (@IsFormator = 1 OR @IsFaculty = 1)) OR (@IsFormator = 1 AND fa.StaffId = @CallerStaffId))
          AND (@CycleId IS NULL OR e.CycleId = @CycleId) AND (@Status IS NULL OR e.Status = @Status)
          AND (@Like IS NULL OR m.FirstName LIKE @Like OR m.LastName LIKE @Like OR m.SeminarianNumber LIKE @Like);

        DECLARE @Page TABLE (Id int PRIMARY KEY, RowNo int);
        INSERT INTO @Page (Id, RowNo)
        SELECT r.Id, ROW_NUMBER() OVER (ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Seminarian' THEN r.SeminarianName END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Seminarian' THEN r.SeminarianName END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Status' THEN r.Status END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Status' THEN r.Status END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'DueDate') NOT IN (N'Seminarian', N'Status') THEN r.DueDate END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'DueDate') NOT IN (N'Seminarian', N'Status') THEN r.DueDate END DESC,
            r.Id)
        FROM @Rows AS r
        ORDER BY 2
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT r.Id, r.SeminarianId, r.SeminarianName, r.SponsorName, r.StageName, r.CycleId, r.CycleName, r.CycleType, r.FormatorName, r.SelfEvaluationStatus,
               (SELECT COUNT(*) FROM Seminary.ReviewVote AS v WHERE v.EvaluationId = r.Id) AS VotesCount,
               (SELECT COUNT(*) FROM Seminary.Staff AS s
                WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND (s.IsFormator = 1 OR s.IsFaculty = 1) AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today)
                  AND NOT EXISTS (SELECT 1 FROM Seminary.SpiritualDirector AS sd WHERE sd.SeminarianId = r.SeminarianId AND sd.StaffId = s.Id AND sd.ToDate IS NULL)) AS VotersTotal,
               r.Status, r.DueDate, CAST(CASE WHEN r.Status IN (1, 3) AND r.DueDate < @Today THEN 1 ELSE 0 END AS bit) AS Overdue, r.ReleasedAt, r.AcknowledgedByName, r.AcknowledgedAt,
               r.HasReply, r.VersionNumber, r.Locked
        FROM @Page AS p JOIN @Rows AS r ON r.Id = p.Id
        ORDER BY p.RowNo;

        SELECT COUNT(*) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 2   -- get
    BEGIN
        SELECT @Outcome AS Result;
        IF @Outcome < 0
            RETURN;

        DECLARE @VotersTotal int;
        SELECT @VotersTotal = COUNT(*) FROM Seminary.Staff AS s
        WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND (s.IsFormator = 1 OR s.IsFaculty = 1) AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today)
          AND NOT EXISTS (SELECT 1 FROM Seminary.SpiritualDirector AS sd WHERE sd.SeminarianId = @ESeminarianId AND sd.StaffId = s.Id AND sd.ToDate IS NULL);

        SELECT e.Id, e.CycleId, c.Name AS CycleName, c.CycleType, c.SelfEvaluationDue, c.DraftDue, c.FacultyReviewDue, c.ReleaseDue, m.Id AS SeminarianId,
               LTRIM(m.FirstName + N' ' + m.LastName) AS SeminarianName, ISNULL(d.Name, cg.Name) AS SponsorName, st.Name AS StageName, y.Name AS YearLevel,
               LTRIM(fu.FirstName + N' ' + ISNULL(fu.LastName, N'')) AS FormatorName, LTRIM(au.FirstName + N' ' + ISNULL(au.LastName, N'')) AS DraftAuthorName,
               e.VersionNumber, e.PreviousEvaluationId, e.Status, e.SelfEvaluationStatus, e.SelfWaiveReason, e.SelfSubmittedAt, e.DevelopmentGoals,
               (SELECT TOP (1) p.DevelopmentGoals FROM Seminary.Evaluation AS p WHERE p.SeminarianId = e.SeminarianId AND p.CycleId <> e.CycleId AND p.Status IN (6, 7)
                ORDER BY p.ReleasedAt DESC, p.Id DESC) AS LastGoals,
               e.SubmittedAt, e.ReviewClosedAt, e.SendBackNote, e.Recommendation, e.Conditions, LTRIM(su.FirstName + N' ' + ISNULL(su.LastName, N'')) AS AdminSignedName, e.AdminSignedAt,
               e.SeminarianReadAt, e.SeminarianRefused, e.SeminarianResponse, e.ReleasedAt, e.AcknowledgedByName, e.AcknowledgedAt, e.SponsorReply, m.ConsentStatus,
               @VotersTotal AS VotersTotal, mv.Vote AS MyVote, mv.Comment AS MyVoteComment,
               @EWriter AS CanEditDraft,
               CAST(CASE WHEN @EWriter = 1 AND e.SelfEvaluationStatus <> 1 THEN 1 ELSE 0 END AS bit) AS CanSubmit,
               CAST(CASE WHEN @HasDecisions = 1 AND e.Status IN (1, 3) AND e.SelfEvaluationStatus = 1 THEN 1 ELSE 0 END AS bit) AS CanWaive,
               CAST(CASE WHEN @EVoter = 1 AND e.Status = 2 AND e.ReviewClosedAt IS NULL THEN 1 ELSE 0 END AS bit) AS CanVote,
               CAST(CASE WHEN @HasDecisions = 1 AND e.Status = 2 AND e.ReviewClosedAt IS NULL THEN 1 ELSE 0 END AS bit) AS CanCloseReview,
               CAST(CASE WHEN @HasDecisions = 1 AND e.Status = 2 AND e.ReviewClosedAt IS NOT NULL THEN 1 ELSE 0 END AS bit) AS CanSendBack,
               CAST(CASE WHEN @HasDecisions = 1 AND e.Status = 2 AND e.ReviewClosedAt IS NOT NULL AND ISNULL(e.FormatorStaffId, 0) <> @CallerStaffId THEN 1 ELSE 0 END AS bit) AS CanSign,
               CAST(CASE WHEN @HasDecisions = 1 AND e.Status = 2 AND e.ReviewClosedAt IS NOT NULL AND e.FormatorStaffId = @CallerStaffId THEN 1 ELSE 0 END AS bit) AS SignBlocked,
               CAST(CASE WHEN @HasDecisions = 1 AND e.Status = 5 THEN 1 ELSE 0 END AS bit) AS CanRelease,
               CAST(CASE WHEN @HasDecisions = 1 AND e.Status IN (6, 7) AND @ENewer = 0 THEN 1 ELSE 0 END AS bit) AS CanCorrect
        FROM Seminary.Evaluation AS e
        JOIN Seminary.EvaluationCycle AS c ON c.Id = e.CycleId
        JOIN Seminary.Seminarian AS m ON m.Id = e.SeminarianId
        LEFT JOIN dbo.Diocese AS d ON d.Id = m.SponsorDioceseId
        LEFT JOIN dbo.Congregation AS cg ON cg.Id = m.SponsorCongregationId
        LEFT JOIN Seminary.Stage AS st ON st.Id = m.CurrentStageId
        LEFT JOIN Seminary.YearLevel AS y ON y.Id = m.CurrentYearLevelId
        LEFT JOIN Seminary.Staff AS fs ON fs.Id = @EAssigned
        LEFT JOIN Seminary.UserAccount AS fu ON fu.Id = fs.UserId
        LEFT JOIN Seminary.Staff AS aus ON aus.Id = e.FormatorStaffId
        LEFT JOIN Seminary.UserAccount AS au ON au.Id = aus.UserId
        LEFT JOIN Seminary.Staff AS ss ON ss.Id = e.AdminSignedStaffId
        LEFT JOIN Seminary.UserAccount AS su ON su.Id = ss.UserId
        LEFT JOIN Seminary.ReviewVote AS mv ON mv.EvaluationId = e.Id AND mv.StaffId = @CallerStaffId
        WHERE e.Id = @Id;

        SELECT tc.Id, tc.TemplateId, t.TemplateKind, tc.Dimension, tc.Prompt
        FROM Seminary.EvaluationCycle AS c
        JOIN Seminary.EvaluationTemplate AS t ON t.Id IN (c.TemplateId, c.SelfTemplateId)
        JOIN Seminary.TemplateCriterion AS tc ON tc.TemplateId = t.Id AND tc.IsActive = 1
        WHERE c.Id = @ECycleId
        ORDER BY t.TemplateKind, tc.Dimension, tc.SortOrder, tc.Id;

        SELECT x.AuthorKind, x.Dimension, x.Strengths, x.GrowthAreas
        FROM Seminary.EvaluationDimension AS x
        WHERE x.EvaluationId = @Id AND (x.AuthorKind = 2 OR @ESelf = 2)
        ORDER BY x.AuthorKind, x.Dimension;

        SELECT x.AuthorKind, x.CriterionId, x.RatingId, r.Value AS RatingName, x.AnswerText
        FROM Seminary.EvaluationAnswer AS x
        LEFT JOIN Seminary.MasterValue AS r ON r.Id = x.RatingId
        WHERE x.EvaluationId = @Id AND (x.AuthorKind = 2 OR @ESelf = 2)
        ORDER BY x.AuthorKind, x.CriterionId;

        SELECT LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')) AS StaffName, v.Vote, v.Comment, ISNULL(v.UpdatedAt, v.CreatedAt) AS VotedAt
        FROM Seminary.ReviewVote AS v
        JOIN Seminary.Staff AS s ON s.Id = v.StaffId
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE v.EvaluationId = @Id
        ORDER BY v.Id;

        SELECT v.Id, v.VersionNumber, v.Status, v.ReleasedAt
        FROM Seminary.Evaluation AS v
        WHERE v.CycleId = @ECycleId AND v.SeminarianId = @ESeminarianId
        ORDER BY v.VersionNumber;

        SELECT l.CreatedAt AS At, LTRIM(ISNULL(ua.FirstName, N'') + N' ' + ISNULL(ua.LastName, N'')) AS [By], l.Detail AS [Text]
        FROM Seminary.AuditLog AS l
        LEFT JOIN Seminary.UserAccount AS ua ON ua.Id = l.UserId
        WHERE l.RecordType = 3 AND l.RecordId = @Id AND l.SeminaryId = @SeminaryId AND l.Action <> 6
        ORDER BY l.Id DESC;

        SELECT c.CourseCode, c.Title, a.Value AS AreaName, a.CreditCategory, ce.CreditsEarned, g.Grade,
               CASE ce.PassFail WHEN 1 THEN N'Pass' WHEN 2 THEN N'Fail' END AS PassFail
        FROM Seminary.CourseEnrollment AS ce
        JOIN Seminary.Course AS c ON c.Id = ce.CourseId
        JOIN Seminary.MasterValue AS a ON a.Id = c.AreaId
        LEFT JOIN Seminary.GradeScale AS g ON g.Id = ce.GradeScaleId
        WHERE ce.SeminarianId = @ESeminarianId AND ce.CreditsEarned IS NOT NULL
        ORDER BY c.CourseCode, c.Id;

        SELECT se.Id, si.Name AS SiteName, se.EvaluationType, se.OverallComment, se.SubmittedByName, se.SubmittedAt, se.ReviewedAt
        FROM Seminary.SupervisorEvaluation AS se
        JOIN Seminary.Placement AS p ON p.Id = se.PlacementId
        JOIN Seminary.Site AS si ON si.Id = p.SiteId
        WHERE se.AttachedEvaluationId = @Id
        ORDER BY se.SubmittedAt, se.Id;
    END
    ELSE IF @ActionId = 3   -- lookups
    BEGIN
        SELECT @IsAdmin AS IsAdmin, CAST(CASE WHEN @IsAdmin = 1 AND @HasDecisions = 1 THEN 1 ELSE 0 END AS bit) AS CanDecide;

        SELECT c.Id, c.Name, c.CycleType, c.AcademicYearId, c.Status, c.DraftDue
        FROM Seminary.EvaluationCycle AS c WHERE c.SeminaryId = @SeminaryId AND @CallerStaffId IS NOT NULL ORDER BY c.AcademicYearId DESC, c.Id DESC;

        SELECT t.Id, t.Name, t.TemplateKind FROM Seminary.EvaluationTemplate AS t WHERE t.SeminaryId = @SeminaryId AND t.IsActive = 1 ORDER BY t.TemplateKind, t.Name, t.Id;

        SELECT r.Id, r.Value AS Name FROM Seminary.MasterValue AS r WHERE r.SeminaryId = @SeminaryId AND r.MasterType = 5 AND r.IsActive = 1 ORDER BY r.SortOrder, r.Id;

        SELECT ay.Id, ay.Name, ay.IsCurrent FROM Seminary.AcademicYear AS ay WHERE ay.SeminaryId = @SeminaryId ORDER BY ay.StartDate DESC, ay.Id DESC;

        SELECT s.Id, s.Name FROM Seminary.Stage AS s WHERE s.IsActive = 1 ORDER BY s.SortOrder, s.Id;

        SELECT y.Id, y.Name, y.StageId FROM Seminary.YearLevel AS y WHERE y.SeminaryId = @SeminaryId AND y.IsActive = 1 ORDER BY y.SortOrder, y.Id;

        SELECT m.Id, LTRIM(m.FirstName + N' ' + m.LastName) AS Name, m.CurrentStageId AS StageId, m.CurrentYearLevelId AS YearLevelId
        FROM Seminary.Seminarian AS m
        WHERE m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND m.Status = 1 AND @HasDecisions = 1
        ORDER BY m.LastName, m.FirstName, m.Id;

        DECLARE @OpenCycleId int = (SELECT TOP (1) c.Id FROM Seminary.EvaluationCycle AS c WHERE c.SeminaryId = @SeminaryId AND c.Status = 1 ORDER BY c.AcademicYearId DESC, c.Id DESC);
        SELECT m.Id, LTRIM(m.FirstName + N' ' + m.LastName) AS Name
        FROM Seminary.Seminarian AS m
        WHERE m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND m.Status = 1 AND @HasDecisions = 1 AND @OpenCycleId IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM Seminary.Evaluation AS e WHERE e.SeminarianId = m.Id AND e.CycleId = @OpenCycleId)
        ORDER BY m.LastName, m.FirstName, m.Id;
    END
    ELSE IF @ActionId = 4   -- open cycle
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Seminary.AcademicYear AS ay WHERE ay.Id = @AcademicYearId AND ay.SeminaryId = @SeminaryId)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Seminary.EvaluationTemplate AS t WHERE t.Id = @TemplateId AND t.SeminaryId = @SeminaryId AND t.TemplateKind = 1 AND t.IsActive = 1)
           OR (@SelfTemplateId IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM Seminary.EvaluationTemplate AS t WHERE t.Id = @SelfTemplateId AND t.SeminaryId = @SeminaryId AND t.TemplateKind = 2 AND t.IsActive = 1))
        BEGIN
            SELECT -31 AS Result;
            RETURN;
        END

        DECLARE @CycleName nvarchar(150) = LTRIM(RTRIM(@Name)), @OpenId int, @OpenStatus tinyint;
        SELECT @OpenId = c.Id, @OpenStatus = c.Status FROM Seminary.EvaluationCycle AS c WHERE c.SeminaryId = @SeminaryId AND c.Name = @CycleName;

        IF @OpenStatus = 2
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        DECLARE @Chosen TABLE (SeminarianId int PRIMARY KEY, FormatorStaffId int, SeminarianUser int);
        INSERT INTO @Chosen (SeminarianId, FormatorStaffId, SeminarianUser)
        SELECT m.Id, fa.StaffId, m.UserId
        FROM Seminary.Seminarian AS m
        LEFT JOIN Seminary.FormatorAssignment AS fa ON fa.SeminarianId = m.Id AND fa.ToDate IS NULL
        WHERE m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND m.Status = 1
          AND (@Scope = 1 OR (@Scope = 2 AND m.CurrentStageId = @StageId) OR (@Scope = 3 AND m.CurrentYearLevelId = @YearLevelId)
               OR (@Scope = 4 AND m.Id IN (SELECT CAST(j.value AS int) FROM OPENJSON(@SeminarianIdsJson) AS j)))
          AND (@OpenId IS NULL OR NOT EXISTS (SELECT 1 FROM Seminary.Evaluation AS e WHERE e.CycleId = @OpenId AND e.SeminarianId = m.Id));

        IF NOT EXISTS (SELECT 1 FROM @Chosen)
        BEGIN
            SELECT -29 AS Result;
            RETURN;
        END

        DECLARE @Created int = (SELECT COUNT(*) FROM @Chosen);
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @OpenId IS NULL
            BEGIN
                INSERT INTO Seminary.EvaluationCycle (SeminaryId, Name, AcademicYearId, CycleType, TemplateId, SelfTemplateId, SelfEvaluationDue, DraftDue, FacultyReviewDue, ReleaseDue, CreatedBy)
                VALUES (@SeminaryId, @CycleName, @AcademicYearId, @CycleType, @TemplateId, @SelfTemplateId, @SelfEvaluationDue, @DraftDue, @FacultyReviewDue, @ReleaseDue, @UserId);
                SET @OpenId = SCOPE_IDENTITY();
            END

            DECLARE @HasSelf bit = CASE WHEN (SELECT SelfTemplateId FROM Seminary.EvaluationCycle WHERE Id = @OpenId) IS NULL THEN 0 ELSE 1 END;

            INSERT INTO Seminary.Evaluation (CycleId, SeminarianId, FormatorStaffId, Status, SelfEvaluationStatus, SelfWaiveReason, CreatedBy)
            SELECT @OpenId, ch.SeminarianId, ch.FormatorStaffId, 1, CASE WHEN @HasSelf = 1 THEN 1 ELSE 3 END,
                   CASE WHEN @HasSelf = 1 THEN NULL ELSE N'No self-evaluation in this cycle.' END, @UserId
            FROM @Chosen AS ch;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Evaluations', 1, N'Evaluation cycle ' + @CycleName + N' opened for ' + CAST(@Created AS nvarchar(10)) + N' seminarian(s).');

            IF @HasSelf = 1
                INSERT INTO Seminary.Notification (SeminaryId, RecipientUserId, NotificationType, Title, Message, RecordType, RecordId)
                SELECT @SeminaryId, ch.SeminarianUser, 2, N'Self-Evaluation Due',
                       N'Your self-evaluation for ' + @CycleName + ISNULL(N' is due on ' + CONVERT(nvarchar(10), @SelfEvaluationDue, 23), N' is open') + N'.', 2, ch.SeminarianId
                FROM @Chosen AS ch WHERE ch.SeminarianUser IS NOT NULL;

            INSERT INTO Seminary.Notification (SeminaryId, RecipientUserId, NotificationType, Title, Message)
            SELECT @SeminaryId, s.UserId, 1, N'Evaluation Drafts To Write',
                   N'Evaluation cycle ' + @CycleName + N': ' + CAST(COUNT(*) AS nvarchar(10)) + N' draft(s) to write' + ISNULL(N', due on ' + CONVERT(nvarchar(10), @DraftDue, 23), N'') + N'.'
            FROM @Chosen AS ch JOIN Seminary.Staff AS s ON s.Id = ch.FormatorStaffId
            WHERE s.UserId <> @UserId
            GROUP BY s.UserId;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @Created AS Result;
    END
    ELSE IF @ActionId IN (5, 6)   -- save draft / submit
    BEGIN
        IF @EStatus NOT IN (1, 3)
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        IF @EWriter = 0
        BEGIN
            SELECT -28 AS Result;
            RETURN;
        END

        IF @ActionId = 6 AND @ESelf = 1
        BEGIN
            SELECT -25 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            MERGE Seminary.EvaluationDimension AS t
            USING (SELECT x.Dimension, MAX(x.Strengths) AS Strengths, MAX(x.GrowthAreas) AS GrowthAreas
                   FROM OPENJSON(@DimensionsJson) WITH (Dimension tinyint '$.Dimension', Strengths nvarchar(max) '$.Strengths', GrowthAreas nvarchar(max) '$.GrowthAreas') AS x
                   WHERE x.Dimension BETWEEN 1 AND 4
                   GROUP BY x.Dimension) AS s
            ON t.EvaluationId = @Id AND t.AuthorKind = 2 AND t.Dimension = s.Dimension
            WHEN MATCHED THEN UPDATE SET Strengths = NULLIF(LTRIM(RTRIM(s.Strengths)), N''), GrowthAreas = NULLIF(LTRIM(RTRIM(s.GrowthAreas)), N''), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHEN NOT MATCHED THEN INSERT (EvaluationId, AuthorKind, Dimension, Strengths, GrowthAreas, CreatedBy)
                                  VALUES (@Id, 2, s.Dimension, NULLIF(LTRIM(RTRIM(s.Strengths)), N''), NULLIF(LTRIM(RTRIM(s.GrowthAreas)), N''), @UserId);

            MERGE Seminary.EvaluationAnswer AS t
            USING (SELECT x.CriterionId, MAX(r.Id) AS RatingId, MAX(x.AnswerText) AS AnswerText
                   FROM OPENJSON(@AnswersJson) WITH (CriterionId int '$.CriterionId', RatingId int '$.RatingId', AnswerText nvarchar(max) '$.AnswerText') AS x
                   JOIN Seminary.TemplateCriterion AS tc ON tc.Id = x.CriterionId AND tc.TemplateId = @ETemplateId
                   LEFT JOIN Seminary.MasterValue AS r ON r.Id = x.RatingId AND r.SeminaryId = @SeminaryId AND r.MasterType = 5
                   GROUP BY x.CriterionId) AS s
            ON t.EvaluationId = @Id AND t.AuthorKind = 2 AND t.CriterionId = s.CriterionId
            WHEN MATCHED THEN UPDATE SET RatingId = s.RatingId, AnswerText = NULLIF(LTRIM(RTRIM(s.AnswerText)), N''), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHEN NOT MATCHED THEN INSERT (EvaluationId, AuthorKind, CriterionId, RatingId, AnswerText, CreatedBy)
                                  VALUES (@Id, 2, s.CriterionId, s.RatingId, NULLIF(LTRIM(RTRIM(s.AnswerText)), N''), @UserId);

            UPDATE Seminary.Evaluation
            SET DevelopmentGoals = NULLIF(LTRIM(RTRIM(@Goals)), N''),
                Status = CASE WHEN @ActionId = 6 THEN 2 ELSE Status END,
                FormatorStaffId = CASE WHEN @ActionId = 6 THEN @CallerStaffId ELSE FormatorStaffId END,
                SubmittedAt = CASE WHEN @ActionId = 6 THEN SYSUTCDATETIME() ELSE SubmittedAt END,
                ReviewClosedBy = CASE WHEN @ActionId = 6 THEN NULL ELSE ReviewClosedBy END,
                ReviewClosedAt = CASE WHEN @ActionId = 6 THEN NULL ELSE ReviewClosedAt END,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, N'Evaluations', 3, @Id, 2, CASE WHEN @ActionId = 6 THEN N'Submitted for faculty review.' ELSE N'Draft saved.' END);

            IF @ActionId = 6
                INSERT INTO Seminary.Notification (SeminaryId, RecipientUserId, NotificationType, Title, Message, RecordType, RecordId)
                SELECT @SeminaryId, s.UserId, 1, N'Faculty Review Open', N'The evaluation of ' + @EWho + N' is open for faculty review and votes.', 3, @Id
                FROM Seminary.Staff AS s
                WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND (s.IsFormator = 1 OR s.IsFaculty = 1) AND s.UserId <> @UserId
                  AND (s.EndDate IS NULL OR s.EndDate >= @Today)
                  AND NOT EXISTS (SELECT 1 FROM Seminary.SpiritualDirector AS sd WHERE sd.SeminarianId = @ESeminarianId AND sd.StaffId = s.Id AND sd.ToDate IS NULL);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 7   -- waive the self-evaluation
    BEGIN
        IF @EStatus NOT IN (1, 3) OR @ESelf <> 1
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        UPDATE Seminary.Evaluation SET SelfEvaluationStatus = 3, SelfWaiveReason = LEFT(LTRIM(RTRIM(@Reason)), 500), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
        VALUES (@SeminaryId, @UserId, 2, N'Evaluations', 3, @Id, 2, LEFT(N'Self-evaluation waived: ' + LTRIM(RTRIM(@Reason)), 1000));

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 8   -- vote
    BEGIN
        IF @EStatus <> 2 OR @EClosed = 1
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        IF @EVoter = 0
        BEGIN
            SELECT -30 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            MERGE Seminary.ReviewVote AS t
            USING (SELECT @CallerStaffId AS StaffId) AS s ON t.EvaluationId = @Id AND t.StaffId = s.StaffId
            WHEN MATCHED THEN UPDATE SET Vote = @Vote, Comment = NULLIF(LTRIM(RTRIM(@Comment)), N''), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHEN NOT MATCHED THEN INSERT (EvaluationId, StaffId, Vote, Comment, CreatedBy) VALUES (@Id, s.StaffId, @Vote, NULLIF(LTRIM(RTRIM(@Comment)), N''), @UserId);

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, N'Evaluations', 3, @Id, 2,
                    N'Vote: ' + CASE @Vote WHEN 1 THEN N'Advance' WHEN 2 THEN N'Advance With Conditions' WHEN 3 THEN N'Do Not Advance' ELSE N'Abstain' END + N'.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 9   -- close the faculty review
    BEGIN
        IF @EStatus <> 2 OR @EClosed = 1
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        UPDATE Seminary.Evaluation SET ReviewClosedBy = @UserId, ReviewClosedAt = SYSUTCDATETIME(), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
        VALUES (@SeminaryId, @UserId, 2, N'Evaluations', 3, @Id, 2,
                N'Faculty review closed with ' + CAST((SELECT COUNT(*) FROM Seminary.ReviewVote WHERE EvaluationId = @Id) AS nvarchar(10)) + N' vote(s).');

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 10  -- send back to the Formator
    BEGIN
        IF @EStatus <> 2 OR @EClosed = 0
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Evaluation
            SET Status = 3, SendBackNote = LTRIM(RTRIM(@Reason)), ReviewClosedBy = NULL, ReviewClosedAt = NULL, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Evaluations', 3, @Id, 2, LEFT(N'Sent back to the Formator: ' + LTRIM(RTRIM(@Reason)), 1000));

            INSERT INTO Seminary.Notification (SeminaryId, RecipientUserId, NotificationType, Title, Message, RecordType, RecordId)
            SELECT @SeminaryId, s.UserId, 3, N'Evaluation Sent Back', N'The evaluation of ' + @EWho + N' was sent back to you with comments.', 3, @Id
            FROM Seminary.Staff AS s WHERE s.Id = ISNULL(@EAuthor, @EAssigned) AND s.UserId <> @UserId;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 11  -- the Admin's recommendation and signature
    BEGIN
        IF @EStatus <> 2 OR @EClosed = 0
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        IF @EAuthor = @CallerStaffId
        BEGIN
            SELECT -26 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Evaluation
            SET Recommendation = @Recommendation, Conditions = CASE WHEN @Recommendation = 2 THEN LTRIM(RTRIM(@Conditions)) END, AdminSignedStaffId = @CallerStaffId,
                AdminSignedAt = SYSUTCDATETIME(), Status = 4, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Evaluations', 3, @Id, 2,
                    N'Signed as Admin; recommendation: ' + CASE @Recommendation WHEN 1 THEN N'Advance' WHEN 2 THEN N'Advance With Conditions' WHEN 3 THEN N'Repeat Or Extend'
                                                                              WHEN 4 THEN N'Recommend For A Milestone' WHEN 5 THEN N'Leave Of Absence' ELSE N'Withdrawal' END + N'.');

            IF @EUser IS NOT NULL
                INSERT INTO Seminary.Notification (SeminaryId, RecipientUserId, NotificationType, Title, Message, RecordType, RecordId)
                VALUES (@SeminaryId, @EUser, 1, N'Evaluation Ready To Read', N'Your evaluation is ready for you to read and sign.', 3, @Id);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 12  -- release to the sponsor
    BEGIN
        IF @EStatus <> 5
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        IF @EConsent <> 1 OR NOT EXISTS (SELECT 1 FROM Seminary.Evaluation AS e WHERE e.Id = @Id AND e.AdminSignedStaffId IS NOT NULL AND (e.SeminarianReadAt IS NOT NULL OR e.SeminarianRefused = 1))
        BEGIN
            SELECT -27 AS Result;
            RETURN;
        END

        DECLARE @SponsorName nvarchar(200);
        SELECT @SponsorName = ISNULL(d.Name, cg.Name)
        FROM Seminary.Seminarian AS m
        LEFT JOIN dbo.Diocese AS d ON d.Id = m.SponsorDioceseId
        LEFT JOIN dbo.Congregation AS cg ON cg.Id = m.SponsorCongregationId
        WHERE m.Id = @ESeminarianId;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Evaluation SET Status = 6, ReleasedBy = @UserId, ReleasedAt = SYSUTCDATETIME(), IsLocked = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Evaluations', 3, @Id, 4, LEFT(N'Released to ' + ISNULL(@SponsorName, N'the sponsor') + N'.', 1000));

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Evaluations', 2, @ESeminarianId, 4, LEFT(N'Evaluation ' + @ERecord + N' released to ' + ISNULL(@SponsorName, N'the sponsor') + N'.', 1000));

            IF @EUser IS NOT NULL
                INSERT INTO Seminary.Notification (SeminaryId, RecipientUserId, NotificationType, Title, Message, RecordType, RecordId)
                VALUES (@SeminaryId, @EUser, 4, N'Evaluation Released', N'Your evaluation was released to your sponsor.', 3, @Id);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 13  -- correction: a new version
    BEGIN
        IF @EStatus NOT IN (6, 7) OR @ENewer = 1
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        DECLARE @NewId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Seminary.Evaluation (CycleId, SeminarianId, VersionNumber, PreviousEvaluationId, FormatorStaffId, Status, SelfEvaluationStatus, SelfWaiveReason, SelfSubmittedAt,
                                             DevelopmentGoals, CreatedBy)
            SELECT e.CycleId, e.SeminarianId, (SELECT MAX(v.VersionNumber) + 1 FROM Seminary.Evaluation AS v WHERE v.CycleId = e.CycleId AND v.SeminarianId = e.SeminarianId), e.Id,
                   e.FormatorStaffId, 1, e.SelfEvaluationStatus, e.SelfWaiveReason, e.SelfSubmittedAt, e.DevelopmentGoals, @UserId
            FROM Seminary.Evaluation AS e WHERE e.Id = @Id;
            SET @NewId = SCOPE_IDENTITY();

            INSERT INTO Seminary.EvaluationDimension (EvaluationId, AuthorKind, Dimension, Strengths, GrowthAreas, CreatedBy)
            SELECT @NewId, x.AuthorKind, x.Dimension, x.Strengths, x.GrowthAreas, @UserId FROM Seminary.EvaluationDimension AS x WHERE x.EvaluationId = @Id;

            INSERT INTO Seminary.EvaluationAnswer (EvaluationId, AuthorKind, CriterionId, RatingId, AnswerText, CreatedBy)
            SELECT @NewId, x.AuthorKind, x.CriterionId, x.RatingId, x.AnswerText, @UserId FROM Seminary.EvaluationAnswer AS x WHERE x.EvaluationId = @Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Evaluations', 3, @Id, 1,
                    N'Correction started as version ' + CAST(@EVersion + 1 AS nvarchar(10)) + N'. The sponsor sees both versions.');

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Evaluations', 3, @NewId, 1, N'Correction of version ' + CAST(@EVersion AS nvarchar(10)) + N'.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
