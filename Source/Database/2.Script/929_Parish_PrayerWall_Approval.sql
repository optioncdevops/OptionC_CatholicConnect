-- Prayer & Faith (Parish): the parish Prayer Wall has an approval step (defect DEF-081, PMS-607). A member's request for the wall is saved as Pending approval (4) and appears on the wall only when staff approve it
-- (Active, 1); staff can also decline it (Declined, 5). Staff and the other audiences (prayer chain, clergy only) are Active at once. Hide (3), Close (2) and Delete work as before.
-- Objects:
--   Parish.PrayerRequest             CK_PrayerRequest_Status widened to 1..5 (1 Active, 2 Closed, 3 Hidden, 4 Pending approval, 5 Declined). No row changes: every existing request keeps its status.
--   Parish.usp_PrayerWall_Manage     replaces the body of 910 (which is 858 plus the PrayFor column): ActionId 1 takes the new parameter @Status (NULL = Active; only 1 or 4 are accepted) and stores it;
--                                    ActionId 5 (my requests) names the new statuses. The wall list (4) and the summary (6) already read Status = 1 only, so a pending request is never public and not counted.
--   Parish.usp_PrayerRequest_Manage  patched in place (live text): the status names answer Pending approval and Declined; ActionId 3 (set the status) accepts 1 to 5, and approving a wall request (4 -> 1)
--                                    restarts its 30 days on the wall from the approval. The list filter @Status (ActionId 2) already takes any value, so Status = 4 is the approval queue.
-- Re-runnable: yes (guarded constraint, CREATE OR ALTER, a patch that is skipped when already made). Only for the Parish database (optionccom_parish). Depends on 858 and 910 (run 910 first).
-- Run with sqlcmd -C -I -b -d optionccom_parish. Run 910 and then 929 again after every run of 858 (or 884). Check: Source/Tests/Database/Parish/prayer/db-test-929-prayerwall-approval.sql.
SET NOCOUNT ON;
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_PrayerRequest_Status' AND parent_object_id = OBJECT_ID(N'Parish.PrayerRequest') AND definition NOT LIKE N'%5%')
BEGIN
    ALTER TABLE Parish.PrayerRequest DROP CONSTRAINT CK_PrayerRequest_Status;
    ALTER TABLE Parish.PrayerRequest ADD CONSTRAINT CK_PrayerRequest_Status CHECK (Status BETWEEN 1 AND 5);
