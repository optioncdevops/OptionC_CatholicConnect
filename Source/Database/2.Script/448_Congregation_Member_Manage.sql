-- Religious Congregations, phase RC10 (owner decision 2026-11-23, rule 0.25): Congregation.usp_Member_Manage, moved from dbo.usp_CongregationPortalMember_Manage because only the Congregation service
-- uses it. The body is the live definition of dbo.usp_CongregationPortalMember_Manage on 2026-11-23 (last script 405 (v4 of 394)), unchanged except the schema and the names of the moved objects
-- (dbo.fn_CongregationPortalScope -> Congregation.fn_PortalScope, dbo.usp_CongregationPortal*_Manage -> Congregation.usp_*_Manage). The old dbo copy is dropped by
-- 454_dbo_CongregationPortal_Drop.sql once the Congregation API calls this one.
-- Depends on: 440_Congregation_Schema.sql, 443_Congregation_PortalScope.sql and the objects named in the original header below. Safe to run more than once. Run with sqlcmd -C -I -b.
--
-- Original header (dbo version):
-- Religious Congregations, phase RC7: Congregation.usp_Member_Manage version 4 (versions 1 to 3 are scripts 394, 402 and 404; all applied, not edited; the header of
-- 394 describes every action, parameter and result code). Found by the second plan check at 100,000 members (db-plan-390-portal-members.sql): after version 3 the get still
-- read about 6,700 pages, all in the final statement that returns the page rows: its cached plan (compiled for an unknown row count of the page table) scanned
-- dbo.ReligiousPerson, dbo.UserDetails, dbo.CongregationAssignment and dbo.CongregationAbsence in parallel. Version 4 recompiles that statement with the real row count of the page
-- (at most @PageSize rows, one for a get), so every name, house and away look-up is a key seek. Every other statement is the text of version 3.
-- Depends on: 404_dbo_CongregationPortalMember_Manage_V3.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of version 3.

