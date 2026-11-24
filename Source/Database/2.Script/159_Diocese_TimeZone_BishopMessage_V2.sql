-- Diocese time zone and the Bishop's message save/history fixes (code review of the Message History).
-- 1. dbo.Diocese.TimeZoneId (nvarchar(50), NULL): the IANA id of the diocese's local time zone, one of the seven USA zones below. It is the authoritative zone
--    for showing and filtering administrative timestamps. NULL = not configured yet: nothing is assumed (the API then falls back to the zone of the viewer's
--    browser for the history filter, and the page asks an administrator to set the zone in General Settings). Existing rows stay NULL; no timestamp is changed
--    (every system timestamp stays UTC, written with SYSUTCDATETIME()).
--      America/New_York, America/Chicago, America/Denver, America/Phoenix (Arizona, no daylight saving), America/Los_Angeles, America/Anchorage, Pacific/Honolulu.
-- 2. Diocese.usp_DioceseTimeZone_Manage: @ActionId 1 = get (the zone of @DioceseId, no row when the diocese does not exist), 2 = save (Result 1 saved, 0 diocese
--    not found, 2 zone not supported).
-- 3. Diocese.usp_BishopMessage_Manage version 3 (replaces 158):
--    - the history filter takes UTC instants: @UpdatedFromUtc (inclusive) and @UpdatedToUtc (exclusive), computed by the API from the diocese-local calendar days
--      (local midnight of the From day, local midnight of the day after the To day); UpdatedOn is compared as it is, so the (DioceseId, VersionNo) index is used
--      and no function touches the column. @DateFrom and @DateTo are gone.
--    - @ActionId 6 = the time zone of the diocese (one row: TimeZoneId, NULL when not configured).
--    - save (2) now REQUIRES @ExpectedVersionNo (0 for the first message): a missing value is an error (50002). The check and the write happen under one exclusive
--      per-diocese application lock taken inside the transaction (sp_getapplock, owner Transaction), so it also serialises two administrators who create the first
--      message at the same time, when there is no row yet for UPDLOCK to lock. Result 3 (conflict) is returned when the latest version is not the expected one.
--    - restore (5) still accepts a missing @ExpectedVersionNo (the restore summary does not depend on the replaced text) but takes the same lock.
-- Unique (DioceseId, VersionNo) from script 158 already prevents a duplicate version number; nothing is added.
-- Depends on: 003_dbo_Diocese.sql, 158_Diocese_BishopMessage_Version.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF COL_LENGTH(N'dbo.Diocese', N'TimeZoneId') IS NULL
    ALTER TABLE dbo.Diocese ADD TimeZoneId nvarchar(50) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Diocese_TimeZoneId' AND parent_object_id = OBJECT_ID(N'dbo.Diocese'))
    ALTER TABLE dbo.Diocese ADD CONSTRAINT CK_Diocese_TimeZoneId CHECK (TimeZoneId IS NULL OR TimeZoneId IN
        (N'America/New_York', N'America/Chicago', N'America/Denver', N'America/Phoenix', N'America/Los_Angeles', N'America/Anchorage', N'Pacific/Honolulu'));
GO

CREATE OR ALTER PROCEDURE Diocese.usp_DioceseTimeZone_Manage
    @ActionId   int,
    @DioceseId  int,
    @TimeZoneId nvarchar(50) = NULL,
    @UpdatedBy  int          = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 2
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1
    BEGIN
        SELECT d.TimeZoneId FROM dbo.Diocese AS d WHERE d.Id = @DioceseId AND d.IsDeleted = 0;
        RETURN;
    END

    IF @TimeZoneId NOT IN (N'America/New_York', N'America/Chicago', N'America/Denver', N'America/Phoenix', N'America/Los_Angeles', N'America/Anchorage', N'Pacific/Honolulu')
       OR @TimeZoneId IS NULL
    BEGIN
        SELECT 2 AS Result;
        RETURN;
    END

    UPDATE dbo.Diocese SET TimeZoneId = @TimeZoneId, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @DioceseId AND IsDeleted = 0;
    SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
