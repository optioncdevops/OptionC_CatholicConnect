-- Parish: a Clergy Only prayer request notifies the parish priests (owner request 2026-12-14).
--
-- Parish.usp_CommunityPrayer_Manage (from script 698) is altered so that ActionId 1 (save), when @Visibility = 4 (Clergy Only), also inserts one
-- Parish.Notification for every active user of the same parish whose PrimaryRoleId is 6 Pastor, 11 Associate Pastor or 12 Assistant Pastor
-- (dbo.Role, script 004), except the requester. The insert and the notifications are one transaction. The other actions are unchanged:
--   1 = save (One)          inserts the request; Result the new Id; Clergy Only also notifies the priests (above)
--   2 = toggle prayed (Two) "I prayed" on or off for a live wall request (@Id); Result 1 added, 2 removed, 0 not found
--   3 = wall (Three)        one page of the live wall requests (Visibility 1 or 2), then the count
--   4 = mine (Four)         one page of the user's requests, then the count
--   5 = clergy (Five)       one page of the requests the clergy see (Visibility 1 or 4), then the count
--   any other value THROWs 50001.
-- Depends on: 004_dbo_Role.sql, 005_dbo_UserDetails.sql, 081_Parish_NotificationRequest.sql, 698_Parish_CommunicationCenter.sql. Safe to run more than once.

CREATE OR ALTER PROCEDURE Parish.usp_CommunityPrayer_Manage
    @ActionId      int,
    @ParishId      int,
    @UserId        int,
    @Id            int           = NULL,
    @PrayFor       nvarchar(100) = NULL,
    @Category      nvarchar(50)  = NULL,
    @Intention     nvarchar(400) = NULL,
    @Visibility    tinyint       = NULL,
    @ValidUntil    date          = NULL,
    @IncludeAtMass bit           = 0,
    @PriestContact bit           = 0,
    @PageNumber    int           = 1,
    @PageSize      int           = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @All tinyint = 1, @Wall tinyint = 2, @Clergy tinyint = 4;
    DECLARE @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12;

    IF @ActionId = 1
    BEGIN
        DECLARE @NewId int;
        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO Parish.CommunityPrayer (ParishId, UserId, PrayFor, Category, Intention, Visibility, ValidUntil, IncludeAtMass, PriestContact)
            VALUES (@ParishId, @UserId, NULLIF(LTRIM(RTRIM(@PrayFor)), N''), @Category, @Intention, @Visibility, @ValidUntil, @IncludeAtMass, @PriestContact);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            IF @Visibility = @Clergy
            BEGIN
                DECLARE @Requester nvarchar(210) = (SELECT LTRIM(RTRIM(ISNULL(FirstName, N'') + N' ' + ISNULL(LastName, N''))) FROM dbo.UserDetails WHERE Id = @UserId);
                DECLARE @Text nvarchar(2000) = LEFT(
                    ISNULL(N'For ' + NULLIF(LTRIM(RTRIM(@PrayFor)), N'') + N': ', N'') + @Intention
                    + CASE WHEN @PriestContact = 1 THEN N' (Asks for a priest to contact them.)' ELSE N'' END, 2000);

                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                SELECT @ParishId, u.Id, @UserId, LEFT(N'Prayer Request From ' + ISNULL(NULLIF(@Requester, N''), N'A Parishioner') + N' (' + @Category + N')', 200), @Text,
                       N'/communication-center/prayer-requests'
                FROM dbo.UserDetails AS u
                WHERE u.ParishId = @ParishId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.Id <> @UserId
                  AND u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId);
            END
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        SELECT @NewId AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.CommunityPrayer WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0 AND Visibility IN (@All, @Wall) AND ValidUntil >= @Today)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        DELETE FROM Parish.CommunityPrayerPrayed WHERE PrayerRequestId = @Id AND UserId = @UserId;
        IF @@ROWCOUNT > 0
        BEGIN
            SELECT 2 AS Result;
            RETURN;
        END

        INSERT INTO Parish.CommunityPrayerPrayed (PrayerRequestId, UserId) VALUES (@Id, @UserId);
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId IN (3, 4, 5)
    BEGIN
        SELECT r.Id, r.PrayFor, r.Category, r.Intention, r.Visibility, r.ValidUntil, r.IncludeAtMass, r.PriestContact, r.CreatedAt,
               LTRIM(u.FirstName + ISNULL(N' ' + LEFT(u.LastName, 1) + N'.', N'')) AS RequestedBy,
               (SELECT COUNT(1) FROM Parish.CommunityPrayerPrayed AS p WHERE p.PrayerRequestId = r.Id) AS PrayedCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.CommunityPrayerPrayed AS p WHERE p.PrayerRequestId = r.Id AND p.UserId = @UserId) THEN 1 ELSE 0 END AS bit) AS PrayedByMe
        FROM Parish.CommunityPrayer AS r
             JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND ((@ActionId = 3 AND r.Visibility IN (@All, @Wall) AND r.ValidUntil >= @Today)
            OR (@ActionId = 4 AND r.UserId = @UserId)
            OR (@ActionId = 5 AND r.Visibility IN (@All, @Clergy)))
        ORDER BY r.CreatedAt DESC, r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.CommunityPrayer AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND ((@ActionId = 3 AND r.Visibility IN (@All, @Wall) AND r.ValidUntil >= @Today)
            OR (@ActionId = 4 AND r.UserId = @UserId)
            OR (@ActionId = 5 AND r.Visibility IN (@All, @Clergy)))
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_CommunityPrayer_Manage: unknown @ActionId.', 1;
END
GO
