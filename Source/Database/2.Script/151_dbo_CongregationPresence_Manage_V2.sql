-- Religious Congregations, phase RC1: dbo.usp_CongregationPresence_Manage version 2 (version 1 is in 144_dbo_CongregationRequest_Manage.sql, applied, not edited).
-- Changes from version 1 (actions, parameters and the other codes unchanged):
--   3 = delete (Three)                Result: 1 deleted (soft delete), 0 not found, -4 the presence has live houses, parish links (current or ended) or documents (script 149).
--                                     The refusal for members comes with dbo.CongregationMember (phase RC2), for works with dbo.CongregationWork (phase RC5).
--   4 = get by id (Four)              the presence row of version 1 plus the read-only master card: CanonicalRight, InstituteForm, IsClerical, HomeDioceseName, Founder,
--                                     FoundedPlace, FoundedYear, Charism, FeastDay, GeneralateAddress, GeneralateCity, GeneralateCountryName, Website (of the master), and the
--                                     live house, parish link and document counts of the presence.
--   5 = get list (Five)               each row also carries HouseCount (the live houses of the presence, counted for the page rows only); the sorts are unchanged.
-- The other actions (1 insert, 2 update, 6 options, 7 master options, 8 province options) are the text of version 1.
-- Depends on: 144_dbo_CongregationRequest_Manage.sql, 149_dbo_CongregationHouse.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of version 1, plus UX_CongregationHouse_PresenceId_Name, IX_CongregationParish_PresenceId, IX_CongregationDocument_PresenceId (the delete refusal and
-- the counts).

