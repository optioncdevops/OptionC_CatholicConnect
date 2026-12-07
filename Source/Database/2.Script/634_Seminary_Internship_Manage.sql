-- Seminary Portal, module 8 (Internships): the internship sites, the placements and their steps (proposed, the sponsor's site approval, started, the final supervisor evaluation, reviewed),
-- the Admin's confirmation of weekly hours for a supervisor without a login, a supervisor evaluation the Admin enters from a paper or e-mailed form, and the review that can attach the
-- final evaluation to the seminarian's annual evaluation (Pastoral). URD sections 7.8, 8.6; Fields and Pages section 6. Depends on 612 to 633 and on dbo.Diocese, dbo.Congregation,
-- dbo.State, dbo.Country, dbo.Parish (read only). Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b. Every object is in the Seminary schema.
-- The caller's seminary (@SeminaryId) and account (@UserId, a Seminary.UserAccount id) come from the token; the API checks the menu right (feature 7) and, for every change, the
-- Administration group (checked again here).
--
-- One column of script 620's tables is added here (guarded, so this works whether 620 was applied or not):
--   Seminary.Placement.ReviewComment   the Admin's comment when the final supervisor evaluation is reviewed.
--
-- Who sees what: an Admin sees every placement of the seminary; a Formator the placements of his assigned seminarians (read only). Sponsors are not portal users: the Admin records the
-- sponsor's approval of the site (name and date). The seminarian logs his weekly hours on his own pages (module 10) and the supervisor's e-mailed link is a later step; here the Admin
-- confirms a week for a supervisor without a login (ConfirmedByAdmin) and enters a supervisor evaluation received outside the portal.
-- Placement.Status: 1 Proposed, 2 Sponsor Approved, 3 Running, 4 Final Submitted, 5 Reviewed. SupervisorEvaluation rows (1 Mid-Point, 2 Final) are created when the placement starts.
--
-- Seminary.usp_Internship_Manage, @ActionId in order with no gap:
--   1 = lookups (One)            result 1 the caller (IsAdmin, CanManage), 2 the Active seminarians, 3 the active sites, 4 the placement types (list 2), 5 the rating scale (list 5).
--   2 = sites (Two)              one page of the sites (search on name, city, supervisor); sort Name (default), Type with Id as tie-breaker; result 2 TotalCount.
--   3 = placements (Three)       one page of the placements the caller sees (@Status, @SeminarianId filters; search on the seminarian's name and the site); sort StartDate (default, newest
--                                 first), Seminarian, Site, Status with Id as tie-breaker; result 2 TotalCount.
--   4 = placement (Four)         result 1 Result (1, -6 not found or not visible: only this result set); 2 the placement with the caller's permissions, 3 the weekly logs, 4 the supervisor
--                                 evaluations, 5 their items, 6 the history (audit rows).
--   5 = save site (Five)         @Id (0 adds), @Name, @PlacementTypeId, address, @StateId, @CountryId, @ParishId, supervisor, @IsActive. Returns Result: the site id, -1 the name exists,
--                                 -6, -32 not an Admin with Administration.
--   6 = save placement (Six)     @Id (0 adds, Proposed), @SeminarianId, @SiteId, @PlacementTypeId (NULL = the site's), supervisor (blank = the site's), @EvaluationMethod, @StartDate, @EndDate,
--                                 @Term, @HoursPerWeek, @Goals. A change is only possible while Proposed. Returns Result: the placement id, -6, -24 not Proposed, -32, -41 no supervisor
--                                 on the form or on the site (and the evaluation is not external).
--   7 = site approval (Seven)    @Id, @SponsorApprovedBy, @SponsorApprovedOn: Proposed -> Sponsor Approved. Returns Result: 1, -6, -24, -32.
--   8 = start (Eight)            @Id: Sponsor Approved -> Running; creates the Mid-Point and Final supervisor evaluations; notifies the seminarian. Returns Result: 1, -6, -24, -32.
--   9 = confirm week (Nine)      @Id, @LogId: the Admin confirms a week for the supervisor (Running or Final Submitted). Returns Result: 1, -6, -24 already confirmed or not running, -32.
--   10 = supervisor eval (Ten)   @Id, @EvaluationType, @SubmittedByName, @Comment, @ItemsJson [{"Skill":"..","RatingId":1,"Comment":".."}]: records a supervisor evaluation received outside
--                                 the portal (Running or Final Submitted; not once reviewed); the Final moves the placement to Final Submitted. Returns Result: 1, -6, -24, -32.
--   11 = review (Eleven)         @Id, @Comment, @AttachToEvaluation: Final Submitted -> Reviewed; attaches the final supervisor evaluation to the seminarian's evaluation of the newest open
--                                 cycle when asked. Returns Result: 1, -6, -24, -32, -40 no open evaluation to attach it to.
--   Any other @ActionId: THROW 50001.
-- Indexes relied on: UX_Site_Name, IX_Placement_List, IX_Placement_Seminarian, UX_WeeklyLog_Week, UX_SupervisorEvaluation_Type, IX_SupervisorEvaluationItem_Evaluation,
-- UX_FormatorAssignment_Current, IX_Evaluation_Seminarian, IX_AuditLog_Record, IX_MasterValue_Order.

IF COL_LENGTH(N'Seminary.Placement', N'ReviewComment') IS NULL
    ALTER TABLE Seminary.Placement ADD ReviewComment nvarchar(1000) NULL;
GO

CREATE OR ALTER PROCEDURE Seminary.usp_Internship_Manage
    @ActionId           int,
    @UserId             int            = NULL,
    @SeminaryId         int            = NULL,
    @Id                 int            = NULL,
    @Status             tinyint        = NULL,
    @SeminarianId       int            = NULL,
    @Name               nvarchar(200)  = NULL,
    @PlacementTypeId    int            = NULL,
    @AddressLine1       nvarchar(200)  = NULL,
    @AddressLine2       nvarchar(200)  = NULL,
    @City               nvarchar(100)  = NULL,
    @StateId            int            = NULL,
    @ZipCode            nvarchar(20)   = NULL,
    @CountryId          int            = NULL,
    @ParishId           int            = NULL,
    @SupervisorName     nvarchar(150)  = NULL,
    @SupervisorEmail    nvarchar(256)  = NULL,
    @SupervisorPhone    nvarchar(30)   = NULL,
    @IsActive           bit            = 1,
    @SiteId             int            = NULL,
    @EvaluationMethod   tinyint        = NULL,
    @StartDate          date           = NULL,
    @EndDate            date           = NULL,
    @Term               tinyint        = NULL,
    @HoursPerWeek       decimal(4,1)   = NULL,
    @Goals              nvarchar(2000) = NULL,
    @SponsorApprovedBy  nvarchar(150)  = NULL,
    @SponsorApprovedOn  date           = NULL,
    @LogId              int            = NULL,
    @EvaluationType     tinyint        = NULL,
    @SubmittedByName    nvarchar(150)  = NULL,
    @Comment            nvarchar(2000) = NULL,
    @ItemsJson          nvarchar(max)  = NULL,
    @AttachToEvaluation bit            = 0,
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
    DECLARE @CallerStaffId int, @IsAdmin bit = 0, @IsFormator bit = 0, @CanManage bit = 0;
    SELECT TOP (1) @CallerStaffId = s.Id, @IsAdmin = s.IsAdmin, @IsFormator = s.IsFormator, @CanManage = CASE WHEN s.IsAdmin = 1 THEN s.HasAdministration ELSE 0 END
    FROM Seminary.Staff AS s
    WHERE s.UserId = @UserId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today);

    IF @ActionId BETWEEN 5 AND 11 AND @CanManage = 0
    BEGIN
        SELECT -32 AS Result;
        RETURN;
    END

    -- the placement of actions 4 and 7 to 11
    DECLARE @PStatus tinyint, @PSeminarianId int, @PWho nvarchar(201), @PUser int, @PSite nvarchar(200), @PVisible bit = 0;
    IF @ActionId = 4 OR @ActionId BETWEEN 7 AND 11
    BEGIN
        SELECT @PStatus = p.Status, @PSeminarianId = m.Id, @PWho = LTRIM(m.FirstName + N' ' + m.LastName), @PUser = m.UserId, @PSite = si.Name,
               @PVisible = CASE WHEN @IsAdmin = 1 OR (@IsFormator = 1 AND EXISTS (SELECT 1 FROM Seminary.FormatorAssignment AS fa WHERE fa.SeminarianId = m.Id AND fa.StaffId = @CallerStaffId AND fa.ToDate IS NULL))
                                THEN 1 ELSE 0 END
        FROM Seminary.Placement AS p
        JOIN Seminary.Seminarian AS m ON m.Id = p.SeminarianId
        JOIN Seminary.Site AS si ON si.Id = p.SiteId
        WHERE p.Id = @Id AND p.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND @CallerStaffId IS NOT NULL;

        IF @PStatus IS NULL OR @PVisible = 0
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- lookups
    BEGIN
        SELECT @IsAdmin AS IsAdmin, @CanManage AS CanManage;

        SELECT m.Id, LTRIM(m.FirstName + N' ' + m.LastName) AS Name, m.CurrentStageId AS StageId, m.CurrentYearLevelId AS YearLevelId
        FROM Seminary.Seminarian AS m
        WHERE m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND m.Status = 1 AND @CanManage = 1
        ORDER BY m.LastName, m.FirstName, m.Id;

        SELECT si.Id, si.Name, si.PlacementTypeId, si.SupervisorName, si.SupervisorEmail, si.SupervisorPhone
        FROM Seminary.Site AS si WHERE si.SeminaryId = @SeminaryId AND si.IsActive = 1 AND @CallerStaffId IS NOT NULL ORDER BY si.Name, si.Id;

        SELECT t.Id, t.Value AS Name FROM Seminary.MasterValue AS t WHERE t.SeminaryId = @SeminaryId AND t.MasterType = 2 AND t.IsActive = 1 ORDER BY t.SortOrder, t.Id;

        SELECT r.Id, r.Value AS Name FROM Seminary.MasterValue AS r WHERE r.SeminaryId = @SeminaryId AND r.MasterType = 5 AND r.IsActive = 1 ORDER BY r.SortOrder, r.Id;
    END
    ELSE IF @ActionId = 2   -- sites
    BEGIN
        DECLARE @SLike nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Sites TABLE (Id int PRIMARY KEY, Name nvarchar(200), PlacementTypeId int, TypeName nvarchar(150));

        INSERT INTO @Sites
        SELECT si.Id, si.Name, si.PlacementTypeId, t.Value
        FROM Seminary.Site AS si JOIN Seminary.MasterValue AS t ON t.Id = si.PlacementTypeId
        WHERE si.SeminaryId = @SeminaryId AND @CallerStaffId IS NOT NULL
          AND (@SLike IS NULL OR si.Name LIKE @SLike OR si.City LIKE @SLike OR si.SupervisorName LIKE @SLike);

        SELECT si.Id, si.Name, si.PlacementTypeId, r.TypeName, si.AddressLine1, si.AddressLine2, si.City, si.StateId, si.ZipCode, si.CountryId, si.ParishId, pa.Name AS ParishName,
               si.SupervisorName, si.SupervisorEmail, si.SupervisorPhone, si.IsActive,
               (SELECT COUNT(*) FROM Seminary.Placement AS p WHERE p.SiteId = si.Id) AS Placements
        FROM @Sites AS r
        JOIN Seminary.Site AS si ON si.Id = r.Id
        LEFT JOIN dbo.Parish AS pa ON pa.Id = si.ParishId
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Type' THEN r.TypeName END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Type' THEN r.TypeName END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'Name') <> N'Type' THEN r.Name END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'Name') <> N'Type' THEN r.Name END DESC,
            r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Sites;
    END
    ELSE IF @ActionId = 3   -- placements
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Rows TABLE (Id int PRIMARY KEY, SeminarianId int, SeminarianName nvarchar(201), SiteName nvarchar(200), TypeName nvarchar(150), SupervisorName nvarchar(150),
                             EvaluationMethod tinyint, Term tinyint, StartDate date, EndDate date, HoursPerWeek decimal(4,1), Status tinyint);

        INSERT INTO @Rows
        SELECT p.Id, m.Id, LTRIM(m.FirstName + N' ' + m.LastName), si.Name, t.Value, p.SupervisorName, p.EvaluationMethod, p.Term, p.StartDate, p.EndDate, p.ExpectedHoursPerWeek, p.Status
        FROM Seminary.Placement AS p
        JOIN Seminary.Seminarian AS m ON m.Id = p.SeminarianId
        JOIN Seminary.Site AS si ON si.Id = p.SiteId
        JOIN Seminary.MasterValue AS t ON t.Id = p.PlacementTypeId
        LEFT JOIN Seminary.FormatorAssignment AS fa ON fa.SeminarianId = m.Id AND fa.ToDate IS NULL
        WHERE p.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND @CallerStaffId IS NOT NULL
          AND (@IsAdmin = 1 OR (@IsFormator = 1 AND fa.StaffId = @CallerStaffId))
          AND (@Status IS NULL OR p.Status = @Status) AND (@SeminarianId IS NULL OR p.SeminarianId = @SeminarianId)
          AND (@Like IS NULL OR m.FirstName LIKE @Like OR m.LastName LIKE @Like OR si.Name LIKE @Like);

        SELECT r.Id, r.SeminarianId, r.SeminarianName, r.SiteName, r.TypeName, r.SupervisorName, r.EvaluationMethod, r.Term, r.StartDate, r.EndDate, r.HoursPerWeek, r.Status,
               (SELECT ISNULL(SUM(w.Hours), 0) FROM Seminary.WeeklyLog AS w WHERE w.PlacementId = r.Id) AS HoursLogged,
               (SELECT ISNULL(SUM(w.Hours), 0) FROM Seminary.WeeklyLog AS w WHERE w.PlacementId = r.Id AND w.IsConfirmed = 1) AS HoursConfirmed
        FROM @Rows AS r
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Seminarian' THEN r.SeminarianName END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Seminarian' THEN r.SeminarianName END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Site' THEN r.SiteName END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Site' THEN r.SiteName END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Status' THEN r.Status END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Status' THEN r.Status END DESC,
            CASE WHEN ISNULL(@SortBy, N'StartDate') NOT IN (N'Seminarian', N'Site', N'Status') AND @SortDescending = 0 THEN r.StartDate END ASC,
            CASE WHEN ISNULL(@SortBy, N'StartDate') NOT IN (N'Seminarian', N'Site', N'Status') AND @SortDescending = 1 THEN r.StartDate END DESC,
            r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 4   -- placement
    BEGIN
        SELECT 1 AS Result;

        SELECT p.Id, p.SeminarianId, @PWho AS SeminarianName, ISNULL(d.Name, cg.Name) AS SponsorName, p.SiteId, si.Name AS SiteName, p.PlacementTypeId, t.Value AS TypeName,
               p.SupervisorName, p.SupervisorEmail, p.SupervisorPhone, p.EvaluationMethod, p.StartDate, p.EndDate, p.Term, p.ExpectedHoursPerWeek AS HoursPerWeek, p.LearningGoals AS Goals,
               p.SponsorApprovedBy, p.SponsorApprovedOn, p.Status, p.ReviewComment,
               (SELECT ISNULL(SUM(w.Hours), 0) FROM Seminary.WeeklyLog AS w WHERE w.PlacementId = p.Id) AS HoursLogged,
               (SELECT ISNULL(SUM(w.Hours), 0) FROM Seminary.WeeklyLog AS w WHERE w.PlacementId = p.Id AND w.IsConfirmed = 1) AS HoursConfirmed,
               @CanManage AS CanManage
        FROM Seminary.Placement AS p
        JOIN Seminary.Seminarian AS m ON m.Id = p.SeminarianId
        JOIN Seminary.Site AS si ON si.Id = p.SiteId
        JOIN Seminary.MasterValue AS t ON t.Id = p.PlacementTypeId
        LEFT JOIN dbo.Diocese AS d ON d.Id = m.SponsorDioceseId
        LEFT JOIN dbo.Congregation AS cg ON cg.Id = m.SponsorCongregationId
        WHERE p.Id = @Id;

        SELECT w.Id, w.WeekStarting, w.Hours, w.Activities, w.IsConfirmed, w.ConfirmedAt, w.ConfirmedByAdmin
        FROM Seminary.WeeklyLog AS w WHERE w.PlacementId = @Id ORDER BY w.WeekStarting, w.Id;

        SELECT se.Id, se.EvaluationType, se.Channel, se.OverallComment, se.SubmittedByName, se.SubmittedAt, se.ReviewedAt, se.AttachedEvaluationId,
               CAST(CASE WHEN se.AccessTokenHash IS NULL THEN 0 ELSE 1 END AS bit) AS LinkSent
        FROM Seminary.SupervisorEvaluation AS se WHERE se.PlacementId = @Id ORDER BY se.EvaluationType;

        SELECT i.SupervisorEvaluationId, i.Skill, i.RatingId, r.Value AS RatingName, i.Comment
        FROM Seminary.SupervisorEvaluationItem AS i
        JOIN Seminary.SupervisorEvaluation AS se ON se.Id = i.SupervisorEvaluationId
        LEFT JOIN Seminary.MasterValue AS r ON r.Id = i.RatingId
        WHERE se.PlacementId = @Id
        ORDER BY se.EvaluationType, i.SortOrder, i.Id;

        SELECT l.CreatedAt AS At, LTRIM(ISNULL(ua.FirstName, N'') + N' ' + ISNULL(ua.LastName, N'')) AS [By], l.Detail AS [Text]
        FROM Seminary.AuditLog AS l
        LEFT JOIN Seminary.UserAccount AS ua ON ua.Id = l.UserId
        WHERE l.RecordType = 4 AND l.RecordId = @Id AND l.SeminaryId = @SeminaryId
        ORDER BY l.Id DESC;
    END
    ELSE IF @ActionId = 5   -- save site
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Seminary.MasterValue AS t WHERE t.Id = @PlacementTypeId AND t.SeminaryId = @SeminaryId AND t.MasterType = 2)
           OR (@StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.Id = @StateId))
           OR (@CountryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Country AS co WHERE co.Id = @CountryId))
           OR (@ParishId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Parish AS pa WHERE pa.Id = @ParishId))
           OR (ISNULL(@Id, 0) > 0 AND NOT EXISTS (SELECT 1 FROM Seminary.Site AS si WHERE si.Id = @Id AND si.SeminaryId = @SeminaryId))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Seminary.Site AS si WHERE si.SeminaryId = @SeminaryId AND si.Name = LTRIM(RTRIM(@Name)) AND si.Id <> ISNULL(@Id, 0))
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        DECLARE @SiteNew int = NULLIF(@Id, 0);
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @SiteNew IS NULL
            BEGIN
                INSERT INTO Seminary.Site (SeminaryId, Name, PlacementTypeId, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, ParishId, SupervisorName, SupervisorEmail,
                                           SupervisorPhone, IsActive, CreatedBy)
                VALUES (@SeminaryId, LTRIM(RTRIM(@Name)), @PlacementTypeId, NULLIF(LTRIM(RTRIM(@AddressLine1)), N''), NULLIF(LTRIM(RTRIM(@AddressLine2)), N''), NULLIF(LTRIM(RTRIM(@City)), N''),
                        @StateId, NULLIF(LTRIM(RTRIM(@ZipCode)), N''), @CountryId, @ParishId, NULLIF(LTRIM(RTRIM(@SupervisorName)), N''), NULLIF(LTRIM(RTRIM(@SupervisorEmail)), N''),
                        NULLIF(LTRIM(RTRIM(@SupervisorPhone)), N''), ISNULL(@IsActive, 1), @UserId);
                SET @SiteNew = SCOPE_IDENTITY();
            END
            ELSE
                UPDATE Seminary.Site
                SET Name = LTRIM(RTRIM(@Name)), PlacementTypeId = @PlacementTypeId, AddressLine1 = NULLIF(LTRIM(RTRIM(@AddressLine1)), N''), AddressLine2 = NULLIF(LTRIM(RTRIM(@AddressLine2)), N''),
                    City = NULLIF(LTRIM(RTRIM(@City)), N''), StateId = @StateId, ZipCode = NULLIF(LTRIM(RTRIM(@ZipCode)), N''), CountryId = @CountryId, ParishId = @ParishId,
                    SupervisorName = NULLIF(LTRIM(RTRIM(@SupervisorName)), N''), SupervisorEmail = NULLIF(LTRIM(RTRIM(@SupervisorEmail)), N''),
                    SupervisorPhone = NULLIF(LTRIM(RTRIM(@SupervisorPhone)), N''), IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @SiteNew;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Internships', CASE WHEN NULLIF(@Id, 0) IS NULL THEN 1 ELSE 2 END,
                    LEFT(N'Internship site ' + LTRIM(RTRIM(@Name)) + CASE WHEN NULLIF(@Id, 0) IS NULL THEN N' added.' ELSE N' changed.' END, 1000));

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @SiteNew AS Result;
    END
    ELSE IF @ActionId = 6   -- save placement
    BEGIN
        DECLARE @SiteType int, @SiteSupName nvarchar(150), @SiteSupEmail nvarchar(256), @SiteSupPhone nvarchar(30), @SiteName nvarchar(200), @Who nvarchar(201);
        SELECT @SiteType = si.PlacementTypeId, @SiteSupName = si.SupervisorName, @SiteSupEmail = si.SupervisorEmail, @SiteSupPhone = si.SupervisorPhone, @SiteName = si.Name
        FROM Seminary.Site AS si WHERE si.Id = @SiteId AND si.SeminaryId = @SeminaryId AND si.IsActive = 1;
        SELECT @Who = LTRIM(m.FirstName + N' ' + m.LastName) FROM Seminary.Seminarian AS m WHERE m.Id = @SeminarianId AND m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND m.Status IN (1, 2);

        IF @SiteType IS NULL OR @Who IS NULL
           OR (@PlacementTypeId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Seminary.MasterValue AS t WHERE t.Id = @PlacementTypeId AND t.SeminaryId = @SeminaryId AND t.MasterType = 2))
           OR (ISNULL(@Id, 0) > 0 AND NOT EXISTS (SELECT 1 FROM Seminary.Placement AS p WHERE p.Id = @Id AND p.SeminaryId = @SeminaryId))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF ISNULL(@Id, 0) > 0 AND EXISTS (SELECT 1 FROM Seminary.Placement AS p WHERE p.Id = @Id AND p.Status <> 1)
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        DECLARE @SupName nvarchar(150) = ISNULL(NULLIF(LTRIM(RTRIM(@SupervisorName)), N''), @SiteSupName);
        IF @SupName IS NULL AND @EvaluationMethod <> 3
        BEGIN
            SELECT -41 AS Result;   -- no supervisor on the form or on the site
            RETURN;
        END

        DECLARE @PlacementNew int = NULLIF(@Id, 0);
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @PlacementNew IS NULL
            BEGIN
                INSERT INTO Seminary.Placement (SeminaryId, SeminarianId, PlacementTypeId, SiteId, SupervisorName, SupervisorEmail, SupervisorPhone, EvaluationMethod, StartDate, EndDate, Term,
                                                ExpectedHoursPerWeek, LearningGoals, CreatedBy)
                VALUES (@SeminaryId, @SeminarianId, ISNULL(@PlacementTypeId, @SiteType), @SiteId, @SupName, ISNULL(NULLIF(LTRIM(RTRIM(@SupervisorEmail)), N''), @SiteSupEmail),
                        ISNULL(NULLIF(LTRIM(RTRIM(@SupervisorPhone)), N''), @SiteSupPhone), @EvaluationMethod, @StartDate, @EndDate, @Term, @HoursPerWeek, NULLIF(LTRIM(RTRIM(@Goals)), N''), @UserId);
                SET @PlacementNew = SCOPE_IDENTITY();
            END
            ELSE
                UPDATE Seminary.Placement
                SET SeminarianId = @SeminarianId, PlacementTypeId = ISNULL(@PlacementTypeId, @SiteType), SiteId = @SiteId, SupervisorName = @SupName,
                    SupervisorEmail = ISNULL(NULLIF(LTRIM(RTRIM(@SupervisorEmail)), N''), @SiteSupEmail), SupervisorPhone = ISNULL(NULLIF(LTRIM(RTRIM(@SupervisorPhone)), N''), @SiteSupPhone),
                    EvaluationMethod = @EvaluationMethod, StartDate = @StartDate, EndDate = @EndDate, Term = @Term, ExpectedHoursPerWeek = @HoursPerWeek,
                    LearningGoals = NULLIF(LTRIM(RTRIM(@Goals)), N''), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @PlacementNew;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Internships', 4, @PlacementNew, CASE WHEN NULLIF(@Id, 0) IS NULL THEN 1 ELSE 2 END,
                    LEFT(CASE WHEN NULLIF(@Id, 0) IS NULL THEN N'Placement proposed for ' + @Who + N' at ' + @SiteName + N'; waiting for the sponsor''s site approval.'
                              ELSE N'Placement details changed.' END, 1000));

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @PlacementNew AS Result;
    END
    ELSE IF @ActionId IN (7, 8)   -- the sponsor's site approval / start
    BEGIN
        IF (@ActionId = 7 AND @PStatus <> 1) OR (@ActionId = 8 AND @PStatus <> 2)
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 7
            BEGIN
                UPDATE Seminary.Placement
                SET Status = 2, SponsorApprovedBy = LTRIM(RTRIM(@SponsorApprovedBy)), SponsorApprovedOn = @SponsorApprovedOn, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
                VALUES (@SeminaryId, @UserId, 1, N'Internships', 4, @Id, 2,
                        LEFT(N'Site approved by the sponsor (' + LTRIM(RTRIM(@SponsorApprovedBy)) + N', ' + CONVERT(nvarchar(10), @SponsorApprovedOn, 23) + N').', 1000));
            END
            ELSE
            BEGIN
                UPDATE Seminary.Placement SET Status = 3, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

                INSERT INTO Seminary.SupervisorEvaluation (PlacementId, EvaluationType, Channel, CreatedBy)
                SELECT @Id, x.EvaluationType, p.EvaluationMethod, @UserId
                FROM Seminary.Placement AS p CROSS JOIN (VALUES (CAST(1 AS tinyint)), (CAST(2 AS tinyint))) AS x (EvaluationType)
                WHERE p.Id = @Id AND NOT EXISTS (SELECT 1 FROM Seminary.SupervisorEvaluation AS se WHERE se.PlacementId = @Id AND se.EvaluationType = x.EvaluationType);

                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
                VALUES (@SeminaryId, @UserId, 1, N'Internships', 4, @Id, 2, N'Placement started.');

                IF @PUser IS NOT NULL
                    INSERT INTO Seminary.Notification (SeminaryId, RecipientUserId, NotificationType, Title, Message, RecordType, RecordId)
                    VALUES (@SeminaryId, @PUser, 1, N'Placement Started', LEFT(N'Your placement at ' + @PSite + N' has started. Log your hours each week.', 1000), 4, @Id);
            END

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 9   -- the Admin confirms a week
    BEGIN
        DECLARE @LogWeek date, @LogConfirmed bit;
        SELECT @LogWeek = w.WeekStarting, @LogConfirmed = w.IsConfirmed FROM Seminary.WeeklyLog AS w WHERE w.Id = @LogId AND w.PlacementId = @Id;

        IF @LogWeek IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @PStatus NOT IN (3, 4) OR @LogConfirmed = 1
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.WeeklyLog SET IsConfirmed = 1, ConfirmedAt = SYSUTCDATETIME(), ConfirmedByAdmin = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @LogId;
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Internships', 4, @Id, 2, N'Week of ' + CONVERT(nvarchar(10), @LogWeek, 23) + N' confirmed by the Admin for the supervisor.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 10  -- a supervisor evaluation received outside the portal
    BEGIN
        DECLARE @EvalId int, @EvalReviewed bit;
        SELECT @EvalId = se.Id, @EvalReviewed = CASE WHEN se.ReviewedAt IS NULL THEN 0 ELSE 1 END
        FROM Seminary.SupervisorEvaluation AS se WHERE se.PlacementId = @Id AND se.EvaluationType = @EvaluationType;

        IF @PStatus NOT IN (3, 4) OR @EvalId IS NULL OR @EvalReviewed = 1
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.SupervisorEvaluation
            SET OverallComment = NULLIF(LTRIM(RTRIM(@Comment)), N''), SubmittedByName = LTRIM(RTRIM(@SubmittedByName)), SubmittedAt = SYSUTCDATETIME(), Channel = 3,
                AccessTokenHash = NULL, TokenExpiresAt = NULL, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @EvalId;

            DELETE FROM Seminary.SupervisorEvaluationItem WHERE SupervisorEvaluationId = @EvalId;
            INSERT INTO Seminary.SupervisorEvaluationItem (SupervisorEvaluationId, Skill, RatingId, Comment, SortOrder)
            SELECT @EvalId, LEFT(LTRIM(RTRIM(x.Skill)), 150), r.Id, NULLIF(LEFT(LTRIM(RTRIM(x.Comment)), 1000), N''), ROW_NUMBER() OVER (ORDER BY (SELECT NULL))
            FROM OPENJSON(@ItemsJson) WITH (Skill nvarchar(150) '$.Skill', RatingId int '$.RatingId', Comment nvarchar(1000) '$.Comment') AS x
            LEFT JOIN Seminary.MasterValue AS r ON r.Id = x.RatingId AND r.SeminaryId = @SeminaryId AND r.MasterType = 5
            WHERE NULLIF(LTRIM(RTRIM(x.Skill)), N'') IS NOT NULL;

            IF @EvaluationType = 2
                UPDATE Seminary.Placement SET Status = 4, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND Status = 3;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Internships', 4, @Id, 2,
                    LEFT(CASE @EvaluationType WHEN 1 THEN N'Mid-Point' ELSE N'Final' END + N' supervisor evaluation recorded (from ' + LTRIM(RTRIM(@SubmittedByName)) + N').', 1000));

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 11  -- review the final supervisor evaluation
    BEGIN
        IF @PStatus <> 4
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        DECLARE @AttachTo int;
        IF @AttachToEvaluation = 1
        BEGIN
            SELECT TOP (1) @AttachTo = e.Id
            FROM Seminary.Evaluation AS e JOIN Seminary.EvaluationCycle AS c ON c.Id = e.CycleId
            WHERE e.SeminarianId = @PSeminarianId AND c.SeminaryId = @SeminaryId AND c.Status = 1 AND e.Status IN (1, 2, 3)
            ORDER BY c.AcademicYearId DESC, c.Id DESC, e.VersionNumber DESC;

            IF @AttachTo IS NULL
            BEGIN
                SELECT -40 AS Result;
                RETURN;
            END
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Placement SET Status = 5, ReviewComment = LTRIM(RTRIM(@Comment)), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            UPDATE Seminary.SupervisorEvaluation SET ReviewedBy = @UserId, ReviewedAt = SYSUTCDATETIME(), AttachedEvaluationId = @AttachTo, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE PlacementId = @Id AND EvaluationType = 2;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Internships', 4, @Id, 2,
                    CASE WHEN @AttachTo IS NULL THEN N'Final supervisor evaluation reviewed.' ELSE N'Final supervisor evaluation reviewed and attached to the annual evaluation (Pastoral).' END);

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
