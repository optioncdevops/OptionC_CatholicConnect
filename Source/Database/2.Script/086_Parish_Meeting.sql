-- The minutes of meeting of the councils, associations and communities (Doc/Migration/ParishPortal/MAPPING.md row 7.10, phase 7 step D). Replaces the legacy
-- Parish.ParishMOMDetails / MOMActionItems / MOMAttachments with [Parish].[ManageParishMOMDetails]: the action items and attachments re-inserted in WHILE loops, the
-- responsible person matched by CAST(... AS BIGINT), no parish filter on a read (M-4), the physical folder stored in every attachment row (M-5), the deleted
-- attachments passed as a varchar(20) list (M-3), and the files in the public wwwroot deleted by client-supplied names (M-1, M-2).
--
-- Tables
--   Parish.Meeting            one meeting of a ministry (Parish.Ministry kind 1, 2 or 4): the name unique per ministry among the live rows, the venue, the number
--                             of attendees, the start and the end (not before the start), the agenda, the proceedings and the remarks, soft delete, audit.
--   Parish.MeetingActionItem  the action items of a meeting (RowNo order): the item, the responsible person (an active member row of the ministry) and the deadline;
--                             replaced as a set on every save.
--   Parish.MeetingAttachment  the PDF files of a meeting (at most 5): the client's file name (shown only), the server's file name under the service file folder
--                             (Meetings/Attachments; never a public path), the size.
--   Parish.MeetingActionItemType  the table type of the action items.
--
-- Parish.usp_Meeting_Manage, @ActionId in ascending order with no gaps; @Kind is the controller's (1 association, 2 council, 4 community), every action is scoped to
-- the parish and the kind:
--   1 = insert (DefaultNumber.One)   Result: the new Id, or 0 the ministry is not a live one of the parish and kind, -7 the ministry is inactive, -4 the start is
--                                    before its establishment date, -2 a responsible person is not an active member of the ministry, -99 the name exists for the
--                                    ministry
--   2 = update (Two)                 Result: 1, 0 (the meeting is not of the parish and kind), -7, -4, -2, -99 (the row itself excluded); the ministry is the row's;
--                                    the action items are replaced in the transaction
--   3 = delete (Three)               soft delete; Result: 1, 0, -7 (the attachment files stay until the attachments are removed)
--   4 = get by id (Four)             three result sets: the meeting with the ministry's name and status; its action items with the responsible names; its
--                                    attachments (Id, OriginalFileName, SizeBytes)
--   5 = list (Five)                  one page of the meetings of one ministry (search: prefix of the name; sort startsAt (default, latest first) / name) with the
--                                    action item and attachment counts, then the count
--   6 = options (Six)                two result sets: the ministry (Name, EstablishedOn, IsActive); the responsible person choices (the active member rows)
--   7 = add attachment (Seven)       Result: the new attachment Id, or 0 the meeting is not of the parish and kind, -7 the ministry is inactive, -3 the meeting has
--                                    5 attachments
--   8 = remove attachment (Eight)    one row: Result 1 with the StoredFileName the service deletes, or 0 / -7
--   9 = attachment file (Nine)       the StoredFileName and OriginalFileName of one attachment of a meeting of the parish and kind, or no row
-- Depends on: 083_Parish_Ministry.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_Meeting_Name (the name rule), IX_Meeting_List (the list and the count), IX_MeetingActionItem_MeetingId, IX_MeetingAttachment_MeetingId,
-- UX_MeetingAttachment_StoredFileName.
-- Plan check (2026-11-13, one council with 100,000 meetings, inserted and rolled back): page 1 latest first 3 reads on IX_Meeting_List plus 20 + 20 for the
-- counts, 30 for the page rows and 577 for the total (798 ms with the first compile); a prefix search 752 + 5 for the total (62 ms); page 5,000 by name 1,081 + 577
-- (the offset walks the index). The first version keyed IX_Meeting_List on (MinistryId, StartsAt DESC) only and sorted the whole ministry for page 1 (1,081 reads).

