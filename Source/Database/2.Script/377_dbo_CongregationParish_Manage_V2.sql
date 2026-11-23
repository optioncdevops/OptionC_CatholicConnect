-- Religious Congregations, phase RC8: dbo.usp_CongregationParish_Manage version 2 (version 1 is in 468_dbo_CongregationHouse_Manage.sql, applied, not edited; its header
-- describes every action, parameter and result code). Built from the live definition of version 1 (read with OBJECT_DEFINITION 2026-11-23; RC7 did not version it).
-- Agreed with RC7 (approval-column contract item 4): the rows of 5 = get list also carry ApprovalStatus (NULL no approval needed, 1 Pending, 2 Approved, 3 Declined; RC7
-- script 390) and ApprovalNote, so the Diocese Parishes tab shows a portal proposal's state. Diocese writes still never touch the approval columns.
-- Every other action, parameter, column and code is the text of version 1.
-- Depends on: 468_dbo_CongregationHouse_Manage.sql, 390_dbo_CongregationApproval.sql (RC7). Safe to run more than once. Run with sqlcmd -C -I -b.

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

        SELECT l.Id, l.PresenceId, l.ParishId, pa.Name AS ParishName, pa.City AS ParishCity, l.LinkKind, l.StartedOn, l.AgreementValidTo, l.EndedOn, l.Notes, l.ApprovalStatus, l.ApprovalNote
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
