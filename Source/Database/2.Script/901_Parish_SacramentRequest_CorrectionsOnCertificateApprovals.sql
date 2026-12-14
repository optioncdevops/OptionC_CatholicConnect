-- Owner request 2026-12-11: the staff side of the register requests moves from New Registrations (feature 3, "Sacramental Requests" tab) to Certificate
-- Approvals (feature 305, "Correction Requests" tab), and it keeps the corrections only. Certificates are asked through My Family > Certificate Requests
-- since phase 16 step C (decision F8); the API refuses a new certificate request since then, so the list now leaves out the old certificate rows.
--   Parish.usp_SacramentRequest_Manage (base: 850_Parish_MemberOwnEntries_RequestsParish360.sql), three changes:
--     ActionId 1: a request that is not a correction (@RequestFor <> 2) finds nothing (Result 0; the validator refuses it first), and the pastor's
--                 notification links to /certificate-approvals instead of /registrations;
--     ActionId 3: the parish list (and its count) holds the corrections only (r.RequestFor = 2).
--   Parish.Notification: the unread and read notifications of a request ("Request For A ... Of ...") that linked to /registrations now link to
--     /certificate-approvals, where the list is.
-- Nothing else changes: same parameters, ActionIds 1 to 4 and result sets; ActionId 2 (decide) and 4 (my requests, the caller's own of both kinds) as in 850.
-- The menu right of the list, approve and reject is checked by the API (SacramentRequestController, feature 305). Depends on 850 and 853. Safe to run
-- more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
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
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @MemberRoleId int = 10, @NewId int, @Notified int;
    DECLARE @KindTitle TABLE (Kind tinyint PRIMARY KEY, Title nvarchar(40) NOT NULL);
    INSERT INTO @KindTitle (Kind, Title) VALUES (1, N'Baptism'), (2, N'Holy Eucharist'), (3, N'Confirmation'), (4, N'Matrimony'), (5, N'Funeral');

    IF @ActionId = 1
    BEGIN
        -- A parishioner (role 10) asks about the entries of the own family only; -1 finds nothing when the account has no member.
        DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;
        -- F4 (script 850): a member who is not the head of the family may ask about the own entries only; the head about those of the live, not archived members.
        DECLARE @OwnMemberId int = CASE WHEN @OwnFamilyId > 0 THEN (SELECT TOP (1) om.Id FROM Parish.Member AS om INNER JOIN Parish.Family AS ofam ON ofam.Id = om.FamilyId WHERE om.UserId = @UserId AND om.IsDeleted = 0 AND ISNULL(ofam.HeadMemberId, 0) <> om.Id) END;
        DECLARE @Code nvarchar(20) =
            CASE @Kind
                WHEN 1 THEN (SELECT x.Code FROM Parish.Baptism AS x LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
                             WHERE x.Id = @EntryId AND x.ParishId = @ParishId AND x.IsDeleted = 0 AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
                WHEN 2 THEN (SELECT x.Code FROM Parish.Eucharist AS x LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
                             WHERE x.Id = @EntryId AND x.ParishId = @ParishId AND x.IsDeleted = 0 AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
                WHEN 3 THEN (SELECT x.Code FROM Parish.Confirmation AS x LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
                             WHERE x.Id = @EntryId AND x.ParishId = @ParishId AND x.IsDeleted = 0 AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
                WHEN 4 THEN (SELECT x.Code FROM Parish.Matrimony AS x LEFT JOIN Parish.Member AS g ON g.Id = x.GroomMemberId LEFT JOIN Parish.Member AS b ON b.Id = x.BrideMemberId
                             WHERE x.Id = @EntryId AND x.ParishId = @ParishId AND x.IsDeleted = 0 AND (@OwnFamilyId IS NULL OR g.FamilyId = @OwnFamilyId AND (g.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND g.IsArchived = 0)) OR b.FamilyId = @OwnFamilyId AND (b.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND b.IsArchived = 0))))
                WHEN 5 THEN (SELECT x.Code FROM Parish.Funeral AS x LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
                             WHERE x.Id = @EntryId AND x.ParishId = @ParishId AND x.IsDeleted = 0 AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
            END;

        IF @Code IS NULL OR ISNULL(@RequestFor, 0) <> 2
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
                VALUES (@ParishId, @PastorId, @UserId, @Title, @Reason, N'/certificate-approvals');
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

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM Parish.SacramentRequest AS r
             OUTER APPLY (SELECT TOP (1) v.Code, v.PersonName
                          FROM (SELECT x.Code, x.FirstName + N' ' + x.LastName AS PersonName FROM Parish.Baptism AS x WHERE r.Kind = 1 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Eucharist AS x WHERE r.Kind = 2 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Confirmation AS x WHERE r.Kind = 3 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.GroomFirstName + N' ' + x.GroomLastName + N' And ' + x.BrideFirstName + N' ' + x.BrideLastName FROM Parish.Matrimony AS x WHERE r.Kind = 4 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Funeral AS x WHERE r.Kind = 5 AND x.Id = r.EntryId) AS v) AS e
             LEFT JOIN dbo.UserDetails AS q ON q.Id = r.RequestedBy
        WHERE r.ParishId = @ParishId AND r.RequestFor = 2
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@SearchPattern IS NULL OR e.Code LIKE @SearchPattern OR e.PersonName LIKE @SearchPattern OR CASE r.Kind WHEN 1 THEN N'Baptism' WHEN 2 THEN N'Holy Eucharist' WHEN 3 THEN N'Confirmation' WHEN 4 THEN N'Matrimony' WHEN 5 THEN N'Bereavement And Funerals' END LIKE @SearchPattern OR CASE r.RequestFor WHEN 1 THEN N'Certificate' WHEN 2 THEN N'Correction' END LIKE @SearchPattern OR r.Reason LIKE @SearchPattern OR LTRIM(ISNULL(q.FirstName, N'') + N' ' + ISNULL(q.LastName, N'')) LIKE @SearchPattern
               OR CONVERT(varchar(10), r.RequestedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, r.RequestedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, r.RequestedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, r.RequestedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, r.RequestedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CASE r.Status WHEN 1 THEN N'Requested' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern OR r.DecisionNote LIKE @SearchPattern)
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
             OUTER APPLY (SELECT TOP (1) v.Code, v.PersonName
                          FROM (SELECT x.Code, x.FirstName + N' ' + x.LastName AS PersonName FROM Parish.Baptism AS x WHERE r.Kind = 1 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Eucharist AS x WHERE r.Kind = 2 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Confirmation AS x WHERE r.Kind = 3 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.GroomFirstName + N' ' + x.GroomLastName + N' And ' + x.BrideFirstName + N' ' + x.BrideLastName FROM Parish.Matrimony AS x WHERE r.Kind = 4 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Funeral AS x WHERE r.Kind = 5 AND x.Id = r.EntryId) AS v) AS e
             LEFT JOIN dbo.UserDetails AS q ON q.Id = r.RequestedBy
        WHERE r.ParishId = @ParishId AND r.RequestFor = 2
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@SearchPattern IS NULL OR e.Code LIKE @SearchPattern OR e.PersonName LIKE @SearchPattern OR CASE r.Kind WHEN 1 THEN N'Baptism' WHEN 2 THEN N'Holy Eucharist' WHEN 3 THEN N'Confirmation' WHEN 4 THEN N'Matrimony' WHEN 5 THEN N'Bereavement And Funerals' END LIKE @SearchPattern OR CASE r.RequestFor WHEN 1 THEN N'Certificate' WHEN 2 THEN N'Correction' END LIKE @SearchPattern OR r.Reason LIKE @SearchPattern OR LTRIM(ISNULL(q.FirstName, N'') + N' ' + ISNULL(q.LastName, N'')) LIKE @SearchPattern
               OR CONVERT(varchar(10), r.RequestedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, r.RequestedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, r.RequestedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, r.RequestedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, r.RequestedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CASE r.Status WHEN 1 THEN N'Requested' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern OR r.DecisionNote LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        -- The caller's own requests (P60): newest first, filters @Kind and @Status, search any text of the columns the grid shows. For an approved request the entry's current
        -- values are returned (the corrected entry) with EntryChanged = 1 when the entry was changed after the request was made.
        DECLARE @Mine TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Mine (Id)
        SELECT r.Id
        FROM Parish.SacramentRequest AS r
             OUTER APPLY (SELECT TOP (1) v.Code, v.PersonName, v.UpdatedAt
                          FROM (SELECT x.Code, x.FirstName + N' ' + x.LastName AS PersonName, x.UpdatedAt FROM Parish.Baptism AS x WHERE r.Kind = 1 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName, x.UpdatedAt FROM Parish.Eucharist AS x WHERE r.Kind = 2 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName, x.UpdatedAt FROM Parish.Confirmation AS x WHERE r.Kind = 3 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.GroomFirstName + N' ' + x.GroomLastName + N' And ' + x.BrideFirstName + N' ' + x.BrideLastName, x.UpdatedAt FROM Parish.Matrimony AS x WHERE r.Kind = 4 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName, x.UpdatedAt FROM Parish.Funeral AS x WHERE r.Kind = 5 AND x.Id = r.EntryId) AS v) AS e
        WHERE r.RequestedBy = @UserId AND r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@SearchPattern IS NULL OR e.Code LIKE @SearchPattern OR e.PersonName LIKE @SearchPattern OR CASE r.Kind WHEN 1 THEN N'Baptism' WHEN 2 THEN N'Holy Eucharist' WHEN 3 THEN N'Confirmation' WHEN 4 THEN N'Matrimony' WHEN 5 THEN N'Bereavement And Funerals' END LIKE @SearchPattern OR CASE r.RequestFor WHEN 1 THEN N'Certificate' WHEN 2 THEN N'Correction' END LIKE @SearchPattern
               OR CONVERT(varchar(10), r.RequestedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, r.RequestedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, r.RequestedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, r.RequestedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, r.RequestedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CASE r.Status WHEN 1 THEN N'Requested' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern OR r.DecisionNote LIKE @SearchPattern OR CASE WHEN r.Status = 2 AND e.UpdatedAt > r.RequestedAt THEN N'Yes' END LIKE @SearchPattern)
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
             OUTER APPLY (SELECT TOP (1) v.Code, v.PersonName, v.UpdatedAt
                          FROM (SELECT x.Code, x.FirstName + N' ' + x.LastName AS PersonName, x.UpdatedAt FROM Parish.Baptism AS x WHERE r.Kind = 1 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName, x.UpdatedAt FROM Parish.Eucharist AS x WHERE r.Kind = 2 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName, x.UpdatedAt FROM Parish.Confirmation AS x WHERE r.Kind = 3 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.GroomFirstName + N' ' + x.GroomLastName + N' And ' + x.BrideFirstName + N' ' + x.BrideLastName, x.UpdatedAt FROM Parish.Matrimony AS x WHERE r.Kind = 4 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName, x.UpdatedAt FROM Parish.Funeral AS x WHERE r.Kind = 5 AND x.Id = r.EntryId) AS v) AS e
        WHERE r.RequestedBy = @UserId AND r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@SearchPattern IS NULL OR e.Code LIKE @SearchPattern OR e.PersonName LIKE @SearchPattern OR CASE r.Kind WHEN 1 THEN N'Baptism' WHEN 2 THEN N'Holy Eucharist' WHEN 3 THEN N'Confirmation' WHEN 4 THEN N'Matrimony' WHEN 5 THEN N'Bereavement And Funerals' END LIKE @SearchPattern OR CASE r.RequestFor WHEN 1 THEN N'Certificate' WHEN 2 THEN N'Correction' END LIKE @SearchPattern
               OR CONVERT(varchar(10), r.RequestedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, r.RequestedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, r.RequestedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, r.RequestedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, r.RequestedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CASE r.Status WHEN 1 THEN N'Requested' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern OR r.DecisionNote LIKE @SearchPattern OR CASE WHEN r.Status = 2 AND e.UpdatedAt > r.RequestedAt THEN N'Yes' END LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_SacramentRequest_Manage: unknown @ActionId.', 1;
END
GO

UPDATE Parish.Notification
SET LinkPath = N'/certificate-approvals'
WHERE LinkPath = N'/registrations' AND (Title LIKE N'Request For A Correction Of %' OR Title LIKE N'Request For A Certificate Of %');
GO