END
GO
CREATE OR ALTER PROCEDURE Parish.usp_PrayerWall_Manage
    @ActionId                   int,
    @ParishId                   int,
    @UserId                     int,
    @Id                         int            = NULL,
    @PrayFor                    nvarchar(150)  = NULL,
    @Category                   tinyint        = NULL,
    @Intention                  nvarchar(400)  = NULL,
    @PostedAs                   nvarchar(100)  = NULL,
    @Audience                   tinyint        = NULL,
    @IsAnonymous                bit            = NULL,
    @IncludeInPrayersOfFaithful bit            = NULL,
    @Status                     tinyint        = NULL,
    @PageNumber                 int            = 1,
    @PageSize                   int            = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();

    IF @ActionId = 1        -- insert
    BEGIN
        IF @Category NOT BETWEEN 1 AND 6 OR @Audience NOT BETWEEN 1 AND 3
            THROW 50002, N'Parish.usp_PrayerWall_Manage: the category must be 1 to 6 and the audience 1 to 3.', 1;

        -- A request starts Active (1) or, for the parish wall, waits for approval (4); the API decides which, the other statuses are set by staff.
        IF @Status IS NOT NULL AND @Status NOT IN (1, 4)
            THROW 50003, N'Parish.usp_PrayerWall_Manage: a new request is Active (1) or Pending approval (4).', 1;

        DECLARE @MemberId int;
        SELECT @MemberId = m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.UserId IS NOT NULL AND m.ParishId = @ParishId AND m.IsDeleted = 0;

        INSERT INTO Parish.PrayerRequest (ParishId, UserId, MemberId, PrayFor, Category, Intention, PostedAs, Audience, IsAnonymous, IncludeInPrayersOfFaithful, ExpiresAt, CreatedBy, CreatedAt, Status)
        VALUES (@ParishId, @UserId, @MemberId, @PrayFor, @Category, ISNULL(@Intention, N''), NULLIF(LTRIM(RTRIM(@PostedAs)), N''), @Audience, ISNULL(@IsAnonymous, 0), ISNULL(@IncludeInPrayersOfFaithful, 0),
                CASE WHEN @Audience = 1 THEN DATEADD(DAY, 30, @Now) END, @UserId, @Now, ISNULL(@Status, 1));

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
    END
    ELSE IF @ActionId = 2   -- close the caller's own active request
    BEGIN
        UPDATE Parish.PrayerRequest SET Status = 2, UpdatedBy = @UserId, UpdatedAt = @Now
        WHERE Id = @Id AND ParishId = @ParishId AND UserId = @UserId AND Status = 1 AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 3   -- "I prayed": a toggle
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.PrayerRequest AS r
                       WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            DELETE FROM Parish.PrayerRequestPrayed WHERE RequestId = @Id AND UserId = @UserId;

            IF @@ROWCOUNT > 0
            BEGIN
                UPDATE Parish.PrayerRequest SET PrayedCount = CASE WHEN PrayedCount > 0 THEN PrayedCount - 1 ELSE 0 END WHERE Id = @Id;
                COMMIT TRANSACTION;
                SELECT 2 AS Result;
            END
            ELSE
            BEGIN
                INSERT INTO Parish.PrayerRequestPrayed (RequestId, UserId, PrayedAt) VALUES (@Id, @UserId, @Now);
                UPDATE Parish.PrayerRequest SET PrayedCount = PrayedCount + 1 WHERE Id = @Id;
                COMMIT TRANSACTION;
                SELECT 1 AS Result;
            END
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            -- Two clicks at once: the primary key refused the second row, so the first click already recorded the prayer.
            IF ERROR_NUMBER() IN (2601, 2627)
                SELECT 1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- wall list: one page, then the count
    BEGIN
        SELECT r.Id, r.PrayFor, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Intention,
               CASE WHEN r.IsAnonymous = 1 THEN N'Anonymous' WHEN r.PostedAs IS NOT NULL THEN r.PostedAs
                    ELSE u.FirstName + CASE WHEN NULLIF(u.LastName, N'') IS NULL THEN N'' ELSE N' ' + LEFT(u.LastName, 1) + N'.' END END AS PostedBy,
               r.CreatedAt AS PostedAt, r.PrayedCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.PrayerRequestPrayed AS p WHERE p.RequestId = r.Id AND p.UserId = @UserId) THEN 1 ELSE 0 END AS bit) AS HasPrayed,
               CAST(CASE WHEN r.UserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsMine
        FROM Parish.PrayerRequest AS r
        INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now
          AND (@Category IS NULL OR r.Category = @Category)
        ORDER BY r.CreatedAt DESC, r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.PrayerRequest AS r
        WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now
          AND (@Category IS NULL OR r.Category = @Category)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 5   -- my requests: one page, then the count
    BEGIN
        SELECT r.Id, r.PrayFor, r.Intention, r.Category,
               CASE r.Category WHEN 1 THEN N'Healing' WHEN 2 THEN N'Repose of the soul' WHEN 3 THEN N'Family' WHEN 4 THEN N'Thanksgiving' WHEN 5 THEN N'Guidance' ELSE N'Other' END AS CategoryName,
               r.Audience, CASE r.Audience WHEN 1 THEN N'Prayer wall' WHEN 2 THEN N'Prayer chain only' ELSE N'Clergy only' END AS AudienceName,
               r.IsAnonymous, r.CreatedAt, r.Status, CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' WHEN 4 THEN N'Pending approval' WHEN 5 THEN N'Declined' ELSE N'Hidden' END AS StatusName,
               r.PrayedCount, r.IncludedInMassIntentions
        FROM Parish.PrayerRequest AS r
        WHERE r.UserId = @UserId AND r.ParishId = @ParishId AND r.IsDeleted = 0
        ORDER BY r.CreatedAt DESC, r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM Parish.PrayerRequest AS r WHERE r.UserId = @UserId AND r.ParishId = @ParishId AND r.IsDeleted = 0;
    END
    ELSE IF @ActionId = 6   -- summary
    BEGIN
        SELECT (SELECT COUNT(1) FROM Parish.PrayerRequest AS r
                WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now) AS IntentionCount,
               (SELECT ISNULL(SUM(CAST(r.PrayedCount AS bigint)), 0) FROM Parish.PrayerRequest AS r
                WHERE r.ParishId = @ParishId AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > @Now) AS PrayerCount,
               (SELECT COUNT(1) FROM Parish.PrayerChainMember AS c WHERE c.ParishId = @ParishId AND c.IsActive = 1) AS ChainMemberCount;
    END
    ELSE IF @ActionId = 7   -- delete the caller's own request (soft delete, whatever its status)
    BEGIN
        UPDATE Parish.PrayerRequest SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = @Now
        WHERE Id = @Id AND ParishId = @ParishId AND UserId = @UserId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE
        THROW 50001, N'Parish.usp_PrayerWall_Manage: unknown ActionId.', 1;
END
GO


DECLARE @Definition nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_PrayerRequest_Manage'));

IF @Definition IS NULL
    THROW 50001, 'Parish.usp_PrayerRequest_Manage does not exist: run 858 first.', 1;

IF @Definition NOT LIKE N'%Pending approval%'
BEGIN
    DECLARE @OldName nvarchar(200) = N'CASE r.Status WHEN 1 THEN N''Active'' WHEN 2 THEN N''Closed'' ELSE N''Hidden'' END',
            @NewName nvarchar(300) = N'CASE r.Status WHEN 1 THEN N''Active'' WHEN 2 THEN N''Closed'' WHEN 4 THEN N''Pending approval'' WHEN 5 THEN N''Declined'' ELSE N''Hidden'' END',
            @OldRange nvarchar(100) = N'IF @Status NOT BETWEEN 1 AND 3',
            @NewRange nvarchar(100) = N'IF @Status NOT BETWEEN 1 AND 5',
            @OldText nvarchar(100) = N'the status must be 1 to 3.',
            @NewText nvarchar(100) = N'the status must be 1 to 5.',
            @OldSet nvarchar(100) = N'SET Status = @Status, UpdatedBy = @UserId',
            @NewSet nvarchar(400) = N'SET ExpiresAt = CASE WHEN @Status = 1 AND Status = 4 AND Audience = 1 THEN DATEADD(DAY, 30, SYSUTCDATETIME()) ELSE ExpiresAt END, Status = @Status, UpdatedBy = @UserId';

    IF @Definition NOT LIKE N'%' + @OldName + N'%' OR @Definition NOT LIKE N'%' + @OldRange + N'%' OR @Definition NOT LIKE N'%' + @OldSet + N'%'
        THROW 50002, 'Parish.usp_PrayerRequest_Manage is not the expected text: check 858 before running this script.', 1;

    SET @Definition = REPLACE(@Definition, @OldName, @NewName);
    SET @Definition = REPLACE(@Definition, @OldRange, @NewRange);
    SET @Definition = REPLACE(@Definition, @OldText, @NewText);
    SET @Definition = REPLACE(@Definition, @OldSet, @NewSet);
    -- The live text begins "CREATE   PROCEDURE" (spacing varies): keep everything from the word PROCEDURE and put ALTER in front.
    SET @Definition = N'ALTER ' + SUBSTRING(@Definition, CHARINDEX(N'PROCEDURE', @Definition), LEN(@Definition));

    EXEC sys.sp_executesql @Definition;
END
GO