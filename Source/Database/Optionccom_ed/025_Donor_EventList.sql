-- Admin event list extras (Donor phase 4 slice A, PHASE.md 1.1 Q9 and 2.1; item D-B.1). Legacy re-specified (read with OBJECT_DEFINITION and the
-- page script, analysis Doc/Migration/Donor/Inventory/F_phase4_donor_events_recheck.md 1.5): Donor.GetEventDetailsByDonorAdmin (the event-list
-- grid: Overall Funds Raised, Donor Count, In Kind Gifts, Posted On).
-- Not carried over (defect 16): EMS.AutoEventCompleted inside the read; the "inside the range" date filter with its empty-date branch that gave no
-- rows; the raised formula without gifts (one more "raised" rule); a donor counted twice when he gave online and in hand; in-kind items counted
-- when deactivated.
-- This script re-creates Donor.usp_Event_Manage of 013 with CREATE OR ALTER (013 is applied and never edited). Only ActionId 5 changes: its page
-- also answers RaisedAmount (Donor.fn_OrganizationDonation of 016 for the organisation: paid online, cash, gift estimates, approved cheques; rows of
-- the event), DonorCount (the distinct donors of those rows), HasInKindItems (the event has an active, not-deleted item) and PostedOn (CreatedOn).
-- The raised amounts are read once per page (one call of the function for the page's events), not per row. Every other ActionId (1 to 4, 6 to 9),
-- the parameters and the answers are unchanged; the header of 013 describes them.
-- Indexes relied on: those of 013, the indexes of 015 / 016 used by Donor.fn_OrganizationDonation.
-- Plan check (2026-11-17, SET STATISTICS IO ON, real data): see LOG.md.
-- Depends on: 013 (Donor.Event, Donor.EventItem, Donor.EventImage, Donor.EventItemList), 016 (Donor.fn_OrganizationDonation). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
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
              AND (@Search IS NULL OR e.EventName LIKE @Search + N'%')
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
          AND (@Search IS NULL OR e.EventName LIKE @Search + N'%')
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
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
