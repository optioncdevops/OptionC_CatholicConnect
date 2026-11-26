-- Donor.usp_Feedback_Manage (text of 028) version 2: the feedback lists are searched on everything they show, not only the start of the feedback text or of the donor's first or last name (owner request, same approach as ../2.Script/168).
-- ActionId 4 (My Feedback): the Event, the feedback type text (Appreciation, Improvement, Positive Notes), the Feedback text, the Reply text, who replied, and the posted and replied dates (MM/DD/YYYY).
-- ActionId 6 (the Admin feedback list): the donor who posted (First Last and Last, First) plus the same columns. ActionId 5 (the Admin donor summary) shows only the donor name and two counts, so its search is the donor name,
-- now matched anywhere in the text. The two Admin lists still share the one filter that fills #Rows, so the page and the TotalCount stay equal.
-- The wildcards of the typed text are escaped. Nothing else changes: same parameters, result sets, sorting, paging and every other ActionId as in 028.
-- Cost: contains-match is not SARGable (the earlier prefix match could not use an index either on the text column). Every list keeps its scope first (DonorId = the caller; OrgId = the organisation of the Admin), the extra
-- joins are single-row primary-key lookups. Check the plan on realistic volume.
-- Depends on: 028_Donor_Feedback.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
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
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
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
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR CASE f.FeedbackTypeId WHEN 1 THEN N'Appreciation' WHEN 2 THEN N'Improvement' WHEN 3 THEN N'Positive Notes' ELSE N'' END LIKE @Pattern OR f.FeedBack LIKE @Pattern OR f.Response LIKE @Pattern OR NULLIF(LTRIM(RTRIM(CONCAT(r.FirstName, N' ', r.LastName))), N'') LIKE @Pattern OR CONVERT(nvarchar(10), f.PostedOn, 101) LIKE @Pattern OR CONVERT(nvarchar(10), f.RespondedOn, 101) LIKE @Pattern)
        ORDER BY CASE WHEN @SortDescending = 0 THEN f.PostedOn END DESC,
                 CASE WHEN @SortDescending = 0 THEN f.FeedbackId END DESC,
                 CASE WHEN @SortDescending = 1 THEN f.PostedOn END ASC,
                 f.FeedbackId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.Feedback AS f
        LEFT JOIN Donor.Event AS e ON e.EventId = f.EventId AND e.OrgId = f.OrgId
        LEFT JOIN dbo.UserDetails AS r ON r.UserId = f.RespondedBy
        WHERE f.DonorId = @UserId
          AND (@OrganizationId IS NULL OR f.OrgId = @OrganizationId)
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR CASE f.FeedbackTypeId WHEN 1 THEN N'Appreciation' WHEN 2 THEN N'Improvement' WHEN 3 THEN N'Positive Notes' ELSE N'' END LIKE @Pattern OR f.FeedBack LIKE @Pattern OR f.Response LIKE @Pattern OR NULLIF(LTRIM(RTRIM(CONCAT(r.FirstName, N' ', r.LastName))), N'') LIKE @Pattern OR CONVERT(nvarchar(10), f.PostedOn, 101) LIKE @Pattern OR CONVERT(nvarchar(10), f.RespondedOn, 101) LIKE @Pattern)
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
        LEFT JOIN Donor.Event AS ev ON ev.EventId = f.EventId AND f.OrgId = ev.OrgId
        LEFT JOIN dbo.UserDetails AS a ON a.UserId = f.RespondedBy
        WHERE f.OrgId = @OrgId AND @OrgId > 0
          AND (@DateFrom IS NULL OR f.PostedOn >= @DateFrom)
          AND (@DateTo IS NULL OR f.PostedOn <= @DateTo)
          AND (@DonorId IS NULL OR f.DonorId = @DonorId)
          AND (@EventId IS NULL OR f.EventId = @EventId)
          AND (@FeedbackTypeId IS NULL OR f.FeedbackTypeId = @FeedbackTypeId)
          AND (@Pattern IS NULL OR LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) LIKE @Pattern OR LTRIM(RTRIM(CONCAT(u.LastName, N', ', u.FirstName))) LIKE @Pattern
          OR (@ActionId = 6 AND (ev.EventName LIKE @Pattern OR CASE f.FeedbackTypeId WHEN 1 THEN N'Appreciation' WHEN 2 THEN N'Improvement' WHEN 3 THEN N'Positive Notes' ELSE N'' END LIKE @Pattern OR f.FeedBack LIKE @Pattern OR f.Response LIKE @Pattern OR NULLIF(LTRIM(RTRIM(CONCAT(a.FirstName, N' ', a.LastName))), N'') LIKE @Pattern
                                 OR CONVERT(nvarchar(10), f.PostedOn, 101) LIKE @Pattern OR CONVERT(nvarchar(10), f.RespondedOn, 101) LIKE @Pattern)))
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
