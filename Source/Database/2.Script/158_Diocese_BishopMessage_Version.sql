-- Version history of the Bishop's message (Diocese service, schema Diocese).
-- Every save that changes the message, and every restore, writes one immutable row to Diocese.BishopMessageVersion; the current message stays in
-- Diocese.BishopMessage as before (one row per diocese), so the dashboard procedures and every older reader are untouched. Messages saved before this
-- script get a version 1 from the current row (backfill below, once).
-- Depends on: 100_dbo_Announcement.sql, 120_Diocese_BishopMessage_RichText.sql, 005_dbo_UserDetails.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
--
-- Diocese.BishopMessageVersion: VersionId (identity key), DioceseId, VersionNo (1, 2, 3 ... per diocese, no gap), Message (nvarchar(max), sanitised HTML), ChangeType
--   (1 = Created, 2 = Updated, 3 = Restored), PreviousVersionNo (the version before this one, NULL for version 1), RestoredFromVersionNo (the source of a restore),
--   ChangeSummary (nvarchar(300), written by the API from the real difference), UpdatedBy and UpdatedByName (the signed-in user, name kept as it was then),
--   UpdatedOn (server UTC). Unique (DioceseId, VersionNo). A row is never updated or deleted by the application.
--
-- Diocese.usp_BishopMessage_Manage (replaces 120): @DioceseId and @UpdatedBy come from the token. @ActionId:
--   1 = get (One)   the current message: Message, VersionNo, UpdatedOn, UpdatedByName; no row when none is saved.
--   2 = save (Two)  inserts the first message or replaces the current one and writes a version. Result: 1 = saved (new version), 2 = unchanged (same text, no
--                   new version), 3 = conflict (@ExpectedVersionNo is given and another administrator saved a newer version).
--   3 = list (Three) the versions, newest first, paged: result set 1 the rows of the page, result set 2 the total count. Filters: @Search (change summary or
--                   name), @DateFrom and @DateTo (calendar days), @UpdatedByName.
--   4 = get version (Four) one version with its Message (@VersionNo); no row when it does not exist.
--   5 = restore (Five) makes version @VersionNo the current message as a new version of type Restored. Result: 1 = restored, 2 = version not found,
--                   3 = conflict (@ExpectedVersionNo), 4 = already the current text (nothing changes).
-- The list is always newest first (VersionNo DESC), the one sort that makes sense for a history, so it has no SortBy; the filters narrow by the
-- (DioceseId, VersionNo) index of one diocese.

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'Diocese.BishopMessageVersion', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.BishopMessageVersion
    (
        VersionId             int            IDENTITY (1, 1) NOT NULL,
        DioceseId             int            NOT NULL,
        VersionNo             int            NOT NULL,
        Message               nvarchar(max)  NOT NULL,
        ChangeType            tinyint        NOT NULL,
        PreviousVersionNo     int            NULL,
        RestoredFromVersionNo int            NULL,
        ChangeSummary         nvarchar(300)  NULL,
        UpdatedBy             int            NULL,
        UpdatedByName         nvarchar(201)  NOT NULL,
        UpdatedOn             datetime2(3)   NOT NULL CONSTRAINT DF_BishopMessageVersion_UpdatedOn DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_BishopMessageVersion PRIMARY KEY CLUSTERED (VersionId),
        CONSTRAINT FK_BishopMessageVersion_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT CK_BishopMessageVersion_ChangeType CHECK (ChangeType IN (1, 2, 3))
    );
    CREATE UNIQUE INDEX UX_BishopMessageVersion_Diocese_VersionNo ON Diocese.BishopMessageVersion (DioceseId, VersionNo DESC) INCLUDE (UpdatedOn, UpdatedByName, ChangeType, RestoredFromVersionNo, ChangeSummary);
END
GO

-- Backfill: the message that exists today becomes version 1 (once; a diocese that already has a version is skipped).
INSERT INTO Diocese.BishopMessageVersion (DioceseId, VersionNo, Message, ChangeType, PreviousVersionNo, ChangeSummary, UpdatedBy, UpdatedByName, UpdatedOn)
SELECT b.DioceseId, 1, b.Message, 1, NULL, N'Message Saved Before Version History Began',
       COALESCE(b.UpdatedBy, b.CreatedBy),
       COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N''), N'Unknown'),
       COALESCE(b.UpdatedAt, b.CreatedAt)
FROM Diocese.BishopMessage AS b
LEFT JOIN dbo.UserDetails AS u ON u.Id = COALESCE(b.UpdatedBy, b.CreatedBy)
WHERE NOT EXISTS (SELECT 1 FROM Diocese.BishopMessageVersion AS v WHERE v.DioceseId = b.DioceseId);
GO