CREATE OR ALTER PROCEDURE dbo.usp_CongregationPresence_Manage
    @ActionId          int,
    @DioceseId         int,
    @CongregationType  tinyint,
    @Id                int           = NULL,
    @CongregationId    int           = NULL,
    @ProvinceId        int           = NULL,
    @ArrivedOn         date          = NULL,
    @Status            tinyint       = NULL,
    @WithdrawnOn       date          = NULL,
    @AgreementSignedOn date          = NULL,
    @AgreementValidTo  date          = NULL,
    @ContactName       nvarchar(150) = NULL,
    @ContactEmail      nvarchar(255) = NULL,
    @ContactPhone      nvarchar(20)  = NULL,
    @Notes             nvarchar(max) = NULL,
    @CreatedBy         int           = NULL,
    @UpdatedBy         int           = NULL,
    @PageNumber        int           = 1,
    @PageSize          int           = 10,
    @Search            nvarchar(100) = NULL,
    @SortBy            nvarchar(50)  = NULL,
    @SortDescending    bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @ActionId = 2
        BEGIN
            SELECT @CongregationId = p.CongregationId
            FROM dbo.CongregationPresence AS p
            INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
            WHERE p.Id = @Id AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;
            IF @@ROWCOUNT = 0
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END

            IF ISNULL(@Status, 1) = 2 AND @WithdrawnOn IS NULL
            BEGIN
                SELECT -7 AS Result;
                RETURN;
            END
        END
        ELSE
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.Congregation WHERE Id = @CongregationId AND CongregationType = @CongregationType AND IsActive = 1 AND IsDeleted = 0)
            BEGIN
                SELECT -5 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.CongregationPresence WHERE DioceseId = @DioceseId AND CongregationId = @CongregationId AND IsDeleted = 0)
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END
        END

        IF @ProvinceId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.CongregationProvince WHERE Id = @ProvinceId AND CongregationId = @CongregationId AND IsDeleted = 0)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId, ArrivedOn, Status, WithdrawnOn, AgreementSignedOn, AgreementValidTo, ContactName, ContactEmail,
                                                  ContactPhone, Notes, CreatedBy)
            VALUES (@DioceseId, @CongregationId, @ProvinceId, @ArrivedOn, 1, NULL, @AgreementSignedOn, @AgreementValidTo, @ContactName, @ContactEmail, @ContactPhone, @Notes, @CreatedBy);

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
        UPDATE dbo.CongregationPresence
        SET ProvinceId = @ProvinceId, ArrivedOn = @ArrivedOn, Status = ISNULL(@Status, 1), WithdrawnOn = CASE WHEN ISNULL(@Status, 1) = 2 THEN @WithdrawnOn END,
            AgreementSignedOn = @AgreementSignedOn, AgreementValidTo = @AgreementValidTo, ContactName = @ContactName, ContactEmail = @ContactEmail, ContactPhone = @ContactPhone,
            Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 3   -- delete: refused while the presence has live houses, parish links or documents
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.CongregationHouse WHERE PresenceId = @Id AND IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM dbo.CongregationParish WHERE PresenceId = @Id AND IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM dbo.CongregationDocument WHERE PresenceId = @Id AND IsDeleted = 0)
        BEGIN
            -- Only a presence of the caller's diocese and type is reported in use; any other answers not found, as before.
            SELECT CASE WHEN EXISTS (SELECT 1
                                     FROM dbo.CongregationPresence AS p
                                     INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
                                     WHERE p.Id = @Id AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType)
                        THEN -4 ELSE 0 END AS Result;
            RETURN;
        END

        UPDATE p
        SET p.IsDeleted = 1, p.UpdatedBy = @UpdatedBy, p.UpdatedAt = SYSUTCDATETIME()
        FROM dbo.CongregationPresence AS p
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE p.Id = @Id AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT p.Id, p.CongregationId, c.Name AS CongregationName, c.Abbreviation, c.CongregationType, p.ProvinceId, v.Name AS ProvinceName, p.ArrivedOn, p.Status, p.WithdrawnOn,
               p.AgreementSignedOn, p.AgreementValidTo, p.ContactName, p.ContactEmail, p.ContactPhone, p.Notes,
               c.CanonicalRight, c.InstituteForm, c.IsClerical, hd.Name AS HomeDioceseName, c.Founder, c.FoundedPlace, c.FoundedYear, c.Charism, c.FeastDay,
               c.GeneralateAddress, c.GeneralateCity, gc.Name AS GeneralateCountryName, c.Website,
               (SELECT COUNT(1) FROM dbo.CongregationHouse AS h WHERE h.PresenceId = p.Id AND h.IsDeleted = 0) AS HouseCount,
               (SELECT COUNT(1) FROM dbo.CongregationParish AS l WHERE l.PresenceId = p.Id AND l.IsDeleted = 0 AND l.EndedOn IS NULL) AS ParishCount,
               (SELECT COUNT(1) FROM dbo.CongregationDocument AS d WHERE d.PresenceId = p.Id AND d.IsDeleted = 0) AS DocumentCount
        FROM dbo.CongregationPresence AS p
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.CongregationProvince AS v ON v.Id = p.ProvinceId
        LEFT JOIN dbo.Diocese AS hd ON hd.Id = c.HomeDioceseId
        LEFT JOIN dbo.Country AS gc ON gc.Id = c.GeneralateCountryId
        WHERE p.Id = @Id AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT p.Id
        FROM dbo.CongregationPresence AS p
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.CongregationProvince AS v ON v.Id = p.ProvinceId
        WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType
          AND (@Status IS NULL OR p.Status = @Status)
          AND (@Search IS NULL OR c.Name LIKE @Search + N'%' OR c.Abbreviation LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'abbreviation' AND @SortDescending = 0 THEN c.Abbreviation END ASC,
                 CASE WHEN @SortBy = N'abbreviation' AND @SortDescending = 1 THEN c.Abbreviation END DESC,
                 CASE WHEN @SortBy = N'province' AND @SortDescending = 0 THEN v.Name END ASC,
                 CASE WHEN @SortBy = N'province' AND @SortDescending = 1 THEN v.Name END DESC,
                 CASE WHEN @SortBy = N'arrivedOn' AND @SortDescending = 0 THEN p.ArrivedOn END ASC,
                 CASE WHEN @SortBy = N'arrivedOn' AND @SortDescending = 1 THEN p.ArrivedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN p.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN p.Status END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'abbreviation', N'province', N'arrivedOn', N'status') THEN c.Name END DESC,
                 c.Name ASC, p.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT p.Id, p.CongregationId, c.Name AS CongregationName, c.Abbreviation, p.ProvinceId, v.Name AS ProvinceName, p.ArrivedOn, p.Status,
               (SELECT COUNT(1) FROM dbo.CongregationHouse AS h WHERE h.PresenceId = p.Id AND h.IsDeleted = 0) AS HouseCount
        FROM @Page AS pg
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = pg.Id
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.CongregationProvince AS v ON v.Id = p.ProvinceId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.CongregationPresence AS p
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType
          AND (@Status IS NULL OR p.Status = @Status)
          AND (@Search IS NULL OR c.Name LIKE @Search + N'%' OR c.Abbreviation LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- options: the active presences of the diocese and type
    BEGIN
        SELECT p.Id, c.Name AS CongregationName, c.Abbreviation
        FROM dbo.CongregationPresence AS p
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND p.Status = 1 AND c.CongregationType = @CongregationType
        ORDER BY c.Name, p.Id;
    END
    ELSE IF @ActionId = 7   -- master options: active masters of the type not yet present in the diocese
    BEGIN
        SELECT TOP (@PageSize) c.Id, c.Name, c.Abbreviation
        FROM dbo.Congregation AS c
        WHERE c.CongregationType = @CongregationType AND c.IsActive = 1 AND c.IsDeleted = 0
          AND (@Search IS NULL OR c.Name LIKE @Search + N'%' OR c.Abbreviation LIKE @Search + N'%')
          AND NOT EXISTS (SELECT 1 FROM dbo.CongregationPresence AS p WHERE p.DioceseId = @DioceseId AND p.CongregationId = c.Id AND p.IsDeleted = 0)
        ORDER BY c.Name, c.Id
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 8   -- province options of one master of the type
    BEGIN
        SELECT v.Id, v.Name
        FROM dbo.CongregationProvince AS v
        INNER JOIN dbo.Congregation AS c ON c.Id = v.CongregationId
        WHERE v.CongregationId = @CongregationId AND v.IsDeleted = 0 AND v.IsActive = 1 AND c.CongregationType = @CongregationType AND c.IsDeleted = 0
        ORDER BY v.Name, v.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
