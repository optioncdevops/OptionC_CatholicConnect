-- Parish.usp_CustomReport_Manage V2 (security review 2026-11-25): the name-uniqueness check ran before the transaction, so two concurrent saves of the same
-- name could both pass it; the check now runs inside the transaction under UPDLOCK, HOLDLOCK, and a duplicate-key error (2601 / 2627) of the unique index
-- UX_CustomReport_ParishId_Name raised by a racing writer is answered with the same -99 (name used) as the check, so the API answers 409, never 500.
-- Re-runnable (CREATE OR ALTER); script 110 is not edited. Everything else is the definition of script 110.
CREATE OR ALTER PROCEDURE Parish.usp_CustomReport_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int                                    = NULL,
    @ReportType     tinyint                                = NULL,
    @Name           nvarchar(50)                           = NULL,
    @Description    nvarchar(500)                          = NULL,
    @Columns        Parish.CustomReportColumnType READONLY,
    @UserId         int                                    = NULL,
    @PageNumber     int                                    = 1,
    @PageSize       int                                    = 10,
    @Search         nvarchar(100)                          = NULL,
    @SortBy         nvarchar(50)                           = NULL,
    @SortDescending bit                                    = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @CustomReportKind tinyint = 10;

    IF @ActionId IN (1, 2)
    BEGIN
        IF @ActionId = 2
            SELECT @ReportType = ReportType FROM Parish.CustomReport WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.CustomReport WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Columns)
           OR EXISTS (SELECT 1 FROM @Columns AS x WHERE NOT EXISTS (SELECT 1 FROM Parish.CustomReportColumn AS c WHERE c.Id = x.ColumnId AND c.ReportType = @ReportType))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.CustomReport WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            -- The authoritative check: inside the transaction, with the key range locked until the commit.
            IF EXISTS (SELECT 1 FROM Parish.CustomReport WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -99 AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                DECLARE @NextNumber int;
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @CustomReportKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @CustomReportKind, @NextNumber);
                END

                INSERT INTO Parish.CustomReport (ParishId, Code, ReportType, Name, Description, CreatedBy)
                VALUES (@ParishId,
                        N'CR/' + CASE @ReportType WHEN 1 THEN N'MR' WHEN 2 THEN N'SR' WHEN 3 THEN N'FR' WHEN 6 THEN N'RMR' ELSE N'RWR' END + N'/' + RIGHT(N'000' + CAST(@NextNumber AS nvarchar(10)), 4),
                        @ReportType, @Name, @Description, @UserId);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.CustomReport
                SET Name = @Name, Description = @Description, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

                DELETE FROM Parish.CustomReportColumnRef WHERE ReportId = @Id;
            END

            INSERT INTO Parish.CustomReportColumnRef (ReportId, ColumnId, SortOrder)
            SELECT @Id, x.ColumnId, ROW_NUMBER() OVER (ORDER BY x.SortOrder, x.ColumnId)
            FROM @Columns AS x;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            DECLARE @ErrorNumber int = ERROR_NUMBER();
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

            -- A racing writer won the unique index UX_CustomReport_ParishId_Name: the same answer as the name check.
            IF @ErrorNumber IN (2601, 2627)
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END

            ;THROW;
        END CATCH

        SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.CustomReport
        SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT r.Id, r.Code, r.ReportType, r.Name, r.Description, r.CreatedAt
        FROM Parish.CustomReport AS r
        WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.IsDeleted = 0;

        SELECT c.Id, c.Category, c.Label, c.ColumnName, c.ValueKind
        FROM Parish.CustomReportColumnRef AS x
             INNER JOIN Parish.CustomReport AS r ON r.Id = x.ReportId AND r.ParishId = @ParishId AND r.IsDeleted = 0
             INNER JOIN Parish.CustomReportColumn AS c ON c.Id = x.ColumnId
        WHERE x.ReportId = @Id
        ORDER BY x.SortOrder;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM Parish.CustomReport AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@Search IS NULL OR r.Name LIKE @Search + N'%' OR r.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN r.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN r.Code END DESC,
                 CASE WHEN @SortBy = N'reportType' AND @SortDescending = 0 THEN r.ReportType END ASC,
                 CASE WHEN @SortBy = N'reportType' AND @SortDescending = 1 THEN r.ReportType END DESC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 0 THEN r.CreatedAt END ASC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 1 THEN r.CreatedAt END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN r.Name END DESC,
                 r.Name ASC,
                 r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, r.Code, r.ReportType, r.Name, r.Description, r.CreatedAt,
               (SELECT COUNT(1) FROM Parish.CustomReportColumnRef AS x WHERE x.ReportId = r.Id) AS ColumnCount
        FROM @Page AS pg
             INNER JOIN Parish.CustomReport AS r ON r.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.CustomReport AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@Search IS NULL OR r.Name LIKE @Search + N'%' OR r.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT c.Id, c.Category, c.Label, c.ColumnName, c.ValueKind
        FROM Parish.CustomReportColumn AS c
        WHERE c.ReportType = @ReportType
        ORDER BY c.CategoryOrder, c.SortOrder;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_CustomReport_Manage: unknown @ActionId.', 1;
END
GO