CREATE OR ALTER PROCEDURE Diocese.usp_BishopMessage_Manage
    @ActionId          int,
    @DioceseId         int,
    @Message           nvarchar(max) = NULL,
    @CreatedBy         int           = NULL,
    @UpdatedBy         int           = NULL,
    @ChangeSummary     nvarchar(300) = NULL,
    @VersionNo         int           = NULL,
    @ExpectedVersionNo int           = NULL,
    @PageNumber        int           = 1,
    @PageSize          int           = 10,
    @Search            nvarchar(100) = NULL,
    @DateFrom          date          = NULL,
    @DateTo            date          = NULL,
    @UpdatedByName     nvarchar(201) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 5
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1
    BEGIN
        SELECT b.Message, v.VersionNo, v.UpdatedOn, v.UpdatedByName
        FROM Diocese.BishopMessage AS b
        OUTER APPLY (SELECT TOP (1) x.VersionNo, x.UpdatedOn, x.UpdatedByName FROM Diocese.BishopMessageVersion AS x WHERE x.DioceseId = b.DioceseId ORDER BY x.VersionNo DESC) AS v
        WHERE b.DioceseId = @DioceseId;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DECLARE @Skip int = (@PageNumber - 1) * @PageSize;
        DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @ToExclusive date = CASE WHEN @DateTo IS NULL THEN NULL ELSE DATEADD(DAY, 1, @DateTo) END;
        DECLARE @Latest int = ISNULL((SELECT MAX(VersionNo) FROM Diocese.BishopMessageVersion WHERE DioceseId = @DioceseId), 0);

        SELECT v.VersionNo, v.UpdatedOn, v.UpdatedByName, v.ChangeType, v.RestoredFromVersionNo, v.ChangeSummary, CAST(CASE WHEN v.VersionNo = @Latest THEN 1 ELSE 0 END AS bit) AS IsCurrent
        FROM Diocese.BishopMessageVersion AS v
        WHERE v.DioceseId = @DioceseId
          AND (@Pattern IS NULL OR v.ChangeSummary LIKE @Pattern OR v.UpdatedByName LIKE @Pattern)
          AND (@DateFrom IS NULL OR v.UpdatedOn >= @DateFrom)
          AND (@ToExclusive IS NULL OR v.UpdatedOn < @ToExclusive)
          AND (@UpdatedByName IS NULL OR v.UpdatedByName = @UpdatedByName)
        ORDER BY v.VersionNo DESC
        OFFSET @Skip ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount
        FROM Diocese.BishopMessageVersion AS v
        WHERE v.DioceseId = @DioceseId
          AND (@Pattern IS NULL OR v.ChangeSummary LIKE @Pattern OR v.UpdatedByName LIKE @Pattern)
          AND (@DateFrom IS NULL OR v.UpdatedOn >= @DateFrom)
          AND (@ToExclusive IS NULL OR v.UpdatedOn < @ToExclusive)
          AND (@UpdatedByName IS NULL OR v.UpdatedByName = @UpdatedByName);
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT v.VersionNo, v.Message, v.UpdatedOn, v.UpdatedByName, v.ChangeType, v.PreviousVersionNo, v.RestoredFromVersionNo, v.ChangeSummary,
               CAST(CASE WHEN v.VersionNo = (SELECT MAX(x.VersionNo) FROM Diocese.BishopMessageVersion AS x WHERE x.DioceseId = v.DioceseId) THEN 1 ELSE 0 END AS bit) AS IsCurrent
        FROM Diocese.BishopMessageVersion AS v
        WHERE v.DioceseId = @DioceseId AND v.VersionNo = @VersionNo;
        RETURN;
    END

    -- ActionId 2 (save) and 5 (restore) change the message and write a version in one transaction.
    -- An early exit (conflict, not found, unchanged) has written nothing, so it commits the empty transaction instead of rolling back: a ROLLBACK would also undo the
    -- transaction of a caller that wraps the call.
    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @Current nvarchar(max);
        DECLARE @HasRow bit = 0;
        SELECT @Current = b.Message, @HasRow = 1 FROM Diocese.BishopMessage AS b WITH (UPDLOCK, HOLDLOCK) WHERE b.DioceseId = @DioceseId;

        DECLARE @MaxNo int = ISNULL((SELECT MAX(VersionNo) FROM Diocese.BishopMessageVersion WHERE DioceseId = @DioceseId), 0);
        DECLARE @Name nvarchar(201) = ISNULL((SELECT NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N'') FROM dbo.UserDetails AS u WHERE u.Id = @UpdatedBy), N'Unknown');
        DECLARE @NewText nvarchar(max) = @Message;
        DECLARE @Type tinyint = CASE WHEN @MaxNo = 0 THEN 1 ELSE 2 END;
        DECLARE @RestoredFrom int = NULL;

        IF @ExpectedVersionNo IS NOT NULL AND @ExpectedVersionNo <> @MaxNo
        BEGIN
            COMMIT TRANSACTION;
            SELECT 3 AS Result;
            RETURN;
        END

        IF @ActionId = 5
        BEGIN
            SELECT @NewText = v.Message FROM Diocese.BishopMessageVersion AS v WHERE v.DioceseId = @DioceseId AND v.VersionNo = @VersionNo;
            IF @@ROWCOUNT = 0
            BEGIN
                COMMIT TRANSACTION;
                SELECT 2 AS Result;
                RETURN;
            END
            SET @Type = 3;
            SET @RestoredFrom = @VersionNo;
        END

        IF @HasRow = 1 AND @Current = @NewText COLLATE Latin1_General_100_BIN2
        BEGIN
            COMMIT TRANSACTION;
            SELECT CASE WHEN @ActionId = 5 THEN 4 ELSE 2 END AS Result;
            RETURN;
        END

        IF @HasRow = 1
            UPDATE Diocese.BishopMessage SET Message = @NewText, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE DioceseId = @DioceseId;
        ELSE
            INSERT INTO Diocese.BishopMessage (DioceseId, Message, CreatedBy) VALUES (@DioceseId, @NewText, @CreatedBy);

        INSERT INTO Diocese.BishopMessageVersion (DioceseId, VersionNo, Message, ChangeType, PreviousVersionNo, RestoredFromVersionNo, ChangeSummary, UpdatedBy, UpdatedByName)
        VALUES (@DioceseId, @MaxNo + 1, @NewText, @Type, NULLIF(@MaxNo, 0), @RestoredFrom, @ChangeSummary, @UpdatedBy, @Name);

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END
GO
