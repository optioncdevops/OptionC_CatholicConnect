-- Religious Congregations, phase RC8: dbo.usp_CongregationAssignment_Manage version 4 (versions 1 to 3 in scripts 303, 307, 333; applied, not edited; the header of 303
-- describes every action, parameter and result code). Built from the live definition of version 3 (read with OBJECT_DEFINITION 2026-11-23; RC7 did not version it).
-- Agreed with RC7 (approval-column contract item 4): the rows of 5 = get by id and 6 = get list also carry ApprovalStatus (NULL no approval needed, 1 Pending, 2 Approved,
-- 3 Declined; RC7 script 390) and ApprovalNote, so the Diocese Assignments tabs show a portal proposal's state. Diocese writes still never touch the approval columns.
-- Every other action, parameter, column and code is the text of version 3.
-- Depends on: 333_dbo_CongregationAssignment_Manage_V3.sql, 390_dbo_CongregationApproval.sql (RC7). Safe to run more than once. Run with sqlcmd -C -I -b.

-- Religious Congregations, phase RC5: dbo.usp_CongregationAssignment_Manage version 3 (version 1 is in 303_dbo_CongregationAssignment_Manage.sql, version 2 in script 307; both
-- applied, not edited; the header of 303 describes every action, parameter and result code). Built from the live definition of version 2 (read with OBJECT_DEFINITION,
-- identical to script 307). Only kind 2 Congregation Work changes (PHASES.md open item 15, dbo.CongregationWork from script 330):
--   1 = insert, 2 = update            kind 2 is accepted (no more -9): exactly WorkId of the target columns is filled, and the work must be a live work of a live presence of the
--                                     same diocese, of either type (RC7: a work of any congregation in the diocese); otherwise -5. The role is a Ministry role as for kinds 3 to 6.
--   5 = get by id, 6 = get list       TargetName of kind 2 is the work name, TargetDetail the congregation of the work (abbreviation, else name); the search and the place sort see
--                                     the work name.
--   7 = target options                kind 2: the active works of every live presence of the diocese (both types) by prefix of the name, at most @PageSize rows; Detail is the
--                                     congregation of the work (abbreviation, else name).
-- Every other action, parameter, sort and code is the text of version 2. The code -9 is no longer answered.
-- Depends on: 307_dbo_CongregationAssignment_Manage_V2.sql, 330_dbo_CongregationWork.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of version 2, plus PK_CongregationWork (the target check, the names), IX_CongregationPresence_List and UX_CongregationWork_PresenceId_Name (kind 2
-- options).