END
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
    @UpdatedFromUtc    datetime2(3)  = NULL,
    @UpdatedToUtc      datetime2(3)  = NULL,
    @UpdatedByName     nvarchar(201) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 6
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
        DECLARE @Latest int = ISNULL((SELECT MAX(VersionNo) FROM Diocese.BishopMessageVersion WHERE DioceseId = @DioceseId), 0);

        -- UpdatedOn is compared as stored (UTC): inclusive lower bound, exclusive upper bound, no function on the column.
        SELECT v.VersionNo, v.UpdatedOn, v.UpdatedByName, v.ChangeType, v.RestoredFromVersionNo, v.ChangeSummary, CAST(CASE WHEN v.VersionNo = @Latest THEN 1 ELSE 0 END AS bit) AS IsCurrent
        FROM Diocese.BishopMessageVersion AS v
        WHERE v.DioceseId = @DioceseId
          AND (@Pattern IS NULL OR v.ChangeSummary LIKE @Pattern OR v.UpdatedByName LIKE @Pattern)
          AND (@UpdatedFromUtc IS NULL OR v.UpdatedOn >= @UpdatedFromUtc)
          AND (@UpdatedToUtc IS NULL OR v.UpdatedOn < @UpdatedToUtc)
          AND (@UpdatedByName IS NULL OR v.UpdatedByName = @UpdatedByName)
        ORDER BY v.VersionNo DESC
        OFFSET @Skip ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount
        FROM Diocese.BishopMessageVersion AS v
        WHERE v.DioceseId = @DioceseId
          AND (@Pattern IS NULL OR v.ChangeSummary LIKE @Pattern OR v.UpdatedByName LIKE @Pattern)
          AND (@UpdatedFromUtc IS NULL OR v.UpdatedOn >= @UpdatedFromUtc)
          AND (@UpdatedToUtc IS NULL OR v.UpdatedOn < @UpdatedToUtc)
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

    IF @ActionId = 6
    BEGIN
        SELECT d.TimeZoneId FROM dbo.Diocese AS d WHERE d.Id = @DioceseId AND d.IsDeleted = 0;
        RETURN;
    END

    -- ActionId 2 (save) needs the version the administrator saw (0 when no message exists yet): without it nothing could tell a stale save from a current one.
    IF @ActionId = 2 AND @ExpectedVersionNo IS NULL
        THROW 50002, 'ExpectedVersionNo is required.', 1;

    -- ActionId 2 (save) and 5 (restore) change the message and write a version in one transaction.
    -- An early exit (conflict, not found, unchanged) has written nothing, so it commits the empty transaction instead of rolling back: a ROLLBACK would also undo the
    -- transaction of a caller that wraps the call.
    BEGIN TRY
        BEGIN TRANSACTION;

        -- One exclusive lock per diocese for the whole read-check-write: it also covers the first message, when there is no BishopMessage row to lock.
        DECLARE @Resource nvarchar(255) = N'Diocese.BishopMessage:' + CAST(@DioceseId AS nvarchar(11));
        DECLARE @Lock int;
        EXEC @Lock = sys.sp_getapplock @Resource = @Resource, @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 15000;
        IF @Lock < 0
            THROW 50003, 'The Bishop message is locked by another save. Try again.', 1;

        DECLARE @Current nvarchar(max);
        DECLARE @HasRow bit = 0;
        SELECT @Current = b.Message, @HasRow = 1 FROM Diocese.BishopMessage AS b WITH (UPDLOCK, HOLDLOCK) WHERE b.DioceseId = @DioceseId;

        DECLARE @MaxNo int = ISNULL((SELECT MAX(VersionNo) FROM Diocese.BishopMessageVersion WHERE DioceseId = @DioceseId), 0);
        DECLARE @Name nvarchar(201) = ISNULL((SELECT NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N'') FROM dbo.UserDetails AS u WHERE u.Id = @UpdatedBy), N'Unknown');
        DECLARE @NewText nvarchar(max) = @Message;
        DECLARE @Type tinyint = CASE WHEN @MaxNo = 0 THEN 1 ELSE 2 END;
        DECLARE @RestoredFrom int = NULL;

        -- Validated inside the transaction, also when no version exists (@MaxNo = 0 and the first save sends 0).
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
