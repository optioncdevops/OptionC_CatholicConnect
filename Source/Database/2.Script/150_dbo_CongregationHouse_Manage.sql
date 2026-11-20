-- Religious Congregations, phase RC1 (README 5.3, 5.4, decisions RC3, RC13): the procedures of the houses, the parish links and the documents of a congregation present in a
-- diocese. Caller: the Diocese API through DPCommon. Every action takes @DioceseId and @CongregationType from the server: a presence (or a row of a presence) of another diocese
-- or of the other type answers "not found" (0, or no row). @ActionId runs in ascending order with no gaps; an unknown value ends in THROW.
-- dbo.usp_CongregationHouse_Manage:
--   1 = insert (DefaultNumber.One)    @PresenceId, the house columns, @CreatedBy. Result: new Id, or 0 the presence is not found, -5 the parish is not a live parish of the diocese,
--                                     -6 the house type is not an active type, -7 ClosedOn before EstablishedOn, -99 a live house of the presence has the name
--   2 = update (Two)                  @Id, the house columns (the presence never changes), @UpdatedBy. Result: 1 updated, 0 not found, -5, -6, -7, -99 as above
--   3 = delete (Three)                @Id, @UpdatedBy. Result: 1 deleted (soft delete), 0 not found. The refusal for a house with current residents comes with the assignments
--                                     (phase RC4); the documents of the house keep their row (HouseId stays, the house is shown as deleted by its absence from the options).
--   4 = get by id (Four)              @Id: one row with the type, parish, state and country names, or none
--   5 = get list (Five)               @PresenceId, optional @IsActive; search: prefix of the name; sort: name (default), type, parish, city, establishedOn, active. One page, then
--                                     the total count. The Local Superior and Residents columns come with the assignments (phase RC4).
--   6 = options (Six)                 result 1: the active house types (Id, Name); result 2: the active houses of @PresenceId (Id, Name), none when the presence is not in scope
-- dbo.usp_CongregationParish_Manage (RC13):
--   1 = insert (One)                  @PresenceId, @ParishId, @LinkKind, @StartedOn, @AgreementValidTo, @Notes, @CreatedBy. Result: new Id, or 0 the presence is not found, -5 the
--                                     parish is not a live parish of the diocese, -7 a date before StartedOn (or an agreement date on a Serves In link), -8 Entrusted on a women's
--                                     congregation, -98 the parish is already entrusted to a congregation (open Entrusted link), -99 the presence already has an open link to the parish
--   2 = update (Two)                  @Id, @LinkKind, @StartedOn, @AgreementValidTo, @Notes, @UpdatedBy (the presence and the parish never change). Result: 1, 0, -7, -8, -98
--   3 = end (Three)                   @Id, @EndedOn, @UpdatedBy. Result: 1 ended, 0 not found, -7 EndedOn before StartedOn, -97 the link has already ended
--   4 = delete (Four)                 @Id, @UpdatedBy. Result: 1 deleted (soft delete), 0 not found
--   5 = get list (Five)               @PresenceId, optional @LinkKind and @Status (1 current = not ended, 2 ended); search: prefix of the parish name; sort: parish (default),
--                                     linkKind, startedOn, agreementValidTo, endedOn. One page (every column the edit dialog needs), then the total count
--   6 = parish options (Six)          the live parishes of the diocese whose name starts with @Search, at most @PageSize rows (Id, Name, City); with @PresenceId (in scope) the
--                                     parishes that presence already links with an open link are left out; with a @PresenceId out of scope no row
-- dbo.usp_CongregationDocument_Manage:
--   1 = insert (One)                  @PresenceId, @HouseId, @DocumentTypeId, @Title, @DocumentDate, @ValidTo, @FileName, @OriginalFileName, @ContentType, @SizeBytes, @CreatedBy.
--                                     Result: new Id, or 0 the presence is not found, -5 the house is not a live house of the presence, -6 the document type is not an active type,
--                                     -7 ValidTo before DocumentDate
--   2 = delete (Two)                  @Id, @UpdatedBy. Result row: Result (1 deleted (soft delete), 0 not found), FileName (the stored file the caller removes)
--   3 = get by id (Three)             @Id: one row with the stored file name, the client's file name and the content type, or none
--   4 = get list (Four)               @PresenceId, optional @DocumentTypeId; search: prefix of the title; sort: title (default), type, documentDate, validTo. One page, then the count
--   5 = type options (Five)           the active document types (Id, Name). (Added while building RC1: the design lists actions 1 to 4; the upload dialog needs the types.)
-- Depends on: 149_dbo_CongregationHouse.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: UX_CongregationPresence_DioceseId_CongregationId / PK (scope), UX_CongregationHouse_PresenceId_Name (duplicate name, list, options),
-- UX_CongregationParish_Open, UX_CongregationParish_Entrusted (refusals), IX_CongregationParish_PresenceId (list), UX_Parish_DioceseId_Code (parish of the diocese, options),
-- IX_CongregationDocument_PresenceId (list).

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
    ELSE IF @ActionId = 3   -- delete
    BEGIN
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

        SELECT h.Id, h.PresenceId, h.Name, h.HouseTypeId, t.Name AS HouseTypeName, h.ParishId, pa.Name AS ParishName, h.City, h.EstablishedOn, h.ClosedOn, h.IsActive
        FROM @Page AS pg
        INNER JOIN dbo.CongregationHouse AS h ON h.Id = pg.Id
        INNER JOIN dbo.CongregationHouseType AS t ON t.Id = h.HouseTypeId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = h.ParishId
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

