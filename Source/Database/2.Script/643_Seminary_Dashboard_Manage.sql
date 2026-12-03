-- Seminary Portal, module 1 (Dashboard): the figures, charts, staff, tasks and recent activity of the entered seminary, read in one call. Read only: nothing is written, no table,
-- column or index is added. Depends on 612 to 642 (Seminary.Stage, Seminary.Seminarian, Seminary.Application, Seminary.Staff, Seminary.UserAccount, Seminary.AcademicYear,
-- Seminary.StageRecord, Seminary.EvaluationCycle, Seminary.Evaluation, Seminary.Petition (PlannedDate of 635), Seminary.Placement, Seminary.AuditLog). Safe to run more than once.
-- Run against optionccom_parish with sqlcmd -C -I -b. Every object is in the Seminary schema.
-- The caller's seminary (@SeminaryId) and account (@UserId, a Seminary.UserAccount id) come from the token; the API checks the menu right on the Dashboard (feature 1). Only an active
-- staff member of the seminary gets data: for anyone else every list is empty and every figure is zero. The frontend hides the sections whose menu the caller has no right on.
--
-- Seminary.usp_Dashboard_Manage, @ActionId in order with no gap:
--   1 = get (One)   @WindowDays (the "next / last N days" of the tasks, default 30), @ListSize (rows per task list, default 5), @TopRows (staff and activity rows, default 10).
--                   result 1 Figures: ActiveSeminarians (Status 1), OnLeaveSeminarians (Status 2), ApplicationsNew (1), ApplicationsMissingItems (2), ApplicationsReady (3), ActiveStaff.
--                   result 2 Stages: StageId, StageName, Total of the Active seminarians per current stage; the four PPF stages always, the Minor Seminary Pathway only when it has one.
--                   result 3 Admissions: MonthStart and Received (by ApplicationDate), Accepted (Status 4) and Returned (Status 5, by DecidedAt) for the 12 months of the current academic
--                            year (Seminary.AcademicYear IsCurrent), or of the calendar year when none is current.
--                   result 4 Staff: the first @TopRows active staff by name (Id, StaffName, Email, Roles, PermissionGroups as text, StartDate); the total is Figures.ActiveStaff.
--                   result 5 Task counts: Kind, Total. result 6 Task items: Kind, RecordId, Label, Detail, DueDate, at most @ListSize per kind.
--                            Kind 1 Applications Ready, 2 Applications in Missing Items for more than @WindowDays days (by ApplicationDate), 3 Evaluations due or overdue (Draft or Sent Back
--                            in an open cycle whose DraftDue is within @WindowDays days or past), 4 Stage proposals pending (StageRecord Status 1), 5 Milestones in the next @WindowDays days
--                            (open or called petitions by PlannedDate), 6 Internships ending in the next @WindowDays days (Sponsor Approved or Running placements by EndDate).
--                   result 7 Activity: the last @TopRows Seminary.AuditLog rows of the seminary (CreatedAt, UserName, Action, Page, RecordLabel = Detail).
--   Any other @ActionId: THROW 50001.
-- Indexes relied on: IX_Staff_User, IX_Staff_Seminary, IX_Seminarian_List, IX_Seminarian_Stage, IX_Application_List, UX_AcademicYear_Current, UX_StageRecord_Proposed, IX_EvaluationCycle_Year,
-- IX_Evaluation_Cycle, IX_Petition_List, IX_Placement_List, IX_AuditLog_Seminary, PK_UserAccount. Every predicate is SARGable on a seminary-leading key; the lists are TOP (n).

