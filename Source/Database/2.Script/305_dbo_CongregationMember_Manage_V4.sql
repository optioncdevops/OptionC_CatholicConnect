-- Religious Congregations, phase RC4: dbo.usp_CongregationMember_Manage version 4 (versions 1 to 3 are scripts 472, 477 and 478, applied, not edited; the header of 472
-- describes every action, parameter and result code). Changes from version 3 (the other actions, codes and the person options unchanged):
--   new parameter @HouseId            (int, default NULL) the House filter of action 5.
--   3 = delete (Three)                the unlink also ends the member's open assignments on the server date (on the StartDate when it lies ahead), in the same transaction;
--                                     absences and ended assignments are not changed (README 5.4). Result unchanged: 1 deleted, 0 not found.
--   5 = get list (Five)               each row also carries HouseId, HouseName and HouseRoleName (the member's current Residence assignment: kind 1, not ended) and IsAway (an
--                                     absence started on or before the server date and not returned); optional @HouseId filter (members whose current residence is the house); new
--                                     sort key house.
-- Depends on: 478_dbo_CongregationMember_Manage_V3.sql, 302_dbo_CongregationAssignment.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of version 3, plus UX_CongregationAssignment_CurrentResidence (the house columns and filter), IX_CongregationAbsence_Open (Away),
-- IX_CongregationAssignment_MemberId (the open assignments ended by the unlink).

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
    @HouseId                 int            = NULL,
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

    DECLARE @Today date = CAST(GETDATE() AS date);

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
    ELSE IF @ActionId = 3   -- delete (unlink): the open assignments end today (version 4); absences and ended assignments stay as they are
    BEGIN
        DECLARE @Unlinked int;

        BEGIN TRANSACTION;

        UPDATE dbo.CongregationMember
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND PresenceId = @PresenceId AND IsDeleted = 0;

        SET @Unlinked = @@ROWCOUNT;

        UPDATE dbo.CongregationAssignment
        SET EndDate = CASE WHEN StartDate > @Today THEN StartDate ELSE @Today END, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE MemberId = @Id AND EndDate IS NULL AND IsDeleted = 0 AND @Unlinked = 1;

        COMMIT TRANSACTION;

        SELECT @Unlinked AS Result;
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
        DECLARE @Rows TABLE (Id int NOT NULL PRIMARY KEY, MemberKind tinyint NOT NULL, FirstName nvarchar(100) NOT NULL, LastName nvarchar(100) NOT NULL, HouseId int NULL,
                             HouseName nvarchar(200) NULL, HouseRoleName nvarchar(100) NULL, IsAway bit NOT NULL);
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        -- The members of one presence are few: they are read once by the list index, then sorted and paged.
        INSERT INTO @Rows (Id, MemberKind, FirstName, LastName, HouseId, HouseName, HouseRoleName, IsAway)
        SELECT m.Id,
               CASE WHEN m.UserId IS NOT NULL THEN 1 WHEN rp.RoleId = 35 THEN 3 WHEN rp.RoleId = 9 THEN 4
                    WHEN EXISTS (SELECT 1 FROM dbo.ReligiousPersonSacrament AS s WHERE s.PersonId = rp.Id AND s.OrdinationDate IS NOT NULL) THEN 1 ELSE 2 END,
               ISNULL(COALESCE(rp.FirstName, u.FirstName), N''), ISNULL(COALESCE(rp.LastName, u.LastName), N''),
               cr.HouseId, h.Name, r.Name,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.CongregationAbsence AS ab WHERE ab.MemberId = m.Id AND ab.ReturnDate IS NULL AND ab.IsDeleted = 0 AND ab.StartDate <= @Today)
                         THEN 1 ELSE 0 END AS bit)
        FROM dbo.CongregationMember AS m
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        LEFT JOIN dbo.CongregationAssignment AS cr ON cr.MemberId = m.Id AND cr.AssignmentKind = 1 AND cr.EndDate IS NULL AND cr.IsDeleted = 0
        LEFT JOIN dbo.CongregationHouse AS h ON h.Id = cr.HouseId
        LEFT JOIN dbo.CongregationRole AS r ON r.Id = cr.RoleId
        WHERE m.PresenceId = @PresenceId AND m.IsDeleted = 0
          AND (@MemberStatus IS NULL OR m.MemberStatus = @MemberStatus)
          AND (@HouseId IS NULL OR cr.HouseId = @HouseId)
          AND (@Search IS NULL OR rp.FirstName LIKE @Search + N'%' OR rp.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%');

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM @Rows AS r
        INNER JOIN dbo.CongregationMember AS m ON m.Id = r.Id
        ORDER BY CASE WHEN @SortBy = N'house' AND @SortDescending = 0 THEN r.HouseName END ASC,
                 CASE WHEN @SortBy = N'house' AND @SortDescending = 1 THEN r.HouseName END DESC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN r.MemberKind END ASC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN r.MemberKind END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN m.MemberStatus END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN m.MemberStatus END DESC,
                 CASE WHEN @SortBy = N'entryDate' AND @SortDescending = 0 THEN m.EntryDate END ASC,
                 CASE WHEN @SortBy = N'entryDate' AND @SortDescending = 1 THEN m.EntryDate END DESC,
                 CASE WHEN @SortBy = N'firstProfessionDate' AND @SortDescending = 0 THEN m.FirstProfessionDate END ASC,
                 CASE WHEN @SortBy = N'firstProfessionDate' AND @SortDescending = 1 THEN m.FirstProfessionDate END DESC,
                 CASE WHEN @SortBy = N'perpetualProfessionDate' AND @SortDescending = 0 THEN m.PerpetualProfessionDate END ASC,
                 CASE WHEN @SortBy = N'perpetualProfessionDate' AND @SortDescending = 1 THEN m.PerpetualProfessionDate END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'house', N'kind', N'status', N'entryDate', N'firstProfessionDate', N'perpetualProfessionDate') THEN r.LastName END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'house', N'kind', N'status', N'entryDate', N'firstProfessionDate', N'perpetualProfessionDate') THEN r.FirstName END DESC,
                 r.LastName ASC, r.FirstName ASC, r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT m.Id, m.PresenceId, m.ReligiousPersonId, m.UserId, r.MemberKind, r.FirstName, r.LastName, m.MemberStatus, m.StatusDate, m.EntryDate, m.FirstProfessionDate,
               m.PerpetualProfessionDate, r.HouseId, r.HouseName, r.HouseRoleName, r.IsAway
        FROM @Page AS pg
        INNER JOIN @Rows AS r ON r.Id = pg.Id
        INNER JOIN dbo.CongregationMember AS m ON m.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 6   -- person options: persons of the diocese and type who are not live members of any congregation
    BEGIN
        -- Version 3: each source chooses its at most @PageSize candidates on its own index with key columns only (IX_ReligiousPerson_Diocese, IX_UserDetails_DioceseId_PrimaryRoleId):
        -- neither a correlated sub-query (version 1) nor a union with the pastors or the e-mail column (version 2) in that step, each of which made the optimizer scan
        -- dbo.ReligiousPerson. The kind and the e-mail are read for the chosen rows only.
        DECLARE @Candidates TABLE (ReligiousPersonId int NULL, UserId int NULL, FirstName nvarchar(100) NOT NULL, LastName nvarchar(100) NOT NULL, RoleId int NOT NULL);

        INSERT INTO @Candidates (ReligiousPersonId, UserId, FirstName, LastName, RoleId)
        SELECT TOP (@PageSize) rp.Id, NULL, rp.FirstName, ISNULL(rp.LastName, N''), rp.RoleId
        FROM dbo.ReligiousPerson AS rp
        WHERE rp.DioceseId = @DioceseId AND rp.IsDeleted = 0
          AND ((@CongregationType = 1 AND rp.RoleId IN (8, 35)) OR (@CongregationType = 2 AND rp.RoleId = 9))
          AND (@Search IS NULL OR rp.FirstName LIKE @Search + N'%' OR rp.LastName LIKE @Search + N'%')
          AND NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS m WHERE m.PersonKey = rp.Id AND m.IsDeleted = 0)
        ORDER BY rp.LastName, rp.FirstName, rp.Id
        OPTION (RECOMPILE);

        IF @CongregationType = 1
            INSERT INTO @Candidates (ReligiousPersonId, UserId, FirstName, LastName, RoleId)
            SELECT TOP (@PageSize) NULL, u.Id, u.FirstName, ISNULL(u.LastName, N''), u.PrimaryRoleId
            FROM dbo.UserDetails AS u
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (4, 6, 11, 12)
              AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
              AND NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS m WHERE m.PersonKey = -u.Id AND m.IsDeleted = 0)
            ORDER BY u.LastName, u.FirstName, u.Id
            OPTION (RECOMPILE);

        SELECT TOP (@PageSize) c.ReligiousPersonId, c.UserId, c.FirstName, c.LastName,
               CAST(CASE WHEN c.UserId IS NOT NULL THEN 1 WHEN c.RoleId = 35 THEN 3 WHEN c.RoleId = 9 THEN 4
                         WHEN EXISTS (SELECT 1 FROM dbo.ReligiousPersonSacrament AS s WHERE s.PersonId = c.ReligiousPersonId AND s.OrdinationDate IS NOT NULL) THEN 1 ELSE 2 END AS tinyint) AS MemberKind,
               COALESCE(rp.Email, u.Email) AS Email
        FROM @Candidates AS c
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = c.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = c.UserId
        ORDER BY c.LastName, c.FirstName, c.ReligiousPersonId, c.UserId;
    END
END
GO
