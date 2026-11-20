-- Religious Congregations, phase RC2 (README 5.3, 5.4, decisions RC3, RC5, RC9): dbo.usp_CongregationMember_Manage, the members of a congregation present in a diocese.
-- Caller: the Diocese API through DPCommon. Every action takes @DioceseId and @CongregationType from the server: a presence (or a member of a presence) of another diocese or of
-- the other type answers "not found" (0, or no row). @ActionId runs in ascending order with no gaps; an unknown value ends in THROW.
-- The type match (RC5) is enforced here: a Men presence takes a religious man (dbo.ReligiousPerson.RoleId 8), a seminarian (35) or a pastor (dbo.UserDetails.PrimaryRoleId 4, 6,
-- 11 or 12); a Women presence takes a religious woman (RoleId 9) only. The person must be live and of the same diocese.
-- MemberKind (computed on read, never stored): 1 Priest (a pastor, or a religious man with an ordination date in dbo.ReligiousPersonSacrament), 2 Brother (any other religious
-- man), 3 Seminarian (RoleId 35), 4 Sister (RoleId 9).
--   1 = insert (DefaultNumber.One)    @PresenceId, @ReligiousPersonId or @UserId (exactly one), @EntryDate, @FirstProfessionDate, @PerpetualProfessionDate, @MemberStatus,
--                                     @StatusDate, @Notes, @CreatedBy. Result: new Id, or 0 the presence is not found, -5 the person is not a live person of the diocese (or both
--                                     or neither id given), -6 the person is not of the menu's type (a sister on a men's congregation, a man or a pastor on a women's one),
--                                     -7 the dates are not in order (entry <= first profession <= perpetual profession), -99 the person is already a live member of a congregation
--   2 = update (Two)                  @Id, the member columns (the presence and the person never change), @UpdatedBy. Result: 1 updated, 0 not found, -7
--   3 = delete (Three)                @Id, @UpdatedBy. Result: 1 deleted (soft delete: the person is unlinked and may join another congregation), 0 not found. The open assignments
--                                     of the member are ended here when dbo.CongregationAssignment exists (phase RC4)
--   4 = get by id (Four)              @Id: one row with the member columns, the person summary (prefix, names, birth date, e-mail, mobile, parish) and the congregation, or none
--   5 = get list (Five)               @PresenceId, optional @MemberStatus; search: prefix of the first or last name; sort: name (default: last name, first name), kind, status,
--                                     entryDate, firstProfessionDate, perpetualProfessionDate. One page, then the total count. The House filter and the House, House Role and Away
--                                     columns come with the assignments and absences (phase RC4)
--   6 = person options (Six)          at most @PageSize persons of the diocese not yet live members of any congregation whose first or last name starts with @Search: Men the
--                                     religious men and seminarians and the pastors, Women the religious women. Columns: ReligiousPersonId, UserId, FirstName, LastName, MemberKind,
--                                     Email
-- Depends on: 153_dbo_CongregationMember.sql, 072_dbo_ReligiousPerson.sql, 083_Diocese_Person_Manage.sql (the pastor roles). Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: PK_CongregationPresence (scope), UX_CongregationMember_PersonKey (already a member), IX_CongregationMember_List (list), PK_ReligiousPerson, PK_UserDetails,
-- IX_UserDetails_DioceseId_PrimaryRoleId (pastor options).

