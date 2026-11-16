-- The minutes of meeting of the ministry bodies of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md row 4.7, phase 6). Replaces the legacy Diocese.MOMDetails /
-- MOMActionItems / MOMAttachments with [Diocese].[ManageDioceseMOMDetails]: the action items split from one "$"-joined string with PARSENAME (an item containing a dot
-- came out NULL or garbled, an item without a responsible person vanished from the read through an inner join), the deleted attachments passed as a varchar(20) id list
-- that was not limited to the meeting (a truncated id deleted an unrelated attachment row, M-3), a read and an update by bare id with no diocese filter (M-4), every
-- stored file name taken from the client, deleted from the public web root with File.Delete(Path.Combine(folder, name)) before the database call (arbitrary file delete by
-- path traversal, M-1) and downloadable without signing in (M-2), the absolute folder stored in every attachment row (M-5). The Parish portal's equivalent (branch
-- origin/rea_diocese, script 086) is Parish.Meeting with MeetingActionItem and MeetingAttachment; this is the same design in the Diocese schema, scoped by DioceseId, for the
-- ministries of script 089 (Kind 1 association, 2 council, 3 commission, 4 community; a program has no minutes).
-- Tables:
--   Diocese.MinutesOfMeeting  one meeting of a ministry: Name unique per ministry among the live rows (the legacy rule, now an index), Venue, Attendees (a number 0 to 9,999; the
--                             legacy kept a number as text), StartsAt and EndsAt (EndsAt after StartsAt), Agenda, Proceedings and Remarks (plain text, 4,000: the legacy stored rich
--                             text and rendered it unsanitised), soft delete.
--   Diocese.MeetingActionItem the action items of a meeting in order (RowNo): Item (100), the responsible person (ResponsibleUserId, an active member of the ministry) and the
--                             Deadline (not before the meeting day). Replaced as a set on every save.
--   Diocese.MeetingAttachment the PDF files of a meeting (at most 5): the client's file name (shown only, never used as a path), the generated StoredFileName under the
--                             service's own folder ApplicationFilePath:Doc_BasePath/Meetings (never a public path; the value is a file name only) and the size. Added and removed
--                             one at a time through the actions below, always by attachment id AND meeting id AND diocese.
-- Diocese.usp_Meeting_Manage: @OwnerKind 1 to 4 (the ministry kind of the controller, else THROW 50002); @OwnerId is the ministry; @ActionItems is a JSON array
-- [{ Item, ResponsibleUserId, Deadline }] (else THROW 50003). @ActionId in ascending order with no gaps; every action is scoped to the diocese and the kind:
--   1 = insert (DefaultNumber.One)   Result: the new Id, or 0 the ministry is not a live one of the diocese and kind, -7 the ministry is inactive, -4 the start is before the
--                                    ministry's establishment date, -3 the end is not after the start, -2 a responsible person is not an active member of the ministry, -5 a
--                                    deadline is before the meeting day, -99 the ministry has a meeting with the name
--   2 = update (Two)                 @Id; Result: 1, 0 (the meeting is not of the diocese and kind), -7, -4, -3, -2, -5, -99 (the row itself excluded); @ActionItems NULL keeps the
--                                    items, a JSON array makes it the full list; the ministry is the row's (an update never moves a meeting)
--   3 = delete (Three)               @Id; soft delete of the meeting; Result: 1, 0, -7. The attachment files are removed by the service from the StoredFileNames it reads first
--   4 = get (Four)                   @Id; three result sets: the meeting with the ministry's name, establishment date and IsActive; its action items (RowNo, Item,
--                                    ResponsibleUserId, ResponsibleName, Deadline); its attachments (Id, OriginalFileName, SizeBytes); all empty when not found
--   5 = list (Five)                  @OwnerId; one page of the meetings of one ministry (search: prefix of the name; sort startsAt (default when no sort is given: latest first), name;
--                                    Id is the tie-breaker) with the action item and attachment counts, then TotalCount
--   6 = options (Six)                @OwnerId; result 1: the ministry (Name, EstablishedOn, IsActive; empty when not found); result 2: the responsible person choices (Id, Name):
--                                    the active members of the ministry, at most @PageSize rows, filtered by the prefix @Search of the first or last name
--   7 = add attachment (Seven)       @Id = the meeting, @OriginalFileName, @StoredFileName, @SizeBytes; Result: the new attachment Id, or 0 the meeting is not of the diocese and
--                                    kind, -7 the ministry is inactive, -12 the meeting already has 5 attachments
--   8 = remove attachment (Eight)    @Id = the meeting, @AttachmentId; one row: Result 1 with the StoredFileName the service deletes, or 0 not found (also when the attachment is another
--                                    meeting's) or -7
--   9 = attachment file (Nine)       @Id = the meeting, @AttachmentId; the StoredFileName and OriginalFileName of one attachment of a meeting of the diocese and kind, or no row
--   10 = file names of a meeting (Ten) @Id; the StoredFileName of every attachment of a meeting of the diocese and kind (read by the service before a delete), or no row
-- Depends on: 003_dbo_Diocese.sql, 005_dbo_UserDetails.sql, 089_Diocese_Ministry.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: UX_MinutesOfMeeting_Ministry_Name (the name rule), IX_MinutesOfMeeting_Ministry_List (the list, the count and the delete guard of a ministry),
-- UX_MeetingActionItem_MeetingId_RowNo, IX_MeetingActionItem_ResponsibleUserId, IX_MeetingAttachment_MeetingId, UX_MeetingAttachment_StoredFileName.
-- Plan check: see .claude/phases/Diocese/phase-6-ministry-activity/db-plan-091-meeting.sql (100,000 rolled-back meetings of one ministry); results in LOG.md.

IF OBJECT_ID(N'Diocese.MinutesOfMeeting', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.MinutesOfMeeting
    (
        Id          int            IDENTITY (1, 1) NOT NULL,
        DioceseId   int            NOT NULL,
        MinistryId  int            NOT NULL,
        Name        nvarchar(100)  NOT NULL,
        Venue       nvarchar(100)  NULL,
        Attendees   smallint       NOT NULL,
        StartsAt    datetime2(0)   NOT NULL,
        EndsAt      datetime2(0)   NOT NULL,
        Agenda      nvarchar(4000) NULL,
        Proceedings nvarchar(4000) NULL,
        Remarks     nvarchar(4000) NULL,
        IsDeleted   bit            NOT NULL CONSTRAINT DF_MinutesOfMeeting_IsDeleted DEFAULT (0),
        CreatedBy   int            NULL,
        CreatedAt   datetime2(3)   NOT NULL CONSTRAINT DF_MinutesOfMeeting_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int            NULL,
        UpdatedAt   datetime2(3)   NULL,
        CONSTRAINT PK_MinutesOfMeeting PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MinutesOfMeeting_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_MinutesOfMeeting_Ministry FOREIGN KEY (MinistryId) REFERENCES Diocese.Ministry (Id),
        CONSTRAINT CK_MinutesOfMeeting_Attendees CHECK (Attendees >= 0),
        CONSTRAINT CK_MinutesOfMeeting_Dates CHECK (EndsAt > StartsAt)
    );
    CREATE UNIQUE INDEX UX_MinutesOfMeeting_Ministry_Name ON Diocese.MinutesOfMeeting (MinistryId, Name) WHERE IsDeleted = 0;
    CREATE INDEX IX_MinutesOfMeeting_Ministry_List ON Diocese.MinutesOfMeeting (MinistryId, StartsAt DESC, Id DESC) INCLUDE (Name) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Diocese.MeetingActionItem', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.MeetingActionItem
    (
        Id                int           IDENTITY (1, 1) NOT NULL,
        MeetingId         int           NOT NULL,
        RowNo             smallint      NOT NULL,
        Item              nvarchar(100) NOT NULL,
        ResponsibleUserId int           NOT NULL,
        Deadline          date          NOT NULL,
        CONSTRAINT PK_MeetingActionItem PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MeetingActionItem_Meeting FOREIGN KEY (MeetingId) REFERENCES Diocese.MinutesOfMeeting (Id),
        CONSTRAINT FK_MeetingActionItem_UserDetails FOREIGN KEY (ResponsibleUserId) REFERENCES dbo.UserDetails (Id)
    );
    CREATE UNIQUE INDEX UX_MeetingActionItem_MeetingId_RowNo ON Diocese.MeetingActionItem (MeetingId, RowNo);
    CREATE INDEX IX_MeetingActionItem_ResponsibleUserId ON Diocese.MeetingActionItem (ResponsibleUserId);
END
GO

IF OBJECT_ID(N'Diocese.MeetingAttachment', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.MeetingAttachment
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        MeetingId        int           NOT NULL,
        OriginalFileName nvarchar(255) NOT NULL,
        StoredFileName   nvarchar(100) NOT NULL,
        SizeBytes        int           NOT NULL,
        CreatedBy        int           NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_MeetingAttachment_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_MeetingAttachment PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MeetingAttachment_Meeting FOREIGN KEY (MeetingId) REFERENCES Diocese.MinutesOfMeeting (Id),
        CONSTRAINT CK_MeetingAttachment_SizeBytes CHECK (SizeBytes >= 0)
    );
    CREATE INDEX IX_MeetingAttachment_MeetingId ON Diocese.MeetingAttachment (MeetingId);
    CREATE UNIQUE INDEX UX_MeetingAttachment_StoredFileName ON Diocese.MeetingAttachment (StoredFileName);
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Meeting_Manage
    @ActionId         int,
    @DioceseId        int,
    @OwnerKind        tinyint,
    @OwnerId          int            = NULL,
    @Id               int            = NULL,
    @Name             nvarchar(100)  = NULL,
    @Venue            nvarchar(100)  = NULL,
    @Attendees        smallint       = 0,
    @StartsAt         datetime2(0)   = NULL,
    @EndsAt           datetime2(0)   = NULL,
    @Agenda           nvarchar(4000) = NULL,
    @Proceedings      nvarchar(4000) = NULL,
    @Remarks          nvarchar(4000) = NULL,
    @ActionItems      nvarchar(max)  = NULL,
    @AttachmentId     int            = NULL,
    @OriginalFileName nvarchar(255)  = NULL,
    @StoredFileName   nvarchar(100)  = NULL,
    @SizeBytes        int            = 0,
    @CreatedBy        int            = NULL,
    @UpdatedBy        int            = NULL,
    @PageNumber       int            = 1,
    @PageSize         int            = 10,
    @Search           nvarchar(100)  = NULL,
    @SortBy           nvarchar(50)   = NULL,
    @SortDescending   bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 10
        THROW 50001, 'Unknown ActionId.', 1;

    IF @OwnerKind NOT IN (1, 2, 3, 4)
        THROW 50002, 'Unknown OwnerKind.', 1;

    IF @ActionItems IS NOT NULL AND (ISJSON(@ActionItems) = 0 OR LEFT(LTRIM(@ActionItems), 1) <> N'[')
        THROW 50003, 'ActionItems is not a JSON array.', 1;

    DECLARE @MaxAttachments int = 5;

    -- The meeting an update, delete, get or attachment action names: of the diocese and of the kind; its ministry is the row's own.
    DECLARE @MeetingMinistryId int;
    IF @ActionId IN (2, 3, 4, 7, 8, 9, 10)
    BEGIN
        SELECT @MeetingMinistryId = g.MinistryId
        FROM Diocese.MinutesOfMeeting AS g
        WHERE g.Id = @Id AND g.DioceseId = @DioceseId AND g.IsDeleted = 0
          AND EXISTS (SELECT 1 FROM Diocese.Ministry AS m WHERE m.Id = g.MinistryId AND m.DioceseId = @DioceseId AND m.Kind = @OwnerKind AND m.IsDeleted = 0);

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId = 4
            BEGIN
                -- Three empty result sets: the shapes the repository reads.
                SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
                SELECT CAST(NULL AS int) AS RowNo WHERE 1 = 0;
                SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
            END
            ELSE IF @ActionId = 8
                SELECT CAST(0 AS int) AS Result, CAST(NULL AS nvarchar(100)) AS StoredFileName;
            ELSE IF @ActionId = 9
                SELECT CAST(NULL AS nvarchar(100)) AS StoredFileName, CAST(NULL AS nvarchar(255)) AS OriginalFileName WHERE 1 = 0;
            ELSE IF @ActionId = 10
                SELECT CAST(NULL AS nvarchar(100)) AS StoredFileName WHERE 1 = 0;
            ELSE
                SELECT 0 AS Result;
            RETURN;
        END
    END

    DECLARE @MinistryId int = CASE WHEN @ActionId IN (2, 3, 4, 7, 8, 9, 10) THEN @MeetingMinistryId ELSE @OwnerId END;
    DECLARE @MinistryName nvarchar(100), @Established date, @MinistryActive bit;
    SELECT @MinistryName = m.Name, @Established = m.EstablishedOn, @MinistryActive = m.IsActive
    FROM Diocese.Ministry AS m
    WHERE m.Id = @MinistryId AND m.DioceseId = @DioceseId AND m.Kind = @OwnerKind AND m.IsDeleted = 0;

    DECLARE @MinistryFound bit = CASE WHEN @MinistryName IS NULL THEN 0 ELSE 1 END;

    -- Get.
    IF @ActionId = 4
    BEGIN
        SELECT g.Id, g.Name, g.Venue, g.Attendees, g.StartsAt, g.EndsAt, g.Agenda, g.Proceedings, g.Remarks,
               @MinistryName AS MinistryName, @Established AS MinistryEstablishedOn, @MinistryActive AS MinistryIsActive
        FROM Diocese.MinutesOfMeeting AS g
        WHERE g.Id = @Id AND g.DioceseId = @DioceseId AND g.IsDeleted = 0;

        SELECT i.RowNo, i.Item, i.ResponsibleUserId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS ResponsibleName, i.Deadline
        FROM Diocese.MeetingActionItem AS i
        INNER JOIN dbo.UserDetails AS u ON u.Id = i.ResponsibleUserId
        WHERE i.MeetingId = @Id
        ORDER BY i.RowNo;

        SELECT a.Id, a.OriginalFileName, a.SizeBytes
        FROM Diocese.MeetingAttachment AS a
        WHERE a.MeetingId = @Id
        ORDER BY a.Id;
        RETURN;
    END

    -- List.
    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @MinistryFound = 1
            INSERT INTO @Page (Id)
            SELECT g.Id
            FROM Diocese.MinutesOfMeeting AS g
            WHERE g.MinistryId = @MinistryId AND g.IsDeleted = 0 AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN g.Name END ASC,
                     CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                     CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN g.StartsAt END ASC,
                     CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 1 THEN g.StartsAt END DESC,
                     CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'name', N'startsAt') THEN g.StartsAt END DESC,
                     g.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT g.Id, g.Name, g.Venue, g.Attendees, g.StartsAt, g.EndsAt,
               (SELECT COUNT(1) FROM Diocese.MeetingActionItem AS i WHERE i.MeetingId = g.Id) AS ActionItemCount,
               (SELECT COUNT(1) FROM Diocese.MeetingAttachment AS a WHERE a.MeetingId = g.Id) AS AttachmentCount
        FROM @Page AS pg
        INNER JOIN Diocese.MinutesOfMeeting AS g ON g.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.MinutesOfMeeting AS g
        WHERE @MinistryFound = 1 AND g.MinistryId = @MinistryId AND g.IsDeleted = 0 AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    -- Options.
    IF @ActionId = 6
    BEGIN
        SELECT @MinistryName AS Name, @Established AS EstablishedOn, @MinistryActive AS IsActive WHERE @MinistryFound = 1;

        SELECT TOP (@PageSize) u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name
        FROM dbo.UserDetails AS u
        WHERE @MinistryFound = 1 AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND EXISTS (SELECT 1 FROM Diocese.MinistryMember AS mm WHERE mm.MinistryId = @MinistryId AND mm.UserId = u.Id AND mm.IsDeleted = 0 AND mm.Status = 1)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
        ORDER BY Name, u.Id;
        RETURN;
    END

    -- Attachment file and file names (read-only).
    IF @ActionId = 9
    BEGIN
        SELECT a.StoredFileName, a.OriginalFileName
        FROM Diocese.MeetingAttachment AS a
        WHERE a.Id = @AttachmentId AND a.MeetingId = @Id;
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        SELECT a.StoredFileName FROM Diocese.MeetingAttachment AS a WHERE a.MeetingId = @Id ORDER BY a.Id;
        RETURN;
    END

    -- Delete.
    IF @ActionId = 3
    BEGIN
        IF @MinistryActive = 0
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE Diocese.MinutesOfMeeting SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    -- Attachment add and remove.
    IF @ActionId = 7
    BEGIN
        IF @MinistryActive = 0
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            -- Serialise two uploads to one meeting so the limit holds.
            DECLARE @LockedMeeting int;
            SELECT @LockedMeeting = g.Id FROM Diocese.MinutesOfMeeting AS g WITH (UPDLOCK, HOLDLOCK) WHERE g.Id = @Id;

            IF (SELECT COUNT(1) FROM Diocese.MeetingAttachment WHERE MeetingId = @Id) >= @MaxAttachments
            BEGIN
                -- Nothing was changed: commit (not roll back) the empty transaction, so a caller's own transaction is never undone.
                COMMIT TRANSACTION;
                SELECT -12 AS Result;
                RETURN;
            END

            INSERT INTO Diocese.MeetingAttachment (MeetingId, OriginalFileName, StoredFileName, SizeBytes, CreatedBy)
            VALUES (@Id, @OriginalFileName, @StoredFileName, @SizeBytes, @CreatedBy);
            DECLARE @NewAttachmentId int = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewAttachmentId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        IF @MinistryActive = 0
        BEGIN
            SELECT CAST(-7 AS int) AS Result, CAST(NULL AS nvarchar(100)) AS StoredFileName;
            RETURN;
        END

        DECLARE @Removed TABLE (StoredFileName nvarchar(100) NOT NULL);
        DELETE FROM Diocese.MeetingAttachment OUTPUT deleted.StoredFileName INTO @Removed WHERE Id = @AttachmentId AND MeetingId = @Id;

        SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS int) AS Result, (SELECT TOP (1) StoredFileName FROM @Removed) AS StoredFileName;
        RETURN;
    END

    -- Writes (1 insert, 2 update): the ministry must exist, be active, and be established before the start.
    IF @MinistryFound = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF @MinistryActive = 0
    BEGIN
        SELECT -7 AS Result;
        RETURN;
    END

    IF @StartsAt IS NULL OR CAST(@StartsAt AS date) < @Established
    BEGIN
        SELECT -4 AS Result;
        RETURN;
    END

    IF @EndsAt IS NULL OR @EndsAt <= @StartsAt
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END

    DECLARE @Items TABLE (RowNo smallint NOT NULL PRIMARY KEY, Item nvarchar(100) NOT NULL, ResponsibleUserId int NULL, Deadline date NULL);
    IF @ActionItems IS NOT NULL
        INSERT INTO @Items (RowNo, Item, ResponsibleUserId, Deadline)
        SELECT CAST(ROW_NUMBER() OVER (ORDER BY CAST(j.[key] AS int)) AS smallint), r.Item, r.ResponsibleUserId, r.Deadline
        FROM OPENJSON(@ActionItems) AS j
        CROSS APPLY OPENJSON(j.value) WITH (Item nvarchar(100) '$.Item', ResponsibleUserId int '$.ResponsibleUserId', Deadline date '$.Deadline') AS r;

    IF EXISTS (SELECT 1
               FROM @Items AS i
               WHERE i.ResponsibleUserId IS NULL
                  OR NOT EXISTS (SELECT 1
                                 FROM dbo.UserDetails AS u
                                 WHERE u.Id = i.ResponsibleUserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                                   AND EXISTS (SELECT 1 FROM Diocese.MinistryMember AS mm WHERE mm.MinistryId = @MinistryId AND mm.UserId = u.Id AND mm.IsDeleted = 0 AND mm.Status = 1)))
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM @Items AS i WHERE i.Deadline IS NULL OR i.Deadline < CAST(@StartsAt AS date))
    BEGIN
        SELECT -5 AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM Diocese.MinutesOfMeeting AS g WHERE g.MinistryId = @MinistryId AND g.Name = @Name AND g.IsDeleted = 0 AND (@Id IS NULL OR g.Id <> @Id))
    BEGIN
        SELECT -99 AS Result;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 1
        BEGIN
            INSERT INTO Diocese.MinutesOfMeeting (DioceseId, MinistryId, Name, Venue, Attendees, StartsAt, EndsAt, Agenda, Proceedings, Remarks, CreatedBy)
            VALUES (@DioceseId, @MinistryId, @Name, @Venue, @Attendees, @StartsAt, @EndsAt, @Agenda, @Proceedings, @Remarks, @CreatedBy);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
        BEGIN
            UPDATE Diocese.MinutesOfMeeting
            SET Name = @Name, Venue = @Venue, Attendees = @Attendees, StartsAt = @StartsAt, EndsAt = @EndsAt, Agenda = @Agenda, Proceedings = @Proceedings, Remarks = @Remarks,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;
        END

        IF @ActionItems IS NOT NULL
        BEGIN
            DELETE FROM Diocese.MeetingActionItem WHERE MeetingId = @Id;
            INSERT INTO Diocese.MeetingActionItem (MeetingId, RowNo, Item, ResponsibleUserId, Deadline)
            SELECT @Id, i.RowNo, i.Item, i.ResponsibleUserId, i.Deadline FROM @Items AS i;
        END

        COMMIT TRANSACTION;
        SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        -- A unique index refused a row that appeared after the check (a parallel writer): report it, nothing is saved.
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END;

        THROW;
    END CATCH
END
GO