CREATE OR ALTER PROCEDURE dbo.usp_CongregationAssignment_Manage
    @ActionId            int,
    @DioceseId           int,
    @CongregationType    tinyint,
    @Id                  int            = NULL,
    @PresenceId          int            = NULL,
    @MemberId            int            = NULL,
    @AssignmentKind      tinyint        = NULL,
    @HouseId             int            = NULL,
    @WorkId              int            = NULL,
    @ParishInstitutionId int            = NULL,
    @ParishId            int            = NULL,
    @PlaceName           nvarchar(200)  = NULL,
    @PlaceCity           nvarchar(100)  = NULL,
    @PlaceCountryId      int            = NULL,
    @RoleId              int            = NULL,
    @RoleNote            nvarchar(100)  = NULL,
    @IsTemporary         bit            = NULL,
    @ExpectedEndDate     date           = NULL,
    @StartDate           date           = NULL,
    @EndDate             date           = NULL,
    @Notes               nvarchar(1000) = NULL,
    @Status              tinyint        = NULL,
    @CreatedBy           int            = NULL,
    @UpdatedBy           int            = NULL,
    @PageNumber          int            = 1,
    @PageSize            int            = 10,
    @Search              nvarchar(100)  = NULL,
    @SortBy              nvarchar(50)   = NULL,
    @SortDescending      bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 7
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @CurrentStartDate date, @CurrentEndDate date;

    -- The row of an update, end, delete or get must belong to a live member of a live presence of the diocese and type; the member and the presence come from the row.
    IF @ActionId IN (2, 3, 4, 5)
    BEGIN
        SELECT @MemberId = a.MemberId, @PresenceId = m.PresenceId, @CurrentStartDate = a.StartDate, @CurrentEndDate = a.EndDate
        FROM dbo.CongregationAssignment AS a
        INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE a.Id = @Id AND a.IsDeleted = 0 AND m.IsDeleted = 0 AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;
        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId = 5
                SELECT TOP (0) CAST(0 AS int) AS Id;
            ELSE
                SELECT 0 AS Result;
            RETURN;
        END
    END
    ELSE IF @ActionId = 1 OR (@ActionId = 6 AND @MemberId IS NOT NULL)
    BEGIN
        SELECT @PresenceId = m.PresenceId
        FROM dbo.CongregationMember AS m
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE m.Id = @MemberId AND m.IsDeleted = 0 AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;
        IF @@ROWCOUNT = 0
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
    ELSE IF @ActionId IN (6, 7)
    BEGIN
        IF NOT EXISTS (SELECT 1
                       FROM dbo.CongregationPresence AS p
                       INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
                       WHERE p.Id = @PresenceId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType)
            SET @PresenceId = NULL;

        IF @PresenceId IS NULL AND @ActionId = 6
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id;
            SELECT 0 AS TotalCount;
            RETURN;
        END
    END

    IF @ActionId IN (1, 2)
    BEGIN
        IF NOT ((@AssignmentKind = 1 AND @HouseId IS NOT NULL AND @WorkId IS NULL AND @ParishInstitutionId IS NULL AND @ParishId IS NULL AND @PlaceName IS NULL AND @PlaceCity IS NULL AND @PlaceCountryId IS NULL)
             OR (@AssignmentKind = 2 AND @HouseId IS NULL AND @WorkId IS NOT NULL AND @ParishInstitutionId IS NULL AND @ParishId IS NULL AND @PlaceName IS NULL AND @PlaceCity IS NULL AND @PlaceCountryId IS NULL)
             OR (@AssignmentKind = 3 AND @HouseId IS NULL AND @WorkId IS NULL AND @ParishInstitutionId IS NOT NULL AND @ParishId IS NULL AND @PlaceName IS NULL AND @PlaceCity IS NULL AND @PlaceCountryId IS NULL)
             OR (@AssignmentKind = 4 AND @HouseId IS NULL AND @WorkId IS NULL AND @ParishInstitutionId IS NULL AND @ParishId IS NOT NULL AND @PlaceName IS NULL AND @PlaceCity IS NULL AND @PlaceCountryId IS NULL)
             OR (@AssignmentKind = 5 AND @HouseId IS NULL AND @WorkId IS NULL AND @ParishInstitutionId IS NULL AND @ParishId IS NULL AND @PlaceName IS NOT NULL AND @PlaceCountryId IS NULL)
             OR (@AssignmentKind = 6 AND @HouseId IS NULL AND @WorkId IS NULL AND @ParishInstitutionId IS NULL AND @ParishId IS NULL AND @PlaceName IS NOT NULL))
           OR (@AssignmentKind = 1 AND NOT EXISTS (SELECT 1 FROM dbo.CongregationHouse WHERE Id = @HouseId AND PresenceId = @PresenceId AND IsDeleted = 0))
           OR (@AssignmentKind = 2 AND NOT EXISTS (SELECT 1 FROM dbo.CongregationWork AS w INNER JOIN dbo.CongregationPresence AS wp ON wp.Id = w.PresenceId
                                                   WHERE w.Id = @WorkId AND w.IsDeleted = 0 AND wp.DioceseId = @DioceseId AND wp.IsDeleted = 0))
           OR (@AssignmentKind = 3 AND NOT EXISTS (SELECT 1 FROM Parish.Institution AS i INNER JOIN dbo.Parish AS pa ON pa.Id = i.ParishId
                                                   WHERE i.Id = @ParishInstitutionId AND i.IsDeleted = 0 AND pa.DioceseId = @DioceseId AND pa.IsDeleted = 0))
           OR (@AssignmentKind = 4 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND DioceseId = @DioceseId AND IsDeleted = 0))
           OR (@PlaceCountryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @PlaceCountryId AND IsActive = 1))
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.CongregationRole WHERE Id = @RoleId AND IsActive = 1 AND AppliesTo = CASE WHEN @AssignmentKind = 1 THEN 1 ELSE 2 END)
           OR (@RoleId = 19 AND NULLIF(LTRIM(RTRIM(@RoleNote)), N'') IS NULL)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF ISNULL(@IsTemporary, 0) = 0
            SET @ExpectedEndDate = NULL;

        IF @StartDate IS NULL OR (@IsTemporary = 1 AND (@ExpectedEndDate IS NULL OR @ExpectedEndDate < @StartDate))
           OR (@ActionId = 2 AND @CurrentEndDate IS NOT NULL AND @CurrentEndDate < @StartDate)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF @AssignmentKind = 1 AND (@ActionId = 1 OR @CurrentEndDate IS NULL)
           AND EXISTS (SELECT 1 FROM dbo.CongregationAssignment
                       WHERE MemberId = @MemberId AND AssignmentKind = 1 AND EndDate IS NULL AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, WorkId, ParishInstitutionId, ParishId, PlaceName, PlaceCity, PlaceCountryId, RoleId, RoleNote,
                                                    IsTemporary, ExpectedEndDate, StartDate, EndDate, Notes, CreatedBy)
            VALUES (@MemberId, @AssignmentKind, @HouseId, @WorkId, @ParishInstitutionId, @ParishId, @PlaceName, @PlaceCity, @PlaceCountryId, @RoleId, @RoleNote,
                    ISNULL(@IsTemporary, 0), @ExpectedEndDate, @StartDate, NULL, @Notes, @CreatedBy);

            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -98 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            UPDATE dbo.CongregationAssignment
            SET AssignmentKind = @AssignmentKind, HouseId = @HouseId, WorkId = @WorkId, ParishInstitutionId = @ParishInstitutionId, ParishId = @ParishId, PlaceName = @PlaceName,
                PlaceCity = @PlaceCity, PlaceCountryId = @PlaceCountryId, RoleId = @RoleId, RoleNote = @RoleNote, IsTemporary = ISNULL(@IsTemporary, 0),
                ExpectedEndDate = @ExpectedEndDate, StartDate = @StartDate, Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND MemberId = @MemberId AND IsDeleted = 0;

            SELECT @@ROWCOUNT AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -98 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- end
    BEGIN
        IF @CurrentEndDate IS NOT NULL
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        IF @EndDate IS NULL OR @EndDate < @CurrentStartDate
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE dbo.CongregationAssignment
        SET EndDate = @EndDate, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND MemberId = @MemberId AND IsDeleted = 0 AND EndDate IS NULL;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 4   -- delete
    BEGIN
        UPDATE dbo.CongregationAssignment
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND MemberId = @MemberId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId IN (5, 6)   -- get by id, or get list (one page, then the total count)
    BEGIN
        DECLARE @Rows TABLE
        (
            Id                  int           NOT NULL PRIMARY KEY,
            FirstName           nvarchar(100) NOT NULL,
            LastName            nvarchar(100) NOT NULL,
            AssignmentKind      tinyint       NOT NULL,
            HouseId             int           NULL,
            WorkId              int           NULL,
            ParishInstitutionId int           NULL,
            ParishId            int           NULL,
            TargetName          nvarchar(500) NULL,
            RoleName            nvarchar(100) NOT NULL,
            RowStatus           tinyint       NOT NULL
        );

        -- The rows of one member or of the members of one presence are few: they are read once by the member indexes, then searched, sorted and paged. Version 2: the place
        -- names are not joined in this step (version 1 scanned dbo.CongregationHouse and Parish.Institution); they are looked up per row below only when the search or the
        -- place sort needs them, and otherwise for the page rows only.
        INSERT INTO @Rows (Id, FirstName, LastName, AssignmentKind, HouseId, WorkId, ParishInstitutionId, ParishId, TargetName, RoleName, RowStatus)
        SELECT a.Id, ISNULL(COALESCE(rp.FirstName, u.FirstName), N''), ISNULL(COALESCE(rp.LastName, u.LastName), N''), a.AssignmentKind, a.HouseId, a.WorkId, a.ParishInstitutionId, a.ParishId,
               a.PlaceName, r.Name,
               CASE WHEN a.EndDate IS NOT NULL THEN 4 WHEN a.ExpectedEndDate < @Today THEN 3 WHEN a.ExpectedEndDate <= DATEADD(DAY, 30, @Today) THEN 2 ELSE 1 END
        FROM dbo.CongregationMember AS m
        INNER JOIN dbo.CongregationAssignment AS a ON a.MemberId = m.Id AND a.IsDeleted = 0
        INNER JOIN dbo.CongregationRole AS r ON r.Id = a.RoleId
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE m.IsDeleted = 0
          AND ((@ActionId = 5 AND a.Id = @Id AND m.Id = @MemberId)
            OR (@ActionId = 6 AND ((@MemberId IS NOT NULL AND m.Id = @MemberId) OR (@MemberId IS NULL AND m.PresenceId = @PresenceId))
                AND (@AssignmentKind IS NULL OR a.AssignmentKind = @AssignmentKind)
                AND (@Status IS NULL
                     OR (@Status = 1 AND a.EndDate IS NULL)
                     OR (@Status = 2 AND a.EndDate IS NULL AND a.ExpectedEndDate >= @Today AND a.ExpectedEndDate <= DATEADD(DAY, 30, @Today))
                     OR (@Status = 3 AND a.EndDate IS NULL AND a.IsTemporary = 1 AND a.ExpectedEndDate < @Today)
                     OR (@Status = 4 AND a.EndDate IS NOT NULL))))
        OPTION (RECOMPILE);

        IF @ActionId = 5 OR @Search IS NOT NULL OR @SortBy = N'place'
            UPDATE r
            SET TargetName = CASE r.AssignmentKind WHEN 1 THEN (SELECT h.Name FROM dbo.CongregationHouse AS h WHERE h.Id = r.HouseId)
                                                   WHEN 2 THEN (SELECT w.Name FROM dbo.CongregationWork AS w WHERE w.Id = r.WorkId)
                                                   WHEN 3 THEN (SELECT i.Name FROM Parish.Institution AS i WHERE i.Id = r.ParishInstitutionId)
                                                   WHEN 4 THEN (SELECT pa.Name FROM dbo.Parish AS pa WHERE pa.Id = r.ParishId)
                                                   ELSE r.TargetName END
            FROM @Rows AS r
            OPTION (RECOMPILE);

        IF @ActionId = 6 AND @Search IS NOT NULL
            DELETE FROM @Rows WHERE NOT (FirstName LIKE @Search + N'%' OR LastName LIKE @Search + N'%' OR TargetName LIKE @Search + N'%');

        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM @Rows AS r
        INNER JOIN dbo.CongregationAssignment AS a ON a.Id = r.Id
        ORDER BY CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN a.AssignmentKind END ASC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN a.AssignmentKind END DESC,
                 CASE WHEN @SortBy = N'place' AND @SortDescending = 0 THEN r.TargetName END ASC,
                 CASE WHEN @SortBy = N'place' AND @SortDescending = 1 THEN r.TargetName END DESC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 0 THEN r.RoleName END ASC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 1 THEN r.RoleName END DESC,
                 CASE WHEN @SortBy = N'startDate' AND @SortDescending = 0 THEN a.StartDate END ASC,
                 CASE WHEN @SortBy = N'startDate' AND @SortDescending = 1 THEN a.StartDate END DESC,
                 CASE WHEN @SortBy = N'expectedEndDate' AND @SortDescending = 0 THEN a.ExpectedEndDate END ASC,
                 CASE WHEN @SortBy = N'expectedEndDate' AND @SortDescending = 1 THEN a.ExpectedEndDate END DESC,
                 CASE WHEN @SortBy = N'endDate' AND @SortDescending = 0 THEN a.EndDate END ASC,
                 CASE WHEN @SortBy = N'endDate' AND @SortDescending = 1 THEN a.EndDate END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.RowStatus END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.RowStatus END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'member') NOT IN (N'kind', N'place', N'role', N'startDate', N'expectedEndDate', N'endDate', N'status') THEN r.LastName END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'member') NOT IN (N'kind', N'place', N'role', N'startDate', N'expectedEndDate', N'endDate', N'status') THEN r.FirstName END DESC,
                 r.LastName ASC, r.FirstName ASC, a.StartDate DESC, r.Id ASC
        OFFSET (CASE WHEN @ActionId = 5 THEN 0 ELSE (@PageNumber - 1) * @PageSize END) ROWS FETCH NEXT (CASE WHEN @ActionId = 5 THEN 1 ELSE @PageSize END) ROWS ONLY;

        SELECT a.Id, a.MemberId, m.PresenceId, r.FirstName, r.LastName, a.AssignmentKind, a.HouseId, a.WorkId, a.ParishInstitutionId, a.ParishId, a.PlaceName, a.PlaceCity,
               a.PlaceCountryId, co.Name AS PlaceCountryName,
               CASE a.AssignmentKind WHEN 1 THEN h.Name WHEN 2 THEN w.Name WHEN 3 THEN i.Name WHEN 4 THEN pa.Name ELSE a.PlaceName END AS TargetName,
               CASE a.AssignmentKind WHEN 3 THEN ipa.Name WHEN 4 THEN pa.City WHEN 1 THEN h.City WHEN 2 THEN ISNULL(wc.Abbreviation, wc.Name) ELSE a.PlaceCity END AS TargetDetail,
               a.RoleId, r.RoleName, a.RoleNote, a.IsTemporary, a.ExpectedEndDate, a.StartDate, a.EndDate, a.Notes, r.RowStatus AS AssignmentStatus,
               a.ApprovalStatus, a.ApprovalNote
        FROM @Page AS pg
        INNER JOIN @Rows AS r ON r.Id = pg.Id
        INNER JOIN dbo.CongregationAssignment AS a ON a.Id = pg.Id
        INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
        LEFT JOIN dbo.Country AS co ON co.Id = a.PlaceCountryId
        LEFT JOIN dbo.CongregationHouse AS h ON h.Id = a.HouseId
        LEFT JOIN dbo.CongregationWork AS w ON w.Id = a.WorkId
        LEFT JOIN dbo.CongregationPresence AS wp ON wp.Id = w.PresenceId
        LEFT JOIN dbo.Congregation AS wc ON wc.Id = wp.CongregationId
        LEFT JOIN Parish.Institution AS i ON i.Id = a.ParishInstitutionId
        LEFT JOIN dbo.Parish AS ipa ON ipa.Id = i.ParishId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = a.ParishId
        ORDER BY pg.RowNo
        OPTION (RECOMPILE);

        IF @ActionId = 6
            SELECT COUNT(1) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 7   -- target options of a kind, the roles of the kind, the countries (kind 6)
    BEGIN
        IF @AssignmentKind = 1
            SELECT h.Id, h.Name, h.City AS Detail
            FROM dbo.CongregationHouse AS h
            WHERE h.PresenceId = @PresenceId AND h.IsDeleted = 0 AND h.IsActive = 1
            ORDER BY h.Name, h.Id;
        ELSE IF @AssignmentKind = 2 AND @PresenceId IS NOT NULL
            SELECT TOP (@PageSize) w.Id, w.Name, ISNULL(c.Abbreviation, c.Name) AS Detail
            FROM dbo.CongregationPresence AS p
            INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
            INNER JOIN dbo.CongregationWork AS w ON w.PresenceId = p.Id
            WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND w.IsDeleted = 0 AND w.IsActive = 1
              AND (@Search IS NULL OR w.Name LIKE @Search + N'%')
            ORDER BY w.Name, w.Id
            OPTION (RECOMPILE);
        ELSE IF @AssignmentKind = 3 AND @PresenceId IS NOT NULL
            SELECT TOP (@PageSize) i.Id, i.Name, pa.Name AS Detail
            FROM dbo.Parish AS pa
            INNER JOIN Parish.Institution AS i ON i.ParishId = pa.Id
            WHERE pa.DioceseId = @DioceseId AND pa.IsDeleted = 0 AND i.IsDeleted = 0
              AND (@Search IS NULL OR i.Name LIKE @Search + N'%')
            ORDER BY i.Name, i.Id
            OPTION (RECOMPILE);
        ELSE IF @AssignmentKind = 4 AND @PresenceId IS NOT NULL
            SELECT TOP (@PageSize) pa.Id, pa.Name, pa.City AS Detail
            FROM dbo.Parish AS pa
            WHERE pa.DioceseId = @DioceseId AND pa.IsDeleted = 0
              AND (@Search IS NULL OR pa.Name LIKE @Search + N'%')
            ORDER BY pa.Name, pa.Id
            OPTION (RECOMPILE);
        ELSE
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(500)) AS Name, CAST(NULL AS nvarchar(500)) AS Detail;

        SELECT Id, Name FROM dbo.CongregationRole WHERE IsActive = 1 AND AppliesTo = CASE WHEN @AssignmentKind = 1 THEN 1 ELSE 2 END ORDER BY Id;

        SELECT Id, Name FROM dbo.Country WHERE IsActive = 1 AND @AssignmentKind = 6 ORDER BY Name, Id;
    END
END
GO
