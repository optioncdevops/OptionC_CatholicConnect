-- Owner decision F4 (phase 16 step B) in the last two places that still let a Member (role 10) read the entries of the whole own family (security review of
-- step B, 2026-12-07). Script 849 applied it to the six register procedures; this script applies the same rule to:
--   Parish.usp_SacramentRequest_Manage (base: 516_Parish_RequestRegistrationSurvey_SearchAllColumns.sql): ActionId 1, a request about a register entry, now
--     accepts from a role 10 caller who is not the head of the family only an entry of the caller's own member; the head an entry of a live, not archived
--     member of the family. Change: after @OwnFamilyId the procedure declares @OwnMemberId (the caller's member when it is not the head, NULL for the head)
--     and every check "<alias>.FamilyId = @OwnFamilyId" becomes "<alias>.FamilyId = @OwnFamilyId AND (<alias>.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND
--     <alias>.IsArchived = 0))" (the expression of 849).
--   Parish.usp_Parish360_Get (base: 615_Parish_ParishPastors.sql): section 6, the recent sacraments of a role 10 caller, now lists the caller's own entries,
--     or, for the head of the family, those of its live, not archived members. Change: the one INSERT INTO @OwnMembers.
-- Nothing else changes: same parameters, ActionIds, result sets and staff behaviour. Depends on 516, 615, 748 (none of its objects), 064. Safe to run more
-- than once. Run with sqlcmd -C -I -b.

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
        WHERE r.ParishId = @ParishId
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
        WHERE r.ParishId = @ParishId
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

