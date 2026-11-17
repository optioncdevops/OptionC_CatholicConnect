-- Donor's own events (Donor phase 2 slice A, PHASE.md 2.1, item D-B.5 rebuilt as Donor's own events, owner decisions 2026-11-14 and 2026-11-16).
-- Legacy re-specified (read with OBJECT_DEFINITION and the EMS editor pages, analysis Doc/Migration/Donor/Inventory/D_phase2_donations_recheck.md
-- 1.8): the EMS event record Event.Events (written by EMS.Event_UpdateEventDetails), its in-kind items Event.InKindRequests (EMS.DonationInKindItems),
-- EMS.AutoEventCompleted (Active -> Completed after the end date) and the event pickers of the Donor screens (fund-raising events of the organisation).
-- Not carried over (PHASE.md 1.1): the dead Donor editor (Donor.EventDetails, the missing Donor.GetEventDetails / SaveEventDetails, hard-coded org
-- 8931 and users, the client file name of UploadFiles); the write inside reads of EMS.AutoEventCompleted (now a read-time rule: an Active event
-- whose end date has passed is SHOWN as Completed, nothing is written); the EMS-only fields (volunteers, event manager, tags, time zone, greetings,
-- mode, participants, co-ordinator); the heap without a key (defect 22); the comma list of cover images (now Donor.EventImage rows); the inverted
-- item flag (legacy IsActive int 1 = deactivated, now IsActive bit 1 = active); the legacy image names (owner decision 4: not copied, the files are
-- not available). The EMS tables Event.Events / Event.InKindRequests and the Event service's dbo.Event are left alone and never read by the new code
-- after the one-time copy below.
--
-- Outcome codes (column Outcome, the Application enum DonationOutcome): 1 done, 2 not found (the event, item or image is unknown, deleted or of
-- another organisation), 3 name in use (another not-deleted event of the organisation has the name, case-insensitive), 4 image limit (the event has
-- 5 images), 5 invalid reference (an item id that is not a not-deleted item of the event, an item id on a create, or two items with the same name).
--
-- Objects:
--   Donor.Event       (EventId int IDENTITY PK, OrgId, EventName nvarchar(50), Description nvarchar(500), StartDate, StartTime, EndDate, EndTime,
--                     Location nvarchar(50), IsFundRaising, TargetAmount decimal(18,2) DF 0, StatusId tinyint 1 Planning / 2 Active / 3 Completed /
--                     4 Suspended (EMS.Status, CHECK), IsGlobalShare DF 0, IsDeleted DF 0, CreatedOn / CreatedBy, UpdatedOn / UpdatedBy, DeletedOn /
--                     DeletedBy; CHECK EndDate >= StartDate; IX_Event_OrgId_IsDeleted_StartDate INCLUDE (EventName, StatusId, IsFundRaising, EndDate)).
--   Donor.EventItem   (ItemId int IDENTITY PK, EventId FK, ItemName nvarchar(50), RequiredQuantity int, Purpose nvarchar(500) NULL, DateFrom / DateTo
--                     date NULL, IsActive bit DF 1 (1 = offered), IsDeleted DF 0, CreatedOn / CreatedBy, UpdatedOn / UpdatedBy; IX_EventItem_EventId_IsDeleted).
--   Donor.EventImage  (EventImageId int IDENTITY PK, EventId FK, FileName varchar(100) (server-generated {eventId}_{guid}{ext}), SortOrder tinyint,
--                     CreatedOn / CreatedBy; IX_EventImage_EventId; at most 5 per event, checked by the procedure).
--   One-time copy (guarded: runs only while Donor.Event is empty, in one transaction): Event.Events -> Donor.Event with the same EventId
--       (IDENTITY_INSERT; NULL texts -> '', status NULL or outside 1 to 4 -> 1, NULL flags -> 0, NULL target -> 0, NULL CreatedBy -> 0), then
--       Event.InKindRequests -> Donor.EventItem with the same ItemId (IsActive = 1 when the legacy IsActive is NULL or 0; CreatedOn / CreatedBy of
--       the item = those of its event, the legacy item has none). No images (owner decision 4). Both identities are then reseeded to the larger of
--       the highest copied id and the legacy table's current identity, so a new id never meets an id a legacy donation, pledge, wishlist or setting
--       row may hold. A second run copies nothing.
--   Donor.EventItemList (ItemId int NULL, ItemName nvarchar(50), RequiredQuantity int, Purpose nvarchar(500) NULL, DateFrom date NULL, DateTo date
--       NULL, IsActive bit)  table type of usp_Event_Manage 1 and 2 (created only when missing; a table type cannot be altered).
--   Donor.usp_Event_Manage (Admin; @OrgId and @UserId of the token), @ActionId in ascending order with no gaps:
--       1 = create (DefaultNumber.One, @Items): 3 when the name is in use, 5 when an item carries an id or two items share a name; else the event
--           (CreatedOn now, CreatedBy the caller; TargetAmount 0 when not fund-raising) and its items, one transaction, the names read with
--           UPDLOCK, HOLDLOCK. Answer: Outcome, EventId.
--       2 = update (DefaultNumber.Two, @Items = the whole item list of the form): 2 when the event is not a not-deleted event of the organisation,
--           3 when another event has the name, 5 when a row id is not a not-deleted item of this event or two rows share a name; else the event
--           columns, the rows with an id updated, the rows without an id inserted, the not-deleted items missing from the list soft-deleted
--           (IsDeleted 1; donations and pledges keep their item id). One transaction. Answer: Outcome, EventId.
--       3 = delete (DefaultNumber.Three): soft (IsDeleted 1, DeletedOn, DeletedBy), 2 when not found; never refused because of donations (legacy EMS
--           delete; donations keep the event id). Images and items stay. Answer: Outcome, EventId.
--       4 = get (DefaultNumber.Four): result set 1 the event (stored StatusId and the shown DisplayStatusId) when it is a not-deleted event of the
--           organisation, else no row; result set 2 its not-deleted items by ItemId; result set 3 its images (EventImageId, SortOrder) by SortOrder.
--       5 = list (DefaultNumber.Five): the organisation's not-deleted events; @StatusId filters the shown status; @DateFrom / @DateTo filter the
--           start date; search = name prefix; sort name / start (default: newest start first) / status; columns EventId, EventName, StartDate,
--           EndDate, Location, IsFundRaising, TargetAmount, StatusId (shown), ItemCount (not-deleted items), ImageCount; page and total count.
--       6 = add image (DefaultNumber.Six, @FileName): 2 when not found, 4 at 5 images; else the row with SortOrder = highest + 1. One transaction,
--           the event row read with UPDLOCK, HOLDLOCK. Answer: Outcome, EventId, EventImageId.
--       7 = delete image (DefaultNumber.Seven, @EventImageId): 2 when the image is not one of a not-deleted event of the organisation; else the row is
--           deleted. Answer: Outcome, EventId, FileName (the file the service deletes afterwards).
--       8 = image file name (DefaultNumber.Eight, @EventImageId): FileName of an image of a not-deleted event of the organisation; no row otherwise
--           (read by the image download only).
--       9 = event picker (DefaultNumber.Nine): the organisation's fund-raising events, not deleted unless @IncludeDeleted = 1 (the donation-list
--           filter, legacy); EventId, EventName, StartDate, EndDate, StatusId (shown), IsDeleted; by name. Bounded by the organisation, returned whole.
--       Any other @ActionId is raised with THROW 50001.
-- Shown status: StatusId 2 (Active) with EndDate < today is shown as 3 (Completed), as EMS.AutoEventCompleted wrote it (2 -> 3 when
-- EndDate < today), without the write.
-- Indexes relied on: IX_Event_OrgId_IsDeleted_StartDate (list, picker, name check), IX_EventItem_EventId_IsDeleted (items, item count),
-- IX_EventImage_EventId (images, image count), the primary keys.
-- Plan check (2026-11-16, SET STATISTICS IO ON, real data after the copy: 72 events, 43 items; organisation 1030 with the most events; the
-- 100,000-row seed of rule 0.28 was not run, PHASE.md 3 open): see LOG.md for the numbers of 5 (page of 10) and 9.
-- Depends on: nothing of the earlier scripts (Event.Events / Event.InKindRequests are legacy). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'Donor.Event', N'U') IS NULL
    CREATE TABLE Donor.Event
    (
        EventId       int            IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Event PRIMARY KEY CLUSTERED,
        OrgId         int            NOT NULL,
        EventName     nvarchar(50)   NOT NULL,
        Description   nvarchar(500)  NOT NULL,
        StartDate     date           NOT NULL,
        StartTime     time(0)        NULL,
        EndDate       date           NOT NULL,
        EndTime       time(0)        NULL,
        Location      nvarchar(50)   NOT NULL,
        IsFundRaising bit            NOT NULL,
        TargetAmount  decimal(18, 2) NOT NULL CONSTRAINT DF_Event_TargetAmount DEFAULT (0),
        StatusId      tinyint        NOT NULL CONSTRAINT CK_Event_StatusId CHECK (StatusId BETWEEN 1 AND 4),
        IsGlobalShare bit            NOT NULL CONSTRAINT DF_Event_IsGlobalShare DEFAULT (0),
        IsDeleted     bit            NOT NULL CONSTRAINT DF_Event_IsDeleted DEFAULT (0),
        CreatedOn     datetime2(0)   NOT NULL,
        CreatedBy     int            NOT NULL,
        UpdatedOn     datetime2(0)   NULL,
        UpdatedBy     int            NULL,
        DeletedOn     datetime2(0)   NULL,
        DeletedBy     int            NULL,
        CONSTRAINT CK_Event_EndDate CHECK (EndDate >= StartDate)
    );

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Event_OrgId_IsDeleted_StartDate' AND object_id = OBJECT_ID(N'Donor.Event'))
    CREATE INDEX IX_Event_OrgId_IsDeleted_StartDate ON Donor.Event (OrgId, IsDeleted, StartDate) INCLUDE (EventName, StatusId, IsFundRaising, EndDate);

