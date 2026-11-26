-- Donor.usp_Event_Manage (text of 047), Donor.usp_EventDonor_Manage (text of 049) and Donor.usp_EventShare_Manage (text of 026) version 2: the Events, Event Cards, Upcoming Events, Event Settings and
-- Shared Events grids are searched on every column they show, not only the start of the event name (owner request, same approach as ../2.Script/168).
-- usp_Event_Manage ActionId 5 (Events list): Event Name, Start Date, End Date (MM/DD/YYYY), Location, Fund Raising (Yes / No), Target Amount ($1,234.50, fund raising events), In Kind Gifts (Yes), Posted On, Status (the display
-- status text: Planning, Active, Completed, Suspended), Items and Images (the counts the grid shows). Overall Funds Raised and Donor Count (read from Donor.fn_OrganizationDonation for the organisation, only when a search text is typed) are searched too.
-- usp_EventDonor_Manage ActionId 1 (donor event cards): Event Name, Organization Name, Description, Status text, Goal ($) and Raised ($, when the card shows it); ActionId 4 (Upcoming Events): Event Name, Goal, Raised and Event Date;
-- ActionId 5 (Event Settings): Event Name, Start Date, Status, Show Raised Amount (Show / Hide) and Event Survey / Default Survey (Event / Default).
-- usp_EventShare_Manage ActionId 6 (Shared Events): Group Name, Group Type, Event Name, Event Description, Shared By and Shared On.
-- The wildcards of the typed text are escaped. The page and the TotalCount use the same predicate in every list. Nothing else changes: same parameters, result sets, sorting, paging and every other ActionId
-- as in 047, 049 and 026.
-- Cost: contains-match is not SARGable (the earlier prefix match on EventName could seek). Each list keeps its organisation / membership scope first (Event.OrgId, the caller's organisations, the caller's groups) and IsDeleted,
-- so the scan is bounded by one organisation's events (hundreds to a few thousand). Check the plan on realistic volume.
-- Depends on: 047_Donor_ListDateRange.sql, 049_Donor_EventListWishlist.sql, 026_Donor_EventShare.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Event_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @EventId        int            = NULL,
    @EventName      nvarchar(50)   = NULL,
    @Description    nvarchar(500)  = NULL,
    @StartDate      date           = NULL,
    @StartTime      time(0)        = NULL,
    @EndDate        date           = NULL,
    @EndTime        time(0)        = NULL,
    @Location       nvarchar(50)   = NULL,
    @IsFundRaising  bit            = 0,
    @TargetAmount   decimal(18, 2) = 0,
    @StatusId       tinyint        = NULL,
    @IsGlobalShare  bit            = 0,
    @Items          Donor.EventItemList READONLY,
    @EventImageId   int            = NULL,
    @FileName       varchar(100)   = NULL,
    @IncludeDeleted bit            = 0,
    @DateFrom       date           = NULL,
    @DateTo         date           = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         varchar(50)    = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Now datetime2(0) = SYSDATETIME();
    DECLARE @Outcome int, @ImageCount int, @Previous varchar(100);

    IF @ActionId IN (1, 2)   -- create, update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Donor.Event AS e WITH (UPDLOCK, HOLDLOCK)
                                             WHERE e.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0)
                SET @Outcome = 2;
            ELSE IF EXISTS (SELECT 1 FROM Donor.Event AS e WITH (UPDLOCK, HOLDLOCK)
                            WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.EventName = @EventName AND (@ActionId = 1 OR e.EventId <> @EventId))
                SET @Outcome = 3;
            ELSE IF EXISTS (SELECT 1 FROM @Items AS i GROUP BY i.ItemName HAVING COUNT(*) > 1)
                    OR (@ActionId = 1 AND EXISTS (SELECT 1 FROM @Items AS i WHERE i.ItemId IS NOT NULL))
                    OR (@ActionId = 2 AND EXISTS (SELECT 1 FROM @Items AS i WHERE i.ItemId IS NOT NULL
                                                  AND NOT EXISTS (SELECT 1 FROM Donor.EventItem AS t
                                                                  WHERE t.ItemId = i.ItemId AND t.EventId = @EventId AND t.IsDeleted = 0)))
                    OR (@ActionId = 2 AND EXISTS (SELECT 1 FROM @Items AS i WHERE i.ItemId IS NOT NULL GROUP BY i.ItemId HAVING COUNT(*) > 1))
                SET @Outcome = 5;
            ELSE IF @ActionId = 1
            BEGIN
                INSERT INTO Donor.Event (OrgId, EventName, Description, StartDate, StartTime, EndDate, EndTime, Location, IsFundRaising, TargetAmount,
                                         StatusId, IsGlobalShare, IsDeleted, CreatedOn, CreatedBy)
                VALUES (@OrgId, @EventName, @Description, @StartDate, @StartTime, @EndDate, @EndTime, @Location, @IsFundRaising,
                        CASE WHEN @IsFundRaising = 1 THEN @TargetAmount ELSE 0 END, @StatusId, @IsGlobalShare, 0, @Now, @UserId);

                SET @EventId = CAST(SCOPE_IDENTITY() AS int);

                INSERT INTO Donor.EventItem (EventId, ItemName, RequiredQuantity, Purpose, DateFrom, DateTo, IsActive, IsDeleted, CreatedOn, CreatedBy)
                SELECT @EventId, i.ItemName, i.RequiredQuantity, NULLIF(i.Purpose, N''), i.DateFrom, i.DateTo, i.IsActive, 0, @Now, @UserId
                FROM @Items AS i;

                SET @Outcome = 1;
            END
            ELSE
            BEGIN
                UPDATE Donor.Event
                SET EventName = @EventName, Description = @Description, StartDate = @StartDate, StartTime = @StartTime, EndDate = @EndDate,
                    EndTime = @EndTime, Location = @Location, IsFundRaising = @IsFundRaising,
                    TargetAmount = CASE WHEN @IsFundRaising = 1 THEN @TargetAmount ELSE 0 END, StatusId = @StatusId, IsGlobalShare = @IsGlobalShare,
                    UpdatedOn = @Now, UpdatedBy = @UserId
                WHERE EventId = @EventId;

                UPDATE t
                SET t.IsDeleted = 1, t.UpdatedOn = @Now, t.UpdatedBy = @UserId
                FROM Donor.EventItem AS t
                WHERE t.EventId = @EventId AND t.IsDeleted = 0
                  AND NOT EXISTS (SELECT 1 FROM @Items AS i WHERE i.ItemId = t.ItemId);

                UPDATE t
                SET t.ItemName = i.ItemName, t.RequiredQuantity = i.RequiredQuantity, t.Purpose = NULLIF(i.Purpose, N''), t.DateFrom = i.DateFrom,
                    t.DateTo = i.DateTo, t.IsActive = i.IsActive, t.UpdatedOn = @Now, t.UpdatedBy = @UserId
                FROM Donor.EventItem AS t
                INNER JOIN @Items AS i ON i.ItemId = t.ItemId
                WHERE t.EventId = @EventId;

                INSERT INTO Donor.EventItem (EventId, ItemName, RequiredQuantity, Purpose, DateFrom, DateTo, IsActive, IsDeleted, CreatedOn, CreatedBy)
                SELECT @EventId, i.ItemName, i.RequiredQuantity, NULLIF(i.Purpose, N''), i.DateFrom, i.DateTo, i.IsActive, 0, @Now, @UserId
                FROM @Items AS i
                WHERE i.ItemId IS NULL;

                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @EventId ELSE 0 END AS EventId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        UPDATE Donor.Event
        SET IsDeleted = 1, DeletedOn = @Now, DeletedBy = @UserId
        WHERE EventId = @EventId AND OrgId = @OrgId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 2 END AS Outcome, @EventId AS EventId;
    END
    ELSE IF @ActionId = 4   -- get: the event, its items, its images
    BEGIN
        SELECT e.EventId, e.EventName, e.Description, CAST(e.StartDate AS datetime) AS StartDate, e.StartTime, CAST(e.EndDate AS datetime) AS EndDate,
               e.EndTime, e.Location, e.IsFundRaising, e.TargetAmount, CAST(e.StatusId AS int) AS StatusId,
               CAST(CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END AS int) AS DisplayStatusId, e.IsGlobalShare,
               CAST(e.CreatedOn AS datetime) AS CreatedOn
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0;

        SELECT t.ItemId, t.ItemName, t.RequiredQuantity, t.Purpose, CAST(t.DateFrom AS datetime) AS DateFrom, CAST(t.DateTo AS datetime) AS DateTo, t.IsActive
        FROM Donor.EventItem AS t
        INNER JOIN Donor.Event AS e ON e.EventId = t.EventId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND e.OrgId = @OrgId AND e.IsDeleted = 0
        ORDER BY t.ItemId;

        SELECT m.EventImageId, CAST(m.SortOrder AS int) AS SortOrder
        FROM Donor.EventImage AS m
        INNER JOIN Donor.Event AS e ON e.EventId = m.EventId
        WHERE m.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0
        ORDER BY m.SortOrder, m.EventImageId;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, EventId int NOT NULL, DisplayStatusId int NOT NULL);

        -- Overall Funds Raised and Donor Count are searched as the grid shows them: read for every event of the organisation, and only when a search text is typed.
        DECLARE @AllRaised TABLE (EventId int NOT NULL PRIMARY KEY, RaisedAmount decimal(18, 2) NOT NULL, DonorCount int NOT NULL);
        IF @Pattern IS NOT NULL
            INSERT INTO @AllRaised (EventId, RaisedAmount, DonorCount)
            SELECT f.EventId, ISNULL(SUM(f.Amount), 0), COUNT(DISTINCT CASE WHEN f.DonorId > 0 THEN f.DonorId END)
            FROM Donor.fn_OrganizationDonation(@OrgId) AS f
            WHERE f.IsOrgDonation = 0
            GROUP BY f.EventId;

        -- INSERT ... SELECT ... ORDER BY numbers the identity in the ORDER BY order, so RowNo keeps the page order.
        INSERT INTO @Page (EventId, DisplayStatusId)
        SELECT x.EventId, x.DisplayStatusId
        FROM
        (
            SELECT e.EventId, e.EventName, e.StartDate, CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END AS DisplayStatusId
            FROM Donor.Event AS e
            WHERE e.OrgId = @OrgId AND e.IsDeleted = 0
              AND (@DateFrom IS NULL OR e.StartDate >= @DateFrom)
              AND (@DateTo IS NULL OR e.StartDate <= @DateTo)
              AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR CONVERT(nvarchar(10), e.StartDate, 101) LIKE @Pattern OR CONVERT(nvarchar(10), e.EndDate, 101) LIKE @Pattern OR e.Location LIKE @Pattern
               OR CASE WHEN e.IsFundRaising = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern
               OR (e.IsFundRaising = 1 AND (N'$' + CONVERT(nvarchar(40), CAST(e.TargetAmount AS money), 1)) LIKE @Pattern)
               OR (e.IsFundRaising = 1 AND (N'$' + CONVERT(nvarchar(40), CAST(ISNULL((SELECT ar.RaisedAmount FROM @AllRaised AS ar WHERE ar.EventId = e.EventId), 0) AS money), 1)) LIKE @Pattern)
               OR CAST(ISNULL((SELECT ar.DonorCount FROM @AllRaised AS ar WHERE ar.EventId = e.EventId), 0) AS nvarchar(10)) LIKE @Pattern
               OR CASE WHEN EXISTS (SELECT 1 FROM Donor.EventItem AS a WHERE a.EventId = e.EventId AND a.IsDeleted = 0 AND a.IsActive = 1) THEN N'Yes' END LIKE @Pattern
               OR CONVERT(nvarchar(10), e.CreatedOn, 101) LIKE @Pattern OR CASE CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END WHEN 1 THEN N'Planning' WHEN 2 THEN N'Active' WHEN 3 THEN N'Completed' WHEN 4 THEN N'Suspended' END LIKE @Pattern
               OR CAST((SELECT COUNT(*) FROM Donor.EventItem AS t WHERE t.EventId = e.EventId AND t.IsDeleted = 0) AS nvarchar(10)) LIKE @Pattern
               OR CAST((SELECT COUNT(*) FROM Donor.EventImage AS m WHERE m.EventId = e.EventId) AS nvarchar(10)) LIKE @Pattern)
        ) AS x
        WHERE (@StatusId IS NULL OR x.DisplayStatusId = @StatusId)
        ORDER BY CASE WHEN @SortBy = 'name' AND @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN @SortBy = 'name' AND @SortDescending = 1 THEN x.EventName END DESC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 0 THEN x.DisplayStatusId END ASC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 1 THEN x.DisplayStatusId END DESC,
                 CASE WHEN @SortBy = 'start' AND @SortDescending = 0 THEN x.StartDate END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('name', 'status') AND NOT (@SortBy = 'start' AND @SortDescending = 0) THEN x.StartDate END DESC,
                 x.EventId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        -- the counted donations of the page's events, read once (Q9: Raised and the distinct donors of the one counting rule)
        DECLARE @Raised TABLE (EventId int NOT NULL PRIMARY KEY, RaisedAmount decimal(18, 2) NOT NULL, DonorCount int NOT NULL);

        INSERT INTO @Raised (EventId, RaisedAmount, DonorCount)
        SELECT f.EventId, ISNULL(SUM(f.Amount), 0), COUNT(DISTINCT CASE WHEN f.DonorId > 0 THEN f.DonorId END)
        FROM Donor.fn_OrganizationDonation(@OrgId) AS f
        WHERE f.IsOrgDonation = 0 AND f.EventId IN (SELECT pg.EventId FROM @Page AS pg)
        GROUP BY f.EventId;

        SELECT e.EventId, e.EventName, CAST(e.StartDate AS datetime) AS StartDate, CAST(e.EndDate AS datetime) AS EndDate, e.Location, e.IsFundRaising,
               e.TargetAmount, pg.DisplayStatusId AS StatusId, ISNULL(ic.ItemCount, 0) AS ItemCount, ISNULL(mc.ImageCount, 0) AS ImageCount,
               ISNULL(r.RaisedAmount, 0) AS RaisedAmount, ISNULL(r.DonorCount, 0) AS DonorCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Donor.EventItem AS a WHERE a.EventId = e.EventId AND a.IsDeleted = 0 AND a.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasInKindItems,
               CAST(e.CreatedOn AS datetime) AS PostedOn
        FROM @Page AS pg
        INNER JOIN Donor.Event AS e ON e.EventId = pg.EventId
        LEFT JOIN @Raised AS r ON r.EventId = e.EventId
        OUTER APPLY (SELECT COUNT(*) AS ItemCount FROM Donor.EventItem AS t WHERE t.EventId = e.EventId AND t.IsDeleted = 0) AS ic
        OUTER APPLY (SELECT COUNT(*) AS ImageCount FROM Donor.EventImage AS m WHERE m.EventId = e.EventId) AS mc
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0
          AND (@DateFrom IS NULL OR e.StartDate >= @DateFrom)
          AND (@DateTo IS NULL OR e.StartDate <= @DateTo)
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR CONVERT(nvarchar(10), e.StartDate, 101) LIKE @Pattern OR CONVERT(nvarchar(10), e.EndDate, 101) LIKE @Pattern OR e.Location LIKE @Pattern
               OR CASE WHEN e.IsFundRaising = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern
               OR (e.IsFundRaising = 1 AND (N'$' + CONVERT(nvarchar(40), CAST(e.TargetAmount AS money), 1)) LIKE @Pattern)
               OR (e.IsFundRaising = 1 AND (N'$' + CONVERT(nvarchar(40), CAST(ISNULL((SELECT ar.RaisedAmount FROM @AllRaised AS ar WHERE ar.EventId = e.EventId), 0) AS money), 1)) LIKE @Pattern)
               OR CAST(ISNULL((SELECT ar.DonorCount FROM @AllRaised AS ar WHERE ar.EventId = e.EventId), 0) AS nvarchar(10)) LIKE @Pattern
               OR CASE WHEN EXISTS (SELECT 1 FROM Donor.EventItem AS a WHERE a.EventId = e.EventId AND a.IsDeleted = 0 AND a.IsActive = 1) THEN N'Yes' END LIKE @Pattern
               OR CONVERT(nvarchar(10), e.CreatedOn, 101) LIKE @Pattern OR CASE CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END WHEN 1 THEN N'Planning' WHEN 2 THEN N'Active' WHEN 3 THEN N'Completed' WHEN 4 THEN N'Suspended' END LIKE @Pattern
               OR CAST((SELECT COUNT(*) FROM Donor.EventItem AS t WHERE t.EventId = e.EventId AND t.IsDeleted = 0) AS nvarchar(10)) LIKE @Pattern
               OR CAST((SELECT COUNT(*) FROM Donor.EventImage AS m WHERE m.EventId = e.EventId) AS nvarchar(10)) LIKE @Pattern)
          AND (@StatusId IS NULL OR CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END = @StatusId)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- add image
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM Donor.Event AS e WITH (UPDLOCK, HOLDLOCK) WHERE e.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0)
                SET @Outcome = 2;
            ELSE
            BEGIN
                SELECT @ImageCount = COUNT(*) FROM Donor.EventImage AS m WITH (UPDLOCK, HOLDLOCK) WHERE m.EventId = @EventId;

                IF @ImageCount >= 5
                    SET @Outcome = 4;
                ELSE
                BEGIN
                    INSERT INTO Donor.EventImage (EventId, FileName, SortOrder, CreatedOn, CreatedBy)
                    SELECT @EventId, @FileName, ISNULL(MAX(m.SortOrder), 0) + 1, @Now, @UserId
                    FROM Donor.EventImage AS m
                    WHERE m.EventId = @EventId;

                    SET @EventImageId = CAST(SCOPE_IDENTITY() AS int);
                    SET @Outcome = 1;
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, @EventId AS EventId, CASE WHEN @Outcome = 1 THEN @EventImageId ELSE 0 END AS EventImageId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- delete image
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Previous = m.FileName
            FROM Donor.EventImage AS m WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN Donor.Event AS e ON e.EventId = m.EventId
            WHERE m.EventImageId = @EventImageId AND m.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
                SET @Outcome = 2;
            ELSE
            BEGIN
                DELETE FROM Donor.EventImage WHERE EventImageId = @EventImageId;
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, @EventId AS EventId, CASE WHEN @Outcome = 1 THEN @Previous END AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- image file name (download only)
        SELECT m.FileName
        FROM Donor.EventImage AS m
        INNER JOIN Donor.Event AS e ON e.EventId = m.EventId
        WHERE m.EventImageId = @EventImageId AND m.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0;
    ELSE IF @ActionId = 9   -- event picker
        SELECT e.EventId, e.EventName, CAST(e.StartDate AS datetime) AS StartDate, CAST(e.EndDate AS datetime) AS EndDate,
               CAST(CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END AS int) AS StatusId, e.IsDeleted
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsFundRaising = 1 AND (e.IsDeleted = 0 OR @IncludeDeleted = 1)
        ORDER BY e.EventName, e.EventId;
    ELSE IF @ActionId = 10  -- list date range: the earliest and latest start date of the rows ActionId 5 lists with no filter
        SELECT CAST(MIN(e.StartDate) AS date) AS DateFrom, CAST(MAX(e.StartDate) AS date) AS DateTo
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

