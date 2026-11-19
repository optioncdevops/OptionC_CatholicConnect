-- Donor feedback and the Admin's replies (Donor phase 5 slice A, PHASE.md 1.1 "Feedback (G7)" and "Feedback replies (G7)"; items D-B.10,
-- D-B.11). Legacy re-specified (read with OBJECT_DEFINITION and the page scripts, analysis
-- Doc/Migration/Donor/Inventory/G_phase5_feedback_surveys_recheck.md 1.1, 1.2): Donor.GetFeedbackOnDonor 1 (save, my organisations with
-- Total / Responded, my feedback) and 2 (event picker), Donor.GetFeedbackOnDonorAdmin (donor summary, events, feedback rows, donor picker; the
-- reply when @ResponseByAdmin is set).
-- Not carried over (defects 1, 5, 17 to 19, 25): the donor, organisation and replier from the browser; state changes through GET; no check of
-- the organisation, the event, the type or the length; EventId -1; Ref_DonorDetails read without IsDeleted; organisations without feedback
-- dropped; the reply through the read procedure, any number of times, without an organisation check; RespondedOn built from PostedOn; the
-- headers counted over all dates while the rows used today; event names from Event.Events; deleted events in the pickers.
-- Kept from the legacy: the table Donor.Feedback and its 4 rows (unchanged); the types 1 Appreciation, 2 Improvement, 3 Positive Notes; the
-- texts at most 500 characters (the legacy browser limit; the columns are varchar(2000)); PostedOn = the server date and PostedTime = the server
-- time of the save (GETDATE(), as the legacy and the other Donor.* legacy columns); one reply per feedback (the legacy UI rule, now on the server);
-- the Admin filters donor, event, type, start and end date; the donors of the picker are the donors who posted to the organisation.
--
-- Objects:
--   IX_Feedback_OrgId_PostedOn   Donor.Feedback (OrgId, PostedOn DESC, FeedbackId DESC) INCLUDE (DonorId, EventId, FeedbackTypeId, RespondedBy).
--   IX_Feedback_DonorId_OrgId    Donor.Feedback (DonorId, OrgId) INCLUDE (PostedOn, RespondedBy).
--   Donor.usp_Feedback_Manage (@UserId, @OrgId and @RoleId of the token), @ActionId in ascending order with no gaps:
--       1 = save (DefaultNumber.One; Donor; @OrganizationId, @EventId optional, @FeedbackTypeId 1 to 3, @Feedback): outcome 2 when the
--           organisation is not one of the caller's (Donor.fn_UserOrganization: home or accepted, not-deleted membership) or the event is not a
--           fund-raising, not-deleted event of it; else one row (EventId NULL when none). Answer: Outcome, FeedbackId.
--       2 = my organisations (DefaultNumber.Two; Donor): the caller's organisations by name with TotalCount and RespondedCount of his feedback
--           (0 / 0 included; the legacy dropped them). Bounded (a donor's memberships), not paged.
--       3 = event picker (DefaultNumber.Three; Donor: @OrganizationId must be one of his; Admin (@RoleId 2): the token's @OrgId): result set 1
--           the organisation (no row when not allowed), result set 2 its fund-raising, not-deleted events (EventId, EventName) by name.
--       4 = my feedback (DefaultNumber.Four; Donor; paged; @OrganizationId optional): sort posted (default, newest first), search = feedback
--           text prefix; result set 1 one page, result set 2 TotalCount.
--       5 = donor summary (DefaultNumber.Five; Admin; paged; filters @DonorId, @EventId, @FeedbackTypeId, @DateFrom, @DateTo on PostedOn): one
--           row per donor with feedback in the filter (DonorId, DonorName, TotalCount, RespondedCount); sort name (default), total; search =
--           first or last name prefix; result set 2 TotalCount.
--       6 = feedback list (DefaultNumber.Six; Admin; paged; the same filters): sort posted (default, newest first), donor; result set 2 TotalCount.
--       7 = donor picker (DefaultNumber.Seven; Admin): the donors who posted feedback to the organisation (DonorId, DonorName), by name. Bounded.
--       8 = reply (DefaultNumber.Eight; Admin; @FeedbackId, @Response): outcome 2 when the feedback is not of @OrgId; outcome 3 when it is
--           replied already (read under UPDLOCK, HOLDLOCK); else Response, RespondedOn = GETDATE(), RespondedBy = @UserId. Answer: Outcome.
--       Any other @ActionId is raised with THROW 50001.
--   Outcome codes (the Application enum FeedbackOutcome): 1 done, 2 not found, 3 already replied.
-- Indexes relied on: the two above, the primary keys of Donor.Feedback, Donor.Event, dbo.UserDetails, dbo.Organizations,
-- IX_Event_OrgId_IsDeleted_StartDate (013), IX_Ref_DonorDetails_DonorId (004).
-- Plan check (2026-11-18, SET STATISTICS IO ON, real data): see the phase 5 LOG.md. The 100,000-row seed of rule 0.28 is waived by the owner.
-- Depends on: 012 (Donor.fn_UserOrganization), 013 (Donor.Event). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Feedback_OrgId_PostedOn' AND object_id = OBJECT_ID(N'Donor.Feedback'))
    CREATE INDEX IX_Feedback_OrgId_PostedOn ON Donor.Feedback (OrgId, PostedOn DESC, FeedbackId DESC) INCLUDE (DonorId, EventId, FeedbackTypeId, RespondedBy);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Feedback_DonorId_OrgId' AND object_id = OBJECT_ID(N'Donor.Feedback'))
    CREATE INDEX IX_Feedback_DonorId_OrgId ON Donor.Feedback (DonorId, OrgId) INCLUDE (PostedOn, RespondedBy);
GO

CREATE OR ALTER PROCEDURE Donor.usp_Feedback_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @OrganizationId int           = NULL,
    @EventId        int           = NULL,
    @FeedbackTypeId int           = NULL,
    @Feedback       varchar(500)  = NULL,
    @FeedbackId     int           = NULL,
    @Response       varchar(500)  = NULL,
    @DonorId        int           = NULL,
    @DateFrom       date          = NULL,
    @DateTo         date          = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @NewId int = 0, @Allowed int, @Replied varchar(2000), @FoundOrg int;

    -- the organisation a donor names (1, 3): home or accepted, not-deleted membership
    IF @ActionId IN (1, 3) AND ISNULL(@RoleId, 0) <> 2
        SELECT TOP (1) @Allowed = m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        WHERE m.OrganizationId = @OrganizationId AND m.IsDeleted = 0 AND m.Isaccepted = 1;
    ELSE IF @ActionId = 3
        SET @Allowed = NULLIF(@OrgId, 0);

    IF @ActionId = 1        -- save
    BEGIN
        IF @Allowed IS NULL
           OR @FeedbackTypeId NOT IN (1, 2, 3)
           OR (@EventId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Donor.Event AS e
                                                    WHERE e.EventId = @EventId AND e.OrgId = @Allowed AND e.IsFundRaising = 1 AND e.IsDeleted = 0))
            SET @Outcome = 2;
        ELSE
        BEGIN
            INSERT INTO Donor.Feedback (DonorId, FeedbackTypeId, PostedOn, FeedBack, OrgId, EventId, PostedTime)
            VALUES (@UserId, @FeedbackTypeId, CAST(GETDATE() AS date), LTRIM(RTRIM(@Feedback)), @Allowed, @EventId, CAST(GETDATE() AS time(0)));
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
        END

        SELECT @Outcome AS Outcome, @NewId AS FeedbackId;
    END
    ELSE IF @ActionId = 2   -- my organisations with Total / Responded
        SELECT o.OrganizationId, ISNULL(o.OrganizationName, '') AS OrganizationName,
               COUNT(f.FeedbackId) AS TotalCount,
               SUM(CASE WHEN f.RespondedBy IS NOT NULL THEN 1 ELSE 0 END) AS RespondedCount
        FROM (SELECT DISTINCT m.OrganizationId FROM Donor.fn_UserOrganization(@UserId) AS m WHERE m.IsDeleted = 0 AND m.Isaccepted = 1) AS g
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = g.OrganizationId
        LEFT JOIN Donor.Feedback AS f ON f.DonorId = @UserId AND f.OrgId = g.OrganizationId
        GROUP BY o.OrganizationId, o.OrganizationName
        ORDER BY o.OrganizationName, o.OrganizationId;
    ELSE IF @ActionId = 3   -- event picker of an organisation
    BEGIN
        SELECT @Allowed AS OrganizationId WHERE @Allowed IS NOT NULL;

        SELECT e.EventId, e.EventName
        FROM Donor.Event AS e
        WHERE @Allowed IS NOT NULL AND e.OrgId = @Allowed AND e.IsFundRaising = 1 AND e.IsDeleted = 0
        ORDER BY e.EventName, e.EventId;
    END
    ELSE IF @ActionId = 4   -- my feedback (paged)
    BEGIN
        SELECT f.FeedbackId, f.OrgId AS OrganizationId, ISNULL(o.OrganizationName, '') AS OrganizationName, e.EventName, f.FeedbackTypeId,
               CASE f.FeedbackTypeId WHEN 1 THEN 'Appreciation' WHEN 2 THEN 'Improvement' WHEN 3 THEN 'Positive Notes' ELSE '' END AS FeedbackTypeName,
               f.FeedBack AS Feedback, CAST(f.PostedOn AS datetime) + CAST(ISNULL(f.PostedTime, CAST('00:00' AS time)) AS datetime) AS PostedOn,
               f.Response, NULLIF(LTRIM(RTRIM(CONCAT(r.FirstName, ' ', r.LastName))), '') AS RespondedByName, f.RespondedOn
        FROM Donor.Feedback AS f
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = f.OrgId
        LEFT JOIN Donor.Event AS e ON e.EventId = f.EventId AND e.OrgId = f.OrgId
        LEFT JOIN dbo.UserDetails AS r ON r.UserId = f.RespondedBy
        WHERE f.DonorId = @UserId
          AND (@OrganizationId IS NULL OR f.OrgId = @OrganizationId)
          AND (@Search IS NULL OR f.FeedBack LIKE @Search + '%')
        ORDER BY CASE WHEN @SortDescending = 0 THEN f.PostedOn END DESC,
                 CASE WHEN @SortDescending = 0 THEN f.FeedbackId END DESC,
                 CASE WHEN @SortDescending = 1 THEN f.PostedOn END ASC,
                 f.FeedbackId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.Feedback AS f
        WHERE f.DonorId = @UserId
          AND (@OrganizationId IS NULL OR f.OrgId = @OrganizationId)
          AND (@Search IS NULL OR f.FeedBack LIKE @Search + '%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId IN (5, 6)   -- Admin: donor summary or feedback list in the filter
    BEGIN
        CREATE TABLE #Rows (FeedbackId int NOT NULL PRIMARY KEY, DonorId int NOT NULL, PostedOn date NULL, IsResponded bit NOT NULL,
                            DonorName varchar(110) NOT NULL);

        INSERT INTO #Rows (FeedbackId, DonorId, PostedOn, IsResponded, DonorName)
        SELECT f.FeedbackId, f.DonorId, f.PostedOn, CASE WHEN f.RespondedBy IS NOT NULL THEN 1 ELSE 0 END,
               ISNULL(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), '')
        FROM Donor.Feedback AS f
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = f.DonorId
        WHERE f.OrgId = @OrgId AND @OrgId > 0
          AND (@DateFrom IS NULL OR f.PostedOn >= @DateFrom)
          AND (@DateTo IS NULL OR f.PostedOn <= @DateTo)
          AND (@DonorId IS NULL OR f.DonorId = @DonorId)
          AND (@EventId IS NULL OR f.EventId = @EventId)
          AND (@FeedbackTypeId IS NULL OR f.FeedbackTypeId = @FeedbackTypeId)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%')
        OPTION (RECOMPILE);

        IF @ActionId = 5
        BEGIN
            SELECT x.DonorId, x.DonorName, x.TotalCount, x.RespondedCount
            FROM (SELECT r.DonorId, MAX(r.DonorName) AS DonorName, COUNT(*) AS TotalCount, SUM(CAST(r.IsResponded AS int)) AS RespondedCount
                  FROM #Rows AS r GROUP BY r.DonorId) AS x
            ORDER BY CASE WHEN @SortBy = 'total' AND @SortDescending = 0 THEN x.TotalCount END ASC,
                     CASE WHEN @SortBy = 'total' AND @SortDescending = 1 THEN x.TotalCount END DESC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'total' AND @SortDescending = 0 THEN x.DonorName END ASC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'total' AND @SortDescending = 1 THEN x.DonorName END DESC,
                     x.DonorId
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

            SELECT COUNT(DISTINCT r.DonorId) AS TotalCount FROM #Rows AS r;
        END
        ELSE
        BEGIN
            CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, FeedbackId int NOT NULL);

            INSERT INTO #Page (FeedbackId)
            SELECT r.FeedbackId
            FROM #Rows AS r
            ORDER BY CASE WHEN @SortBy = 'donor' AND @SortDescending = 0 THEN r.DonorName END ASC,
                     CASE WHEN @SortBy = 'donor' AND @SortDescending = 1 THEN r.DonorName END DESC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'donor' AND @SortDescending = 0 THEN r.PostedOn END DESC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'donor' AND @SortDescending = 0 THEN r.FeedbackId END DESC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'donor' AND @SortDescending = 1 THEN r.PostedOn END ASC,
                     r.FeedbackId
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

            SELECT f.FeedbackId, f.DonorId, r.DonorName AS PostedByName, e.EventName, f.FeedbackTypeId,
                   CASE f.FeedbackTypeId WHEN 1 THEN 'Appreciation' WHEN 2 THEN 'Improvement' WHEN 3 THEN 'Positive Notes' ELSE '' END AS FeedbackTypeName,
                   f.FeedBack AS Feedback, CAST(f.PostedOn AS datetime) + CAST(ISNULL(f.PostedTime, CAST('00:00' AS time)) AS datetime) AS PostedOn,
                   f.Response, NULLIF(LTRIM(RTRIM(CONCAT(a.FirstName, ' ', a.LastName))), '') AS RespondedByName, f.RespondedOn,
                   CAST(CASE WHEN f.RespondedBy IS NULL THEN 1 ELSE 0 END AS bit) AS CanReply
            FROM #Page AS p
            INNER JOIN #Rows AS r ON r.FeedbackId = p.FeedbackId
            INNER JOIN Donor.Feedback AS f ON f.FeedbackId = p.FeedbackId
            LEFT JOIN Donor.Event AS e ON e.EventId = f.EventId AND e.OrgId = f.OrgId
            LEFT JOIN dbo.UserDetails AS a ON a.UserId = f.RespondedBy
            ORDER BY p.RowNo;

            SELECT COUNT(1) AS TotalCount FROM #Rows;
        END
    END
    ELSE IF @ActionId = 7   -- donor picker: the donors who posted to the organisation
        SELECT x.DonorId, x.DonorName
        FROM (SELECT DISTINCT f.DonorId, ISNULL(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), '') AS DonorName
              FROM Donor.Feedback AS f
              LEFT JOIN dbo.UserDetails AS u ON u.UserId = f.DonorId
              WHERE f.OrgId = @OrgId AND @OrgId > 0) AS x
        ORDER BY x.DonorName, x.DonorId;
    ELSE IF @ActionId = 8   -- reply (one per feedback)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @FoundOrg = f.OrgId, @Replied = CASE WHEN f.RespondedBy IS NOT NULL OR NULLIF(LTRIM(RTRIM(f.Response)), '') IS NOT NULL THEN 'Y' END
            FROM Donor.Feedback AS f WITH (UPDLOCK, HOLDLOCK)
            WHERE f.FeedbackId = @FeedbackId AND f.OrgId = @OrgId AND @OrgId > 0;

            IF @FoundOrg IS NULL
                SET @Outcome = 2;
            ELSE IF @Replied IS NOT NULL
                SET @Outcome = 3;
            ELSE
                UPDATE Donor.Feedback SET Response = LTRIM(RTRIM(@Response)), RespondedOn = GETDATE(), RespondedBy = @UserId WHERE FeedbackId = @FeedbackId;

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