IF OBJECT_ID(N'Donor.EventItem', N'U') IS NULL
    CREATE TABLE Donor.EventItem
    (
        ItemId           int           IDENTITY(1, 1) NOT NULL CONSTRAINT PK_EventItem PRIMARY KEY CLUSTERED,
        EventId          int           NOT NULL CONSTRAINT FK_EventItem_Event REFERENCES Donor.Event (EventId),
        ItemName         nvarchar(50)  NOT NULL,
        RequiredQuantity int           NOT NULL,
        Purpose          nvarchar(500) NULL,
        DateFrom         date          NULL,
        DateTo           date          NULL,
        IsActive         bit           NOT NULL CONSTRAINT DF_EventItem_IsActive DEFAULT (1),
        IsDeleted        bit           NOT NULL CONSTRAINT DF_EventItem_IsDeleted DEFAULT (0),
        CreatedOn        datetime2(0)  NOT NULL,
        CreatedBy        int           NOT NULL,
        UpdatedOn        datetime2(0)  NULL,
        UpdatedBy        int           NULL
    );

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_EventItem_EventId_IsDeleted' AND object_id = OBJECT_ID(N'Donor.EventItem'))
    CREATE INDEX IX_EventItem_EventId_IsDeleted ON Donor.EventItem (EventId, IsDeleted);