IF OBJECT_ID(N'Parish.Meeting', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Meeting
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        MinistryId  int           NOT NULL,
        Name        nvarchar(100) NOT NULL,
        Venue       nvarchar(100) NULL,
        Attendees   smallint      NOT NULL,
        StartsAt    datetime2(0)  NOT NULL,
        EndsAt      datetime2(0)  NOT NULL,
        Agenda      nvarchar(max) NULL,
        Proceedings nvarchar(max) NULL,
        Remarks     nvarchar(max) NULL,
        IsDeleted   bit           NOT NULL CONSTRAINT DF_Meeting_IsDeleted DEFAULT (0),
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_Meeting_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_Meeting PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Meeting_Ministry FOREIGN KEY (MinistryId) REFERENCES Parish.Ministry (Id),
        CONSTRAINT CK_Meeting_Attendees CHECK (Attendees BETWEEN 0 AND 9999),
        CONSTRAINT CK_Meeting_Times CHECK (EndsAt >= StartsAt)
    );
    CREATE UNIQUE INDEX UX_Meeting_Name ON Parish.Meeting (MinistryId, Name) WHERE IsDeleted = 0;
END
GO

-- Keyed on Id DESC as well: the list orders by StartsAt DESC, Id DESC, and without the tie-breaker in the key the first page sorted the whole ministry (the first
-- version of this script on the development database had the two-column key; it is replaced here).
IF EXISTS (SELECT 1 FROM sys.index_columns AS ic INNER JOIN sys.indexes AS i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
           WHERE i.name = N'IX_Meeting_List' AND i.object_id = OBJECT_ID(N'Parish.Meeting') AND ic.key_ordinal > 0
           GROUP BY i.index_id HAVING COUNT(1) < 3)
BEGIN
    DROP INDEX IX_Meeting_List ON Parish.Meeting;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Meeting_List' AND object_id = OBJECT_ID(N'Parish.Meeting'))
BEGIN
    CREATE INDEX IX_Meeting_List ON Parish.Meeting (MinistryId, StartsAt DESC, Id DESC) INCLUDE (Name, Venue, Attendees, EndsAt) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.MeetingActionItem', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MeetingActionItem
    (
        Id                          int           IDENTITY (1, 1) NOT NULL,
        MeetingId                   int           NOT NULL,
        RowNo                       int           NOT NULL,
        Item                        nvarchar(100) NOT NULL,
        ResponsibleMinistryMemberId int           NOT NULL,
        Deadline                    date          NOT NULL,
        CONSTRAINT PK_MeetingActionItem PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MeetingActionItem_Meeting FOREIGN KEY (MeetingId) REFERENCES Parish.Meeting (Id),
        CONSTRAINT FK_MeetingActionItem_MinistryMember FOREIGN KEY (ResponsibleMinistryMemberId) REFERENCES Parish.MinistryMember (Id)
    );
    CREATE INDEX IX_MeetingActionItem_MeetingId ON Parish.MeetingActionItem (MeetingId, RowNo);
END
GO

IF OBJECT_ID(N'Parish.MeetingAttachment', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MeetingAttachment
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        MeetingId        int           NOT NULL,
        OriginalFileName nvarchar(255) NOT NULL,
        StoredFileName   nvarchar(100) NOT NULL,
        SizeBytes        int           NOT NULL,
        CreatedBy        int           NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_MeetingAttachment_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_MeetingAttachment PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MeetingAttachment_Meeting FOREIGN KEY (MeetingId) REFERENCES Parish.Meeting (Id)
    );
    CREATE UNIQUE INDEX UX_MeetingAttachment_StoredFileName ON Parish.MeetingAttachment (StoredFileName);
    CREATE INDEX IX_MeetingAttachment_MeetingId ON Parish.MeetingAttachment (MeetingId) INCLUDE (OriginalFileName, SizeBytes);
END
GO