CREATE OR ALTER PROCEDURE Congregation.usp_Member_Manage
    @ActionId                int,
    @CongregationId          int,
    @ProvinceId              int            = NULL,
    @HouseId                 int            = NULL,
    @Id                      int            = NULL,
    @PresenceId              int            = NULL,
    @MemberKind              tinyint        = NULL,
    @FirstName               nvarchar(100)  = NULL,
    @LastName                nvarchar(100)  = NULL,
    @DateOfBirth             date           = NULL,
    @Email                   nvarchar(255)  = NULL,
    @Mobile                  nvarchar(20)   = NULL,
    @AddressLine1            nvarchar(255)  = NULL,
    @AddressLine2            nvarchar(255)  = NULL,
    @City                    nvarchar(100)  = NULL,
    @ZipCode                 nvarchar(20)   = NULL,
    @EntryDate               date           = NULL,
    @FirstProfessionDate     date           = NULL,
    @PerpetualProfessionDate date           = NULL,
    @MemberStatus            tinyint        = NULL,
    @StatusDate              date           = NULL,
    @Notes                   nvarchar(2000) = NULL,
    @FilterHouseId           int            = NULL,
    @TransferDate            date           = NULL,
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

    IF @ActionId NOT BETWEEN 1 AND 7
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @DioceseId int, @CongregationType tinyint, @DioceseCountryId int, @MemberPresenceId int, @PersonId int, @UserId int, @RoleId int;
    DECLARE @Result int, @OwnTransaction bit;
    DECLARE @Out TABLE (Result int NOT NULL);

    -- The member of an update, delete, get, transfer or history must be in scope (a Local Superior: a current resident of the house).
    IF @ActionId IN (2, 3, 4, 6, 7)
    BEGIN
        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType, @MemberPresenceId = m.PresenceId, @PersonId = m.ReligiousPersonId, @UserId = m.UserId
        FROM dbo.CongregationMember AS m
        INNER JOIN Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s ON s.PresenceId = m.PresenceId
        WHERE m.Id = @Id AND m.IsDeleted = 0
          AND (@HouseId IS NULL OR (@ActionId NOT IN (3, 6)
                                    AND EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS a
                                                WHERE a.MemberId = m.Id AND a.AssignmentKind = 1 AND a.HouseId = @HouseId AND a.EndDate IS NULL AND a.IsDeleted = 0)));
        IF @DioceseId IS NULL
        BEGIN
            IF @ActionId = 4
                SELECT TOP (0) CAST(0 AS int) AS Id;
            ELSE IF @ActionId = 7
                SELECT TOP (0) CAST(0 AS int) AS Id;
            ELSE
                SELECT 0 AS Result;
            RETURN;
        END
    END
    ELSE IF @ActionId = 1
    BEGIN
        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType, @DioceseCountryId = s.DioceseCountryId
        FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
        WHERE s.PresenceId = @PresenceId AND @HouseId IS NULL;
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ActionId IN (1, 2)
    BEGIN
        SET @RoleId = CASE WHEN @CongregationType = 1 AND @MemberKind IN (1, 2) THEN 8
                           WHEN @CongregationType = 1 AND @MemberKind = 3 THEN 35
                           WHEN @CongregationType = 2 AND @MemberKind = 4 THEN 9 END;
        IF @RoleId IS NULL AND (@ActionId = 1 OR @PersonId IS NOT NULL)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
    END

    IF @ActionId IN (1, 2) AND (@ActionId = 1 OR @PersonId IS NOT NULL)
       AND (NULLIF(LTRIM(RTRIM(@Email)), N'') IS NULL
            OR EXISTS (SELECT 1 FROM dbo.ReligiousPerson WHERE Email = @Email AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @PersonId)))
    BEGIN
        SELECT -9 AS Result;
        RETURN;
    END

    IF @ActionId = 1        -- insert: the person in the presence's diocese, then the membership (Diocese rules), one transaction
    BEGIN
        DECLARE @DesignationId int = (SELECT TOP (1) Id FROM dbo.Designation WHERE IsForReligious = 1 AND IsActive = 1 ORDER BY Id);
        IF @DioceseCountryId IS NULL OR @DesignationId IS NULL
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        SET @OwnTransaction = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
        IF @OwnTransaction = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION PortalMemberSave;

        INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, AddressLine2, City, ZipCode, CountryId,
                                         CreatedBy)
        VALUES (@RoleId, @DioceseId, @FirstName, @LastName, @DateOfBirth, @DesignationId, ISNULL(@Mobile, N''), @Email, ISNULL(@AddressLine1, N''),
                NULLIF(@AddressLine2, N''), ISNULL(@City, N''), ISNULL(@ZipCode, N''), @DioceseCountryId, @CreatedBy);
        SET @PersonId = CAST(SCOPE_IDENTITY() AS int);

        INSERT INTO @Out (Result)
        EXEC dbo.usp_CongregationMember_Manage @ActionId = 1, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @PresenceId = @PresenceId,
             @ReligiousPersonId = @PersonId, @EntryDate = @EntryDate, @FirstProfessionDate = @FirstProfessionDate, @PerpetualProfessionDate = @PerpetualProfessionDate,
             @MemberStatus = @MemberStatus, @StatusDate = @StatusDate, @Notes = @Notes, @CreatedBy = @CreatedBy;
        SELECT @Result = Result FROM @Out;

        IF ISNULL(@Result, 0) <= 0
        BEGIN
            IF @OwnTransaction = 1 ROLLBACK TRANSACTION; ELSE ROLLBACK TRANSACTION PortalMemberSave;
        END
        ELSE IF @OwnTransaction = 1
            COMMIT TRANSACTION;

        SELECT ISNULL(@Result, 0) AS Result;
    END
    ELSE IF @ActionId = 2   -- update: the person (a religious person only), then the membership (Diocese rules), one transaction
    BEGIN
        SET @OwnTransaction = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
        IF @OwnTransaction = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION PortalMemberUpdate;

        UPDATE dbo.ReligiousPerson
        SET RoleId = @RoleId, FirstName = @FirstName, LastName = @LastName, DateOfBirth = @DateOfBirth, Mobile = ISNULL(@Mobile, N''), Email = @Email,
            AddressLine1 = ISNULL(@AddressLine1, N''), AddressLine2 = NULLIF(@AddressLine2, N''), City = ISNULL(@City, N''), ZipCode = ISNULL(@ZipCode, N''),
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @PersonId AND IsDeleted = 0;

        INSERT INTO @Out (Result)
        EXEC dbo.usp_CongregationMember_Manage @ActionId = 2, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @Id = @Id, @EntryDate = @EntryDate,
             @FirstProfessionDate = @FirstProfessionDate, @PerpetualProfessionDate = @PerpetualProfessionDate, @MemberStatus = @MemberStatus, @StatusDate = @StatusDate,
             @Notes = @Notes, @UpdatedBy = @UpdatedBy;
        SELECT @Result = Result FROM @Out;

        IF ISNULL(@Result, 0) <= 0
        BEGIN
            IF @OwnTransaction = 1 ROLLBACK TRANSACTION; ELSE ROLLBACK TRANSACTION PortalMemberUpdate;
        END
        ELSE IF @OwnTransaction = 1
            COMMIT TRANSACTION;

        SELECT ISNULL(@Result, 0) AS Result;
    END
    ELSE IF @ActionId = 3   -- delete (unlink): the Diocese action 3
    BEGIN
        EXEC dbo.usp_CongregationMember_Manage @ActionId = 3, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @Id = @Id, @UpdatedBy = @UpdatedBy;
    END
    ELSE IF @ActionId IN (4, 5)   -- get, or list (one page, then the total count)
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL, DioceseName nvarchar(250) NOT NULL);

        IF @ActionId = 4    -- get: the one member (in scope, checked above), read by its key (version 3)
            INSERT INTO @Page (Id, DioceseName)
            SELECT m.Id, s.DioceseName
            FROM dbo.CongregationMember AS m
            INNER JOIN Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s ON s.PresenceId = m.PresenceId
            WHERE m.Id = @Id AND m.IsDeleted = 0;
        ELSE
            INSERT INTO @Page (Id, DioceseName)
            SELECT m.Id, s.DioceseName
            FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
            INNER JOIN dbo.CongregationMember AS m ON m.PresenceId = s.PresenceId AND m.IsDeleted = 0
            LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
            LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
            LEFT JOIN dbo.CongregationAssignment AS cr ON cr.MemberId = m.Id AND cr.AssignmentKind = 1 AND cr.EndDate IS NULL AND cr.IsDeleted = 0
            LEFT JOIN dbo.CongregationHouse AS h ON h.Id = cr.HouseId
            WHERE ((@ActionId = 4 AND m.Id = @Id)
                OR (@ActionId = 5 AND (@PresenceId IS NULL OR s.PresenceId = @PresenceId)
                    AND (@MemberStatus IS NULL OR m.MemberStatus = @MemberStatus)
                    AND (@FilterHouseId IS NULL OR cr.HouseId = @FilterHouseId)
                    AND (@Search IS NULL OR rp.FirstName LIKE @Search + N'%' OR rp.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')))
              AND (@HouseId IS NULL OR cr.HouseId = @HouseId)
            ORDER BY CASE WHEN @SortBy = N'diocese' AND @SortDescending = 0 THEN s.DioceseName END ASC,
                     CASE WHEN @SortBy = N'diocese' AND @SortDescending = 1 THEN s.DioceseName END DESC,
                     CASE WHEN @SortBy = N'house' AND @SortDescending = 0 THEN h.Name END ASC,
                     CASE WHEN @SortBy = N'house' AND @SortDescending = 1 THEN h.Name END DESC,
                     CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN CASE WHEN m.UserId IS NOT NULL THEN 1 WHEN rp.RoleId = 35 THEN 3 WHEN rp.RoleId = 9 THEN 4 ELSE 2 END END ASC,
                     CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN CASE WHEN m.UserId IS NOT NULL THEN 1 WHEN rp.RoleId = 35 THEN 3 WHEN rp.RoleId = 9 THEN 4 ELSE 2 END END DESC,
                     CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN m.MemberStatus END ASC,
                     CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN m.MemberStatus END DESC,
                     CASE WHEN @SortBy = N'entryDate' AND @SortDescending = 0 THEN m.EntryDate END ASC,
                     CASE WHEN @SortBy = N'entryDate' AND @SortDescending = 1 THEN m.EntryDate END DESC,
                     CASE WHEN @SortBy = N'firstProfessionDate' AND @SortDescending = 0 THEN m.FirstProfessionDate END ASC,
                     CASE WHEN @SortBy = N'firstProfessionDate' AND @SortDescending = 1 THEN m.FirstProfessionDate END DESC,
                     CASE WHEN @SortBy = N'perpetualProfessionDate' AND @SortDescending = 0 THEN m.PerpetualProfessionDate END ASC,
                     CASE WHEN @SortBy = N'perpetualProfessionDate' AND @SortDescending = 1 THEN m.PerpetualProfessionDate END DESC,
                     CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'diocese', N'house', N'kind', N'status', N'entryDate', N'firstProfessionDate', N'perpetualProfessionDate')
                          THEN COALESCE(rp.LastName, u.LastName) END DESC,
                     CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'diocese', N'house', N'kind', N'status', N'entryDate', N'firstProfessionDate', N'perpetualProfessionDate')
                          THEN COALESCE(rp.FirstName, u.FirstName) END DESC,
                     COALESCE(rp.LastName, u.LastName) ASC, COALESCE(rp.FirstName, u.FirstName) ASC, m.Id ASC
            OPTION (RECOMPILE);

        SELECT m.Id, m.PresenceId, pg.DioceseName, m.ReligiousPersonId, m.UserId,
               CAST(CASE WHEN m.UserId IS NOT NULL THEN 1 WHEN rp.RoleId = 35 THEN 3 WHEN rp.RoleId = 9 THEN 4
                         WHEN EXISTS (SELECT 1 FROM dbo.ReligiousPersonSacrament AS sc WHERE sc.PersonId = rp.Id AND sc.OrdinationDate IS NOT NULL) THEN 1 ELSE 2 END AS tinyint) AS MemberKind,
               ISNULL(COALESCE(rp.FirstName, u.FirstName), N'') AS FirstName, ISNULL(COALESCE(rp.LastName, u.LastName), N'') AS LastName, m.MemberStatus, m.StatusDate, m.EntryDate,
               m.FirstProfessionDate, m.PerpetualProfessionDate, cr.HouseId, h.Name AS HouseName, r.Name AS HouseRoleName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.CongregationAbsence AS ab WHERE ab.MemberId = m.Id AND ab.ReturnDate IS NULL AND ab.IsDeleted = 0 AND ab.StartDate <= @Today)
                         THEN 1 ELSE 0 END AS bit) AS IsAway,
               COALESCE(rp.DateOfBirth, pe.BirthDate) AS DateOfBirth, NULLIF(COALESCE(rp.Email, pe.ContactEmail, u.Email), N'') AS Email,
               NULLIF(COALESCE(rp.Mobile, pe.Mobile), N'') AS Mobile, NULLIF(rp.AddressLine1, N'') AS AddressLine1, rp.AddressLine2, NULLIF(rp.City, N'') AS City,
               NULLIF(rp.ZipCode, N'') AS ZipCode, m.Notes, c.Name AS CongregationName
        FROM @Page AS pg
        INNER JOIN dbo.CongregationMember AS m ON m.Id = pg.Id
        INNER JOIN dbo.Congregation AS c ON c.Id = @CongregationId
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        LEFT JOIN Diocese.Person AS pe ON pe.UserId = m.UserId
        LEFT JOIN dbo.CongregationAssignment AS cr ON cr.MemberId = m.Id AND cr.AssignmentKind = 1 AND cr.EndDate IS NULL AND cr.IsDeleted = 0
        LEFT JOIN dbo.CongregationHouse AS h ON h.Id = cr.HouseId
        LEFT JOIN dbo.CongregationRole AS r ON r.Id = cr.RoleId
        WHERE @ActionId = 4 OR (pg.RowNo > (@PageNumber - 1) * @PageSize AND pg.RowNo <= @PageNumber * @PageSize)
        ORDER BY pg.RowNo
        OPTION (RECOMPILE);

        IF @ActionId = 5
            SELECT COUNT(1) AS TotalCount FROM @Page;
    END
    ELSE IF @ActionId = 6   -- transfer to another presence of the congregation (RC18)
    BEGIN
        DECLARE @TargetDioceseId int;

        SELECT @TargetDioceseId = s.DioceseId
        FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
        WHERE s.PresenceId = @PresenceId AND s.PresenceStatus = 1;

        IF @TargetDioceseId IS NULL
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @PersonId IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @TransferDate IS NULL
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF @PresenceId = @MemberPresenceId
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        SET @OwnTransaction = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
        IF @OwnTransaction = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION PortalMemberTransfer;

        UPDATE dbo.CongregationAssignment
        SET EndDate = CASE WHEN StartDate > @TransferDate THEN StartDate ELSE @TransferDate END, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE MemberId = @Id AND AssignmentKind BETWEEN 1 AND 5 AND EndDate IS NULL AND IsDeleted = 0;

        UPDATE dbo.ReligiousPerson
        SET DioceseId = @TargetDioceseId, ParishId = NULL, MissionParishId = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @PersonId;

        UPDATE dbo.CongregationMember
        SET PresenceId = @PresenceId, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND IsDeleted = 0;

        INSERT INTO dbo.CongregationMemberTransfer (MemberId, ReligiousPersonId, FromPresenceId, ToPresenceId, FromDioceseId, ToDioceseId, TransferDate, Notes, CreatedBy)
        VALUES (@Id, @PersonId, @MemberPresenceId, @PresenceId, @DioceseId, @TargetDioceseId, @TransferDate, NULLIF(@Notes, N''), @UpdatedBy);

        IF @OwnTransaction = 1
            COMMIT TRANSACTION;

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 7   -- transfer history of the member, newest first
    BEGIN
        SELECT t.Id, t.MemberId, t.FromPresenceId, fd.Name AS FromDioceseName, t.ToPresenceId, td.Name AS ToDioceseName, t.TransferDate, t.Notes,
               NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N'') AS TransferredByName
        FROM dbo.CongregationMemberTransfer AS t
        INNER JOIN dbo.Diocese AS fd ON fd.Id = t.FromDioceseId
        INNER JOIN dbo.Diocese AS td ON td.Id = t.ToDioceseId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = t.CreatedBy
        WHERE t.MemberId = @Id
        ORDER BY t.TransferDate DESC, t.Id DESC;
    END
END
GO
