-- 879 (2026-12-12, defect list TSL-Seminarians #18, Formation stage order): restates Seminary.usp_Formation_Manage from script 631 with one change in ActionId 11 (out-of-order
-- stage change): the stage must come after the current one in the order of formation (Minor Seminary Pathway 5, then 1, 2, 3, 4) and must not be the very next stage, which is the normal
-- proposal (ActionId 5). A seminarian with no stage may start in any stage 1 to 4. Going back or moving to the next stage answers -17. Everything else is the text of 631.
--
-- Seminary Portal, module 5 (Formation): the formation grid, the pending stage proposals, the lists of the page, the checks of a move, propose / approve / reject a next stage, assign a
-- Formator, record a spiritual director, set year levels, an out-of-order stage change (sponsor approved) and the sponsor's decision on a leave. URD sections 5, 7.5, 8.5, 8.8;
-- Fields and Pages section 3. Depends on 612 to 630 and on dbo.Diocese, dbo.Congregation (read only). Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.
-- Every object is in the Seminary schema. The caller's seminary (@SeminaryId) and account (@UserId, a Seminary.UserAccount id) come from the token; the API checks the menu right
-- (feature 4) and, for approve, reject, assign, out-of-order change and leave decision, the Formation Decisions group (checked again here).
--
-- Who sees whom: an Admin sees every seminarian in formation (Active or On Leave); a Formator sees his assigned seminarians (open Seminary.FormatorAssignment); nobody else sees a row.
-- A next stage is proposed by the seminarian's Formator or an Admin; it needs a released evaluation recommending Advance (1) or Advance With Conditions (2), and, before Configuration,
-- the philosophy and undergraduate theology credit minimums of Seminary.Setting (default 30 and 12, locked results only), and, before Vocational Synthesis, the Diaconate received
-- (Seminary.Petition, Milestone 4, Status 7). Nothing from the internal forum is stored: the spiritual director row holds the name and dates only, and a staff member cannot be both the
-- Formator and the spiritual director of the same seminarian.
--
-- ProposeBlock (action 1): 0 can propose, 1 not his Formator or an Admin, 2 not Active (on leave), 3 Vocational Synthesis (ordination closes it), 4 Minor Seminary Pathway or no stage
-- (it ends with a transition), 5 a proposal is pending, 6 no released evaluation recommending Advance.
-- CheckType (actions 4 and 5): 1 Released Evaluation Recommends Advance, 2 Philosophy Credit Hours, 3 Undergraduate Theology Credit Hours, 4 Diaconate Ordination Recorded.
--
-- Seminary.usp_Formation_Manage, @ActionId in order with no gap:
--   1 = grid (One)                one page of the seminarians in formation the caller sees (@StageId, @FormatorStaffId, @YearLevelId, @PendingOnly filters; search on name and number); sort Name
--                                  (default), Stage, YearLevel, Formator, TimeInStage with Id as tie-breaker; result 2 TotalCount.
--   2 = proposals (Two)           one page of the pending proposals of the seminarians the caller sees; sort ProposedAt (default), Name, EffectiveDate with Id as tie-breaker; result 2 TotalCount.
--   3 = lookups (Three)           result 1 the caller (IsAdmin, CanDecide), result 2 the stages, result 3 the active year levels, result 4 the Formators, result 5 the active staff.
--   4 = checks (Four)             result 1 Result (1, or -6 not a seminarian the caller sees), result 2 the checks of a move of @Id to @StageId.
--   5 = propose (Five)            a proposal of the next stage (Status 1). Returns Result: 1, -6 not found, -13 the date is before the start of the current stage, -16 not his Formator or an
--                                  Admin, -17 a proposal is not possible now (not Active, no next stage, @StageId is not the next stage, one is pending), -18 a check is not met, -19 the year
--                                  level is not of that stage. The Admins with Formation Decisions are notified.
--   6 = approve (Six)             @Id = the proposal: closes the current stage on the effective date and opens the proposed one. Returns Result: 1, -6, -12 he is no longer Active, -13, -15.
--   7 = reject (Seven)            @Id = the proposal, @Reason. Returns Result: 1, -6, -15.
--   8 = assign Formator (Eight)   @StaffId to the seminarians of @SeminarianIdsJson (a JSON array of ids) from @StartDate; closes the previous assignment. Returns Result: 1, -6 none of them is in
--                                  formation, -13 a current assignment starts after @StartDate, -15, -20 not an active Formator, -22 he is the spiritual director of one of them.
--   9 = spiritual director (Nine) @Id the seminarian, @StaffId (a staff member) or @Name, @StartDate, @EndDate; closes the open row. Admin only. Returns Result: 1, -6, -13 the open row starts
--                                  after @StartDate, -21 not an Admin, -22 the staff member is his Formator.
--   10 = year levels (Ten)        @YearLevelsJson [{"SeminarianId":1,"YearLevelId":2}]: the current year level (seminarian, current stage, current academic year). Admin only; all or nothing.
--                                  Returns Result: 1, -6 none of them is in formation, -19 a year level is not of his current stage, -21.
--   11 = out of order (Eleven)    @Id the seminarian, @StageId (1 to 4, not the current stage), @YearLevelId, @EffectiveDate, @Reason, @SponsorApprovedBy, @SponsorApprovedOn: closes the current
--                                  stage, rejects a pending proposal and opens the stage as a skip. Returns Result: 1, -6, -13, -15, -17 not Active or the same stage, -19.
--   12 = leave decision (Twelve)  @Id the seminarian, @IsApproved, @SponsorApprovedBy, @SponsorApprovedOn: the sponsor's decision on the leave that waits for it (SponsorApproval 2 or 3).
--                                  Returns Result: 1, -6 no leave waits for the sponsor, -13 the decision is before the leave was recorded, -15.
--   Any other @ActionId: THROW 50001.
-- Indexes relied on: IX_Seminarian_List, IX_Seminarian_Stage, UX_FormatorAssignment_Current, IX_FormatorAssignment_Staff, UX_StageRecord_Current, UX_StageRecord_Proposed,
-- IX_StageRecord_Seminarian, IX_StatusChange_OpenLeave, IX_SpiritualDirector_Seminarian, IX_SpiritualDirector_Staff, IX_Evaluation_Seminarian, IX_CourseEnrollment_Transcript,
-- IX_Staff_Seminary, IX_YearLevel_Order, UX_AcademicYear_Current.