CREATE OR ALTER PROCEDURE dbo.usp_CongregationMember_Manage
    @ActionId                int,
    @DioceseId               int,
    @CongregationType        tinyint,
    @Id                      int            = NULL,
    @PresenceId              int            = NULL,
    @ReligiousPersonId       int            = NULL,
    @UserId                  int            = NULL,
    @EntryDate               date           = NULL,
    @FirstProfessionDate     date           = NULL,
    @PerpetualProfessionDate date           = NULL,
    @MemberStatus            tinyint        = NULL,
    @StatusDate              date           = NULL,
    @Notes                   nvarchar(2000) = NULL,
    @CreatedBy               int            = NULL,
    @UpdatedBy               int            = NULL,
    @PageNumber              int            = 1,
    @PageSize                int            = 10,
    @Search                  nvarchar(100)  = NULL,
    @SortBy                  nvarchar(50)   = NULL,
    @SortDescending          bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 6
        THROW 50001, 'Unknown ActionId.', 1;

    -- The row of an update, delete or get must belong to a live presence of the diocese and type; its presence is taken from the row.
    IF @ActionId IN (2, 3, 4)
    BEGIN
        SELECT @PresenceId = m.PresenceId
        FROM dbo.CongregationMember AS m
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE m.Id = @Id AND m.IsDeleted = 0 AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;
        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId IN (2, 3)
                SELECT 0 AS Result;
            ELSE
                SELECT TOP (0) CAST(0 AS int) AS Id;
            RETURN;
        END
    END
    ELSE IF @ActionId IN (1, 5)
    BEGIN
        IF NOT EXISTS (SELECT 1
                       FROM dbo.CongregationPresence AS p
                       INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
                       WHERE p.Id = @PresenceId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType)
        BEGIN
            IF @ActionId = 1
                SELECT 0 AS Result;
            ELSE
            BEGIN
                SELECT TOP (0) CAST(0 AS int) AS Id;
                SELECT 0 AS TotalCount;
            END
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @PersonRoleId int;

        IF (@ReligiousPersonId IS NULL AND @UserId IS NULL) OR (@ReligiousPersonId IS NOT NULL AND @UserId IS NOT NULL)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @ReligiousPersonId IS NOT NULL
            SELECT @PersonRoleId = RoleId FROM dbo.ReligiousPerson WHERE Id = @ReligiousPersonId AND DioceseId = @DioceseId AND IsDeleted = 0;
        ELSE
            SELECT @PersonRoleId = PrimaryRoleId FROM dbo.UserDetails WHERE Id = @UserId AND DioceseId = @DioceseId AND IsDeleted = 0 AND PrimaryRoleId IN (4, 6, 11, 12);

        IF @PersonRoleId IS NULL
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF (@CongregationType = 1 AND @ReligiousPersonId IS NOT NULL AND @PersonRoleId NOT IN (8, 35))
           OR (@CongregationType = 2 AND (@UserId IS NOT NULL OR @PersonRoleId <> 9))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
    END

    IF @ActionId IN (1, 2)
    BEGIN
        IF (@FirstProfessionDate IS NOT NULL AND @EntryDate IS NOT NULL AND @FirstProfessionDate < @EntryDate)
           OR (@PerpetualProfessionDate IS NOT NULL AND @FirstProfessionDate IS NOT NULL AND @PerpetualProfessionDate < @FirstProfessionDate)
           OR (@PerpetualProfessionDate IS NOT NULL AND @EntryDate IS NOT NULL AND @PerpetualProfessionDate < @EntryDate)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.CongregationMember WHERE PersonKey = ISNULL(@ReligiousPersonId, -@UserId) AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, UserId, EntryDate, FirstProfessionDate, PerpetualProfessionDate, MemberStatus, StatusDate, Notes, CreatedBy)
            VALUES (@PresenceId, @ReligiousPersonId, @UserId, @EntryDate, @FirstProfessionDate, @PerpetualProfessionDate, ISNULL(@MemberStatus, 1), @StatusDate, @Notes, @CreatedBy);

            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        UPDATE dbo.CongregationMember
        SET EntryDate = @EntryDate, FirstProfessionDate = @FirstProfessionDate, PerpetualProfessionDate = @PerpetualProfessionDate, MemberStatus = ISNULL(@MemberStatus, 1),
            StatusDate = @StatusDate, Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND PresenceId = @PresenceId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 3   -- delete (unlink)
    BEGIN
        UPDATE dbo.CongregationMember
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND PresenceId = @PresenceId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT m.Id, m.PresenceId, m.ReligiousPersonId, m.UserId,
               CAST(CASE WHEN m.UserId IS NOT NULL THEN 1 WHEN rp.RoleId = 35 THEN 3 WHEN rp.RoleId = 9 THEN 4
                         WHEN EXISTS (SELECT 1 FROM dbo.ReligiousPersonSacrament AS s WHERE s.PersonId = rp.Id AND s.OrdinationDate IS NOT NULL) THEN 1 ELSE 2 END AS tinyint) AS MemberKind,
               COALESCE(rp.FirstName, u.FirstName) AS FirstName, ISNULL(COALESCE(rp.LastName, u.LastName), N'') AS LastName,
               m.MemberStatus, m.StatusDate, m.EntryDate, m.FirstProfessionDate, m.PerpetualProfessionDate, m.Notes,
               px.Name AS PrefixName, COALESCE(rp.DateOfBirth, pe.BirthDate) AS DateOfBirth, COALESCE(rp.Email, pe.ContactEmail, u.Email) AS Email,
               COALESCE(rp.Mobile, pe.Mobile) AS Mobile, pa.Name AS ParishName, c.Name AS CongregationName, c.Abbreviation
        FROM dbo.CongregationMember AS m
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        LEFT JOIN Diocese.Person AS pe ON pe.UserId = m.UserId
        LEFT JOIN dbo.Prefix AS px ON px.Id = COALESCE(rp.PrefixId, pe.PrefixId)
        LEFT JOIN dbo.Parish AS pa ON pa.Id = COALESCE(rp.ParishId, u.ParishId)
        WHERE m.Id = @Id AND m.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        DECLARE @Rows TABLE (Id int NOT NULL PRIMARY KEY, MemberKind tinyint NOT NULL, FirstName nvarchar(100) NOT NULL, LastName nvarchar(100) NOT NULL);
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        -- The members of one presence are few: they are read once by the list index, then sorted and paged.
        INSERT INTO @Rows (Id, MemberKind, FirstName, LastName)
        SELECT m.Id,
               CASE WHEN m.UserId IS NOT NULL THEN 1 WHEN rp.RoleId = 35 THEN 3 WHEN rp.RoleId = 9 THEN 4
                    WHEN EXISTS (SELECT 1 FROM dbo.ReligiousPersonSacrament AS s WHERE s.PersonId = rp.Id AND s.OrdinationDate IS NOT NULL) THEN 1 ELSE 2 END,
               ISNULL(COALESCE(rp.FirstName, u.FirstName), N''), ISNULL(COALESCE(rp.LastName, u.LastName), N'')
        FROM dbo.CongregationMember AS m
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE m.PresenceId = @PresenceId AND m.IsDeleted = 0
          AND (@MemberStatus IS NULL OR m.MemberStatus = @MemberStatus)
          AND (@Search IS NULL OR rp.FirstName LIKE @Search + N'%' OR rp.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%');

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM @Rows AS r
        INNER JOIN dbo.CongregationMember AS m ON m.Id = r.Id
        ORDER BY CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN r.MemberKind END ASC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN r.MemberKind END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN m.MemberStatus END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN m.MemberStatus END DESC,
                 CASE WHEN @SortBy = N'entryDate' AND @SortDescending = 0 THEN m.EntryDate END ASC,
                 CASE WHEN @SortBy = N'entryDate' AND @SortDescending = 1 THEN m.EntryDate END DESC,
                 CASE WHEN @SortBy = N'firstProfessionDate' AND @SortDescending = 0 THEN m.FirstProfessionDate END ASC,
                 CASE WHEN @SortBy = N'firstProfessionDate' AND @SortDescending = 1 THEN m.FirstProfessionDate END DESC,
                 CASE WHEN @SortBy = N'perpetualProfessionDate' AND @SortDescending = 0 THEN m.PerpetualProfessionDate END ASC,
                 CASE WHEN @SortBy = N'perpetualProfessionDate' AND @SortDescending = 1 THEN m.PerpetualProfessionDate END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'kind', N'status', N'entryDate', N'firstProfessionDate', N'perpetualProfessionDate') THEN r.LastName END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'kind', N'status', N'entryDate', N'firstProfessionDate', N'perpetualProfessionDate') THEN r.FirstName END DESC,
                 r.LastName ASC, r.FirstName ASC, r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT m.Id, m.PresenceId, m.ReligiousPersonId, m.UserId, r.MemberKind, r.FirstName, r.LastName, m.MemberStatus, m.StatusDate, m.EntryDate, m.FirstProfessionDate,
               m.PerpetualProfessionDate
        FROM @Page AS pg
        INNER JOIN @Rows AS r ON r.Id = pg.Id
        INNER JOIN dbo.CongregationMember AS m ON m.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 6   -- person options: persons of the diocese and type who are not live members of any congregation
    BEGIN
        SELECT TOP (@PageSize) o.ReligiousPersonId, o.UserId, o.FirstName, o.LastName, o.MemberKind, o.Email
        FROM (
            SELECT rp.Id AS ReligiousPersonId, CAST(NULL AS int) AS UserId, rp.FirstName, ISNULL(rp.LastName, N'') AS LastName,
                   CAST(CASE WHEN rp.RoleId = 35 THEN 3 WHEN rp.RoleId = 9 THEN 4
                             WHEN EXISTS (SELECT 1 FROM dbo.ReligiousPersonSacrament AS s WHERE s.PersonId = rp.Id AND s.OrdinationDate IS NOT NULL) THEN 1 ELSE 2 END AS tinyint) AS MemberKind,
                   rp.Email
            FROM dbo.ReligiousPerson AS rp
            WHERE rp.DioceseId = @DioceseId AND rp.IsDeleted = 0
              AND ((@CongregationType = 1 AND rp.RoleId IN (8, 35)) OR (@CongregationType = 2 AND rp.RoleId = 9))
              AND (@Search IS NULL OR rp.FirstName LIKE @Search + N'%' OR rp.LastName LIKE @Search + N'%')
              AND NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS m WHERE m.PersonKey = rp.Id AND m.IsDeleted = 0)
            UNION ALL
            SELECT CAST(NULL AS int), u.Id, u.FirstName, ISNULL(u.LastName, N''), CAST(1 AS tinyint), u.Email
            FROM dbo.UserDetails AS u
            WHERE @CongregationType = 1 AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (4, 6, 11, 12)
              AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
              AND NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS m WHERE m.PersonKey = -u.Id AND m.IsDeleted = 0)
        ) AS o
        ORDER BY o.LastName, o.FirstName, o.ReligiousPersonId, o.UserId
        OPTION (RECOMPILE);
    END
END
GO