IF OBJECT_ID(N'Donor.EventImage', N'U') IS NULL
    CREATE TABLE Donor.EventImage
    (
        EventImageId int          IDENTITY(1, 1) NOT NULL CONSTRAINT PK_EventImage PRIMARY KEY CLUSTERED,
        EventId      int          NOT NULL CONSTRAINT FK_EventImage_Event REFERENCES Donor.Event (EventId),
        FileName     varchar(100) NOT NULL,
        SortOrder    tinyint      NOT NULL,
        CreatedOn    datetime2(0) NOT NULL,
        CreatedBy    int          NOT NULL
    );

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_EventImage_EventId' AND object_id = OBJECT_ID(N'Donor.EventImage'))
    CREATE INDEX IX_EventImage_EventId ON Donor.EventImage (EventId);
GO

-- One-time copy of the legacy events and items with the same ids (owner decision 1). Guarded on Donor.Event being empty, so a second run copies nothing.
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF NOT EXISTS (SELECT 1 FROM Donor.Event)
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;

        SET IDENTITY_INSERT Donor.Event ON;

        INSERT INTO Donor.Event (EventId, OrgId, EventName, Description, StartDate, StartTime, EndDate, EndTime, Location, IsFundRaising, TargetAmount,
                                 StatusId, IsGlobalShare, IsDeleted, CreatedOn, CreatedBy)
        SELECT e.EventID, ISNULL(e.OrganizationID, 0), ISNULL(e.EventName, ''), ISNULL(e.EventDescription, ''), e.StartDate, e.StartTime,
               ISNULL(e.EndDate, e.StartDate), e.EndTime, ISNULL(e.Location, ''), ISNULL(e.IsFundRaisingEvent, 0), ISNULL(e.FundRaisingAmount, 0),
               CASE WHEN e.Status BETWEEN 1 AND 4 THEN e.Status ELSE 1 END, ISNULL(e.IsGlobalShareEvent, 0), ISNULL(e.IsDeleted, 0),
               ISNULL(e.CreatedOn, CAST(e.StartDate AS datetime2(0))), ISNULL(e.CreatedBy, 0)
        FROM Event.Events AS e;

        PRINT CONCAT(@@ROWCOUNT, ' event(s) copied from Event.Events.');

        SET IDENTITY_INSERT Donor.Event OFF;
        SET IDENTITY_INSERT Donor.EventItem ON;

        INSERT INTO Donor.EventItem (ItemId, EventId, ItemName, RequiredQuantity, Purpose, DateFrom, DateTo, IsActive, IsDeleted, CreatedOn, CreatedBy)
        SELECT i.ItemID, i.EventID, ISNULL(i.ItemName, ''), ISNULL(i.Quantity, 0), NULLIF(i.Purpose, ''), CAST(i.DateFrom AS date), CAST(i.DateTo AS date),
               CASE WHEN ISNULL(i.IsActive, 0) = 0 THEN 1 ELSE 0 END, ISNULL(i.IsDeleted, 0), ev.CreatedOn, ev.CreatedBy
        FROM Event.InKindRequests AS i
        INNER JOIN Donor.Event AS ev ON ev.EventId = i.EventID;

        PRINT CONCAT(@@ROWCOUNT, ' item(s) copied from Event.InKindRequests.');

        SET IDENTITY_INSERT Donor.EventItem OFF;

        DECLARE @EventSeed int = (SELECT MAX(v) FROM (VALUES (ISNULL((SELECT MAX(EventId) FROM Donor.Event), 0)),
                                                             (ISNULL(CAST(IDENT_CURRENT(N'Event.Events') AS int), 0))) AS x (v));
        DECLARE @ItemSeed int = (SELECT MAX(v) FROM (VALUES (ISNULL((SELECT MAX(ItemId) FROM Donor.EventItem), 0)),
                                                            (ISNULL(CAST(IDENT_CURRENT(N'Event.InKindRequests') AS int), 0))) AS x (v));

        IF @EventSeed > 0
            DBCC CHECKIDENT (N'Donor.Event', RESEED, @EventSeed) WITH NO_INFOMSGS;
        IF @ItemSeed > 0
            DBCC CHECKIDENT (N'Donor.EventItem', RESEED, @ItemSeed) WITH NO_INFOMSGS;

        PRINT CONCAT('Identities reseeded: Donor.Event ', @EventSeed, ', Donor.EventItem ', @ItemSeed, '.');

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END
ELSE
    PRINT 'Donor.Event already has rows: nothing copied.';
GO

IF TYPE_ID(N'Donor.EventItemList') IS NULL
    CREATE TYPE Donor.EventItemList AS TABLE
    (
        ItemId           int           NULL,
        ItemName         nvarchar(50)  NOT NULL,
        RequiredQuantity int           NOT NULL,
        Purpose          nvarchar(500) NULL,
        DateFrom         date          NULL,
        DateTo           date          NULL,
        IsActive         bit           NOT NULL
    );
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

        SELECT e.EventId, e.EventName, CAST(e.StartDate AS datetime) AS StartDate, CAST(e.EndDate AS datetime) AS EndDate, e.Location, e.IsFundRaising,
               e.TargetAmount, pg.DisplayStatusId AS StatusId, ISNULL(ic.ItemCount, 0) AS ItemCount, ISNULL(mc.ImageCount, 0) AS ImageCount
        FROM @Page AS pg
        INNER JOIN Donor.Event AS e ON e.EventId = pg.EventId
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