CREATE OR ALTER PROCEDURE Seminary.usp_Formation_Manage
    @ActionId           int,
    @UserId             int            = NULL,
    @SeminaryId         int            = NULL,
    @Id                 int            = NULL,
    @StageId            tinyint        = NULL,
    @YearLevelId        int            = NULL,
    @FormatorStaffId    int            = NULL,
    @PendingOnly        bit            = 0,
    @EffectiveDate      date           = NULL,
    @Note               nvarchar(1000) = NULL,
    @Reason             nvarchar(500)  = NULL,
    @StaffId            int            = NULL,
    @Name               nvarchar(150)  = NULL,
    @StartDate          date           = NULL,
    @EndDate            date           = NULL,
    @SeminarianIdsJson  nvarchar(max)  = NULL,
    @YearLevelsJson     nvarchar(max)  = NULL,
    @IsApproved         bit            = NULL,
    @SponsorApprovedBy  nvarchar(150)  = NULL,
    @SponsorApprovedOn  date           = NULL,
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
    DECLARE @CallerStaffId int, @IsAdmin bit = 0, @IsFormator bit = 0, @HasDecisions bit = 0;
    SELECT TOP (1) @CallerStaffId = s.Id, @IsAdmin = s.IsAdmin, @IsFormator = s.IsFormator, @HasDecisions = CASE WHEN s.IsAdmin = 1 THEN s.HasFormationDecisions ELSE 0 END
    FROM Seminary.Staff AS s
    WHERE s.UserId = @UserId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today);

    DECLARE @PhilosophyNeed decimal(5,1) = 30, @TheologyNeed decimal(5,1) = 12;
    SELECT @PhilosophyNeed = st.PhilosophyCreditMinimum, @TheologyNeed = st.TheologyCreditMinimum FROM Seminary.Setting AS st WHERE st.SeminaryId = @SeminaryId;

    -- the seminarian of actions 4, 5, 9, 11 and 12: found only when the caller sees him (an Admin, or his Formator)
    DECLARE @Who nvarchar(201), @Status tinyint, @Stage tinyint, @Mine bit = 0, @StageRecordId int, @StageStart date;
    IF @ActionId IN (4, 5, 9, 11, 12)
    BEGIN
        SELECT @Who = LTRIM(m.FirstName + N' ' + m.LastName), @Status = m.Status, @Stage = m.CurrentStageId,
               @Mine = CASE WHEN @IsFormator = 1 AND EXISTS (SELECT 1 FROM Seminary.FormatorAssignment AS fa WHERE fa.SeminarianId = m.Id AND fa.StaffId = @CallerStaffId AND fa.ToDate IS NULL)
                            THEN 1 ELSE 0 END
        FROM Seminary.Seminarian AS m
        WHERE m.Id = @Id AND m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND m.Status IN (1, 2) AND @CallerStaffId IS NOT NULL;

        IF @Who IS NOT NULL AND @IsAdmin = 0 AND @Mine = 0 AND @ActionId = 4
            SET @Who = NULL;

        SELECT @StageRecordId = sr.Id, @StageStart = sr.StartDate FROM Seminary.StageRecord AS sr WHERE sr.SeminarianId = @Id AND sr.Status = 2;
    END

    -- the checks of a move of @Id to @StageId (actions 4 and 5)
    DECLARE @Checks TABLE (CheckType tinyint PRIMARY KEY, Passed bit, Have decimal(6,1), Need decimal(6,1), Recommendation tinyint, [On] date);
    DECLARE @EvaluationId int;
    IF @ActionId IN (4, 5) AND @Who IS NOT NULL
    BEGIN
        DECLARE @Recommendation tinyint;
        SELECT TOP (1) @Recommendation = e.Recommendation, @EvaluationId = e.Id
        FROM Seminary.Evaluation AS e WHERE e.SeminarianId = @Id AND e.Status IN (6, 7) ORDER BY e.ReleasedAt DESC, e.Id DESC;

        INSERT INTO @Checks (CheckType, Passed, Recommendation) VALUES (1, CASE WHEN @Recommendation IN (1, 2) THEN 1 ELSE 0 END, @Recommendation);

        IF @StageId = 3
        BEGIN
            DECLARE @PhilosophyHave decimal(6,1), @TheologyHave decimal(6,1);
            SELECT @PhilosophyHave = ISNULL(SUM(CASE WHEN a.CreditCategory = 1 THEN ce.CreditsEarned END), 0), @TheologyHave = ISNULL(SUM(CASE WHEN a.CreditCategory = 2 THEN ce.CreditsEarned END), 0)
            FROM Seminary.CourseEnrollment AS ce
            JOIN Seminary.Course AS c ON c.Id = ce.CourseId
            JOIN Seminary.MasterValue AS a ON a.Id = c.AreaId
            WHERE ce.SeminarianId = @Id AND ce.CreditsEarned IS NOT NULL AND a.CreditCategory IN (1, 2);

            INSERT INTO @Checks (CheckType, Passed, Have, Need)
            VALUES (2, CASE WHEN @PhilosophyHave >= @PhilosophyNeed THEN 1 ELSE 0 END, @PhilosophyHave, @PhilosophyNeed),
                   (3, CASE WHEN @TheologyHave >= @TheologyNeed THEN 1 ELSE 0 END, @TheologyHave, @TheologyNeed);
        END

        IF @StageId = 4
        BEGIN
            DECLARE @DiaconateOn date;
            SELECT TOP (1) @DiaconateOn = p.CeremonyDate FROM Seminary.Petition AS p WHERE p.SeminarianId = @Id AND p.Milestone = 4 AND p.Status = 7 ORDER BY p.CeremonyDate DESC, p.Id DESC;
            INSERT INTO @Checks (CheckType, Passed, [On]) VALUES (4, CASE WHEN @DiaconateOn IS NULL THEN 0 ELSE 1 END, @DiaconateOn);
        END
    END

    IF @ActionId = 1        -- grid
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Rows TABLE (Id int PRIMARY KEY, SeminarianNumber nvarchar(20), Name nvarchar(201), SponsorName nvarchar(200), StageId tinyint, StageName nvarchar(60), YearLevelId int,
                             YearLevel nvarchar(60), YearLevelOrder int, FormatorStaffId int, FormatorName nvarchar(201), Status tinyint, DaysInStage int, LastRecommendation tinyint,
                             PendingProposalId int, PendingLeaveId int, SpiritualDirector nvarchar(150), ProposeBlock tinyint);

        INSERT INTO @Rows
        SELECT m.Id, m.SeminarianNumber, LTRIM(m.FirstName + N' ' + m.LastName), ISNULL(d.Name, c.Name), m.CurrentStageId, st.Name, m.CurrentYearLevelId, y.Name, y.SortOrder,
               fa.StaffId, LTRIM(fu.FirstName + N' ' + ISNULL(fu.LastName, N'')), m.Status,
               CASE WHEN sr.StartDate IS NULL THEN NULL
                    ELSE DATEDIFF(DAY, sr.StartDate, @Today) - sr.PausedDays - CASE WHEN lv.EffectiveDate IS NULL OR lv.EffectiveDate > @Today THEN 0 ELSE DATEDIFF(DAY, lv.EffectiveDate, @Today) END END,
               ev.Recommendation, pp.Id, CASE WHEN lv.SponsorApproval = 1 THEN lv.Id END, sd.DirectorName,
               CASE WHEN @IsAdmin = 0 AND (fa.StaffId IS NULL OR fa.StaffId <> @CallerStaffId) THEN 1
                    WHEN m.Status <> 1 THEN 2
                    WHEN m.CurrentStageId = 4 THEN 3
                    WHEN m.CurrentStageId IS NULL OR m.CurrentStageId = 5 THEN 4
                    WHEN pp.Id IS NOT NULL THEN 5
                    WHEN ev.Recommendation IS NULL OR ev.Recommendation NOT IN (1, 2) THEN 6
                    ELSE 0 END
        FROM Seminary.Seminarian AS m
        LEFT JOIN dbo.Diocese AS d ON d.Id = m.SponsorDioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = m.SponsorCongregationId
        LEFT JOIN Seminary.Stage AS st ON st.Id = m.CurrentStageId
        LEFT JOIN Seminary.YearLevel AS y ON y.Id = m.CurrentYearLevelId
        LEFT JOIN Seminary.FormatorAssignment AS fa ON fa.SeminarianId = m.Id AND fa.ToDate IS NULL
        LEFT JOIN Seminary.Staff AS fs ON fs.Id = fa.StaffId
        LEFT JOIN Seminary.UserAccount AS fu ON fu.Id = fs.UserId
        LEFT JOIN Seminary.StageRecord AS sr ON sr.SeminarianId = m.Id AND sr.Status = 2
        LEFT JOIN Seminary.StageRecord AS pp ON pp.SeminarianId = m.Id AND pp.Status = 1
        OUTER APPLY (SELECT TOP (1) x.Id, x.EffectiveDate, x.SponsorApproval
                     FROM Seminary.StatusChange AS x WHERE x.SeminarianId = m.Id AND x.ChangeType = 1 AND x.ActualReturnDate IS NULL ORDER BY x.EffectiveDate DESC, x.Id DESC) AS lv
        OUTER APPLY (SELECT TOP (1) x.Recommendation FROM Seminary.Evaluation AS x WHERE x.SeminarianId = m.Id AND x.Status IN (6, 7) ORDER BY x.ReleasedAt DESC, x.Id DESC) AS ev
        OUTER APPLY (SELECT TOP (1) x.DirectorName FROM Seminary.SpiritualDirector AS x WHERE x.SeminarianId = m.Id AND x.ToDate IS NULL ORDER BY x.FromDate DESC, x.Id DESC) AS sd
        WHERE m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND m.Status IN (1, 2) AND @CallerStaffId IS NOT NULL
          AND (@IsAdmin = 1 OR (@IsFormator = 1 AND fa.StaffId = @CallerStaffId))
          AND (@StageId IS NULL OR m.CurrentStageId = @StageId) AND (@YearLevelId IS NULL OR m.CurrentYearLevelId = @YearLevelId)
          AND (@FormatorStaffId IS NULL OR fa.StaffId = @FormatorStaffId) AND (ISNULL(@PendingOnly, 0) = 0 OR pp.Id IS NOT NULL)
          AND (@Like IS NULL OR m.FirstName LIKE @Like OR m.LastName LIKE @Like OR m.SeminarianNumber LIKE @Like);

        SELECT r.Id, r.SeminarianNumber, r.Name, r.SponsorName, r.StageId, r.StageName, r.YearLevelId, r.YearLevel, r.FormatorStaffId, r.FormatorName, r.Status, r.DaysInStage,
               r.LastRecommendation, r.PendingProposalId, r.PendingLeaveId, r.SpiritualDirector, CAST(CASE WHEN r.StageId BETWEEN 1 AND 3 THEN r.StageId + 1 END AS tinyint) AS NextStageId,
               r.ProposeBlock
        FROM @Rows AS r
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Stage' THEN r.StageId END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Stage' THEN r.StageId END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'YearLevel' THEN r.YearLevelOrder END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'YearLevel' THEN r.YearLevelOrder END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Formator' THEN r.FormatorName END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Formator' THEN r.FormatorName END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'TimeInStage' THEN r.DaysInStage END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'TimeInStage' THEN r.DaysInStage END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'Name') NOT IN (N'Stage', N'YearLevel', N'Formator', N'TimeInStage') THEN r.Name END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'Name') NOT IN (N'Stage', N'YearLevel', N'Formator', N'TimeInStage') THEN r.Name END DESC,
            r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 2   -- proposals
    BEGIN
        DECLARE @PLike nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Proposals TABLE (Id int PRIMARY KEY, SeminarianId int, SeminarianName nvarchar(201), SponsorName nvarchar(200), FromStageName nvarchar(60), ToStageId tinyint,
                                  ToStageName nvarchar(60), YearLevel nvarchar(60), EffectiveDate date, Note nvarchar(1000), ProposedBy nvarchar(201), ProposedAt datetime2(3));

        INSERT INTO @Proposals
        SELECT p.Id, m.Id, LTRIM(m.FirstName + N' ' + m.LastName), ISNULL(d.Name, c.Name), fst.Name, p.StageId, tst.Name, y.Name, p.StartDate, p.Notes,
               LTRIM(ISNULL(pu.FirstName, N'') + N' ' + ISNULL(pu.LastName, N'')), p.ProposedAt
        FROM Seminary.StageRecord AS p
        JOIN Seminary.Seminarian AS m ON m.Id = p.SeminarianId
        JOIN Seminary.Stage AS tst ON tst.Id = p.StageId
        LEFT JOIN Seminary.Stage AS fst ON fst.Id = m.CurrentStageId
        LEFT JOIN Seminary.YearLevel AS y ON y.Id = p.YearLevelId
        LEFT JOIN dbo.Diocese AS d ON d.Id = m.SponsorDioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = m.SponsorCongregationId
        LEFT JOIN Seminary.UserAccount AS pu ON pu.Id = p.ProposedBy
        LEFT JOIN Seminary.FormatorAssignment AS fa ON fa.SeminarianId = m.Id AND fa.ToDate IS NULL
        WHERE p.Status = 1 AND m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND @CallerStaffId IS NOT NULL
          AND (@IsAdmin = 1 OR (@IsFormator = 1 AND fa.StaffId = @CallerStaffId))
          AND (@PLike IS NULL OR m.FirstName LIKE @PLike OR m.LastName LIKE @PLike OR m.SeminarianNumber LIKE @PLike);

        SELECT r.Id, r.SeminarianId, r.SeminarianName, r.SponsorName, r.FromStageName, r.ToStageId, r.ToStageName, r.YearLevel, r.EffectiveDate, r.Note, r.ProposedBy, r.ProposedAt
        FROM @Proposals AS r
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Name' THEN r.SeminarianName END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Name' THEN r.SeminarianName END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'EffectiveDate' THEN r.EffectiveDate END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'EffectiveDate' THEN r.EffectiveDate END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'ProposedAt') NOT IN (N'Name', N'EffectiveDate') THEN r.ProposedAt END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'ProposedAt') NOT IN (N'Name', N'EffectiveDate') THEN r.ProposedAt END DESC,
            r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Proposals;
    END
    ELSE IF @ActionId = 3   -- lookups
    BEGIN
        SELECT @IsAdmin AS IsAdmin, CAST(CASE WHEN @IsAdmin = 1 AND @HasDecisions = 1 THEN 1 ELSE 0 END AS bit) AS CanDecide;

        SELECT s.Id, s.Name FROM Seminary.Stage AS s WHERE s.IsActive = 1 ORDER BY s.SortOrder, s.Id;

        SELECT y.Id, y.Name, y.StageId FROM Seminary.YearLevel AS y WHERE y.SeminaryId = @SeminaryId AND y.IsActive = 1 ORDER BY y.SortOrder, y.Id;

        SELECT s.Id, LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')) AS Name
        FROM Seminary.Staff AS s JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.IsFormator = 1 AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today)
        ORDER BY ua.LastName, ua.FirstName, s.Id;

        SELECT s.Id, LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')) AS Name
        FROM Seminary.Staff AS s JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today)
        ORDER BY ua.LastName, ua.FirstName, s.Id;
    END
    ELSE IF @ActionId = 4   -- checks
    BEGIN
        SELECT CASE WHEN @Who IS NULL THEN -6 ELSE 1 END AS Result;
        SELECT k.CheckType, k.Passed, k.Have, k.Need, k.Recommendation, k.[On] FROM @Checks AS k ORDER BY k.CheckType;
    END
    ELSE IF @ActionId = 5   -- propose
    BEGIN
        IF @Who IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @IsAdmin = 0 AND @Mine = 0
        BEGIN
            SELECT -16 AS Result;
            RETURN;
        END

        IF @Status <> 1 OR @Stage IS NULL OR @Stage NOT BETWEEN 1 AND 3 OR @StageId <> @Stage + 1
           OR EXISTS (SELECT 1 FROM Seminary.StageRecord AS p WHERE p.SeminarianId = @Id AND p.Status = 1)
        BEGIN
            SELECT -17 AS Result;
            RETURN;
        END

        IF @YearLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Seminary.YearLevel AS y WHERE y.Id = @YearLevelId AND y.SeminaryId = @SeminaryId AND y.IsActive = 1 AND y.StageId = @StageId)
        BEGIN
            SELECT -19 AS Result;
            RETURN;
        END

        IF @StageStart IS NOT NULL AND @EffectiveDate < @StageStart
        BEGIN
            SELECT -13 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Checks WHERE Passed = 0)
        BEGIN
            SELECT -18 AS Result;
            RETURN;
        END

        DECLARE @ToName nvarchar(60) = (SELECT Name FROM Seminary.Stage WHERE Id = @StageId);
        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Seminary.StageRecord (SeminarianId, StageId, YearLevelId, StartDate, Status, ProposedBy, ProposedAt, BasedOnEvaluationId, Notes, CreatedBy)
            VALUES (@Id, @StageId, @YearLevelId, @EffectiveDate, 1, @UserId, SYSUTCDATETIME(), @EvaluationId, NULLIF(LTRIM(RTRIM(@Note)), N''), @UserId);

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, N'Formation', 2, @Id, 1, N'Next stage proposed: ' + @ToName + N' from ' + CONVERT(nvarchar(10), @EffectiveDate, 23) + N'.');

            INSERT INTO Seminary.Notification (SeminaryId, RecipientUserId, NotificationType, Title, Message, RecordType, RecordId)
            SELECT @SeminaryId, s.UserId, 1, N'Stage Proposal Waits For Approval', N'The stage proposal for ' + @Who + N' (' + @ToName + N') waits for approval.', 2, @Id
            FROM Seminary.Staff AS s
            WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.IsAdmin = 1 AND s.HasFormationDecisions = 1 AND s.UserId <> @UserId
              AND (s.EndDate IS NULL OR s.EndDate >= @Today);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId IN (6, 7)   -- approve / reject a proposal
    BEGIN
        IF @IsAdmin = 0 OR @HasDecisions = 0
        BEGIN
            SELECT -15 AS Result;
            RETURN;
        END

        DECLARE @PSeminarianId int, @PStage tinyint, @PYearLevel int, @PDate date, @PBy int, @PStatus tinyint, @PWho nvarchar(201), @PUser int;
        SELECT @PSeminarianId = m.Id, @PStage = p.StageId, @PYearLevel = p.YearLevelId, @PDate = p.StartDate, @PBy = p.ProposedBy, @PStatus = m.Status,
               @PWho = LTRIM(m.FirstName + N' ' + m.LastName), @PUser = m.UserId
        FROM Seminary.StageRecord AS p
        JOIN Seminary.Seminarian AS m ON m.Id = p.SeminarianId
        WHERE p.Id = @Id AND p.Status = 1 AND m.SeminaryId = @SeminaryId AND m.IsDeleted = 0;

        IF @PSeminarianId IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        DECLARE @PName nvarchar(60) = (SELECT Name FROM Seminary.Stage WHERE Id = @PStage);

        IF @ActionId = 6
        BEGIN
            IF @PStatus <> 1
            BEGIN
                SELECT -12 AS Result;
                RETURN;
            END

            DECLARE @CurrentId int, @CurrentStart date;
            SELECT @CurrentId = sr.Id, @CurrentStart = sr.StartDate FROM Seminary.StageRecord AS sr WHERE sr.SeminarianId = @PSeminarianId AND sr.Status = 2;

            IF @PDate IS NULL OR (@CurrentStart IS NOT NULL AND @PDate < @CurrentStart)
            BEGIN
                SELECT -13 AS Result;
                RETURN;
            END

            BEGIN TRY
                BEGIN TRANSACTION;

                UPDATE Seminary.StageRecord SET EndDate = @PDate, Status = 3, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @CurrentId;
                UPDATE Seminary.StageRecord SET Status = 2, ApprovedBy = @UserId, ApprovedAt = SYSUTCDATETIME(), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
                UPDATE Seminary.Seminarian SET CurrentStageId = @PStage, CurrentYearLevelId = @PYearLevel, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @PSeminarianId;

                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
                VALUES (@SeminaryId, @UserId, 2, N'Formation', 2, @PSeminarianId, 8, N'Stage approved: ' + @PName + N' from ' + CONVERT(nvarchar(10), @PDate, 23) + N'.');

                INSERT INTO Seminary.Notification (SeminaryId, RecipientUserId, NotificationType, Title, Message, RecordType, RecordId)
                SELECT @SeminaryId, u.UserId, 8, N'Stage Approved', @PWho + N' moved to ' + @PName + N'.', 2, @PSeminarianId
                FROM (SELECT @PBy AS UserId UNION SELECT @PUser) AS u
                WHERE u.UserId IS NOT NULL AND u.UserId <> @UserId;

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                THROW;
            END CATCH
        END
        ELSE
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                UPDATE Seminary.StageRecord
                SET Status = 4, Reason = LTRIM(RTRIM(@Reason)), ApprovedBy = @UserId, ApprovedAt = SYSUTCDATETIME(), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
                VALUES (@SeminaryId, @UserId, 2, N'Formation', 2, @PSeminarianId, 2, N'Stage proposal rejected (' + @PName + N'): ' + LTRIM(RTRIM(@Reason)));

                IF @PBy IS NOT NULL AND @PBy <> @UserId
                    INSERT INTO Seminary.Notification (SeminaryId, RecipientUserId, NotificationType, Title, Message, RecordType, RecordId)
                    VALUES (@SeminaryId, @PBy, 8, N'Stage Proposal Rejected', N'The stage proposal for ' + @PWho + N' (' + @PName + N') was rejected.', 2, @PSeminarianId);

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                THROW;
            END CATCH
        END

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 8   -- assign Formator
    BEGIN
        IF @IsAdmin = 0 OR @HasDecisions = 0
        BEGIN
            SELECT -15 AS Result;
            RETURN;
        END

        DECLARE @FormatorUser int, @FormatorName nvarchar(201);
        SELECT @FormatorUser = s.UserId, @FormatorName = LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N''))
        FROM Seminary.Staff AS s JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE s.Id = @StaffId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.IsFormator = 1 AND (s.EndDate IS NULL OR s.EndDate >= @Today);

        IF @FormatorUser IS NULL
        BEGIN
            SELECT -20 AS Result;
            RETURN;
        END

        DECLARE @Assign TABLE (SeminarianId int PRIMARY KEY, CurrentStaffId int, CurrentFrom date);
        INSERT INTO @Assign (SeminarianId, CurrentStaffId, CurrentFrom)
        SELECT m.Id, fa.StaffId, fa.FromDate
        FROM (SELECT DISTINCT CAST(j.value AS int) AS SeminarianId FROM OPENJSON(@SeminarianIdsJson) AS j) AS i
        JOIN Seminary.Seminarian AS m ON m.Id = i.SeminarianId AND m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND m.Status IN (1, 2)
        LEFT JOIN Seminary.FormatorAssignment AS fa ON fa.SeminarianId = m.Id AND fa.ToDate IS NULL;

        DELETE FROM @Assign WHERE CurrentStaffId = @StaffId;   -- already his Formator: nothing to change

        IF NOT EXISTS (SELECT 1 FROM @Assign)
        BEGIN
            SELECT CASE WHEN EXISTS (SELECT 1 FROM OPENJSON(@SeminarianIdsJson) AS j JOIN Seminary.FormatorAssignment AS fa ON fa.SeminarianId = CAST(j.value AS int) AND fa.ToDate IS NULL
                                     AND fa.StaffId = @StaffId) THEN 1 ELSE -6 END AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Assign WHERE CurrentFrom > @StartDate)
        BEGIN
            SELECT -13 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Assign AS a JOIN Seminary.SpiritualDirector AS sd ON sd.SeminarianId = a.SeminarianId AND sd.StaffId = @StaffId AND sd.ToDate IS NULL)
        BEGIN
            SELECT -22 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE fa SET ToDate = @StartDate, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            FROM Seminary.FormatorAssignment AS fa JOIN @Assign AS a ON a.SeminarianId = fa.SeminarianId
            WHERE fa.ToDate IS NULL;

            INSERT INTO Seminary.FormatorAssignment (SeminarianId, StaffId, FromDate, CreatedBy)
            SELECT a.SeminarianId, @StaffId, @StartDate, @UserId FROM @Assign AS a;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            SELECT @SeminaryId, @UserId, 2, N'Formation', 2, a.SeminarianId, 2, N'Formator set to ' + @FormatorName + N' from ' + CONVERT(nvarchar(10), @StartDate, 23) + N'.'
            FROM @Assign AS a;

            IF @FormatorUser <> @UserId
                INSERT INTO Seminary.Notification (SeminaryId, RecipientUserId, NotificationType, Title, Message, RecordType, RecordId)
                SELECT @SeminaryId, @FormatorUser, 1, N'Seminarian Assigned', LTRIM(m.FirstName + N' ' + m.LastName) + N' is assigned to you as his Formator.', 2, m.Id
                FROM @Assign AS a JOIN Seminary.Seminarian AS m ON m.Id = a.SeminarianId;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 9   -- spiritual director
    BEGIN
        IF @IsAdmin = 0
        BEGIN
            SELECT -21 AS Result;
            RETURN;
        END

        IF @Who IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        DECLARE @DirectorName nvarchar(150) = NULLIF(LTRIM(RTRIM(@Name)), N'');
        IF @StaffId IS NOT NULL
        BEGIN
            SET @DirectorName = NULL;
            SELECT @DirectorName = LEFT(LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')), 150)
            FROM Seminary.Staff AS s JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
            WHERE s.Id = @StaffId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1;
        END

        IF @DirectorName IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @StaffId IS NOT NULL AND EXISTS (SELECT 1 FROM Seminary.FormatorAssignment AS fa WHERE fa.SeminarianId = @Id AND fa.StaffId = @StaffId AND fa.ToDate IS NULL)
        BEGIN
            SELECT -22 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Seminary.SpiritualDirector AS sd WHERE sd.SeminarianId = @Id AND sd.ToDate IS NULL AND sd.FromDate > @StartDate)
        BEGIN
            SELECT -13 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.SpiritualDirector SET ToDate = @StartDate, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE SeminarianId = @Id AND ToDate IS NULL;

            INSERT INTO Seminary.SpiritualDirector (SeminarianId, DirectorName, StaffId, FromDate, ToDate, CreatedBy)
            VALUES (@Id, @DirectorName, @StaffId, @StartDate, @EndDate, @UserId);

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, N'Formation', 2, @Id, 2,
                    N'Spiritual director recorded: ' + @DirectorName + N' (name and dates only)' + CASE WHEN @StaffId IS NOT NULL THEN N'; a staff member, now excluded from his evaluations and votes.' ELSE N'.' END);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 10  -- year levels
    BEGIN
        IF @IsAdmin = 0
        BEGIN
            SELECT -21 AS Result;
            RETURN;
        END

        DECLARE @Levels TABLE (SeminarianId int PRIMARY KEY, YearLevelId int, Valid bit, Changed bit, Who nvarchar(201), LevelName nvarchar(60));
        INSERT INTO @Levels (SeminarianId, YearLevelId, Valid, Changed, Who, LevelName)
        SELECT m.Id, j.YearLevelId,
               CASE WHEN y.Id IS NOT NULL AND y.StageId = m.CurrentStageId THEN 1 ELSE 0 END,
               CASE WHEN ISNULL(m.CurrentYearLevelId, 0) <> j.YearLevelId THEN 1 ELSE 0 END,
               LTRIM(m.FirstName + N' ' + m.LastName), y.Name
        FROM (SELECT x.SeminarianId, MAX(x.YearLevelId) AS YearLevelId
              FROM OPENJSON(@YearLevelsJson) WITH (SeminarianId int '$.SeminarianId', YearLevelId int '$.YearLevelId') AS x GROUP BY x.SeminarianId) AS j
        JOIN Seminary.Seminarian AS m ON m.Id = j.SeminarianId AND m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND m.Status IN (1, 2)
        LEFT JOIN Seminary.YearLevel AS y ON y.Id = j.YearLevelId AND y.SeminaryId = @SeminaryId AND y.IsActive = 1;

        IF NOT EXISTS (SELECT 1 FROM @Levels)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Levels WHERE Valid = 0)
        BEGIN
            SELECT -19 AS Result;
            RETURN;
        END

        DELETE FROM @Levels WHERE Changed = 0;
        DECLARE @AcademicYearId int = (SELECT ay.Id FROM Seminary.AcademicYear AS ay WHERE ay.SeminaryId = @SeminaryId AND ay.IsCurrent = 1);

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE m SET CurrentYearLevelId = l.YearLevelId, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            FROM Seminary.Seminarian AS m JOIN @Levels AS l ON l.SeminarianId = m.Id;

            UPDATE sr SET YearLevelId = l.YearLevelId, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            FROM Seminary.StageRecord AS sr JOIN @Levels AS l ON l.SeminarianId = sr.SeminarianId
            WHERE sr.Status = 2;

            IF @AcademicYearId IS NOT NULL
                MERGE Seminary.SeminarianYearLevel AS t
                USING (SELECT l.SeminarianId, l.YearLevelId FROM @Levels AS l) AS s ON t.SeminarianId = s.SeminarianId AND t.AcademicYearId = @AcademicYearId
                WHEN MATCHED THEN UPDATE SET YearLevelId = s.YearLevelId, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHEN NOT MATCHED THEN INSERT (SeminarianId, AcademicYearId, YearLevelId, CreatedBy) VALUES (s.SeminarianId, @AcademicYearId, s.YearLevelId, @UserId);

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
            SELECT @SeminaryId, @UserId, N'Formation', 2, l.SeminarianId, 2, N'Year level set to ' + l.LevelName + N'.' FROM @Levels AS l;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 11  -- out-of-order stage change
    BEGIN
        IF @IsAdmin = 0 OR @HasDecisions = 0
        BEGIN
            SELECT -15 AS Result;
            RETURN;
        END

        IF @Who IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @Status <> 1 OR @StageId NOT BETWEEN 1 AND 4 OR (@Stage IS NOT NULL AND @StageId <= CASE WHEN @Stage = 5 THEN 1 ELSE @Stage + 1 END)
        BEGIN
            SELECT -17 AS Result;
            RETURN;
        END

        IF @YearLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Seminary.YearLevel AS y WHERE y.Id = @YearLevelId AND y.SeminaryId = @SeminaryId AND y.IsActive = 1 AND y.StageId = @StageId)
        BEGIN
            SELECT -19 AS Result;
            RETURN;
        END

        IF @StageStart IS NOT NULL AND @EffectiveDate < @StageStart
        BEGIN
            SELECT -13 AS Result;
            RETURN;
        END

        DECLARE @FromName nvarchar(60) = ISNULL((SELECT Name FROM Seminary.Stage WHERE Id = @Stage), N'no stage'), @SkipName nvarchar(60) = (SELECT Name FROM Seminary.Stage WHERE Id = @StageId);
        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.StageRecord SET Status = 4, Reason = N'Replaced by an out-of-order stage change.', ApprovedBy = @UserId, ApprovedAt = SYSUTCDATETIME(), UpdatedBy = @UserId,
                   UpdatedAt = SYSUTCDATETIME()
            WHERE SeminarianId = @Id AND Status = 1;

            UPDATE Seminary.StageRecord SET EndDate = @EffectiveDate, Status = 3, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @StageRecordId;

            INSERT INTO Seminary.StageRecord (SeminarianId, StageId, YearLevelId, StartDate, Status, ProposedBy, ProposedAt, ApprovedBy, ApprovedAt, IsSkip, Reason, SponsorApprovedBy,
                                              SponsorApprovedOn, CreatedBy)
            VALUES (@Id, @StageId, @YearLevelId, @EffectiveDate, 2, @UserId, SYSUTCDATETIME(), @UserId, SYSUTCDATETIME(), 1, LTRIM(RTRIM(@Reason)), LTRIM(RTRIM(@SponsorApprovedBy)),
                    @SponsorApprovedOn, @UserId);

            UPDATE Seminary.Seminarian SET CurrentStageId = @StageId, CurrentYearLevelId = @YearLevelId, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Formation', 2, @Id, 8,
                    LEFT(N'Stage changed out of order: ' + @FromName + N' to ' + @SkipName + N' from ' + CONVERT(nvarchar(10), @EffectiveDate, 23) + N'; sponsor approval by '
                         + LTRIM(RTRIM(@SponsorApprovedBy)) + N' on ' + CONVERT(nvarchar(10), @SponsorApprovedOn, 23) + N'. Reason: ' + LTRIM(RTRIM(@Reason)), 1000));

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 12  -- the sponsor's decision on a leave
    BEGIN
        IF @IsAdmin = 0 OR @HasDecisions = 0
        BEGIN
            SELECT -15 AS Result;
            RETURN;
        END

        DECLARE @LeaveId int, @LeaveRecorded date;
        SELECT TOP (1) @LeaveId = x.Id, @LeaveRecorded = CAST(x.CreatedAt AS date)
        FROM Seminary.StatusChange AS x
        WHERE x.SeminarianId = @Id AND x.ChangeType = 1 AND x.ActualReturnDate IS NULL AND x.SponsorApproval = 1 AND @Who IS NOT NULL
        ORDER BY x.EffectiveDate DESC, x.Id DESC;

        IF @LeaveId IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @SponsorApprovedOn < @LeaveRecorded
        BEGIN
            SELECT -13 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.StatusChange
            SET SponsorApproval = CASE WHEN @IsApproved = 1 THEN 2 ELSE 3 END, SponsorApprovedBy = LTRIM(RTRIM(@SponsorApprovedBy)), SponsorApprovedOn = @SponsorApprovedOn,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @LeaveId;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Formation', 6, @LeaveId, 2,
                    N'Leave of ' + @Who + CASE WHEN @IsApproved = 1 THEN N' approved' ELSE N' not approved' END + N' by the sponsor (' + LTRIM(RTRIM(@SponsorApprovedBy)) + N', '
                    + CONVERT(nvarchar(10), @SponsorApprovedOn, 23) + N').');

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
