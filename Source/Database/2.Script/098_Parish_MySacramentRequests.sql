-- The parishioner's own register requests (Doc/Migration/ParishPortal/README.md, owner decision P60 of 2026-11-14, rework R2 of .claude/phases/Parish/PHASES.md;
-- changes P34). Until now the requester learned the decision only from a notification; now the requester has a list of the own requests with the decision, the
-- note, and for an approved request the entry's current values (the corrected entry).
--
-- Parish.usp_SacramentRequest_Manage (first version in 081_Parish_NotificationRequest.sql), @ActionId in ascending order with no gaps:
--   1 = insert, 2 = decide, 3 = list of the parish: unchanged, except that the decision notification now links to /my-requests.
--   4 = my requests (Four)            one page of the requests of @UserId in @ParishId (filters @Kind and @Status; search: prefix of the entry code; newest first,
--                                     sortBy requestedAt ascending reverses it) with the columns of action 3 and, for an approved request, the entry's current date
--                                     (BaptismDate, EucharistDate, ConfirmationDate, MarriageDate, BurialDate), place, minister, book, page, entry number, notations,
--                                     its last change and EntryChanged (changed after the request); NULL for a pending or rejected request or a deleted entry; then
--                                     the count.
-- Index: IX_SacramentRequest_RequestedBy (RequestedBy, ParishId, RequestedAt DESC, Id DESC) INCLUDE (Kind, EntryId, Status) for action 4.
-- Depends on: 081_Parish_NotificationRequest.sql, 076 to 079 (the registers). Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-14, 100,000 decided requests of one user in a temporary parish, inserted and rolled back): page 1 3 + 30 reads and 388 for the count
-- (1.2 s with the first compile), page 5,000 196 + 30 + 388 (69 ms), approved only 3 + 30 + 202 (31 ms), another user 3 reads. A parishioner makes a few requests a year.

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SacramentRequest_RequestedBy' AND object_id = OBJECT_ID(N'Parish.SacramentRequest'))
    CREATE INDEX IX_SacramentRequest_RequestedBy ON Parish.SacramentRequest (RequestedBy, ParishId, RequestedAt DESC, Id DESC) INCLUDE (Kind, EntryId, Status);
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
            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            VALUES (@ParishId, @RequestedBy, @UserId, @DecisionTitle, @DecisionNote, N'/my-requests');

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

    IF @ActionId = 4
    BEGIN
        -- The caller's own requests (P60): newest first, filters @Kind and @Status, search a prefix of the entry code. For an approved request the entry's current
        -- values are returned (the corrected entry) with EntryChanged = 1 when the entry was changed after the request was made.
        DECLARE @MyLike nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Mine TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Mine (Id)
        SELECT r.Id
        FROM Parish.SacramentRequest AS r
             OUTER APPLY (SELECT CASE r.Kind
                                     WHEN 1 THEN (SELECT x.Code FROM Parish.Baptism AS x WHERE x.Id = r.EntryId)
                                     WHEN 2 THEN (SELECT x.Code FROM Parish.Eucharist AS x WHERE x.Id = r.EntryId)
                                     WHEN 3 THEN (SELECT x.Code FROM Parish.Confirmation AS x WHERE x.Id = r.EntryId)
                                     WHEN 4 THEN (SELECT x.Code FROM Parish.Matrimony AS x WHERE x.Id = r.EntryId)
                                     ELSE (SELECT x.Code FROM Parish.Funeral AS x WHERE x.Id = r.EntryId) END AS Code) AS e
        WHERE r.RequestedBy = @UserId AND r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@MyLike IS NULL OR e.Code LIKE @MyLike)
        ORDER BY CASE WHEN @SortDescending = 0 AND @SortBy = N'requestedAt' THEN r.RequestedAt END ASC,
                 r.RequestedAt DESC,
                 r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, r.Kind, r.EntryId, e.Code AS EntryCode, e.PersonName, r.RequestFor, r.Reason, r.Status, r.RequestedAt,
               NULLIF(LTRIM(ISNULL(q.FirstName, N'') + N' ' + ISNULL(q.LastName, N'')), N'') AS RequestedByName, r.DecidedAt,
               NULLIF(LTRIM(ISNULL(d.FirstName, N'') + N' ' + ISNULL(d.LastName, N'')), N'') AS DecidedByName, r.DecisionNote,
               CASE WHEN r.Status = 2 THEN e.EntryDate END AS EntryDate,
               CASE WHEN r.Status = 2 THEN e.Place END AS EntryPlace,
               CASE WHEN r.Status = 2 THEN e.MinisterName END AS EntryMinister,
               CASE WHEN r.Status = 2 THEN e.BookNumber END AS BookNumber,
               CASE WHEN r.Status = 2 THEN e.BookPage END AS BookPage,
               CASE WHEN r.Status = 2 THEN e.EntryNumber END AS EntryNumber,
               CASE WHEN r.Status = 2 THEN e.Notations END AS Notations,
               CASE WHEN r.Status = 2 THEN COALESCE(e.UpdatedAt, e.CreatedAt) END AS EntryUpdatedAt,
               CAST(CASE WHEN r.Status = 2 AND e.UpdatedAt > r.RequestedAt THEN 1 ELSE 0 END AS bit) AS EntryChanged
        FROM @Mine AS pg
             INNER JOIN Parish.SacramentRequest AS r ON r.Id = pg.Id
             OUTER APPLY (SELECT TOP (1) v.Code, v.PersonName, v.EntryDate, v.Place, v.MinisterName, v.BookNumber, v.BookPage, v.EntryNumber, v.Notations, v.CreatedAt, v.UpdatedAt
                          FROM (SELECT x.Code, x.FirstName + N' ' + x.LastName AS PersonName, x.BaptismDate AS EntryDate, x.Place, x.MinisterName, x.BookNumber, x.BookPage,
                                       x.EntryNumber, x.Notations, x.CreatedAt, x.UpdatedAt
                                FROM Parish.Baptism AS x WHERE r.Kind = 1 AND x.Id = r.EntryId AND x.IsDeleted = 0
                                UNION ALL
                                SELECT x.Code, x.FirstName + N' ' + x.LastName, x.EucharistDate, x.Place, x.MinisterName, x.BookNumber, x.BookPage, x.EntryNumber, x.Notations,
                                       x.CreatedAt, x.UpdatedAt
                                FROM Parish.Eucharist AS x WHERE r.Kind = 2 AND x.Id = r.EntryId AND x.IsDeleted = 0
                                UNION ALL
                                SELECT x.Code, x.FirstName + N' ' + x.LastName, x.ConfirmationDate, x.Place, x.MinisterName, x.BookNumber, x.BookPage, x.EntryNumber, x.Notations,
                                       x.CreatedAt, x.UpdatedAt
                                FROM Parish.Confirmation AS x WHERE r.Kind = 3 AND x.Id = r.EntryId AND x.IsDeleted = 0
                                UNION ALL
                                SELECT x.Code, x.GroomFirstName + N' ' + x.GroomLastName + N' And ' + x.BrideFirstName + N' ' + x.BrideLastName, x.MarriageDate, x.Place,
                                       x.MinisterName, x.BookNumber, x.BookPage, x.EntryNumber, x.Notations, x.CreatedAt, x.UpdatedAt
                                FROM Parish.Matrimony AS x WHERE r.Kind = 4 AND x.Id = r.EntryId AND x.IsDeleted = 0
                                UNION ALL
                                SELECT x.Code, x.FirstName + N' ' + x.LastName, x.BurialDate, x.Place, x.MinisterName, x.BookNumber, x.BookPage, x.EntryNumber, x.Notations,
                                       x.CreatedAt, x.UpdatedAt
                                FROM Parish.Funeral AS x WHERE r.Kind = 5 AND x.Id = r.EntryId AND x.IsDeleted = 0) AS v) AS e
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
        WHERE r.RequestedBy = @UserId AND r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@MyLike IS NULL OR e.Code LIKE @MyLike)
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_SacramentRequest_Manage: unknown @ActionId.', 1;
END
GO