CREATE OR ALTER PROCEDURE Seminary.usp_Dashboard_Manage
    @ActionId   int,
    @UserId     int     = NULL,
    @SeminaryId int     = NULL,
    @WindowDays int     = 30,
    @ListSize   int     = 5,
    @TopRows    int     = 10
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
        DECLARE @WindowEnd date = DATEADD(DAY, @WindowDays, @Today), @StaleBefore date = DATEADD(DAY, -@WindowDays, @Today);
        DECLARE @Seminary int = NULL;
        SELECT TOP (1) @Seminary = s.SeminaryId
        FROM Seminary.Staff AS s
        WHERE s.UserId = @UserId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today);

        -- 1 figures
        SELECT
            (SELECT COUNT(*) FROM Seminary.Seminarian AS m WHERE m.SeminaryId = @Seminary AND m.Status = 1 AND m.IsDeleted = 0) AS ActiveSeminarians,
            (SELECT COUNT(*) FROM Seminary.Seminarian AS m WHERE m.SeminaryId = @Seminary AND m.Status = 2 AND m.IsDeleted = 0) AS OnLeaveSeminarians,
            (SELECT COUNT(*) FROM Seminary.Application AS a WHERE a.SeminaryId = @Seminary AND a.Status = 1 AND a.IsDeleted = 0) AS ApplicationsNew,
            (SELECT COUNT(*) FROM Seminary.Application AS a WHERE a.SeminaryId = @Seminary AND a.Status = 2 AND a.IsDeleted = 0) AS ApplicationsMissingItems,
            (SELECT COUNT(*) FROM Seminary.Application AS a WHERE a.SeminaryId = @Seminary AND a.Status = 3 AND a.IsDeleted = 0) AS ApplicationsReady,
            (SELECT COUNT(*) FROM Seminary.Staff AS s
             WHERE s.SeminaryId = @Seminary AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today)) AS ActiveStaff;

        -- 2 Active seminarians by current stage
        SELECT st.Id AS StageId, st.Name AS StageName, ISNULL(c.Total, 0) AS Total
        FROM Seminary.Stage AS st
        LEFT JOIN (SELECT m.CurrentStageId, COUNT(*) AS Total
                   FROM Seminary.Seminarian AS m
                   WHERE m.SeminaryId = @Seminary AND m.Status = 1 AND m.IsDeleted = 0 AND m.CurrentStageId IS NOT NULL
                   GROUP BY m.CurrentStageId) AS c ON c.CurrentStageId = st.Id
        WHERE st.IsActive = 1 AND (st.IsPpfStage = 1 OR c.Total > 0)
        ORDER BY st.IsPpfStage DESC, st.SortOrder, st.Id;

        -- 3 admissions by month of the current academic year (else the calendar year)
        DECLARE @From date, @To date;
        SELECT @From = y.StartDate FROM Seminary.AcademicYear AS y WHERE y.SeminaryId = @SeminaryId AND y.IsCurrent = 1;
        SET @From = DATEFROMPARTS(YEAR(ISNULL(@From, DATEFROMPARTS(YEAR(@Today), 1, 1))), MONTH(ISNULL(@From, DATEFROMPARTS(YEAR(@Today), 1, 1))), 1);
        SET @To = DATEADD(MONTH, 12, @From);
        DECLARE @FromAt datetime2(3) = CAST(@From AS datetime2(3)), @ToAt datetime2(3) = CAST(@To AS datetime2(3));

        WITH Months AS
        (
            SELECT DATEADD(MONTH, n.N, @From) AS MonthStart
            FROM (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9), (10), (11)) AS n (N)
        ),
        Received AS
        (
            SELECT DATEFROMPARTS(YEAR(a.ApplicationDate), MONTH(a.ApplicationDate), 1) AS MonthStart, COUNT(*) AS Total
            FROM Seminary.Application AS a
            WHERE a.SeminaryId = @Seminary AND a.IsDeleted = 0 AND a.ApplicationDate >= @From AND a.ApplicationDate < @To
            GROUP BY DATEFROMPARTS(YEAR(a.ApplicationDate), MONTH(a.ApplicationDate), 1)
        ),
        Decided AS
        (
            SELECT DATEFROMPARTS(YEAR(a.DecidedAt), MONTH(a.DecidedAt), 1) AS MonthStart,
                   SUM(CASE WHEN a.Status = 4 THEN 1 ELSE 0 END) AS Accepted, SUM(CASE WHEN a.Status = 5 THEN 1 ELSE 0 END) AS Returned
            FROM Seminary.Application AS a
            WHERE a.SeminaryId = @Seminary AND a.Status IN (4, 5) AND a.IsDeleted = 0 AND a.DecidedAt >= @FromAt AND a.DecidedAt < @ToAt
            GROUP BY DATEFROMPARTS(YEAR(a.DecidedAt), MONTH(a.DecidedAt), 1)
        )
        SELECT mo.MonthStart, ISNULL(r.Total, 0) AS Received, ISNULL(d.Accepted, 0) AS Accepted, ISNULL(d.Returned, 0) AS Returned
        FROM Months AS mo
        LEFT JOIN Received AS r ON r.MonthStart = mo.MonthStart
        LEFT JOIN Decided AS d ON d.MonthStart = mo.MonthStart
        ORDER BY mo.MonthStart;

        -- 4 the first active staff by name
        SELECT TOP (@TopRows) s.Id, LTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N'')) AS StaffName, u.Email,
               CONCAT_WS(N', ', CASE WHEN s.IsAdmin = 1 THEN N'Admin' END, CASE WHEN s.IsFormator = 1 THEN N'Formator' END, CASE WHEN s.IsFaculty = 1 THEN N'Faculty' END) AS Roles,
               CONCAT_WS(N', ', CASE WHEN s.HasAdministration = 1 THEN N'Administration' END, CASE WHEN s.HasFormationDecisions = 1 THEN N'Formation Decisions' END,
                         CASE WHEN s.HasConfidentialDocuments = 1 THEN N'Confidential Documents' END) AS PermissionGroups,
               s.StartDate
        FROM Seminary.Staff AS s
        JOIN Seminary.UserAccount AS u ON u.Id = s.UserId
        WHERE s.SeminaryId = @Seminary AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today)
        ORDER BY u.FirstName, u.LastName, s.Id;

        -- 5 and 6 the tasks
        DECLARE @Tasks TABLE (Kind tinyint NOT NULL, RecordId int NOT NULL, Label nvarchar(300) NOT NULL, Detail nvarchar(300) NULL, DueDate date NULL, Seq bigint NOT NULL);

        INSERT INTO @Tasks (Kind, RecordId, Label, Detail, DueDate, Seq)
        SELECT CASE a.Status WHEN 3 THEN 1 ELSE 2 END, a.Id, LTRIM(a.FirstName + N' ' + a.LastName), a.ApplicationNumber, a.ApplicationDate,
               ROW_NUMBER() OVER (PARTITION BY a.Status ORDER BY a.ApplicationDate, a.Id)
        FROM Seminary.Application AS a
        WHERE a.SeminaryId = @Seminary AND a.IsDeleted = 0 AND (a.Status = 3 OR (a.Status = 2 AND a.ApplicationDate < @StaleBefore));

        INSERT INTO @Tasks (Kind, RecordId, Label, Detail, DueDate, Seq)
        SELECT 3, e.Id, LTRIM(m.FirstName + N' ' + m.LastName), c.Name, c.DraftDue, ROW_NUMBER() OVER (ORDER BY c.DraftDue, e.Id)
        FROM Seminary.EvaluationCycle AS c
        JOIN Seminary.Evaluation AS e ON e.CycleId = c.Id AND e.Status IN (1, 3)
        JOIN Seminary.Seminarian AS m ON m.Id = e.SeminarianId AND m.IsDeleted = 0
        WHERE c.SeminaryId = @Seminary AND c.Status = 1 AND c.DraftDue <= @WindowEnd;

        INSERT INTO @Tasks (Kind, RecordId, Label, Detail, DueDate, Seq)
        SELECT 4, r.Id, LTRIM(m.FirstName + N' ' + m.LastName), st.Name, CAST(r.ProposedAt AS date), ROW_NUMBER() OVER (ORDER BY r.ProposedAt, r.Id)
        FROM Seminary.Seminarian AS m
        JOIN Seminary.StageRecord AS r ON r.SeminarianId = m.Id AND r.Status = 1
        JOIN Seminary.Stage AS st ON st.Id = r.StageId
        WHERE m.SeminaryId = @Seminary AND m.IsDeleted = 0;

        INSERT INTO @Tasks (Kind, RecordId, Label, Detail, DueDate, Seq)
        SELECT 5, p.Id, LTRIM(m.FirstName + N' ' + m.LastName),
               CASE p.Milestone WHEN 1 THEN N'Candidacy' WHEN 2 THEN N'Lector' WHEN 3 THEN N'Acolyte' WHEN 4 THEN N'Diaconate' ELSE N'Priesthood' END,
               p.PlannedDate, ROW_NUMBER() OVER (ORDER BY p.PlannedDate, p.Id)
        FROM Seminary.Petition AS p
        JOIN Seminary.Seminarian AS m ON m.Id = p.SeminarianId AND m.IsDeleted = 0
        WHERE p.SeminaryId = @Seminary AND p.Status IN (1, 2, 3, 4) AND p.PlannedDate >= @Today AND p.PlannedDate <= @WindowEnd;

        INSERT INTO @Tasks (Kind, RecordId, Label, Detail, DueDate, Seq)
        SELECT 6, pl.Id, LTRIM(m.FirstName + N' ' + m.LastName), si.Name, pl.EndDate, ROW_NUMBER() OVER (ORDER BY pl.EndDate, pl.Id)
        FROM Seminary.Placement AS pl
        JOIN Seminary.Seminarian AS m ON m.Id = pl.SeminarianId AND m.IsDeleted = 0
        JOIN Seminary.Site AS si ON si.Id = pl.SiteId
        WHERE pl.SeminaryId = @Seminary AND pl.Status IN (2, 3) AND pl.EndDate >= @Today AND pl.EndDate <= @WindowEnd;

        SELECT k.Kind, COUNT(t.Kind) AS Total
        FROM (VALUES (CAST(1 AS tinyint)), (2), (3), (4), (5), (6)) AS k (Kind)
        LEFT JOIN @Tasks AS t ON t.Kind = k.Kind
        GROUP BY k.Kind
        ORDER BY k.Kind;

        SELECT t.Kind, t.RecordId, t.Label, t.Detail, t.DueDate
        FROM @Tasks AS t
        WHERE t.Seq <= @ListSize
        ORDER BY t.Kind, t.Seq;

        -- 7 recent activity
        SELECT TOP (@TopRows) l.Id, l.CreatedAt, LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')) AS UserName, l.Action, l.Page, l.Detail AS RecordLabel
        FROM Seminary.AuditLog AS l
        LEFT JOIN Seminary.UserAccount AS u ON u.Id = l.UserId
        WHERE l.SeminaryId = @Seminary
        ORDER BY l.CreatedAt DESC, l.Id DESC;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
