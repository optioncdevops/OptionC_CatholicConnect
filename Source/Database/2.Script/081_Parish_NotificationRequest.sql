-- The in-app notifications and the sacramental register requests of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 6.1 and 6.5, phase 6 step A;
-- decisions P34 and P38). Replaces the legacy Parish.Notifications (HTML content, read and marked by any caller through anonymous endpoints, a sender join that
-- hid rows), [Parish].[GetNofificationDetails], Parish.SacramentRequestHistory and [Parish].[UpdateSacramentRequestStatus] / [GetSacramentRequests] (no parish
-- check, an approved request approvable again, no transaction, the decider not stored, the requester never told, an unpaged UNION over five registers).
--
-- Parish.Notification        one notification to one user of the parish: the title, the plain-text content (never HTML), an optional route of the app, the sender,
--                            when it was created and read, soft delete.
-- Parish.SacramentRequest    one request about a register entry: the kind (1 baptism, 2 eucharist, 3 confirmation, 4 matrimony, 5 funeral; the legacy
--                            SacramentType), the entry, what is asked (1 certificate, 2 correction), the reason, the status (1 requested, 2 approved, 3 rejected),
--                            who asked and when, who decided, when and with which note. One open request per entry (UX_SacramentRequest_Open).
--
-- Parish.usp_Notification_Manage, @ActionId in ascending order with no gaps; @UserId is always the signed-in user (a user sees only the own rows). The rows are
-- written by the procedures of the features that notify (usp_SacramentRequest_Manage below), with a plain INSERT inside their own transaction (a nested
-- INSERT ... EXEC is not allowed):
--   1 = mark read (DefaultNumber.One) one row of the caller (@Id), or every unread row of the caller in the parish when @Id is NULL; Result the rows marked
--   2 = delete (Two)                  one row of the caller; Result 1, 0 not found
--   3 = summary (Three)               one row with the unread count, then the five newest unread rows
--   4 = list (Four)                   one page of the caller's rows (newest first; @UnreadOnly), then the count
-- Parish.usp_SacramentRequest_Manage, @ActionId in ascending order with no gaps; @ParishId is the signed-in user's parish:
--   1 = insert (One)                  a request of @UserId about a live entry of the parish (for role 10, an entry whose member is of the own family); Result the new
--                                     Id, 0 the entry not found, -97 an open request exists for the entry. A notification to the parish pastor (unless the pastor asks)
--   2 = decide (Two)                  @Status 2 approve or 3 reject an open request of the parish, with @DecisionNote; Result 1, 0 not found, -98 already decided.
--                                     A notification to the requester
--   3 = list (Three)                  one page (filters @Kind and @Status; search: prefix of the entry code or of the last name; newest first), with the entry code,
--                                     the person of the entry and the names of the requester and the decider, then the count
-- Depends on: 005_dbo_UserDetails.sql, 013_dbo_Parish.sql, 064_Parish_People.sql, 076 to 079 (the registers). Safe to run more than once. Run with sqlcmd -I.
-- Indexes: IX_Notification_ToUserId (the caller's rows and the unread count), UX_SacramentRequest_Open (one open request per entry), IX_SacramentRequest_List.
-- Plan check (2026-11-13, 100,000 notifications of one user and 100,000 requests of one parish inserted and rolled back; times include the first compile):
-- notification summary 724 reads for the unread count plus 22 for the five rows (1.3 s with the compile, 0.1 s after), page 1 38 + 724 reads (36 ms), page 500
-- of the unread 1,034 + 724 reads (114 ms); open requests page 1 3 reads plus a few per register for the codes and 135 for the count (556 ms with the compile).
-- A user gets a few notifications a week and a parish a few requests a month, so this is far above real volume.

IF OBJECT_ID(N'Parish.Notification', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Notification
    (
        Id         int            IDENTITY (1, 1) NOT NULL,
        ParishId   int            NOT NULL,
        ToUserId   int            NOT NULL,
        FromUserId int            NULL,
        Title      nvarchar(200)  NOT NULL,
        Content    nvarchar(2000) NULL,
        LinkPath   nvarchar(200)  NULL,
        CreatedAt  datetime2(3)   NOT NULL CONSTRAINT DF_Notification_CreatedAt DEFAULT (SYSUTCDATETIME()),
        ReadAt     datetime2(3)   NULL,
        IsDeleted  bit            NOT NULL CONSTRAINT DF_Notification_IsDeleted DEFAULT (0),
        CONSTRAINT PK_Notification PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Notification_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Notification_ToUser FOREIGN KEY (ToUserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_Notification_FromUser FOREIGN KEY (FromUserId) REFERENCES dbo.UserDetails (Id)
    );
    CREATE INDEX IX_Notification_ToUserId ON Parish.Notification (ToUserId, ParishId, CreatedAt DESC, Id DESC) INCLUDE (Title, ReadAt) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.SacramentRequest', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.SacramentRequest
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        ParishId     int           NOT NULL,
        Kind         tinyint       NOT NULL,
        EntryId      int           NOT NULL,
        RequestFor   tinyint       NOT NULL,
        Reason       nvarchar(500) NOT NULL,
        Status       tinyint       NOT NULL CONSTRAINT DF_SacramentRequest_Status DEFAULT (1),
        RequestedBy  int           NOT NULL,
        RequestedAt  datetime2(3)  NOT NULL CONSTRAINT DF_SacramentRequest_RequestedAt DEFAULT (SYSUTCDATETIME()),
        DecidedBy    int           NULL,
        DecidedAt    datetime2(3)  NULL,
        DecisionNote nvarchar(500) NULL,
        CONSTRAINT PK_SacramentRequest PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SacramentRequest_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_SacramentRequest_RequestedBy FOREIGN KEY (RequestedBy) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_SacramentRequest_DecidedBy FOREIGN KEY (DecidedBy) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_SacramentRequest_Kind CHECK (Kind BETWEEN 1 AND 5),
        CONSTRAINT CK_SacramentRequest_RequestFor CHECK (RequestFor IN (1, 2)),
        CONSTRAINT CK_SacramentRequest_Status CHECK (Status IN (1, 2, 3))
    );
    CREATE UNIQUE INDEX UX_SacramentRequest_Open ON Parish.SacramentRequest (Kind, EntryId) WHERE Status = 1;
    CREATE INDEX IX_SacramentRequest_List ON Parish.SacramentRequest (ParishId, Status, RequestedAt DESC, Id DESC) INCLUDE (Kind, EntryId, RequestFor, RequestedBy);
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Notification_Manage
    @ActionId   int,
    @ParishId   int,
    @UserId     int            = NULL,
    @Id         int            = NULL,
    @UnreadOnly bit            = 0,
    @PageNumber int            = 1,
    @PageSize   int            = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        UPDATE Parish.Notification
        SET ReadAt = SYSUTCDATETIME()
        WHERE ToUserId = @UserId AND ParishId = @ParishId AND IsDeleted = 0 AND ReadAt IS NULL AND (@Id IS NULL OR Id = @Id);
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        UPDATE Parish.Notification
        SET IsDeleted = 1
        WHERE Id = @Id AND ToUserId = @UserId AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        SELECT COUNT(1) AS UnreadCount
        FROM Parish.Notification
        WHERE ToUserId = @UserId AND ParishId = @ParishId AND IsDeleted = 0 AND ReadAt IS NULL;

        SELECT TOP (5) n.Id, n.Title, n.Content, n.LinkPath, n.CreatedAt, n.ReadAt,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS FromName
        FROM Parish.Notification AS n
             LEFT JOIN dbo.UserDetails AS u ON u.Id = n.FromUserId
        WHERE n.ToUserId = @UserId AND n.ParishId = @ParishId AND n.IsDeleted = 0 AND n.ReadAt IS NULL
        ORDER BY n.CreatedAt DESC, n.Id DESC;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT n.Id, n.Title, n.Content, n.LinkPath, n.CreatedAt, n.ReadAt,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS FromName
        FROM Parish.Notification AS n
             LEFT JOIN dbo.UserDetails AS u ON u.Id = n.FromUserId
        WHERE n.ToUserId = @UserId AND n.ParishId = @ParishId AND n.IsDeleted = 0 AND (@UnreadOnly = 0 OR n.ReadAt IS NULL)
        ORDER BY n.CreatedAt DESC, n.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Notification AS n
        WHERE n.ToUserId = @UserId AND n.ParishId = @ParishId AND n.IsDeleted = 0 AND (@UnreadOnly = 0 OR n.ReadAt IS NULL)
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Notification_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_SacramentRequest_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int           = NULL,
    @RoleId         int           = NULL,
    @Id             int           = NULL,
    @Kind           tinyint       = NULL,
    @EntryId        int           = NULL,
    @RequestFor     tinyint       = NULL,
    @Reason         nvarchar(500) = NULL,
    @Status         tinyint       = NULL,
    @DecisionNote   nvarchar(500) = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MemberRoleId int = 10, @NewId int, @Notified int;
    DECLARE @KindTitle TABLE (Kind tinyint PRIMARY KEY, Title nvarchar(40) NOT NULL);
    INSERT INTO @KindTitle (Kind, Title) VALUES (1, N'Baptism'), (2, N'Holy Eucharist'), (3, N'Confirmation'), (4, N'Matrimony'), (5, N'Funeral');

    IF @ActionId = 1
    BEGIN
        -- A parishioner (role 10) asks about the entries of the own family only; -1 finds nothing when the account has no member.
        DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;
        DECLARE @Code nvarchar(20) =
            CASE @Kind
                WHEN 1 THEN (SELECT x.Code FROM Parish.Baptism AS x LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
                             WHERE x.Id = @EntryId AND x.ParishId = @ParishId AND x.IsDeleted = 0 AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId))
                WHEN 2 THEN (SELECT x.Code FROM Parish.Eucharist AS x LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
                             WHERE x.Id = @EntryId AND x.ParishId = @ParishId AND x.IsDeleted = 0 AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId))
                WHEN 3 THEN (SELECT x.Code FROM Parish.Confirmation AS x LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
                             WHERE x.Id = @EntryId AND x.ParishId = @ParishId AND x.IsDeleted = 0 AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId))
                WHEN 4 THEN (SELECT x.Code FROM Parish.Matrimony AS x LEFT JOIN Parish.Member AS g ON g.Id = x.GroomMemberId LEFT JOIN Parish.Member AS b ON b.Id = x.BrideMemberId
                             WHERE x.Id = @EntryId AND x.ParishId = @ParishId AND x.IsDeleted = 0 AND (@OwnFamilyId IS NULL OR g.FamilyId = @OwnFamilyId OR b.FamilyId = @OwnFamilyId))
                WHEN 5 THEN (SELECT x.Code FROM Parish.Funeral AS x LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
                             WHERE x.Id = @EntryId AND x.ParishId = @ParishId AND x.IsDeleted = 0 AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId))
            END;

        IF @Code IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.SacramentRequest WHERE Kind = @Kind AND EntryId = @EntryId AND Status = 1)
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Parish.SacramentRequest (ParishId, Kind, EntryId, RequestFor, Reason, RequestedBy)
            VALUES (@ParishId, @Kind, @EntryId, @RequestFor, @Reason, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            -- The parish pastor is told (the legacy rule); a parish without a pastor has nobody to tell, and a pastor asking is not told of the own request.
            DECLARE @PastorId int = (SELECT PastorId FROM dbo.Parish WHERE Id = @ParishId);
            IF @PastorId IS NOT NULL AND @PastorId <> @UserId
            BEGIN
                DECLARE @Title nvarchar(200) = N'Request For A ' + CASE @RequestFor WHEN 1 THEN N'Certificate' ELSE N'Correction' END + N' Of ' + (SELECT Title FROM @KindTitle WHERE Kind = @Kind) + N' ' + @Code;
                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                VALUES (@ParishId, @PastorId, @UserId, @Title, @Reason, N'/registrations');
            END

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @Current tinyint, @RequestedBy int, @ReqKind tinyint, @ReqEntry int, @ReqFor tinyint;
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Current = Status, @RequestedBy = RequestedBy, @ReqKind = Kind, @ReqEntry = EntryId, @ReqFor = RequestFor
            FROM Parish.SacramentRequest WITH (UPDLOCK)
            WHERE Id = @Id AND ParishId = @ParishId;

            IF @Current IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @Current <> 1
            BEGIN
                COMMIT TRANSACTION;
                SELECT -98 AS Result;
                RETURN;
            END

            UPDATE Parish.SacramentRequest
            SET Status = @Status, DecidedBy = @UserId, DecidedAt = SYSUTCDATETIME(), DecisionNote = @DecisionNote
            WHERE Id = @Id;

            -- The requester is told the decision (the legacy never told anyone).
            DECLARE @DecisionTitle nvarchar(200) = N'Your ' + CASE @ReqFor WHEN 1 THEN N'Certificate' ELSE N'Correction' END + N' Request For ' + (SELECT Title FROM @KindTitle WHERE Kind = @ReqKind)
                                                   + N' Was ' + CASE @Status WHEN 2 THEN N'Approved' ELSE N'Rejected' END;
            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content)
            VALUES (@ParishId, @RequestedBy, @UserId, @DecisionTitle, @DecisionNote);

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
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
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @Like nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE LTRIM(RTRIM(@Search)) + N'%' END;

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM Parish.SacramentRequest AS r
             OUTER APPLY (SELECT CASE r.Kind
                                     WHEN 1 THEN (SELECT x.Code FROM Parish.Baptism AS x WHERE x.Id = r.EntryId)
                                     WHEN 2 THEN (SELECT x.Code FROM Parish.Eucharist AS x WHERE x.Id = r.EntryId)
                                     WHEN 3 THEN (SELECT x.Code FROM Parish.Confirmation AS x WHERE x.Id = r.EntryId)
                                     WHEN 4 THEN (SELECT x.Code FROM Parish.Matrimony AS x WHERE x.Id = r.EntryId)
                                     ELSE (SELECT x.Code FROM Parish.Funeral AS x WHERE x.Id = r.EntryId) END AS Code) AS e
             LEFT JOIN dbo.UserDetails AS q ON q.Id = r.RequestedBy
        WHERE r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@Like IS NULL OR e.Code LIKE @Like OR q.LastName LIKE @Like OR q.FirstName LIKE @Like)
        ORDER BY CASE WHEN @SortDescending = 0 AND @SortBy = N'requestedAt' THEN r.RequestedAt END ASC,
                 r.RequestedAt DESC,
                 r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, r.Kind, r.EntryId, e.Code AS EntryCode, e.PersonName, r.RequestFor, r.Reason, r.Status, r.RequestedAt,
               NULLIF(LTRIM(ISNULL(q.FirstName, N'') + N' ' + ISNULL(q.LastName, N'')), N'') AS RequestedByName, r.DecidedAt,
               NULLIF(LTRIM(ISNULL(d.FirstName, N'') + N' ' + ISNULL(d.LastName, N'')), N'') AS DecidedByName, r.DecisionNote
        FROM @Page AS pg
             INNER JOIN Parish.SacramentRequest AS r ON r.Id = pg.Id
             OUTER APPLY (SELECT TOP (1) v.Code, v.PersonName
                          FROM (SELECT x.Code, x.FirstName + N' ' + x.LastName AS PersonName FROM Parish.Baptism AS x WHERE r.Kind = 1 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Eucharist AS x WHERE r.Kind = 2 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Confirmation AS x WHERE r.Kind = 3 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.GroomFirstName + N' ' + x.GroomLastName + N' And ' + x.BrideFirstName + N' ' + x.BrideLastName FROM Parish.Matrimony AS x
                                          WHERE r.Kind = 4 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Funeral AS x WHERE r.Kind = 5 AND x.Id = r.EntryId) AS v) AS e
             LEFT JOIN dbo.UserDetails AS q ON q.Id = r.RequestedBy
             LEFT JOIN dbo.UserDetails AS d ON d.Id = r.DecidedBy
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.SacramentRequest AS r
             OUTER APPLY (SELECT CASE r.Kind
                                     WHEN 1 THEN (SELECT x.Code FROM Parish.Baptism AS x WHERE x.Id = r.EntryId)
                                     WHEN 2 THEN (SELECT x.Code FROM Parish.Eucharist AS x WHERE x.Id = r.EntryId)
                                     WHEN 3 THEN (SELECT x.Code FROM Parish.Confirmation AS x WHERE x.Id = r.EntryId)
                                     WHEN 4 THEN (SELECT x.Code FROM Parish.Matrimony AS x WHERE x.Id = r.EntryId)
                                     ELSE (SELECT x.Code FROM Parish.Funeral AS x WHERE x.Id = r.EntryId) END AS Code) AS e
             LEFT JOIN dbo.UserDetails AS q ON q.Id = r.RequestedBy
        WHERE r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@Like IS NULL OR e.Code LIKE @Like OR q.LastName LIKE @Like OR q.FirstName LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_SacramentRequest_Manage: unknown @ActionId.', 1;
END
GO
