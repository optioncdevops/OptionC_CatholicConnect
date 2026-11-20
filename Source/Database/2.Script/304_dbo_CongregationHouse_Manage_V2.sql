-- Religious Congregations, phase RC4: dbo.usp_CongregationHouse_Manage version 2 (version 1 is in 150_dbo_CongregationHouse_Manage.sql, applied, not edited; its header
-- describes every action, parameter and result code). Changes from version 1 (parameters, the other actions, sorts and codes unchanged):
--   3 = delete (Three)                Result: 1 deleted (soft delete), 0 not found, -4 the house has current residents (a live member with an open Residence assignment, kind 1,
--                                     to the house; README 5.4). Ended residences (history) do not block the delete; their rows keep the HouseId.
--   5 = get list (Five)               each row also carries LocalSuperiorName (the member of the latest open Residence assignment with role 1 Local Superior, or null) and
--                                     ResidentCount (the open Residence assignments of live members), computed for the page rows only.
-- Depends on: 150_dbo_CongregationHouse_Manage.sql, 302_dbo_CongregationAssignment.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of version 1, plus IX_CongregationAssignment_HouseId (the refusal, the resident count, the local superior).

CREATE OR ALTER PROCEDURE dbo.usp_CongregationHouse_Manage
    @ActionId         int,
    @DioceseId        int,
    @CongregationType tinyint,
    @Id               int            = NULL,
    @PresenceId       int            = NULL,
    @Name             nvarchar(200)  = NULL,
    @HouseTypeId      int            = NULL,
    @ParishId         int            = NULL,
    @BishopConsentOn  date           = NULL,
    @EstablishedOn    date           = NULL,
    @ClosedOn         date           = NULL,
    @AddressLine1     nvarchar(255)  = NULL,
    @AddressLine2     nvarchar(255)  = NULL,
    @City             nvarchar(100)  = NULL,
    @StateId          int            = NULL,
    @ZipCode          nvarchar(10)   = NULL,
    @CountryId        int            = NULL,
    @Phone            nvarchar(20)   = NULL,
    @Email            nvarchar(255)  = NULL,
    @Notes            nvarchar(1000) = NULL,
    @IsActive         bit            = NULL,
    @CreatedBy        int            = NULL,
    @UpdatedBy        int            = NULL,
    @PageNumber       int            = 1,
    @PageSize         int            = 10,
    @Search           nvarchar(100)  = NULL,
    @SortBy           nvarchar(50)   = NULL,
    @SortDescending   bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The row of an update, delete or get must belong to a live presence of the diocese and type; its presence is taken from the row.
    IF @ActionId IN (2, 3, 4)
    BEGIN
        SELECT @PresenceId = h.PresenceId
        FROM dbo.CongregationHouse AS h
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = h.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE h.Id = @Id AND h.IsDeleted = 0 AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;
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

    IF @ActionId IN (1, 2)
    BEGIN
        IF @ParishId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.CongregationHouseType WHERE Id = @HouseTypeId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @ClosedOn IS NOT NULL AND @EstablishedOn IS NOT NULL AND @ClosedOn < @EstablishedOn
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.CongregationHouse WHERE PresenceId = @PresenceId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, ParishId, BishopConsentOn, EstablishedOn, ClosedOn, AddressLine1, AddressLine2, City, StateId, ZipCode,
                                               CountryId, Phone, Email, Notes, IsActive, CreatedBy)
            VALUES (@PresenceId, @Name, @HouseTypeId, @ParishId, @BishopConsentOn, @EstablishedOn, @ClosedOn, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId,
                    @Phone, @Email, @Notes, ISNULL(@IsActive, 1), @CreatedBy);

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
        BEGIN TRY
            UPDATE dbo.CongregationHouse
            SET Name = @Name, HouseTypeId = @HouseTypeId, ParishId = @ParishId, BishopConsentOn = @BishopConsentOn, EstablishedOn = @EstablishedOn, ClosedOn = @ClosedOn,
                AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Phone = @Phone,
                Email = @Email, Notes = @Notes, IsActive = ISNULL(@IsActive, 1), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND PresenceId = @PresenceId AND IsDeleted = 0;

            SELECT @@ROWCOUNT AS Result;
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
    ELSE IF @ActionId = 3   -- delete: refused while the house has current residents (version 2)
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS a
                   INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
                   WHERE a.HouseId = @Id AND a.AssignmentKind = 1 AND a.EndDate IS NULL AND a.IsDeleted = 0 AND m.IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE dbo.CongregationHouse
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND PresenceId = @PresenceId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT h.Id, h.PresenceId, h.Name, h.HouseTypeId, t.Name AS HouseTypeName, h.ParishId, pa.Name AS ParishName, h.City, h.EstablishedOn, h.ClosedOn, h.IsActive,
               h.BishopConsentOn, h.AddressLine1, h.AddressLine2, h.StateId, s.Name AS StateName, h.ZipCode, h.CountryId, co.Name AS CountryName, h.Phone, h.Email, h.Notes
        FROM dbo.CongregationHouse AS h
        INNER JOIN dbo.CongregationHouseType AS t ON t.Id = h.HouseTypeId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = h.ParishId
        LEFT JOIN dbo.State AS s ON s.Id = h.StateId
        LEFT JOIN dbo.Country AS co ON co.Id = h.CountryId
        WHERE h.Id = @Id AND h.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT h.Id
        FROM dbo.CongregationHouse AS h
        INNER JOIN dbo.CongregationHouseType AS t ON t.Id = h.HouseTypeId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = h.ParishId
        WHERE h.PresenceId = @PresenceId AND h.IsDeleted = 0
          AND (@IsActive IS NULL OR h.IsActive = @IsActive)
          AND (@Search IS NULL OR h.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN t.Name END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN t.Name END DESC,
                 CASE WHEN @SortBy = N'parish' AND @SortDescending = 0 THEN pa.Name END ASC,
                 CASE WHEN @SortBy = N'parish' AND @SortDescending = 1 THEN pa.Name END DESC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN h.City END ASC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN h.City END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN h.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN h.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'active' AND @SortDescending = 0 THEN h.IsActive END ASC,
                 CASE WHEN @SortBy = N'active' AND @SortDescending = 1 THEN h.IsActive END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'type', N'parish', N'city', N'establishedOn', N'active') THEN h.Name END DESC,
                 h.Name ASC, h.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT h.Id, h.PresenceId, h.Name, h.HouseTypeId, t.Name AS HouseTypeName, h.ParishId, pa.Name AS ParishName, h.City, h.EstablishedOn, h.ClosedOn, h.IsActive,
               ls.LocalSuperiorName,
               (SELECT COUNT(1) FROM dbo.CongregationAssignment AS a INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
                WHERE a.HouseId = h.Id AND a.AssignmentKind = 1 AND a.EndDate IS NULL AND a.IsDeleted = 0 AND m.IsDeleted = 0) AS ResidentCount
        FROM @Page AS pg
        INNER JOIN dbo.CongregationHouse AS h ON h.Id = pg.Id
        INNER JOIN dbo.CongregationHouseType AS t ON t.Id = h.HouseTypeId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = h.ParishId
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(CONCAT(COALESCE(rp.FirstName, u.FirstName), N' ', COALESCE(rp.LastName, u.LastName)))) AS LocalSuperiorName
                     FROM dbo.CongregationAssignment AS a
                     INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId AND m.IsDeleted = 0
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                     WHERE a.HouseId = h.Id AND a.AssignmentKind = 1 AND a.RoleId = 1 AND a.EndDate IS NULL AND a.IsDeleted = 0
                     ORDER BY a.StartDate DESC, a.Id DESC) AS ls
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.CongregationHouse AS h
        WHERE h.PresenceId = @PresenceId AND h.IsDeleted = 0
          AND (@IsActive IS NULL OR h.IsActive = @IsActive)
          AND (@Search IS NULL OR h.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- options: the house types, then the active houses of the presence
    BEGIN
        SELECT Id, Name FROM dbo.CongregationHouseType WHERE IsActive = 1 ORDER BY Id;

        SELECT h.Id, h.Name
        FROM dbo.CongregationHouse AS h
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = h.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE h.PresenceId = @PresenceId AND h.IsDeleted = 0 AND h.IsActive = 1
          AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType
        ORDER BY h.Name, h.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