CREATE OR ALTER PROCEDURE Donor.usp_EventDonor_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @EventId        int           = NULL,
    @EventImageId   int           = NULL,
    @StatusId       int           = NULL,
    @Settings       Donor.EventSettingList READONLY,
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

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Outcome int = 1, @SavedCount int = 0, @VisibleOrgId int;
    DECLARE @Orgs TABLE (OrganizationId int NOT NULL PRIMARY KEY);

    -- the organisations whose events a donor sees: home or membership accepted, not deleted, subscribed, with an active licence
    IF @ActionId IN (1, 2, 3) AND ISNULL(@RoleId, 0) <> 2
        INSERT INTO @Orgs (OrganizationId)
        SELECT m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        WHERE m.IsDeleted = 0 AND m.Isaccepted = 1 AND m.Issubscribed = 1
          AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today;

    -- the event of 2 and 3 when the caller may see it: a donor any shown status but Suspended, an Admin a not-deleted event of his organisation
    IF @ActionId IN (2, 3)
        SELECT @VisibleOrgId = e.OrgId
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.IsDeleted = 0
          AND ((ISNULL(@RoleId, 0) = 2 AND e.OrgId = @OrgId)
               OR (ISNULL(@RoleId, 0) <> 2 AND e.IsFundRaising = 1 AND e.StatusId <> 4 AND e.OrgId IN (SELECT g.OrganizationId FROM @Orgs AS g)));

    IF @ActionId = 1        -- donor event list
    BEGIN
        -- Raised (the amount a card shows when the organisation shows it) is searched too: read for the events of the caller's organisations, only when a search text is typed.
        CREATE TABLE #CardRaised (EventId int NOT NULL PRIMARY KEY, RaisedAmount decimal(18, 2) NOT NULL);
        IF @Pattern IS NOT NULL
            INSERT INTO #CardRaised (EventId, RaisedAmount)
            SELECT f.EventId, ISNULL(SUM(f.Amount), 0)
            FROM @Orgs AS g
            CROSS APPLY Donor.fn_OrganizationDonation(g.OrganizationId) AS f
            WHERE f.IsOrgDonation = 0
            GROUP BY f.EventId;

        CREATE TABLE #Cards (EventId int NOT NULL PRIMARY KEY, EventName nvarchar(50) NOT NULL, OrganizationName varchar(250) NOT NULL,
                             StartDate date NOT NULL, DisplayStatusId int NOT NULL);

        INSERT INTO #Cards (EventId, EventName, OrganizationName, StartDate, DisplayStatusId)
        SELECT x.EventId, x.EventName, x.OrganizationName, x.StartDate, x.DisplayStatusId
        FROM
        (
            SELECT e.EventId, e.EventName, ISNULL(o.OrganizationName, '') AS OrganizationName, e.StartDate,
                   CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE CAST(e.StatusId AS int) END AS DisplayStatusId
            FROM Donor.Event AS e
            INNER JOIN @Orgs AS g ON g.OrganizationId = e.OrgId
            LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
            WHERE e.IsFundRaising = 1 AND e.IsDeleted = 0
              AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR o.OrganizationName LIKE @Pattern OR e.Description LIKE @Pattern OR CASE CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END WHEN 1 THEN N'Planning' WHEN 2 THEN N'Active' WHEN 3 THEN N'Completed' WHEN 4 THEN N'Suspended' END LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(e.TargetAmount AS money), 1)) LIKE @Pattern
                   OR (ISNULL((SELECT MAX(CAST(f.IsShow AS int)) FROM Donor.EventFundRaisingStatus AS f WHERE f.OrgId = e.OrgId AND f.EventId = e.EventId), 1) <> 0 AND (N'$' + CONVERT(nvarchar(40), CAST(ISNULL((SELECT cr.RaisedAmount FROM #CardRaised AS cr WHERE cr.EventId = e.EventId), 0) AS money), 1)) LIKE @Pattern))
        ) AS x
        WHERE (@StatusId IS NULL AND x.DisplayStatusId IN (1, 2)) OR (@StatusId IN (1, 2, 3) AND x.DisplayStatusId = @StatusId);

        CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, EventId int NOT NULL);

        -- INSERT ... SELECT ... ORDER BY numbers the identity in the ORDER BY order, so RowNo keeps the page order.
        INSERT INTO #Page (EventId)
        SELECT c.EventId
        FROM #Cards AS c
        ORDER BY CASE WHEN @SortBy = 'name' AND @SortDescending = 0 THEN c.EventName END ASC,
                 CASE WHEN @SortBy = 'name' AND @SortDescending = 1 THEN c.EventName END DESC,
                 CASE WHEN @SortBy = 'start' AND @SortDescending = 0 THEN c.StartDate END ASC,
                 CASE WHEN @SortBy = 'start' AND @SortDescending = 1 THEN c.StartDate END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('name', 'start') AND @SortDescending = 0 THEN c.OrganizationName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('name', 'start') AND @SortDescending = 1 THEN c.OrganizationName END DESC,
                 c.StartDate, c.EventId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT e.EventId, e.EventName, e.Description, e.OrgId AS OrganizationId, c.OrganizationName, CAST(e.StartDate AS datetime) AS StartDate,
               CAST(e.EndDate AS datetime) AS EndDate, c.DisplayStatusId AS StatusId, e.TargetAmount AS GoalAmount,
               CASE WHEN ISNULL(fs.IsShow, 1) <> 0 THEN ISNULL(r.RaisedAmount, 0) END AS RaisedAmount,
               CAST(CASE WHEN ISNULL(fs.IsShow, 1) <> 0 THEN 1 ELSE 0 END AS bit) AS IsRaisedShown, e.IsGlobalShare,
               CAST(CASE WHEN wl.WishlistId IS NOT NULL THEN 1 ELSE 0 END AS bit) AS IsInWishlist, ISNULL(wl.WishlistId, 0) AS WishlistId,
               fi.EventImageId AS FirstImageId, ISNULL(ic.ImageCount, 0) AS ImageCount,
               CASE WHEN mm.MMOrganizationId > 0 THEN mm.MMOrganizationId END AS ProviderOrganizationId,
               CASE WHEN ud.MM_UserId > 0 THEN ud.MM_UserId END AS ProviderUserId
        FROM #Page AS p
        INNER JOIN #Cards AS c ON c.EventId = p.EventId
        INNER JOIN Donor.Event AS e ON e.EventId = p.EventId
        LEFT JOIN Donor.EventFundRaisingStatus AS fs ON fs.OrgId = e.OrgId AND fs.EventId = e.EventId
        LEFT JOIN dbo.MattMoneyDetails AS mm ON mm.OrganizationId = e.OrgId
        LEFT JOIN dbo.UserDetails AS ud ON ud.UserId = @UserId
        OUTER APPLY (SELECT TOP (1) m.EventImageId FROM Donor.EventImage AS m WHERE m.EventId = e.EventId ORDER BY m.SortOrder, m.EventImageId) AS fi
        OUTER APPLY (SELECT COUNT(*) AS ImageCount FROM Donor.EventImage AS m WHERE m.EventId = e.EventId) AS ic
        OUTER APPLY (SELECT SUM(f.Amount) AS RaisedAmount
                     FROM Donor.fn_OrganizationDonation(e.OrgId) AS f
                     WHERE f.EventId = e.EventId AND f.IsOrgDonation = 0) AS r
        OUTER APPLY (SELECT MAX(w.WishlistId) AS WishlistId
                     FROM Donor.MyWishlist AS w
                     WHERE ISNULL(@RoleId, 0) <> 2 AND w.DonorId = @UserId AND w.EventId = e.EventId AND (w.IsDeleted = 0 OR w.IsDeleted IS NULL)) AS wl
        ORDER BY p.RowNo
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM #Cards;
    END
    ELSE IF @ActionId = 2   -- event details: the event, then its images
    BEGIN
        SELECT e.EventId, e.EventName, e.Description, e.OrgId AS OrganizationId, ISNULL(o.OrganizationName, '') AS OrganizationName,
               CAST(e.StartDate AS datetime) AS StartDate, e.StartTime, CAST(e.EndDate AS datetime) AS EndDate, e.EndTime, e.Location,
               CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE CAST(e.StatusId AS int) END AS StatusId, e.IsFundRaising,
               e.TargetAmount AS GoalAmount, CASE WHEN ISNULL(fs.IsShow, 1) <> 0 THEN ISNULL(r.RaisedAmount, 0) END AS RaisedAmount,
               CAST(CASE WHEN ISNULL(fs.IsShow, 1) <> 0 THEN 1 ELSE 0 END AS bit) AS IsRaisedShown, ISNULL(r.DonorCount, 0) AS DonorCount,
               e.IsGlobalShare,
               COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(rs.FirstName, ' ', rs.LastName))), ''), NULLIF(LTRIM(RTRIM(CONCAT(gs.FirstName, ' ', gs.LastName))), '')) AS InvitedByName,
               gs.GroupName AS InvitedGroupName,
               CAST(COALESCE(rs.SharedOn, gs.SharedOn) AS datetime) AS InvitedOn,
               CASE WHEN mm.MMOrganizationId > 0 THEN mm.MMOrganizationId END AS ProviderOrganizationId,
               CASE WHEN ud.MM_UserId > 0 THEN ud.MM_UserId END AS ProviderUserId,
               CAST(CASE WHEN wl.WishlistId IS NOT NULL THEN 1 ELSE 0 END AS bit) AS IsInWishlist, ISNULL(wl.WishlistId, 0) AS WishlistId
        FROM Donor.Event AS e
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
        LEFT JOIN Donor.EventFundRaisingStatus AS fs ON fs.OrgId = e.OrgId AND fs.EventId = e.EventId
        LEFT JOIN dbo.MattMoneyDetails AS mm ON mm.OrganizationId = e.OrgId
        LEFT JOIN dbo.UserDetails AS ud ON ud.UserId = @UserId
        OUTER APPLY (SELECT SUM(f.Amount) AS RaisedAmount, COUNT(DISTINCT CASE WHEN f.DonorId > 0 THEN f.DonorId END) AS DonorCount
                     FROM Donor.fn_OrganizationDonation(e.OrgId) AS f
                     WHERE f.EventId = e.EventId AND f.IsOrgDonation = 0) AS r
        OUTER APPLY (SELECT TOP (1) u.FirstName, u.LastName, COALESCE(t.SharedOn, t.HitOn) AS SharedOn
                     FROM Donor.EventShareTreeView AS t
                     INNER JOIN dbo.UserDetails AS u ON u.UserId = t.SharedBy
                     WHERE t.EventId = e.EventId AND t.SharedTo = @UserId
                     ORDER BY t.SharedId) AS rs
        OUTER APPLY (SELECT TOP (1) g.GroupName, u.FirstName, u.LastName, s.SharedOn
                     FROM Donor.EventsSharedViaGroup AS s
                     INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = s.GroupId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                     INNER JOIN Donor.DonorGroupMembers AS gm ON gm.GroupId = s.GroupId AND gm.DonorId = @UserId AND gm.StatusId = 2
                                                             AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
                     LEFT JOIN dbo.UserDetails AS u ON u.UserId = s.SharedBy
                     WHERE s.EventId = e.EventId
                     ORDER BY s.SharedOn DESC, s.SharedId DESC) AS gs
        OUTER APPLY (SELECT MAX(w.WishlistId) AS WishlistId
                     FROM Donor.MyWishlist AS w
                     WHERE ISNULL(@RoleId, 0) <> 2 AND w.DonorId = @UserId AND w.EventId = e.EventId AND (w.IsDeleted = 0 OR w.IsDeleted IS NULL)) AS wl
        WHERE e.EventId = @EventId AND @VisibleOrgId IS NOT NULL;

        SELECT m.EventImageId, CAST(m.SortOrder AS int) AS SortOrder
        FROM Donor.EventImage AS m
        WHERE m.EventId = @EventId AND @VisibleOrgId IS NOT NULL
        ORDER BY m.SortOrder, m.EventImageId;
    END
    ELSE IF @ActionId = 3   -- image file name of an event the caller may see
        SELECT m.FileName
        FROM Donor.EventImage AS m
        WHERE m.EventImageId = @EventImageId AND m.EventId = @EventId AND @VisibleOrgId IS NOT NULL;
    ELSE IF @ActionId = 4   -- upcoming events of the Admin's organisation
    BEGIN
        DECLARE @Upcoming TABLE (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, EventId int NOT NULL);

        -- Raised (a column of the grid) is searched too: read for the organisation's events, only when a search text is typed.
        DECLARE @UpRaised TABLE (EventId int NOT NULL PRIMARY KEY, RaisedAmount decimal(18, 2) NOT NULL);
        IF @Pattern IS NOT NULL
            INSERT INTO @UpRaised (EventId, RaisedAmount)
            SELECT f.EventId, ISNULL(SUM(f.Amount), 0)
            FROM Donor.fn_OrganizationDonation(@OrgId) AS f
            WHERE f.IsOrgDonation = 0
            GROUP BY f.EventId;

        INSERT INTO @Upcoming (EventId)
        SELECT e.EventId
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StartDate > @Today AND e.StatusId IN (1, 2)
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(e.TargetAmount AS money), 1)) LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(ISNULL((SELECT ur.RaisedAmount FROM @UpRaised AS ur WHERE ur.EventId = e.EventId), 0) AS money), 1)) LIKE @Pattern OR CONVERT(nvarchar(10), e.StartDate, 101) LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = 'name' AND @SortDescending = 0 THEN e.EventName END ASC,
                 CASE WHEN @SortBy = 'name' AND @SortDescending = 1 THEN e.EventName END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'name' AND @SortDescending = 1 THEN e.StartDate END DESC,
                 e.StartDate, e.EventId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT e.EventId, e.EventName, CAST(e.StartDate AS datetime) AS StartDate, CAST(e.EndDate AS datetime) AS EndDate, CAST(e.StatusId AS int) AS StatusId,
               e.TargetAmount AS GoalAmount, ISNULL(r.RaisedAmount, 0) AS RaisedAmount
        FROM @Upcoming AS p
        INNER JOIN Donor.Event AS e ON e.EventId = p.EventId
        LEFT JOIN (SELECT f.EventId, SUM(f.Amount) AS RaisedAmount
                   FROM Donor.fn_OrganizationDonation(@OrgId) AS f
                   WHERE f.IsOrgDonation = 0 AND f.EventId IN (SELECT u.EventId FROM @Upcoming AS u)
                   GROUP BY f.EventId) AS r ON r.EventId = e.EventId
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StartDate > @Today AND e.StatusId IN (1, 2)
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(e.TargetAmount AS money), 1)) LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(ISNULL((SELECT ur.RaisedAmount FROM @UpRaised AS ur WHERE ur.EventId = e.EventId), 0) AS money), 1)) LIKE @Pattern OR CONVERT(nvarchar(10), e.StartDate, 101) LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 5   -- settings list of the Admin's organisation
    BEGIN
        DECLARE @Settled TABLE (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, EventId int NOT NULL);

        INSERT INTO @Settled (EventId)
        SELECT e.EventId
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR CONVERT(nvarchar(10), e.StartDate, 101) LIKE @Pattern OR CASE CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END WHEN 1 THEN N'Planning' WHEN 2 THEN N'Active' WHEN 3 THEN N'Completed' WHEN 4 THEN N'Suspended' END LIKE @Pattern OR CASE WHEN ISNULL((SELECT MAX(CAST(f.IsShow AS int)) FROM Donor.EventFundRaisingStatus AS f WHERE f.OrgId = e.OrgId AND f.EventId = e.EventId), 1) <> 0 THEN N'Show' ELSE N'Hide' END LIKE @Pattern OR CASE WHEN EXISTS (SELECT 1 FROM Donor.EventFundRaisingStatus AS f WHERE f.OrgId = e.OrgId AND f.EventId = e.EventId AND f.IsEventSurvey = 1) THEN N'Event' ELSE N'Default' END LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = 'start' AND @SortDescending = 0 THEN e.StartDate END ASC,
                 CASE WHEN @SortBy = 'start' AND @SortDescending = 1 THEN e.StartDate END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'start' AND @SortDescending = 1 THEN e.EventName END DESC,
                 e.EventName, e.EventId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT e.EventId, e.EventName, CAST(e.StartDate AS datetime) AS StartDate,
               CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE CAST(e.StatusId AS int) END AS StatusId,
               CAST(CASE WHEN ISNULL(fs.IsShow, 1) <> 0 THEN 1 ELSE 0 END AS bit) AS IsShowRaised,
               CAST(CASE WHEN fs.IsEventSurvey = 1 THEN 1 ELSE 0 END AS bit) AS IsEventSurvey
        FROM @Settled AS p
        INNER JOIN Donor.Event AS e ON e.EventId = p.EventId
        LEFT JOIN Donor.EventFundRaisingStatus AS fs ON fs.OrgId = e.OrgId AND fs.EventId = e.EventId
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR CONVERT(nvarchar(10), e.StartDate, 101) LIKE @Pattern OR CASE CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END WHEN 1 THEN N'Planning' WHEN 2 THEN N'Active' WHEN 3 THEN N'Completed' WHEN 4 THEN N'Suspended' END LIKE @Pattern OR CASE WHEN ISNULL((SELECT MAX(CAST(f.IsShow AS int)) FROM Donor.EventFundRaisingStatus AS f WHERE f.OrgId = e.OrgId AND f.EventId = e.EventId), 1) <> 0 THEN N'Show' ELSE N'Hide' END LIKE @Pattern OR CASE WHEN EXISTS (SELECT 1 FROM Donor.EventFundRaisingStatus AS f WHERE f.OrgId = e.OrgId AND f.EventId = e.EventId AND f.IsEventSurvey = 1) THEN N'Event' ELSE N'Default' END LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- save settings (typed list)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM @Settings)
               OR EXISTS (SELECT 1 FROM @Settings AS s
                          WHERE NOT EXISTS (SELECT 1 FROM Donor.Event AS e
                                            WHERE e.EventId = s.EventId AND e.OrgId = @OrgId AND e.IsFundRaising = 1 AND e.IsDeleted = 0))
                SET @Outcome = 2;
            ELSE
            BEGIN
                UPDATE f
                SET f.IsShow = CASE WHEN s.IsShowRaised = 1 THEN 1 ELSE 0 END, f.IsEventSurvey = CASE WHEN s.IsEventSurvey = 1 THEN 1 ELSE 0 END
                FROM Donor.EventFundRaisingStatus AS f WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN @Settings AS s ON s.EventId = f.EventId
                WHERE f.OrgId = @OrgId;

                INSERT INTO Donor.EventFundRaisingStatus (OrgId, EventId, IsShow, IsEventSurvey)
                SELECT @OrgId, s.EventId, CASE WHEN s.IsShowRaised = 1 THEN 1 ELSE 0 END, CASE WHEN s.IsEventSurvey = 1 THEN 1 ELSE 0 END
                FROM @Settings AS s
                WHERE NOT EXISTS (SELECT 1 FROM Donor.EventFundRaisingStatus AS f WITH (UPDLOCK, HOLDLOCK) WHERE f.OrgId = @OrgId AND f.EventId = s.EventId);

                SELECT @SavedCount = COUNT(*) FROM @Settings;
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, @SavedCount AS SavedCount;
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