CREATE OR ALTER PROCEDURE dbo.usp_CongregationParish_Manage
    @ActionId         int,
    @DioceseId        int,
    @CongregationType tinyint,
    @Id               int            = NULL,
    @PresenceId       int            = NULL,
    @ParishId         int            = NULL,
    @LinkKind         tinyint        = NULL,
    @StartedOn        date           = NULL,
    @AgreementValidTo date           = NULL,
    @EndedOn          date           = NULL,
    @Notes            nvarchar(1000) = NULL,
    @Status           tinyint        = NULL,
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

    DECLARE @CurrentStartedOn date, @CurrentEndedOn date, @CurrentParishId int;

    IF @ActionId IN (2, 3, 4)
    BEGIN
        SELECT @PresenceId = l.PresenceId, @CurrentStartedOn = l.StartedOn, @CurrentEndedOn = l.EndedOn, @CurrentParishId = l.ParishId
        FROM dbo.CongregationParish AS l
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = l.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE l.Id = @Id AND l.IsDeleted = 0 AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;
        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result;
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
        IF @ActionId = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @LinkKind = 2 AND @CongregationType <> 1
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        IF @StartedOn IS NULL OR (@AgreementValidTo IS NOT NULL AND (@LinkKind <> 2 OR @AgreementValidTo < @StartedOn))
           OR (@ActionId = 2 AND @CurrentEndedOn IS NOT NULL AND @CurrentEndedOn < @StartedOn)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF @ActionId = 1 AND EXISTS (SELECT 1 FROM dbo.CongregationParish WHERE PresenceId = @PresenceId AND ParishId = @ParishId AND EndedOn IS NULL AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF @LinkKind = 2 AND (@ActionId = 1 OR @CurrentEndedOn IS NULL)
           AND EXISTS (SELECT 1 FROM dbo.CongregationParish
                       WHERE ParishId = ISNULL(@CurrentParishId, @ParishId) AND LinkKind = 2 AND EndedOn IS NULL AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn, AgreementValidTo, EndedOn, Notes, CreatedBy)
            VALUES (@PresenceId, @ParishId, @LinkKind, @StartedOn, @AgreementValidTo, NULL, @Notes, @CreatedBy);

            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT CASE WHEN @LinkKind = 2 AND EXISTS (SELECT 1 FROM dbo.CongregationParish WHERE ParishId = @ParishId AND LinkKind = 2 AND EndedOn IS NULL AND IsDeleted = 0)
                            THEN -98 ELSE -99 END AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            UPDATE dbo.CongregationParish
            SET LinkKind = @LinkKind, StartedOn = @StartedOn, AgreementValidTo = @AgreementValidTo, Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND PresenceId = @PresenceId AND IsDeleted = 0;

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
        IF @CurrentEndedOn IS NOT NULL
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        IF @EndedOn IS NULL OR @EndedOn < @CurrentStartedOn
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE dbo.CongregationParish
        SET EndedOn = @EndedOn, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND PresenceId = @PresenceId AND IsDeleted = 0 AND EndedOn IS NULL;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 4   -- delete
    BEGIN
        UPDATE dbo.CongregationParish
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND PresenceId = @PresenceId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT l.Id
        FROM dbo.CongregationParish AS l
        INNER JOIN dbo.Parish AS pa ON pa.Id = l.ParishId
        WHERE l.PresenceId = @PresenceId AND l.IsDeleted = 0
          AND (@LinkKind IS NULL OR l.LinkKind = @LinkKind)
          AND (@Status IS NULL OR (@Status = 1 AND l.EndedOn IS NULL) OR (@Status = 2 AND l.EndedOn IS NOT NULL))
          AND (@Search IS NULL OR pa.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'linkKind' AND @SortDescending = 0 THEN l.LinkKind END ASC,
                 CASE WHEN @SortBy = N'linkKind' AND @SortDescending = 1 THEN l.LinkKind END DESC,
                 CASE WHEN @SortBy = N'startedOn' AND @SortDescending = 0 THEN l.StartedOn END ASC,
                 CASE WHEN @SortBy = N'startedOn' AND @SortDescending = 1 THEN l.StartedOn END DESC,
                 CASE WHEN @SortBy = N'agreementValidTo' AND @SortDescending = 0 THEN l.AgreementValidTo END ASC,
                 CASE WHEN @SortBy = N'agreementValidTo' AND @SortDescending = 1 THEN l.AgreementValidTo END DESC,
                 CASE WHEN @SortBy = N'endedOn' AND @SortDescending = 0 THEN l.EndedOn END ASC,
                 CASE WHEN @SortBy = N'endedOn' AND @SortDescending = 1 THEN l.EndedOn END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'parish') NOT IN (N'linkKind', N'startedOn', N'agreementValidTo', N'endedOn') THEN pa.Name END DESC,
                 pa.Name ASC, l.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT l.Id, l.PresenceId, l.ParishId, pa.Name AS ParishName, pa.City AS ParishCity, l.LinkKind, l.StartedOn, l.AgreementValidTo, l.EndedOn, l.Notes
        FROM @Page AS pg
        INNER JOIN dbo.CongregationParish AS l ON l.Id = pg.Id
        INNER JOIN dbo.Parish AS pa ON pa.Id = l.ParishId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.CongregationParish AS l
        INNER JOIN dbo.Parish AS pa ON pa.Id = l.ParishId
        WHERE l.PresenceId = @PresenceId AND l.IsDeleted = 0
          AND (@LinkKind IS NULL OR l.LinkKind = @LinkKind)
          AND (@Status IS NULL OR (@Status = 1 AND l.EndedOn IS NULL) OR (@Status = 2 AND l.EndedOn IS NOT NULL))
          AND (@Search IS NULL OR pa.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- parish options of the diocese (not yet linked by the presence when it is given)
    BEGIN
        IF @PresenceId IS NOT NULL AND NOT EXISTS (SELECT 1
                                                  FROM dbo.CongregationPresence AS p
                                                  INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
                                                  WHERE p.Id = @PresenceId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType)
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(500)) AS Name, CAST(NULL AS nvarchar(100)) AS City;
            RETURN;
        END

        SELECT TOP (@PageSize) pa.Id, pa.Name, pa.City
        FROM dbo.Parish AS pa
        WHERE pa.DioceseId = @DioceseId AND pa.IsDeleted = 0
          AND (@Search IS NULL OR pa.Name LIKE @Search + N'%')
          AND (@PresenceId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.CongregationParish AS l
                                                  WHERE l.PresenceId = @PresenceId AND l.ParishId = pa.Id AND l.EndedOn IS NULL AND l.IsDeleted = 0))
        ORDER BY pa.Name, pa.Id
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_CongregationDocument_Manage
    @ActionId         int,
    @DioceseId        int,
    @CongregationType tinyint,
    @Id               int           = NULL,
    @PresenceId       int           = NULL,
    @HouseId          int           = NULL,
    @DocumentTypeId   int           = NULL,
    @Title            nvarchar(200) = NULL,
    @DocumentDate     date          = NULL,
    @ValidTo          date          = NULL,
    @FileName         nvarchar(255) = NULL,
    @OriginalFileName nvarchar(255) = NULL,
    @ContentType      nvarchar(100) = NULL,
    @SizeBytes        int           = NULL,
    @CreatedBy        int           = NULL,
    @UpdatedBy        int           = NULL,
    @PageNumber       int           = 1,
    @PageSize         int           = 10,
    @Search           nvarchar(100) = NULL,
    @SortBy           nvarchar(50)  = NULL,
    @SortDescending   bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @StoredFileName nvarchar(255);

    IF @ActionId IN (2, 3)
    BEGIN
        SELECT @PresenceId = d.PresenceId, @StoredFileName = d.FileName
        FROM dbo.CongregationDocument AS d
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = d.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE d.Id = @Id AND d.IsDeleted = 0 AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;
        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId = 2
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            ELSE
                SELECT TOP (0) CAST(0 AS int) AS Id;
            RETURN;
        END
    END
    ELSE IF @ActionId IN (1, 4)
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

    IF @ActionId = 1        -- insert
    BEGIN
        IF @HouseId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.CongregationHouse WHERE Id = @HouseId AND PresenceId = @PresenceId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.CongregationDocumentType WHERE Id = @DocumentTypeId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @ValidTo IS NOT NULL AND @DocumentDate IS NOT NULL AND @ValidTo < @DocumentDate
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        INSERT INTO dbo.CongregationDocument (PresenceId, HouseId, DocumentTypeId, Title, DocumentDate, ValidTo, FileName, OriginalFileName, ContentType, SizeBytes, CreatedBy)
        VALUES (@PresenceId, @HouseId, @DocumentTypeId, @Title, @DocumentDate, @ValidTo, @FileName, @OriginalFileName, @ContentType, @SizeBytes, @CreatedBy);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
    END
    ELSE IF @ActionId = 2   -- delete: the caller removes the stored file
    BEGIN
        UPDATE dbo.CongregationDocument
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND PresenceId = @PresenceId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result, @StoredFileName AS FileName;
    END
    ELSE IF @ActionId = 3   -- get by id (the download)
    BEGIN
        SELECT d.Id, d.PresenceId, d.Title, d.FileName, d.OriginalFileName, d.ContentType
        FROM dbo.CongregationDocument AS d
        WHERE d.Id = @Id AND d.IsDeleted = 0;
    END
    ELSE IF @ActionId = 4   -- get list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT d.Id
        FROM dbo.CongregationDocument AS d
        INNER JOIN dbo.CongregationDocumentType AS t ON t.Id = d.DocumentTypeId
        WHERE d.PresenceId = @PresenceId AND d.IsDeleted = 0
          AND (@DocumentTypeId IS NULL OR d.DocumentTypeId = @DocumentTypeId)
          AND (@Search IS NULL OR d.Title LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN t.Name END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN t.Name END DESC,
                 CASE WHEN @SortBy = N'documentDate' AND @SortDescending = 0 THEN d.DocumentDate END ASC,
                 CASE WHEN @SortBy = N'documentDate' AND @SortDescending = 1 THEN d.DocumentDate END DESC,
                 CASE WHEN @SortBy = N'validTo' AND @SortDescending = 0 THEN d.ValidTo END ASC,
                 CASE WHEN @SortBy = N'validTo' AND @SortDescending = 1 THEN d.ValidTo END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'title') NOT IN (N'type', N'documentDate', N'validTo') THEN d.Title END DESC,
                 d.Title ASC, d.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT d.Id, d.PresenceId, d.HouseId, h.Name AS HouseName, d.DocumentTypeId, t.Name AS DocumentTypeName, d.Title, d.DocumentDate, d.ValidTo, d.OriginalFileName,
               d.ContentType, d.SizeBytes
        FROM @Page AS pg
        INNER JOIN dbo.CongregationDocument AS d ON d.Id = pg.Id
        INNER JOIN dbo.CongregationDocumentType AS t ON t.Id = d.DocumentTypeId
        LEFT JOIN dbo.CongregationHouse AS h ON h.Id = d.HouseId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.CongregationDocument AS d
        WHERE d.PresenceId = @PresenceId AND d.IsDeleted = 0
          AND (@DocumentTypeId IS NULL OR d.DocumentTypeId = @DocumentTypeId)
          AND (@Search IS NULL OR d.Title LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 5   -- document type options
    BEGIN
        SELECT Id, Name FROM dbo.CongregationDocumentType WHERE IsActive = 1 ORDER BY Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