CREATE OR ALTER PROCEDURE Parish.usp_Parish360_Get
    @ParishId int,
    @UserId   int,
    @RoleId   int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today datetime2(0) = CAST(CAST(SYSDATETIME() AS date) AS datetime2(0));
    DECLARE @Found bit = CASE WHEN EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0) THEN 1 ELSE 0 END;
    DECLARE @MemberRoleId int = 10, @PastorRoleId int = 6;
    DECLARE @MaxClergy int = 20, @MaxClusters int = 10, @MaxSacraments int = 5, @MaxActivities int = 5;
    -- A caller of role 10 sees only the register entries of the members of the own family (-1: no live member row in this parish, so none), as the register
    -- procedures. Two seeks: the member id from the filtered UX_Member_UserId (it covers Id; its IS NOT NULL is written out because a parameter alone does not
    -- match the filter), then the row by the key; the parish and the soft delete are checked on that one row.
    DECLARE @OwnFamilyId int;
    IF @RoleId = @MemberRoleId
    BEGIN
        DECLARE @OwnMemberId int, @OwnParishId int, @OwnDeleted bit;
        SELECT @OwnMemberId = m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.UserId IS NOT NULL;

        SELECT @OwnFamilyId = m.FamilyId, @OwnParishId = m.ParishId, @OwnDeleted = m.IsDeleted FROM Parish.Member AS m WHERE m.Id = @OwnMemberId;

        IF @OwnMemberId IS NULL OR @OwnParishId <> @ParishId OR @OwnDeleted = 1
            SET @OwnFamilyId = -1;
    END

    -- The features the role may read among those the page shows, then one flag per section (each list statement runs only when its flag is set).
    DECLARE @Readable TABLE (FeatureId int NOT NULL PRIMARY KEY);
    INSERT INTO @Readable (FeatureId)
    SELECT f.Id
    FROM Parish.ModuleFeature AS f
         LEFT JOIN Parish.ModuleRight AS pr ON pr.FeatureId = f.Id AND pr.ParishId = @ParishId AND pr.RoleId = @RoleId
         LEFT JOIN Parish.ModuleRight AS dr ON dr.FeatureId = f.Id AND dr.ParishId IS NULL AND dr.RoleId = @RoleId
    WHERE @Found = 1
      AND f.Id IN (9, 10, 11, 12, 14, 15, 34, 98, 101)
      AND f.IsActive = 1
      AND COALESCE(pr.AccessRight, dr.AccessRight) IN (1, 2);

    DECLARE @CanReadClergy bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 101) THEN 1 ELSE 0 END,
            @CanReadClusters bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 34) THEN 1 ELSE 0 END,
            @CanReadActivities bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 98) THEN 1 ELSE 0 END,
            @CanReadBaptisms bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 9) THEN 1 ELSE 0 END,
            @CanReadEucharists bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 10) THEN 1 ELSE 0 END,
            @CanReadConfirmations bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 11) THEN 1 ELSE 0 END,
            @CanReadMatrimonies bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 12) THEN 1 ELSE 0 END,
            @CanReadAnointings bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 14) THEN 1 ELSE 0 END,
            @CanReadFunerals bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 15) THEN 1 ELSE 0 END;

    -- 1 the parish header (the columns of the dashboard header)
    SELECT p.Name AS ParishName, p.Patron, p.AddressLine1, p.AddressLine2, p.City, st.Name AS StateName, p.ZipCode, c.Name AS CountryName,
           d.Name AS DioceseName, v.Name AS VicariateName, p.StartedOn, p.EstablishedOn, p.Mobile, p.Email,
           NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName, u.Email AS PastorEmail, up.Mobile AS PastorMobile,
           p.LogoFileName
    FROM dbo.Parish AS p
         INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
         LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId AND v.IsDeleted = 0
         LEFT JOIN dbo.State AS st ON st.Id = p.StateId
         LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
         LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId AND u.IsDeleted = 0
         LEFT JOIN Parish.UserProfile AS up ON up.UserId = u.Id
    WHERE @Found = 1 AND p.Id = @ParishId;

    -- 2 the access row
    SELECT @CanReadClergy AS CanReadClergy, @CanReadClusters AS CanReadClusters, @CanReadActivities AS CanReadActivities, @CanReadBaptisms AS CanReadBaptisms,
           @CanReadEucharists AS CanReadEucharists, @CanReadConfirmations AS CanReadConfirmations, @CanReadMatrimonies AS CanReadMatrimonies,
           @CanReadAnointings AS CanReadAnointings, @CanReadFunerals AS CanReadFunerals
    WHERE @Found = 1;

    -- 3 the counts (every caller of the page)
    SELECT n.MissionParishes, n.Families, n.Members, n.Councils, n.Associations, n.Communities, n.BaseCommunities, n.Programs, n.Institutions
    FROM Parish.fn_ParishCounts(@ParishId) AS n
    WHERE @Found = 1;

    -- 4 the clergy: the parish priest first ('Parish Priest', IsParishPriest 1), then the clergy (pastors, associate and assistant pastors) by role and name
    SELECT TOP (@MaxClergy) x.UserId, x.Name, x.Email, x.RoleId, CASE WHEN x.IsParishPriest = 1 THEN N'Parish Priest' ELSE r.Name END AS RoleName, x.IsParishPriest
    FROM (SELECT pa.Id AS UserId, LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS Name, pa.Email, @PastorRoleId AS RoleId, CAST(1 AS bit) AS IsParishPriest
          FROM dbo.Parish AS p
               INNER JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId AND pa.IsDeleted = 0
          WHERE p.Id = @ParishId AND p.IsDeleted = 0
          UNION ALL
          SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), u.Email, pc.RoleId, CAST(0 AS bit)
          FROM dbo.ParishClergy AS pc
               INNER JOIN dbo.UserDetails AS u ON u.Id = pc.UserId AND u.IsDeleted = 0
          WHERE pc.ParishId = @ParishId) AS x
         INNER JOIN dbo.Role AS r ON r.Id = x.RoleId
    WHERE @CanReadClergy = 1
    ORDER BY x.IsParishPriest DESC, x.RoleId, x.Name, x.UserId;

    -- 5 the clusters: the mission parishes
    SELECT TOP (@MaxClusters) m.Id, m.Code, m.Name, m.Patron, m.City
    FROM dbo.Parish AS m
    WHERE @CanReadClusters = 1 AND m.MainParishId = @ParishId AND m.IsDeleted = 0
    ORDER BY m.Name, m.Id;

    -- 6 the recent sacraments. A staff caller (@OwnFamilyId NULL): the latest entries of the register by its list index. A caller of role 10: the latest
    --   entries of the live members of the own family, found through the member indexes of the registers (a handful of rows), never by reading the register.
    DECLARE @Sacraments TABLE (FeatureId int NOT NULL, Id int NOT NULL, Name nvarchar(250) NOT NULL, SacramentDate date NOT NULL, PRIMARY KEY (FeatureId, Id));
    DECLARE @OwnMembers TABLE (Id int NOT NULL PRIMARY KEY);
    IF @OwnFamilyId IS NOT NULL
        -- F4 (script 850): the caller's own member, or the live, not archived members of the family when the caller is its head.
        INSERT INTO @OwnMembers (Id) SELECT m.Id FROM Parish.Member AS m WHERE m.FamilyId = @OwnFamilyId AND m.IsDeleted = 0 AND (m.Id = @OwnMemberId OR (m.IsArchived = 0 AND EXISTS (SELECT 1 FROM Parish.Family AS hf WHERE hf.Id = @OwnFamilyId AND hf.HeadMemberId = @OwnMemberId)));

    IF @CanReadBaptisms = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 9, b.Id, LTRIM(RTRIM(b.FirstName + N' ' + b.LastName)), b.BaptismDate
        FROM Parish.Baptism AS b WHERE b.ParishId = @ParishId AND b.IsDeleted = 0 ORDER BY b.BaptismDate DESC, b.Id DESC;
    IF @CanReadBaptisms = 1 AND @OwnFamilyId IS NOT NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 9, b.Id, LTRIM(RTRIM(b.FirstName + N' ' + b.LastName)), b.BaptismDate
        FROM @OwnMembers AS o INNER JOIN Parish.Baptism AS b ON b.MemberId = o.Id AND b.MemberId IS NOT NULL AND b.IsDeleted = 0
        WHERE b.ParishId = @ParishId ORDER BY b.BaptismDate DESC, b.Id DESC;

    IF @CanReadEucharists = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 10, e.Id, LTRIM(RTRIM(e.FirstName + N' ' + e.LastName)), e.EucharistDate
        FROM Parish.Eucharist AS e WHERE e.ParishId = @ParishId AND e.IsDeleted = 0 ORDER BY e.EucharistDate DESC, e.Id DESC;
    IF @CanReadEucharists = 1 AND @OwnFamilyId IS NOT NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 10, e.Id, LTRIM(RTRIM(e.FirstName + N' ' + e.LastName)), e.EucharistDate
        FROM @OwnMembers AS o INNER JOIN Parish.Eucharist AS e ON e.MemberId = o.Id AND e.MemberId IS NOT NULL AND e.IsDeleted = 0
        WHERE e.ParishId = @ParishId ORDER BY e.EucharistDate DESC, e.Id DESC;

    IF @CanReadConfirmations = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 11, c.Id, LTRIM(RTRIM(c.FirstName + N' ' + c.LastName)), c.ConfirmationDate
        FROM Parish.Confirmation AS c WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 ORDER BY c.ConfirmationDate DESC, c.Id DESC;
    IF @CanReadConfirmations = 1 AND @OwnFamilyId IS NOT NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 11, c.Id, LTRIM(RTRIM(c.FirstName + N' ' + c.LastName)), c.ConfirmationDate
        FROM @OwnMembers AS o INNER JOIN Parish.Confirmation AS c ON c.MemberId = o.Id AND c.MemberId IS NOT NULL AND c.IsDeleted = 0
        WHERE c.ParishId = @ParishId ORDER BY c.ConfirmationDate DESC, c.Id DESC;

    IF @CanReadMatrimonies = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 12, x.Id,
               LTRIM(RTRIM(x.GroomFirstName + N' ' + x.GroomLastName)) + N' & ' + LTRIM(RTRIM(x.BrideFirstName + N' ' + x.BrideLastName)), x.MarriageDate
        FROM Parish.Matrimony AS x WHERE x.ParishId = @ParishId AND x.IsDeleted = 0 ORDER BY x.MarriageDate DESC, x.Id DESC;
    IF @CanReadMatrimonies = 1 AND @OwnFamilyId IS NOT NULL
    BEGIN
        -- the marriages whose groom or bride is of the own family, first (two seeks per member), then their rows
        DECLARE @OwnMarriages TABLE (Id int NOT NULL PRIMARY KEY);
        INSERT INTO @OwnMarriages (Id)
        SELECT g.Id FROM @OwnMembers AS o INNER JOIN Parish.Matrimony AS g ON g.GroomMemberId = o.Id AND g.GroomMemberId IS NOT NULL AND g.IsDeleted = 0
        UNION
        SELECT w.Id FROM @OwnMembers AS o INNER JOIN Parish.Matrimony AS w ON w.BrideMemberId = o.Id AND w.BrideMemberId IS NOT NULL AND w.IsDeleted = 0;

        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 12, x.Id,
               LTRIM(RTRIM(x.GroomFirstName + N' ' + x.GroomLastName)) + N' & ' + LTRIM(RTRIM(x.BrideFirstName + N' ' + x.BrideLastName)), x.MarriageDate
        FROM @OwnMarriages AS k INNER JOIN Parish.Matrimony AS x ON x.Id = k.Id
        WHERE x.ParishId = @ParishId AND x.IsDeleted = 0
        ORDER BY x.MarriageDate DESC, x.Id DESC;
    END

    IF @CanReadAnointings = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 14, a.Id, LTRIM(RTRIM(a.FirstName + N' ' + a.LastName)), a.AnointingDate
        FROM Parish.AnointingOfTheSick AS a WHERE a.ParishId = @ParishId AND a.IsDeleted = 0 ORDER BY a.AnointingDate DESC, a.Id DESC;
    IF @CanReadAnointings = 1 AND @OwnFamilyId IS NOT NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 14, a.Id, LTRIM(RTRIM(a.FirstName + N' ' + a.LastName)), a.AnointingDate
        FROM @OwnMembers AS o INNER JOIN Parish.AnointingOfTheSick AS a ON a.MemberId = o.Id AND a.MemberId IS NOT NULL AND a.IsDeleted = 0
        WHERE a.ParishId = @ParishId ORDER BY a.AnointingDate DESC, a.Id DESC;

    IF @CanReadFunerals = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 15, fu.Id, LTRIM(RTRIM(fu.FirstName + N' ' + fu.LastName)), fu.DateOfDeath
        FROM Parish.Funeral AS fu WHERE fu.ParishId = @ParishId AND fu.IsDeleted = 0 ORDER BY fu.DateOfDeath DESC, fu.Id DESC;
    IF @CanReadFunerals = 1 AND @OwnFamilyId IS NOT NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 15, fu.Id, LTRIM(RTRIM(fu.FirstName + N' ' + fu.LastName)), fu.DateOfDeath
        FROM @OwnMembers AS o INNER JOIN Parish.Funeral AS fu ON fu.MemberId = o.Id AND fu.MemberId IS NOT NULL AND fu.IsDeleted = 0
        WHERE fu.ParishId = @ParishId ORDER BY fu.DateOfDeath DESC, fu.Id DESC;

    SELECT s.FeatureId, s.Id, s.Name, s.SacramentDate
    FROM @Sacraments AS s
    ORDER BY s.FeatureId, s.SacramentDate DESC, s.Id DESC;

    -- 7 the upcoming activities of every kind
    SELECT TOP (@MaxActivities) a.Id, a.ParentKind, a.ParentId,
           CASE a.ParentKind WHEN 0 THEN p.Name WHEN 5 THEN b.Name WHEN 6 THEN g.Name ELSE mi.Name END AS ParentName,
           a.Title, a.StartsAt, a.Status
    FROM Parish.Activity AS a
         INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId
         LEFT JOIN Parish.vw_Ministry AS mi ON a.ParentKind IN (1, 2, 4) AND mi.Id = a.ParentId AND mi.IsDeleted = 0
         LEFT JOIN Parish.BaseCommunity AS b ON a.ParentKind = 5 AND b.Id = a.ParentId AND b.IsDeleted = 0
         LEFT JOIN Parish.ParishProgram AS g ON a.ParentKind = 6 AND g.Id = a.ParentId AND g.IsDeleted = 0
    WHERE @CanReadActivities = 1 AND a.ParishId = @ParishId AND a.IsDeleted = 0 AND a.StartsAt >= @Today
      AND (a.ParentKind = 0 OR mi.Id IS NOT NULL OR b.Id IS NOT NULL OR g.Id IS NOT NULL)
    ORDER BY a.StartsAt, a.Id;
END
GO