CREATE OR ALTER PROCEDURE Donor.usp_EventShare_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @EventId        int           = NULL,
    @Channel        tinyint       = NULL,
    @Links          Donor.ShareLinkList READONLY,
    @TokenHash      char(64)      = NULL,
    @Groups         Donor.IdList READONLY,
    @GroupId        int           = NULL,
    @Description    varchar(500)  = NULL,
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

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Outcome int = 1, @EventOrgId int, @IsGlobal bit, @LinkId int, @Hash binary(32), @SharedBy int, @LinkChannel tinyint, @LinkOn date;
    DECLARE @IsJoined bit = 0, @IsReferred bit = 0, @RefId int, @RefDeleted bit, @RefAccepted int, @HomeOrgId int, @Level int;
    DECLARE @Orgs TABLE (OrganizationId int NOT NULL PRIMARY KEY);

    -- the organisations where a donor may share: home or membership accepted, not deleted, subscribed, with an active licence
    IF @ActionId IN (1, 4, 5) AND ISNULL(@RoleId, 0) <> 2
        INSERT INTO @Orgs (OrganizationId)
        SELECT m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        WHERE m.IsDeleted = 0 AND m.Isaccepted = 1 AND m.Issubscribed = 1
          AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today;

    IF @ActionId IN (1, 4, 5)
        SELECT @EventOrgId = e.OrgId, @IsGlobal = e.IsGlobalShare
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StatusId <> 4
          AND ((ISNULL(@RoleId, 0) = 2 AND @ActionId = 1 AND e.OrgId = @OrgId)
               OR (ISNULL(@RoleId, 0) <> 2 AND e.OrgId IN (SELECT g.OrganizationId FROM @Orgs AS g)));

    -- a valid link: the event alive and fund-raising, the licence active, the sharer still a member of the organisation
    IF @ActionId IN (2, 3)
    BEGIN
        SET @Hash = CONVERT(binary(32), @TokenHash, 2);

        SELECT @LinkId = l.ShareLinkId, @EventId = l.EventId, @EventOrgId = l.OrgId, @SharedBy = l.SharedBy, @LinkChannel = l.Channel,
               @LinkOn = CAST(l.CreatedOn AS date)
        FROM Donor.EventShareLink AS l
        INNER JOIN Donor.Event AS e ON e.EventId = l.EventId AND e.OrgId = l.OrgId
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = l.OrgId
        WHERE l.TokenHash = @Hash
          AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StatusId <> 4
          AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today
          AND EXISTS (SELECT 1 FROM Donor.fn_UserOrganization(l.SharedBy) AS s WHERE s.OrganizationId = l.OrgId AND s.IsDeleted = 0 AND s.Isaccepted = 1);
    END

    IF @ActionId = 1        -- create links (social, e-mail)
    BEGIN
        IF @EventOrgId IS NULL
            SET @Outcome = 2;
        ELSE IF ISNULL(@RoleId, 0) <> 2 AND @IsGlobal = 0
            SET @Outcome = 3;
        ELSE
            INSERT INTO Donor.EventShareLink (TokenHash, EventId, OrgId, SharedBy, Channel, RecipientEmail, CreatedOn)
            SELECT CONVERT(binary(32), k.TokenHash, 2), @EventId, @EventOrgId, @UserId, @Channel, NULLIF(k.RecipientEmail, ''), SYSDATETIME()
            FROM @Links AS k;

        SELECT @Outcome AS Outcome, ISNULL(@EventId, 0) AS EventId, CASE WHEN @Outcome = 1 THEN (SELECT COUNT(*) FROM @Links) ELSE 0 END AS LinkCount;
    END
    ELSE IF @ActionId = 2   -- resolve (anonymous): the two names only
        SELECT e.EventName, ISNULL(o.OrganizationName, '') AS OrganizationName
        FROM Donor.Event AS e
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
        WHERE e.EventId = @EventId AND @LinkId IS NOT NULL;
    ELSE IF @ActionId = 3   -- accept: the referral and the membership
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @LinkId IS NULL
                SET @Outcome = 2;
            ELSE
            BEGIN
                SELECT @HomeOrgId = u.OrgId FROM dbo.UserDetails AS u WHERE u.UserId = @UserId;

                SELECT TOP (1) @RefId = r.Ref_DonorId, @RefDeleted = CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END, @RefAccepted = ISNULL(r.Isaccepted, 0)
                FROM Donor.Ref_DonorDetails AS r WITH (UPDLOCK, HOLDLOCK)
                WHERE r.DonorId = @UserId AND r.OrgId = @EventOrgId
                ORDER BY CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END, CASE WHEN r.Isaccepted = 1 THEN 0 ELSE 1 END, r.Ref_DonorId;

                IF ISNULL(@HomeOrgId, 0) <> @EventOrgId AND @RefId IS NOT NULL AND @RefDeleted = 1
                    SET @Outcome = 4;
                ELSE
                BEGIN
                    IF ISNULL(@HomeOrgId, 0) <> @EventOrgId AND @RefId IS NULL
                    BEGIN
                        INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                            Issubscribed, JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
                        VALUES (@UserId, @EventOrgId, @SharedBy, GETDATE(), 0, @UserId, 0, 1, 1, GETDATE(), 3, 1, 0, 0, 0);
                        SET @IsJoined = 1;
                    END
                    ELSE IF ISNULL(@HomeOrgId, 0) <> @EventOrgId AND @RefAccepted <> 1
                    BEGIN
                        UPDATE Donor.Ref_DonorDetails SET Isaccepted = 1, JoinedOn = GETDATE() WHERE Ref_DonorId = @RefId;
                        SET @IsJoined = 1;
                    END

                    IF @SharedBy <> @UserId
                       AND NOT EXISTS (SELECT 1 FROM Donor.EventShareTreeView AS t WITH (UPDLOCK, HOLDLOCK) WHERE t.EventId = @EventId AND t.SharedTo = @UserId)
                    BEGIN
                        SELECT TOP (1) @Level = t.Level
                        FROM Donor.EventShareTreeView AS t
                        WHERE t.EventId = @EventId AND t.SharedTo = @SharedBy
                        ORDER BY t.SharedId;

                        INSERT INTO Donor.EventShareTreeView (EventId, SharedBy, SharedThrough, SharedTo, SharedOn, HitOn, Level)
                        VALUES (@EventId, @SharedBy, @LinkChannel, @UserId, @LinkOn, @Today, ISNULL(@Level + 1, 2));
                        SET @IsReferred = 1;
                    END
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome IN (1, 4) THEN @EventId ELSE 0 END AS EventId, @IsJoined AS IsJoined, @IsReferred AS IsReferred;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- group picker: the event, then the caller's joined groups of its organisation without the event
    BEGIN
        SELECT e.EventId, e.EventName FROM Donor.Event AS e WHERE e.EventId = @EventId AND @EventOrgId IS NOT NULL;

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE @EventOrgId IS NOT NULL AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
          AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND g.OrgId = @EventOrgId
          AND NOT EXISTS (SELECT 1 FROM Donor.EventsSharedViaGroup AS s WHERE s.EventId = @EventId AND s.GroupId = g.GroupId)
        ORDER BY CASE WHEN g.IsFamilyGroup = 1 THEN 0 ELSE 1 END, g.GroupName, g.GroupId;
    END
    ELSE IF @ActionId = 5   -- share to groups
    BEGIN
        DECLARE @Chosen TABLE (GroupId int NOT NULL PRIMARY KEY, GroupName varchar(100) NOT NULL, IsShared bit NOT NULL DEFAULT 0);

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO @Chosen (GroupId, GroupName)
            SELECT DISTINCT g.GroupId, g.GroupName
            FROM @Groups AS c
            INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = c.Id
            INNER JOIN Donor.DonorGroupMembers AS gm ON gm.GroupId = g.GroupId
            WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
              AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL) AND g.OrgId = @EventOrgId;

            IF @EventOrgId IS NULL OR NOT EXISTS (SELECT 1 FROM @Groups)
               OR (SELECT COUNT(*) FROM @Chosen) <> (SELECT COUNT(DISTINCT c.Id) FROM @Groups AS c)
                SET @Outcome = 2;
            ELSE
            BEGIN
                UPDATE c SET c.IsShared = 1
                FROM @Chosen AS c
                WHERE NOT EXISTS (SELECT 1 FROM Donor.EventsSharedViaGroup AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.EventId = @EventId AND s.GroupId = c.GroupId);

                INSERT INTO Donor.EventsSharedViaGroup (EventId, GroupId, SharedBy, Description, SharedOn)
                SELECT @EventId, c.GroupId, @UserId, NULLIF(LTRIM(RTRIM(@Description)), ''), GETDATE()
                FROM @Chosen AS c
                WHERE c.IsShared = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome;
            SELECT c.GroupId, c.GroupName, c.IsShared FROM @Chosen AS c WHERE @Outcome = 1 ORDER BY c.GroupName, c.GroupId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 6   -- shared events of the caller's joined, subscribed groups
    BEGIN
        CREATE TABLE #Shared (SharedId int NOT NULL PRIMARY KEY, GroupId int NOT NULL, GroupName varchar(100) NOT NULL, EventId int NOT NULL,
                              EventName nvarchar(50) NOT NULL, SharedOn datetime NULL);

        INSERT INTO #Shared (SharedId, GroupId, GroupName, EventId, EventName, SharedOn)
        SELECT s.SharedId, g.GroupId, g.GroupName, e.EventId, e.EventName, s.SharedOn
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        INNER JOIN Donor.EventsSharedViaGroup AS s ON s.GroupId = g.GroupId
        INNER JOIN Donor.Event AS e ON e.EventId = s.EventId
        LEFT JOIN dbo.UserDetails AS sb ON sb.UserId = s.SharedBy
        WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
          AND ISNULL(gm.Issubscribed, 1) = 1 AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
          AND e.IsDeleted = 0 AND e.IsFundRaising = 1
          AND (@GroupId IS NULL OR g.GroupId = @GroupId)
          AND (@Pattern IS NULL OR g.GroupName LIKE @Pattern OR CASE WHEN ISNULL(g.IsFamilyGroup, 0) = 1 THEN N'Family Group' ELSE N'Friends Group' END LIKE @Pattern
               OR e.EventName LIKE @Pattern OR e.Description LIKE @Pattern OR NULLIF(LTRIM(RTRIM(CONCAT(sb.FirstName, N' ', sb.LastName))), N'') LIKE @Pattern OR CONVERT(nvarchar(10), s.SharedOn, 101) LIKE @Pattern);

        CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, SharedId int NOT NULL);

        INSERT INTO #Page (SharedId)
        SELECT x.SharedId
        FROM #Shared AS x
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN x.EventName END DESC,
                 CASE WHEN @SortBy = 'group' AND @SortDescending = 0 THEN x.GroupName END ASC,
                 CASE WHEN @SortBy = 'group' AND @SortDescending = 1 THEN x.GroupName END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'group') AND @SortDescending = 0 THEN x.SharedOn END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'group') AND @SortDescending = 1 THEN x.SharedOn END ASC,
                 x.SharedId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT x.GroupId, x.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup, x.EventId, x.EventName, e.Description,
               NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), '') AS SharedByName, x.SharedOn, s.Description AS ShareDescription
        FROM #Page AS p
        INNER JOIN #Shared AS x ON x.SharedId = p.SharedId
        INNER JOIN Donor.EventsSharedViaGroup AS s ON s.SharedId = x.SharedId
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = x.GroupId
        INNER JOIN Donor.Event AS e ON e.EventId = x.EventId
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = s.SharedBy
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount FROM #Shared;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO
