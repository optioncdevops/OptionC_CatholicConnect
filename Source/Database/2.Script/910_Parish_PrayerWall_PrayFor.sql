-- =============================================================================================================
-- Script      : 910_Parish_PrayerWall_PrayFor.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Defect DEF-088: a prayer request saved with an empty "Your Intention" showed as a blank card on the Prayer Wall. The wall list did not return the "Pray For" text, so the
--               card (which shows the intention, else Pray For) had nothing to show. The wall list now returns Pray For too.
-- Objects     :
--   Parish.usp_PrayerWall_Manage   replaces the body of 858 (as changed by 872 to 874); same parameters, ActionIds and result shapes except ActionId 4 (wall list), which returns one more
--                 column, PrayFor, after Id. The other ActionIds are the 858 text unchanged.
-- Indexes     : none new; the query is unchanged apart from the extra column of the same row.
-- Plan check  : not needed (one more column of the rows already read; no new predicate).
-- Depends on  : 858_Parish_Prayer_Combined.sql.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish. Run 910 again after every run of 858 (or 884, which holds a copy of 858).
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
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

        DECLARE @MemberId int;
        SELECT @MemberId = m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.UserId IS NOT NULL AND m.ParishId = @ParishId AND m.IsDeleted = 0;

        INSERT INTO Parish.PrayerRequest (ParishId, UserId, MemberId, PrayFor, Category, Intention, PostedAs, Audience, IsAnonymous, IncludeInPrayersOfFaithful, ExpiresAt, CreatedBy, CreatedAt)
        VALUES (@ParishId, @UserId, @MemberId, @PrayFor, @Category, ISNULL(@Intention, N''), NULLIF(LTRIM(RTRIM(@PostedAs)), N''), @Audience, ISNULL(@IsAnonymous, 0), ISNULL(@IncludeInPrayersOfFaithful, 0),
                CASE WHEN @Audience = 1 THEN DATEADD(DAY, 30, @Now) END, @UserId, @Now);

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
               r.IsAnonymous, r.CreatedAt, r.Status, CASE r.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Closed' ELSE N'Hidden' END AS StatusName,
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
