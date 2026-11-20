-- Religious Congregations, phase RC4 (README 5.3, 5.4, decisions RC3, RC7, RC8): the procedures of the assignments and the absences of the members of a congregation present in a
-- diocese. Caller: the Diocese API through DPCommon. Every action takes @DioceseId and @CongregationType from the server: a member (or a row of a member) of a presence of another
-- diocese or of the other type answers "not found" (0, or no row). @ActionId runs in ascending order with no gaps; an unknown value ends in THROW. "Today" is the server date
-- (CAST(GETDATE() AS date)); every derived status is computed on read and never stored.
-- dbo.usp_CongregationAssignment_Manage (RC7):
--   1 = insert (DefaultNumber.One)    @MemberId, @AssignmentKind, the target columns of the kind (@HouseId, @WorkId, @ParishInstitutionId, @ParishId, @PlaceName, @PlaceCity,
--                                     @PlaceCountryId), @RoleId, @RoleNote, @IsTemporary, @ExpectedEndDate, @StartDate, @Notes, @CreatedBy. Result: new Id, or
--                                     0 the member is not a live member of a presence of the diocese and type,
--                                     -5 the target is not valid (columns of another kind, a house not a live house of the member's presence, an institution or a parish not of the
--                                        diocese, an unknown country),
--                                     -6 the role is not an active role of the kind (House roles for kind 1, Ministry roles otherwise) or the role Other (19) has no RoleNote,
--                                     -7 the dates are not in order (no StartDate, a temporary assignment without an ExpectedEndDate or with one before StartDate),
--                                     -9 kind 2 Congregation Work: refused until phase RC5 creates dbo.CongregationWork (a new version of this procedure then accepts it),
--                                     -98 the member already has a current residence (kind 1 without EndDate; UX_CongregationAssignment_CurrentResidence)
--   2 = update (Two)                  @Id, the same columns (the member never changes; an ended assignment keeps its EndDate), @UpdatedBy. Result: 1, 0, -5, -6, -7 (also a StartDate
--                                     after the EndDate of an ended row), -9, -98
--   3 = end (Three)                   @Id, @EndDate, @UpdatedBy. Result: 1 ended, 0 not found, -7 EndDate missing or before StartDate, -97 already ended
--   4 = delete (Four)                 @Id, @UpdatedBy. Result: 1 deleted (soft delete), 0 not found
--   5 = get by id (Five)              @Id: one row (the columns of action 6), or none
--   6 = get list (Six)                @PresenceId (every member of the presence) or @MemberId (one member's timeline); optional @AssignmentKind; @Status 1 Current (not ended),
--                                     2 Ending In 30 Days (not ended, ExpectedEndDate from today to today + 30), 3 Overdue (temporary, not ended, ExpectedEndDate before today),
--                                     4 Ended; search: prefix of the member's first or last name or of the place; sort: member (default), kind, place, role, startDate,
--                                     expectedEndDate, endDate, status (tie-breaker last name, first name, StartDate descending, Id). One page, then the total count. Every row
--                                     carries AssignmentStatus 1 Current, 2 Ending Soon, 3 Overdue, 4 Ended (for the status chip).
--   7 = target options (Seven)        @AssignmentKind, @PresenceId, @Search. Result 1 the targets (Id, Name, Detail): kind 1 the active houses of the presence; kind 3 the
--                                     institutions of the parishes of the diocese (name prefix, at most @PageSize, Detail the parish); kind 4 the parishes of the diocese (name prefix,
--                                     at most @PageSize, Detail the city); kinds 2, 5, 6 none. Result 2 the active roles of the kind (Id, Name). Result 3 the active countries
--                                     (Id, Name) for kind 6, none otherwise. A presence out of scope gives no target.
-- dbo.usp_CongregationAbsence_Manage (RC8; owner answer Q2: record only):
--   1 = insert (One)                  @MemberId, @AbsencePurposeId, @CountryId, @City, @HostInstitution, @AddressAbroad, @ContactPhone, @ContactEmail, @StartDate,
--                                     @ExpectedReturnDate, @ReturnDate, @Notes, @CreatedBy. Result: new Id, or 0 the member is not found, -5 the country is not an active country,
--                                     -6 the purpose is not an active purpose, -7 a return date before StartDate, -98 the absence overlaps another absence of the member
--   2 = update (Two)                  @Id, the same columns (the member never changes), @UpdatedBy. Result: 1, 0, -5, -6, -7, -98
--   3 = record return (Three)         @Id, @ReturnDate, @UpdatedBy. Result: 1, 0 not found, -7 ReturnDate missing or before StartDate, -97 already returned, -98 the return makes the
--                                     absence overlap a later one
--   4 = delete (Four)                 @Id, @UpdatedBy. Result: 1 deleted (soft delete), 0 not found
--   5 = get by id (Five)              @Id: one row (the columns of action 6), or none
--   6 = get list (Six)                @PresenceId or @MemberId; @Status 1 Planned (StartDate after today), 2 Away Now (started, not returned: Away or Overdue), 3 Overdue (not
--                                     returned, ExpectedReturnDate before today), 4 Returned; search: prefix of the member's first or last name, the city or the host institution;
--                                     sort: member (default), purpose, country, city, startDate, expectedReturnDate, returnDate, status (tie-breaker last name, first name,
--                                     StartDate descending, Id). One page, then the total count. Every row carries AbsenceStatus 1 Planned, 2 Away, 3 Overdue, 4 Returned and
--                                     IsAbroad (the country differs from dbo.Diocese.CountryId of the diocese).
--   7 = options (Seven)               result 1 the active purposes (Id, Name); result 2 the active countries (Id, Name); result 3 one row DioceseCountryId (the default country).
--                                     (Added while building RC4: the design lists 1 to 6; the dialog needs the purposes and the countries, which no endpoint of features 71 / 72
--                                     offered, RC1 open item 6.)
-- Overlap (absences): two live absences of one member overlap when each starts on or before the other's end; the end of an absence is its ReturnDate, else its
-- ExpectedReturnDate, else open (9999-12-31).
-- Depends on: 302_dbo_CongregationAssignment.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: PK_CongregationMember and UX_CongregationPresence / PK (scope), IX_CongregationMember_List (members of a presence), IX_CongregationAssignment_MemberId,
-- UX_CongregationAssignment_CurrentResidence, IX_CongregationAbsence_MemberId, IX_CongregationAbsence_Open, UX_CongregationHouse_PresenceId_Name (house options),
-- UX_Parish_DioceseId_Code (parishes of the diocese).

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
        IF @AssignmentKind = 2
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END

        IF NOT ((@AssignmentKind = 1 AND @HouseId IS NOT NULL AND @WorkId IS NULL AND @ParishInstitutionId IS NULL AND @ParishId IS NULL AND @PlaceName IS NULL AND @PlaceCity IS NULL AND @PlaceCountryId IS NULL)
             OR (@AssignmentKind = 3 AND @HouseId IS NULL AND @WorkId IS NULL AND @ParishInstitutionId IS NOT NULL AND @ParishId IS NULL AND @PlaceName IS NULL AND @PlaceCity IS NULL AND @PlaceCountryId IS NULL)
             OR (@AssignmentKind = 4 AND @HouseId IS NULL AND @WorkId IS NULL AND @ParishInstitutionId IS NULL AND @ParishId IS NOT NULL AND @PlaceName IS NULL AND @PlaceCity IS NULL AND @PlaceCountryId IS NULL)
             OR (@AssignmentKind = 5 AND @HouseId IS NULL AND @WorkId IS NULL AND @ParishInstitutionId IS NULL AND @ParishId IS NULL AND @PlaceName IS NOT NULL AND @PlaceCountryId IS NULL)
             OR (@AssignmentKind = 6 AND @HouseId IS NULL AND @WorkId IS NULL AND @ParishInstitutionId IS NULL AND @ParishId IS NULL AND @PlaceName IS NOT NULL))
           OR (@AssignmentKind = 1 AND NOT EXISTS (SELECT 1 FROM dbo.CongregationHouse WHERE Id = @HouseId AND PresenceId = @PresenceId AND IsDeleted = 0))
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
            Id         int           NOT NULL PRIMARY KEY,
            FirstName  nvarchar(100) NOT NULL,
            LastName   nvarchar(100) NOT NULL,
            TargetName nvarchar(500) NULL,
            RoleName   nvarchar(100) NOT NULL,
            RowStatus  tinyint       NOT NULL
        );

        -- The rows of one member or of the members of one presence are few: they are read once by the member indexes, then searched, sorted and paged.
        INSERT INTO @Rows (Id, FirstName, LastName, TargetName, RoleName, RowStatus)
        SELECT a.Id, ISNULL(COALESCE(rp.FirstName, u.FirstName), N''), ISNULL(COALESCE(rp.LastName, u.LastName), N''),
               CASE a.AssignmentKind WHEN 1 THEN h.Name WHEN 3 THEN i.Name WHEN 4 THEN pa.Name ELSE a.PlaceName END,
               r.Name,
               CASE WHEN a.EndDate IS NOT NULL THEN 4 WHEN a.ExpectedEndDate < @Today THEN 3 WHEN a.ExpectedEndDate <= DATEADD(DAY, 30, @Today) THEN 2 ELSE 1 END
        FROM dbo.CongregationMember AS m
        INNER JOIN dbo.CongregationAssignment AS a ON a.MemberId = m.Id AND a.IsDeleted = 0
        INNER JOIN dbo.CongregationRole AS r ON r.Id = a.RoleId
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        LEFT JOIN dbo.CongregationHouse AS h ON h.Id = a.HouseId
        LEFT JOIN Parish.Institution AS i ON i.Id = a.ParishInstitutionId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = a.ParishId
        WHERE m.IsDeleted = 0
          AND ((@ActionId = 5 AND a.Id = @Id AND m.Id = @MemberId)
            OR (@ActionId = 6 AND ((@MemberId IS NOT NULL AND m.Id = @MemberId) OR (@MemberId IS NULL AND m.PresenceId = @PresenceId))
                AND (@AssignmentKind IS NULL OR a.AssignmentKind = @AssignmentKind)
                AND (@Status IS NULL
                     OR (@Status = 1 AND a.EndDate IS NULL)
                     OR (@Status = 2 AND a.EndDate IS NULL AND a.ExpectedEndDate >= @Today AND a.ExpectedEndDate <= DATEADD(DAY, 30, @Today))
                     OR (@Status = 3 AND a.EndDate IS NULL AND a.IsTemporary = 1 AND a.ExpectedEndDate < @Today)
                     OR (@Status = 4 AND a.EndDate IS NOT NULL))));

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
               a.PlaceCountryId, co.Name AS PlaceCountryName, r.TargetName,
               CASE a.AssignmentKind WHEN 3 THEN ipa.Name WHEN 4 THEN pa.City WHEN 1 THEN h.City ELSE a.PlaceCity END AS TargetDetail,
               a.RoleId, r.RoleName, a.RoleNote, a.IsTemporary, a.ExpectedEndDate, a.StartDate, a.EndDate, a.Notes, r.RowStatus AS AssignmentStatus
        FROM @Page AS pg
        INNER JOIN @Rows AS r ON r.Id = pg.Id
        INNER JOIN dbo.CongregationAssignment AS a ON a.Id = pg.Id
        INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
        LEFT JOIN dbo.Country AS co ON co.Id = a.PlaceCountryId
        LEFT JOIN dbo.CongregationHouse AS h ON h.Id = a.HouseId
        LEFT JOIN Parish.Institution AS i ON i.Id = a.ParishInstitutionId
        LEFT JOIN dbo.Parish AS ipa ON ipa.Id = i.ParishId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = a.ParishId
        ORDER BY pg.RowNo;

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

