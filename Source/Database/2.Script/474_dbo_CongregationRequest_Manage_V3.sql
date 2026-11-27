-- Religious Congregations, phase RC2: dbo.usp_CongregationRequest_Manage version 3 (version 1 is script 462, which describes every action, its parameters and its result codes;
-- version 2 is script 465; both applied, not edited). Only action 3 (approve) changes, and only by one step inside its transaction (decision RC10, completed in RC2): when the
-- request carries a LegacyInstituteId (a Diocese.Institute row turned into a request by script 470) and is of type Men, the pastors of the requesting diocese (dbo.UserDetails
-- PrimaryRoleId 4, 6, 11 or 12, live) whose Diocese.Person.InstituteId is that institute become members (dbo.CongregationMember, script 471; MemberStatus 1 Active) of the
-- presence the approval created or found. A pastor who is already a live member of any congregation is skipped. The result row (Result, CongregationId, PresenceId), the
-- refusals and every other action are the text of version 2; the ParishAcutis caller is unchanged.
-- Depends on: 465_dbo_CongregationRequest_Manage_V2.sql, 471_dbo_CongregationMember.sql, 082_Diocese_Person.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of version 2, plus IX_Person_InstituteId (the pastors of the institute) and UX_CongregationMember_PersonKey (already a member).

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
        DECLARE @ReqDioceseId int, @ReqType tinyint, @ReqName nvarchar(250), @ReqAbbreviation nvarchar(20), @ReqProvince nvarchar(150), @ReqWebsite nvarchar(255), @ReqStatus tinyint,
                @ReqLegacyInstituteId int;
        DECLARE @PresenceId int, @ProvinceId int, @OuterTran int = @@TRANCOUNT;

        -- The refusals are decided before the transaction, so no refusal path issues a ROLLBACK (which would also undo a caller's transaction).
        SELECT @ReqDioceseId = DioceseId, @ReqType = CongregationType, @ReqName = Name, @ReqAbbreviation = Abbreviation, @ReqProvince = ProvinceName, @ReqWebsite = Website,
               @ReqStatus = Status, @ReqLegacyInstituteId = LegacyInstituteId
        FROM dbo.CongregationRequest
        WHERE Id = @Id AND IsDeleted = 0;

        IF @ReqStatus IS NULL OR @ReqStatus <> 1
        BEGIN
            SELECT CASE WHEN @ReqStatus IS NULL THEN 0 ELSE -97 END AS Result, CAST(NULL AS int) AS CongregationId, CAST(NULL AS int) AS PresenceId;
            RETURN;
        END

        IF @CongregationId IS NOT NULL
        BEGIN
            DECLARE @LinkType tinyint = (SELECT CongregationType FROM dbo.Congregation WHERE Id = @CongregationId AND IsDeleted = 0 AND IsActive = 1);
            IF @LinkType IS NULL OR @LinkType <> @ReqType
            BEGIN
                SELECT CASE WHEN @LinkType IS NULL THEN -95 ELSE -96 END AS Result, CAST(NULL AS int) AS CongregationId, CAST(NULL AS int) AS PresenceId;
                RETURN;
            END
        END
        ELSE IF EXISTS (SELECT 1 FROM dbo.Congregation WHERE CongregationType = @ReqType AND Name = @ReqName AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result, CAST(NULL AS int) AS CongregationId, CAST(NULL AS int) AS PresenceId;
            RETURN;
        END

        BEGIN TRY
            IF @OuterTran = 0
                BEGIN TRANSACTION;
            ELSE
                SAVE TRANSACTION CongregationApprove;

            IF @CongregationId IS NULL
            BEGIN
                INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, Website, IsActive, CreatedBy)
                VALUES (@ReqType, @ReqName, @ReqAbbreviation, 1, 1, @ReqWebsite, 1, @UpdatedBy);
                SET @CongregationId = CAST(SCOPE_IDENTITY() AS int);
            END

            -- Claim the request: a parallel approval, reject or withdrawal makes this update touch no row, and everything above is undone.
            UPDATE dbo.CongregationRequest
            SET Status = 2, CongregationId = @CongregationId, ReviewedBy = @UpdatedBy, ReviewedAt = SYSUTCDATETIME(), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND Status = 1 AND IsDeleted = 0;
            IF @@ROWCOUNT = 0
                THROW 50097, 'The request is no longer pending.', 1;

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

            -- RC10 (version 3): the pastors of the requesting diocese whose legacy institute is the request's become members of the presence (men only; a pastor already a
            -- live member of a congregation is skipped). Diocese.Person.InstituteId is kept as it was (it is no longer read).
            IF @ReqLegacyInstituteId IS NOT NULL AND @ReqType = 1
            BEGIN
                INSERT INTO dbo.CongregationMember (PresenceId, UserId, MemberStatus, CreatedBy)
                SELECT @PresenceId, u.Id, 1, @UpdatedBy
                FROM Diocese.Person AS pe
                INNER JOIN dbo.UserDetails AS u ON u.Id = pe.UserId
                WHERE pe.InstituteId = @ReqLegacyInstituteId AND pe.DioceseId = @ReqDioceseId AND pe.IsDeleted = 0
                  AND u.DioceseId = @ReqDioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (4, 6, 11, 12)
                  AND NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS m WITH (UPDLOCK, HOLDLOCK) WHERE m.PersonKey = -u.Id AND m.IsDeleted = 0);
            END

            IF @OuterTran = 0
                COMMIT TRANSACTION;
            SELECT 1 AS Result, @CongregationId AS CongregationId, @PresenceId AS PresenceId;
        END TRY
        BEGIN CATCH
            IF @OuterTran = 0 AND @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            ELSE IF @OuterTran > 0 AND XACT_STATE() = 1
                ROLLBACK TRANSACTION CongregationApprove;

            IF ERROR_NUMBER() IN (2601, 2627, 50097) AND XACT_STATE() <> -1
            BEGIN
                SELECT CASE WHEN ERROR_NUMBER() = 50097 THEN -97 ELSE -99 END AS Result, CAST(NULL AS int) AS CongregationId, CAST(NULL AS int) AS PresenceId;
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
