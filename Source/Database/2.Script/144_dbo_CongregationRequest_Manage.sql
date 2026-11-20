-- Religious Congregations, phase RC0: the requests of a diocese for a new master congregation and the congregations present in a diocese (README 5.3, 5.4, decisions RC2, RC3).
-- dbo.usp_CongregationRequest_Manage (callers: the Diocese API through DPCommon for 1, 2, 5, 6; the ParishAcutis API for 3, 4, 5, 6), @ActionId in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)    diocese: @DioceseId, @CongregationType, @Name, @Abbreviation, @ProvinceName, @Website, @Notes, @CreatedBy.
--                                     Result: new Id, or -99 a pending request of the same diocese, type and name exists, -98 a congregation of that type and name is already
--                                     present in the diocese
--   2 = withdraw (Two)                diocese: @Id, @DioceseId, @CongregationType, @UpdatedBy. Result: 1 withdrawn, 0 not found (another diocese or type), -97 not pending
--   3 = approve (Three)               Acutis: @Id, @CongregationId (NULL = create the master from the request, else link to that master), @UpdatedBy. ONE transaction: the master
--                                     (when new; CanonicalRight 1 Pontifical and InstituteForm 1 Religious Institute until Acutis edits it), the province named by the request
--                                     (found by name in the master, else created), the presence of the requesting diocese (kept when it already exists) and the request row.
--                                     Result row: Result (1 approved, 0 not found, -97 not pending, -96 the linked congregation is of the other type, -95 the linked congregation
--                                     does not exist or is inactive, -99 a master of that type and name already exists: link to it), CongregationId, PresenceId.
--                                     RC10 (moving the pastors of LegacyInstituteId in as members) comes with the member table in phase RC2.
--   4 = reject (Four)                 Acutis: @Id, @ReviewNote, @UpdatedBy. Result: 1 rejected, 0 not found, -97 not pending, -94 note missing
--   5 = get list (Five)               @DioceseId (NULL = every diocese, Acutis), @CongregationType (NULL = both), @Status (NULL = all); search: name prefix; sort: pending first then
--                                     newest (default), requestedAt, name, diocese, status, type. One page, then the total count
--   6 = get by id (Six)               @Id, optional @DioceseId and @CongregationType (the diocese caller passes both: another diocese's or type's request is not found).
--                                     Result 1: the request; result 2: up to 10 similar masters of the same type (same abbreviation, or a name starting with the request's first word)
-- dbo.usp_CongregationPresence_Manage (caller: the Diocese API through DPCommon; every action is limited to @DioceseId and @CongregationType from the server), @ActionId:
--   1 = insert (One)                  Result: new Id, or -5 the master is not live, not active or of the other type, -99 already present in the diocese, -6 the province is not a live
--                                     province of that congregation
--   2 = update (Two)                  Result: 1 updated, 0 not found, -6 as above, -7 Withdrawn without a withdrawal date (the congregation of a presence never changes)
--   3 = delete (Three)                Result: 1 deleted (soft delete), 0 not found. (RC0 has no children; the refusals for members, houses and works come with those tables.)
--   4 = get by id (Four)              one row, or none
--   5 = get list (Five)               one page (optional @Status; search: prefix of the congregation name or abbreviation; sort: name (default), abbreviation, province, arrivedOn,
--                                     status), then the total count
--   6 = options (Six)                 the active presences of the diocese and type (Id, CongregationName, Abbreviation), bounded per diocese
--   7 = master options (Seven)        the active masters of the type not yet present in the diocese, prefix @Search of name or abbreviation, at most @PageSize rows
--   8 = province options (Eight)      the active provinces of @CongregationId when that master is of @CongregationType (Id, Name)
-- Depends on: 142_dbo_Congregation.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: UX_CongregationRequest_Pending (duplicate pending check), IX_CongregationRequest_Status_RequestedAt (Acutis list), IX_CongregationRequest_DioceseId_Status
-- (diocese list), UX_Congregation_CongregationType_Name (present-by-name check, similar names, master options), UX_CongregationPresence_DioceseId_CongregationId (duplicate and
-- not-yet-present checks), IX_CongregationPresence_List (presence list), UX_CongregationProvince_CongregationId_Name (province by name on approval, province options).

CREATE OR ALTER PROCEDURE dbo.usp_CongregationRequest_Manage
    @ActionId         int,
    @Id               int            = NULL,
    @DioceseId        int            = NULL,
    @CongregationType tinyint        = NULL,
    @Name             nvarchar(250)  = NULL,
    @Abbreviation     nvarchar(20)   = NULL,
    @ProvinceName     nvarchar(150)  = NULL,
    @Website          nvarchar(255)  = NULL,
    @Notes            nvarchar(1000) = NULL,
    @Status           tinyint        = NULL,
    @CongregationId   int            = NULL,
    @ReviewNote       nvarchar(500)  = NULL,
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

    IF @ActionId = 1        -- insert (diocese)
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.CongregationRequest WHERE DioceseId = @DioceseId AND CongregationType = @CongregationType AND Name = @Name AND Status = 1 AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1
                   FROM dbo.Congregation AS c
                   INNER JOIN dbo.CongregationPresence AS p ON p.CongregationId = c.Id AND p.DioceseId = @DioceseId AND p.IsDeleted = 0
                   WHERE c.CongregationType = @CongregationType AND c.Name = @Name AND c.IsDeleted = 0)
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END

        BEGIN TRY
            INSERT INTO dbo.CongregationRequest (DioceseId, CongregationType, Name, Abbreviation, ProvinceName, Website, Notes, Status, RequestedBy)
            VALUES (@DioceseId, @CongregationType, @Name, @Abbreviation, @ProvinceName, @Website, @Notes, 1, @CreatedBy);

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
    ELSE IF @ActionId = 2   -- withdraw (diocese, pending only)
    BEGIN
        DECLARE @WithdrawStatus tinyint = (SELECT Status FROM dbo.CongregationRequest WHERE Id = @Id AND DioceseId = @DioceseId AND CongregationType = @CongregationType AND IsDeleted = 0);
        IF @WithdrawStatus IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @WithdrawStatus <> 1
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        UPDATE dbo.CongregationRequest
        SET Status = 4, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND Status = 1 AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -97 END AS Result;
    END
    ELSE IF @ActionId = 3   -- approve (Acutis): master (when new), province, presence and request in one transaction
    BEGIN
        DECLARE @ReqDioceseId int, @ReqType tinyint, @ReqName nvarchar(250), @ReqAbbreviation nvarchar(20), @ReqProvince nvarchar(150), @ReqWebsite nvarchar(255), @ReqStatus tinyint;
        DECLARE @PresenceId int, @ProvinceId int;

        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @ReqDioceseId = DioceseId, @ReqType = CongregationType, @ReqName = Name, @ReqAbbreviation = Abbreviation, @ReqProvince = ProvinceName, @ReqWebsite = Website,
                   @ReqStatus = Status
            FROM dbo.CongregationRequest WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND IsDeleted = 0;

            IF @ReqStatus IS NULL OR @ReqStatus <> 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT CASE WHEN @ReqStatus IS NULL THEN 0 ELSE -97 END AS Result, CAST(NULL AS int) AS CongregationId, CAST(NULL AS int) AS PresenceId;
                RETURN;
            END

            IF @CongregationId IS NOT NULL
            BEGIN
                DECLARE @LinkType tinyint = (SELECT CongregationType FROM dbo.Congregation WHERE Id = @CongregationId AND IsDeleted = 0 AND IsActive = 1);
                IF @LinkType IS NULL OR @LinkType <> @ReqType
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT CASE WHEN @LinkType IS NULL THEN -95 ELSE -96 END AS Result, CAST(NULL AS int) AS CongregationId, CAST(NULL AS int) AS PresenceId;
                    RETURN;
                END
            END
            ELSE
            BEGIN
                IF EXISTS (SELECT 1 FROM dbo.Congregation WITH (UPDLOCK, HOLDLOCK) WHERE CongregationType = @ReqType AND Name = @ReqName AND IsDeleted = 0)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -99 AS Result, CAST(NULL AS int) AS CongregationId, CAST(NULL AS int) AS PresenceId;
                    RETURN;
                END

                INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, Website, IsActive, CreatedBy)
                VALUES (@ReqType, @ReqName, @ReqAbbreviation, 1, 1, @ReqWebsite, 1, @UpdatedBy);
                SET @CongregationId = CAST(SCOPE_IDENTITY() AS int);
            END

            IF @ReqProvince IS NOT NULL
            BEGIN
                SET @ProvinceId = (SELECT Id FROM dbo.CongregationProvince WITH (UPDLOCK, HOLDLOCK) WHERE CongregationId = @CongregationId AND Name = @ReqProvince AND IsDeleted = 0);
                IF @ProvinceId IS NULL
                BEGIN
                    INSERT INTO dbo.CongregationProvince (CongregationId, Name, IsActive, CreatedBy) VALUES (@CongregationId, @ReqProvince, 1, @UpdatedBy);
                    SET @ProvinceId = CAST(SCOPE_IDENTITY() AS int);
                END
            END

            SET @PresenceId = (SELECT Id FROM dbo.CongregationPresence WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @ReqDioceseId AND CongregationId = @CongregationId AND IsDeleted = 0);
            IF @PresenceId IS NULL
            BEGIN
                INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId, Status, CreatedBy) VALUES (@ReqDioceseId, @CongregationId, @ProvinceId, 1, @UpdatedBy);
                SET @PresenceId = CAST(SCOPE_IDENTITY() AS int);
            END

            UPDATE dbo.CongregationRequest
            SET Status = 2, CongregationId = @CongregationId, ReviewedBy = @UpdatedBy, ReviewedAt = SYSUTCDATETIME(), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @CongregationId AS CongregationId, @PresenceId AS PresenceId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -99 AS Result, CAST(NULL AS int) AS CongregationId, CAST(NULL AS int) AS PresenceId;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- reject (Acutis)
    BEGIN
        DECLARE @RejectStatus tinyint = (SELECT Status FROM dbo.CongregationRequest WHERE Id = @Id AND IsDeleted = 0);
        IF @RejectStatus IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @RejectStatus <> 1
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        IF NULLIF(LTRIM(RTRIM(@ReviewNote)), N'') IS NULL
        BEGIN
            SELECT -94 AS Result;
            RETURN;
        END

        UPDATE dbo.CongregationRequest
        SET Status = 3, ReviewNote = @ReviewNote, ReviewedBy = @UpdatedBy, ReviewedAt = SYSUTCDATETIME(), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND Status = 1 AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -97 END AS Result;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM dbo.CongregationRequest AS r
        INNER JOIN dbo.Diocese AS d ON d.Id = r.DioceseId
        WHERE r.IsDeleted = 0
          AND (@DioceseId IS NULL OR r.DioceseId = @DioceseId)
          AND (@CongregationType IS NULL OR r.CongregationType = @CongregationType)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@Search IS NULL OR r.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN r.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN r.Name END DESC,
                 CASE WHEN @SortBy = N'diocese' AND @SortDescending = 0 THEN d.Name END ASC,
                 CASE WHEN @SortBy = N'diocese' AND @SortDescending = 1 THEN d.Name END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.Status END DESC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN r.CongregationType END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN r.CongregationType END DESC,
                 CASE WHEN @SortBy = N'requestedAt' AND @SortDescending = 0 THEN r.RequestedAt END ASC,
                 CASE WHEN ISNULL(@SortBy, N'') NOT IN (N'name', N'diocese', N'status', N'type', N'requestedAt') THEN CASE WHEN r.Status = 1 THEN 0 ELSE 1 END END ASC,
                 r.RequestedAt DESC, r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, r.DioceseId, d.Name AS DioceseName, r.CongregationType, r.Name, r.Abbreviation, r.ProvinceName, r.Status, r.RequestedAt, r.ReviewedAt, r.ReviewNote,
               r.CongregationId, c.Name AS CongregationName
        FROM @Page AS pg
        INNER JOIN dbo.CongregationRequest AS r ON r.Id = pg.Id
        INNER JOIN dbo.Diocese AS d ON d.Id = r.DioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = r.CongregationId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.CongregationRequest AS r
        WHERE r.IsDeleted = 0
          AND (@DioceseId IS NULL OR r.DioceseId = @DioceseId)
          AND (@CongregationType IS NULL OR r.CongregationType = @CongregationType)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@Search IS NULL OR r.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- get by id, then the similar masters
    BEGIN
        DECLARE @GetType tinyint, @GetName nvarchar(250), @GetAbbreviation nvarchar(20);
        SELECT @GetType = CongregationType, @GetName = Name, @GetAbbreviation = Abbreviation
        FROM dbo.CongregationRequest
        WHERE Id = @Id AND IsDeleted = 0
          AND (@DioceseId IS NULL OR DioceseId = @DioceseId)
          AND (@CongregationType IS NULL OR CongregationType = @CongregationType);

        SELECT r.Id, r.DioceseId, d.Name AS DioceseName, r.CongregationType, r.Name, r.Abbreviation, r.ProvinceName, r.Website, r.Notes, r.Status, r.CongregationId,
               c.Name AS CongregationName, r.LegacyInstituteId, r.ReviewNote, r.RequestedAt, r.ReviewedAt,
               NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N'') AS RequestedByName
        FROM dbo.CongregationRequest AS r
        INNER JOIN dbo.Diocese AS d ON d.Id = r.DioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = r.CongregationId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = r.RequestedBy
        WHERE r.Id = @Id AND @GetType IS NOT NULL;

        DECLARE @FirstWord nvarchar(250) = CASE WHEN @GetName IS NULL THEN NULL ELSE LEFT(@GetName, CHARINDEX(N' ', @GetName + N' ') - 1) END;
        SELECT TOP (10) c.Id, c.Name, c.Abbreviation, c.CanonicalRight, c.IsActive,
               (SELECT COUNT(1) FROM dbo.CongregationPresence AS p WHERE p.CongregationId = c.Id AND p.IsDeleted = 0) AS DioceseCount
        FROM dbo.Congregation AS c
        WHERE @GetType IS NOT NULL AND c.CongregationType = @GetType AND c.IsDeleted = 0
          AND (c.Name LIKE @FirstWord + N'%' OR (@GetAbbreviation IS NOT NULL AND c.Abbreviation = @GetAbbreviation))
        ORDER BY CASE WHEN c.Name = @GetName THEN 0 WHEN c.Abbreviation = @GetAbbreviation THEN 1 ELSE 2 END, c.Name, c.Id
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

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
    ELSE IF @ActionId = 3   -- delete
    BEGIN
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
               p.AgreementSignedOn, p.AgreementValidTo, p.ContactName, p.ContactEmail, p.ContactPhone, p.Notes
        FROM dbo.CongregationPresence AS p
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.CongregationProvince AS v ON v.Id = p.ProvinceId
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

        SELECT p.Id, p.CongregationId, c.Name AS CongregationName, c.Abbreviation, p.ProvinceId, v.Name AS ProvinceName, p.ArrivedOn, p.Status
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