CREATE OR ALTER PROCEDURE dbo.usp_CongregationAbsence_Manage
    @ActionId           int,
    @DioceseId          int,
    @CongregationType   tinyint,
    @Id                 int            = NULL,
    @PresenceId         int            = NULL,
    @MemberId           int            = NULL,
    @AbsencePurposeId   int            = NULL,
    @CountryId          int            = NULL,
    @City               nvarchar(100)  = NULL,
    @HostInstitution    nvarchar(200)  = NULL,
    @AddressAbroad      nvarchar(255)  = NULL,
    @ContactPhone       nvarchar(20)   = NULL,
    @ContactEmail       nvarchar(255)  = NULL,
    @StartDate          date           = NULL,
    @ExpectedReturnDate date           = NULL,
    @ReturnDate         date           = NULL,
    @Notes              nvarchar(1000) = NULL,
    @Status             tinyint        = NULL,
    @CreatedBy          int            = NULL,
    @UpdatedBy          int            = NULL,
    @PageNumber         int            = 1,
    @PageSize           int            = 10,
    @Search             nvarchar(100)  = NULL,
    @SortBy             nvarchar(50)   = NULL,
    @SortDescending     bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 7
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Open date = '9999-12-31';
    DECLARE @CurrentStartDate date, @CurrentExpectedReturnDate date, @CurrentReturnDate date;
    DECLARE @DioceseCountryId int = (SELECT CountryId FROM dbo.Diocese WHERE Id = @DioceseId);

    IF @ActionId IN (2, 3, 4, 5)
    BEGIN
        SELECT @MemberId = a.MemberId, @PresenceId = m.PresenceId, @CurrentStartDate = a.StartDate, @CurrentExpectedReturnDate = a.ExpectedReturnDate,
               @CurrentReturnDate = a.ReturnDate
        FROM dbo.CongregationAbsence AS a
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
    ELSE IF @ActionId = 6
    BEGIN
        IF NOT EXISTS (SELECT 1
                       FROM dbo.CongregationPresence AS p
                       INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
                       WHERE p.Id = @PresenceId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType)
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id;
            SELECT 0 AS TotalCount;
            RETURN;
        END
    END

    IF @ActionId IN (1, 2)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.AbsencePurpose WHERE Id = @AbsencePurposeId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @StartDate IS NULL OR @ExpectedReturnDate < @StartDate OR @ReturnDate < @StartDate
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END
    END
    ELSE IF @ActionId = 3
    BEGIN
        IF @CurrentReturnDate IS NOT NULL
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        IF @ReturnDate IS NULL OR @ReturnDate < @CurrentStartDate
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        SELECT @StartDate = @CurrentStartDate, @ExpectedReturnDate = @CurrentExpectedReturnDate;
    END

    -- No overlap with another live absence of the member (insert, update, record return).
    IF @ActionId IN (1, 2, 3)
       AND EXISTS (SELECT 1 FROM dbo.CongregationAbsence AS o
                   WHERE o.MemberId = @MemberId AND o.IsDeleted = 0 AND (@ActionId = 1 OR o.Id <> @Id)
                     AND o.StartDate <= COALESCE(@ReturnDate, @ExpectedReturnDate, @Open)
                     AND @StartDate <= COALESCE(o.ReturnDate, o.ExpectedReturnDate, @Open))
    BEGIN
        SELECT -98 AS Result;
        RETURN;
    END

    IF @ActionId = 1        -- insert
    BEGIN
        INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, HostInstitution, AddressAbroad, ContactPhone, ContactEmail, StartDate, ExpectedReturnDate,
                                             ReturnDate, Notes, CreatedBy)
        VALUES (@MemberId, @AbsencePurposeId, @CountryId, @City, @HostInstitution, @AddressAbroad, @ContactPhone, @ContactEmail, @StartDate, @ExpectedReturnDate, @ReturnDate, @Notes,
                @CreatedBy);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        UPDATE dbo.CongregationAbsence
        SET AbsencePurposeId = @AbsencePurposeId, CountryId = @CountryId, City = @City, HostInstitution = @HostInstitution, AddressAbroad = @AddressAbroad,
            ContactPhone = @ContactPhone, ContactEmail = @ContactEmail, StartDate = @StartDate, ExpectedReturnDate = @ExpectedReturnDate, ReturnDate = @ReturnDate, Notes = @Notes,
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND MemberId = @MemberId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 3   -- record return
    BEGIN
        UPDATE dbo.CongregationAbsence
        SET ReturnDate = @ReturnDate, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND MemberId = @MemberId AND IsDeleted = 0 AND ReturnDate IS NULL;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 4   -- delete
    BEGIN
        UPDATE dbo.CongregationAbsence
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND MemberId = @MemberId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId IN (5, 6)   -- get by id, or get list (one page, then the total count)
    BEGIN
        DECLARE @Rows TABLE
        (
            Id          int           NOT NULL PRIMARY KEY,
            FirstName   nvarchar(100) NOT NULL,
            LastName    nvarchar(100) NOT NULL,
            PurposeName nvarchar(100) NOT NULL,
            CountryName nvarchar(200) NOT NULL,
            RowStatus   tinyint       NOT NULL
        );

        INSERT INTO @Rows (Id, FirstName, LastName, PurposeName, CountryName, RowStatus)
        SELECT a.Id, ISNULL(COALESCE(rp.FirstName, u.FirstName), N''), ISNULL(COALESCE(rp.LastName, u.LastName), N''), pu.Name, co.Name,
               CASE WHEN a.ReturnDate IS NOT NULL THEN 4 WHEN a.StartDate > @Today THEN 1 WHEN a.ExpectedReturnDate < @Today THEN 3 ELSE 2 END
        FROM dbo.CongregationMember AS m
        INNER JOIN dbo.CongregationAbsence AS a ON a.MemberId = m.Id AND a.IsDeleted = 0
        INNER JOIN dbo.AbsencePurpose AS pu ON pu.Id = a.AbsencePurposeId
        INNER JOIN dbo.Country AS co ON co.Id = a.CountryId
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE m.IsDeleted = 0
          AND ((@ActionId = 5 AND a.Id = @Id AND m.Id = @MemberId)
            OR (@ActionId = 6 AND ((@MemberId IS NOT NULL AND m.Id = @MemberId) OR (@MemberId IS NULL AND m.PresenceId = @PresenceId))
                AND (@Status IS NULL
                     OR (@Status = 1 AND a.ReturnDate IS NULL AND a.StartDate > @Today)
                     OR (@Status = 2 AND a.ReturnDate IS NULL AND a.StartDate <= @Today)
                     OR (@Status = 3 AND a.ReturnDate IS NULL AND a.StartDate <= @Today AND a.ExpectedReturnDate < @Today)
                     OR (@Status = 4 AND a.ReturnDate IS NOT NULL))
                AND (@Search IS NULL OR rp.FirstName LIKE @Search + N'%' OR rp.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%'
                     OR a.City LIKE @Search + N'%' OR a.HostInstitution LIKE @Search + N'%')));

        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM @Rows AS r
        INNER JOIN dbo.CongregationAbsence AS a ON a.Id = r.Id
        ORDER BY CASE WHEN @SortBy = N'purpose' AND @SortDescending = 0 THEN r.PurposeName END ASC,
                 CASE WHEN @SortBy = N'purpose' AND @SortDescending = 1 THEN r.PurposeName END DESC,
                 CASE WHEN @SortBy = N'country' AND @SortDescending = 0 THEN r.CountryName END ASC,
                 CASE WHEN @SortBy = N'country' AND @SortDescending = 1 THEN r.CountryName END DESC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN a.City END ASC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN a.City END DESC,
                 CASE WHEN @SortBy = N'startDate' AND @SortDescending = 0 THEN a.StartDate END ASC,
                 CASE WHEN @SortBy = N'startDate' AND @SortDescending = 1 THEN a.StartDate END DESC,
                 CASE WHEN @SortBy = N'expectedReturnDate' AND @SortDescending = 0 THEN a.ExpectedReturnDate END ASC,
                 CASE WHEN @SortBy = N'expectedReturnDate' AND @SortDescending = 1 THEN a.ExpectedReturnDate END DESC,
                 CASE WHEN @SortBy = N'returnDate' AND @SortDescending = 0 THEN a.ReturnDate END ASC,
                 CASE WHEN @SortBy = N'returnDate' AND @SortDescending = 1 THEN a.ReturnDate END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.RowStatus END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.RowStatus END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'member') NOT IN (N'purpose', N'country', N'city', N'startDate', N'expectedReturnDate', N'returnDate', N'status') THEN r.LastName END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'member') NOT IN (N'purpose', N'country', N'city', N'startDate', N'expectedReturnDate', N'returnDate', N'status') THEN r.FirstName END DESC,
                 r.LastName ASC, r.FirstName ASC, a.StartDate DESC, r.Id ASC
        OFFSET (CASE WHEN @ActionId = 5 THEN 0 ELSE (@PageNumber - 1) * @PageSize END) ROWS FETCH NEXT (CASE WHEN @ActionId = 5 THEN 1 ELSE @PageSize END) ROWS ONLY;

        SELECT a.Id, a.MemberId, m.PresenceId, r.FirstName, r.LastName, a.AbsencePurposeId, r.PurposeName AS AbsencePurposeName, a.CountryId, r.CountryName, a.City,
               a.HostInstitution, a.AddressAbroad, a.ContactPhone, a.ContactEmail, a.StartDate, a.ExpectedReturnDate, a.ReturnDate, a.Notes, r.RowStatus AS AbsenceStatus,
               CAST(CASE WHEN @DioceseCountryId IS NOT NULL AND a.CountryId <> @DioceseCountryId THEN 1 ELSE 0 END AS bit) AS IsAbroad
        FROM @Page AS pg
        INNER JOIN @Rows AS r ON r.Id = pg.Id
        INNER JOIN dbo.CongregationAbsence AS a ON a.Id = pg.Id
        INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
        ORDER BY pg.RowNo;

        IF @ActionId = 6
            SELECT COUNT(1) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 7   -- options: the purposes, the countries and the diocese's country
    BEGIN
        SELECT Id, Name FROM dbo.AbsencePurpose WHERE IsActive = 1 ORDER BY Id;

        SELECT Id, Name FROM dbo.Country WHERE IsActive = 1 ORDER BY Name, Id;

        SELECT @DioceseCountryId AS DioceseCountryId;
    END
END
GO