IF TYPE_ID(N'Parish.MeetingActionItemType') IS NULL
BEGIN
    CREATE TYPE Parish.MeetingActionItemType AS TABLE
    (
        RowNo                       int           NOT NULL PRIMARY KEY,
        Item                        nvarchar(100) NOT NULL,
        ResponsibleMinistryMemberId int           NOT NULL,
        Deadline                    date          NOT NULL
    );
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Meeting_Manage
    @ActionId         int,
    @ParishId         int,
    @Kind             tinyint,
    @MinistryId       int                          = NULL,
    @Id               int                          = NULL,
    @Name             nvarchar(100)                = NULL,
    @Venue            nvarchar(100)                = NULL,
    @Attendees        smallint                     = NULL,
    @StartsAt         datetime2(0)                 = NULL,
    @EndsAt           datetime2(0)                 = NULL,
    @Agenda           nvarchar(max)                = NULL,
    @Proceedings      nvarchar(max)                = NULL,
    @Remarks          nvarchar(max)                = NULL,
    @ActionItems      Parish.MeetingActionItemType READONLY,
    @AttachmentId     int                          = NULL,
    @OriginalFileName nvarchar(255)                = NULL,
    @StoredFileName   nvarchar(100)                = NULL,
    @SizeBytes        int                          = NULL,
    @CreatedBy        int                          = NULL,
    @UpdatedBy        int                          = NULL,
    @PageNumber       int                          = 1,
    @PageSize         int                          = 10,
    @Search           nvarchar(100)                = NULL,
    @SortBy           nvarchar(50)                 = NULL,
    @SortDescending   bit                          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MaxAttachments int = 5, @ActiveMember tinyint = 1;

    -- The meeting's ministry for every action on an existing meeting (never the request's).
    IF @ActionId IN (2, 3, 4, 7, 8, 9)
    BEGIN
        SELECT @MinistryId = m.MinistryId
        FROM Parish.Meeting AS m
             INNER JOIN Parish.Ministry AS g ON g.Id = m.MinistryId
        WHERE m.Id = @Id AND m.IsDeleted = 0 AND g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId IN (2, 3, 7, 8)
                SELECT 0 AS Result;
            RETURN;
        END
    END

    DECLARE @MinistryName nvarchar(100), @EstablishedOn date, @MinistryActive bit;
    SELECT @MinistryName = Name, @EstablishedOn = EstablishedOn, @MinistryActive = IsActive
    FROM Parish.Ministry
    WHERE Id = @MinistryId AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0;

    IF @ActionId IN (1, 2, 3, 7, 8)
    BEGIN
        IF @MinistryName IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MinistryActive = 0
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF CAST(@StartsAt AS date) < @EstablishedOn
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @ActionItems AS i
                   WHERE NOT EXISTS (SELECT 1 FROM Parish.MinistryMember AS mm
                                     WHERE mm.Id = i.ResponsibleMinistryMemberId AND mm.MinistryId = @MinistryId AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Meeting WHERE MinistryId = @MinistryId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                INSERT INTO Parish.Meeting (MinistryId, Name, Venue, Attendees, StartsAt, EndsAt, Agenda, Proceedings, Remarks, CreatedBy)
                VALUES (@MinistryId, @Name, @Venue, @Attendees, @StartsAt, @EndsAt, @Agenda, @Proceedings, @Remarks, @CreatedBy);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.Meeting
                SET Name = @Name, Venue = @Venue, Attendees = @Attendees, StartsAt = @StartsAt, EndsAt = @EndsAt, Agenda = @Agenda, Proceedings = @Proceedings,
                    Remarks = @Remarks, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                DELETE FROM Parish.MeetingActionItem WHERE MeetingId = @Id;
            END

            INSERT INTO Parish.MeetingActionItem (MeetingId, RowNo, Item, ResponsibleMinistryMemberId, Deadline)
            SELECT @Id, i.RowNo, i.Item, i.ResponsibleMinistryMemberId, i.Deadline FROM @ActionItems AS i;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.Meeting SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        IF @MinistryName IS NULL
            RETURN;

        SELECT m.Id, m.MinistryId, @MinistryName AS MinistryName, @MinistryActive AS MinistryIsActive, m.Name, m.Venue, m.Attendees, m.StartsAt, m.EndsAt, m.Agenda,
               m.Proceedings, m.Remarks
        FROM Parish.Meeting AS m
        WHERE m.Id = @Id;

        SELECT i.RowNo, i.Item, i.ResponsibleMinistryMemberId,
               COALESCE(mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS ResponsibleName, i.Deadline
        FROM Parish.MeetingActionItem AS i
             INNER JOIN Parish.MinistryMember AS mm ON mm.Id = i.ResponsibleMinistryMemberId
             LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
        WHERE i.MeetingId = @Id
        ORDER BY i.RowNo;

        SELECT a.Id, a.OriginalFileName, a.SizeBytes FROM Parish.MeetingAttachment AS a WHERE a.MeetingId = @Id ORDER BY a.Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        IF @MinistryName IS NULL
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(100)) AS Name, CAST(NULL AS nvarchar(100)) AS Venue, CAST(0 AS smallint) AS Attendees,
                   CAST(NULL AS datetime2(0)) AS StartsAt, CAST(NULL AS datetime2(0)) AS EndsAt, 0 AS ActionItemCount, 0 AS AttachmentCount;
            SELECT 0 AS TotalCount;
            RETURN;
        END

        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM Parish.Meeting AS m
        WHERE m.MinistryId = @MinistryId AND m.IsDeleted = 0
          AND (@Search IS NULL OR m.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN m.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.Name END DESC,
                 CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN m.StartsAt END ASC,
                 m.StartsAt DESC,
                 m.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, m.Name, m.Venue, m.Attendees, m.StartsAt, m.EndsAt,
               (SELECT COUNT(1) FROM Parish.MeetingActionItem AS i WHERE i.MeetingId = m.Id) AS ActionItemCount,
               (SELECT COUNT(1) FROM Parish.MeetingAttachment AS a WHERE a.MeetingId = m.Id) AS AttachmentCount
        FROM @Page AS pg
             INNER JOIN Parish.Meeting AS m ON m.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Meeting AS m
        WHERE m.MinistryId = @MinistryId AND m.IsDeleted = 0
          AND (@Search IS NULL OR m.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT @MinistryName AS Name, @EstablishedOn AS EstablishedOn, @MinistryActive AS IsActive WHERE @MinistryName IS NOT NULL;

        SELECT mm.Id, COALESCE(mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) + N' (' + r.Name + N')' AS Name
        FROM Parish.MinistryMember AS mm
             INNER JOIN dbo.ManagementRole AS r ON r.Id = mm.ManagementRoleId
             LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
        WHERE mm.MinistryId = @MinistryId AND @MinistryName IS NOT NULL AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember
        ORDER BY r.SortOrder, Name, mm.Id;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        IF (SELECT COUNT(1) FROM Parish.MeetingAttachment WITH (UPDLOCK, HOLDLOCK) WHERE MeetingId = @Id) >= @MaxAttachments
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        INSERT INTO Parish.MeetingAttachment (MeetingId, OriginalFileName, StoredFileName, SizeBytes, CreatedBy)
        VALUES (@Id, @OriginalFileName, @StoredFileName, @SizeBytes, @CreatedBy);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @Removed TABLE (StoredFileName nvarchar(100) NOT NULL);
        DELETE FROM Parish.MeetingAttachment OUTPUT deleted.StoredFileName INTO @Removed WHERE Id = @AttachmentId AND MeetingId = @Id;

        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result, (SELECT TOP (1) StoredFileName FROM @Removed) AS StoredFileName;
        RETURN;
    END

    IF @ActionId = 9
    BEGIN
        SELECT a.StoredFileName, a.OriginalFileName FROM Parish.MeetingAttachment AS a WHERE a.Id = @AttachmentId AND a.MeetingId = @Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Meeting_Manage: unknown @ActionId.', 1;
END
GO
