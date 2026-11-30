-- ParishAcutis CFR user sync (owner request 2026-11-30): a user added in the Diocese or Parish portal (Pastors, Religious Men / Women, Seminarians, Staff, Families, Members) is pushed to CFR by the
-- ParishAcutis background worker within a minute, when its diocese, parish or mission is already ENABLED in CFR (its latest real push succeeded; script 604). When the e-mail of a user that CFR
-- already accepted is changed, the user is pushed again: CFR (CreateUser with the same external user id and a new e-mail) retires the old entry of this product and organization and creates a NEW
-- entry for the new e-mail; the old CFR identity and its other products are untouched (DataSync 030 / 035 in the CFR project). Nothing in the Diocese and Parish write procedures changes: the worker
-- finds the users that need a push from the data itself.
-- ParishAcutis.CfrSyncUserState: one row per CFR user entry (EntityType DioceseUser or ParishUser, EntityId = dbo.UserDetails.Id) that the worker has handled:
--   EmailHash  SHA-256 of the lower-case, trimmed e-mail that was last pushed (no e-mail text is stored: a different hash means the e-mail changed)
--   Status     1 accepted by CFR, 0 failed or skipped (a retry waits until NextAttemptAt; after @MaxAttempts failures it waits for a change of the e-mail)
--   Attempts, NextAttemptAt, SyncedAt, UpdatedAt
-- The table is seeded here from the audit: a user whose latest real push was accepted gets a row with its current e-mail, so the worker does not push everybody again.
-- ParishAcutis.usp_CfrSyncUser_Manage, @ActionId in ascending order with no gap (DefaultNumber One and Two):
--   1 (One) list   @Kind (1 Diocese users, 2 Parish users), @BatchSize, @MaxAttempts: up to @BatchSize users of the kind, lowest id first, whose organization is enabled and that have no state row, or
--                  whose e-mail changed since the last push, or whose last push failed and is due (NextAttemptAt passed, Attempts < @MaxAttempts). Result: EntityType, EntityId, Attempts (0 after
--                  an e-mail change). Only active, unlocked users with portal access are in the source view (script 158), so a deactivated user is never listed.
--   2 (Two) mark   @EntityTypeId (4 DioceseUser, 5 ParishUser), @EntityId, @Success, @Attempts (as listed), @DelayMinutes: records the result with the CURRENT e-mail hash. Success = 1: Status 1, Attempts 0.
--                  Success = 0: Status 0, Attempts + 1, NextAttemptAt = now + @DelayMinutes. Result: RowsAffected (0 when the user is no longer in the source view).
-- Cost: one pass over the users of one kind (about 13,000 parish users on the development database) with an indexed audit look-up of the organization; the worker runs it once a minute.
-- Depends on: 158_ParishAcutis_CfrSync.sql, 604_ParishAcutis_CfrSync_EnableAndUsers.sql. Safe to run more than once. No secrets, no personal data (only hashes).
-- Apply: sqlcmd -C -I -b -i 606_ParishAcutis_CfrSyncUser.sql
GO

IF OBJECT_ID(N'ParishAcutis.CfrSyncUserState', N'U') IS NULL
BEGIN
    CREATE TABLE ParishAcutis.CfrSyncUserState
    (
        EntityType    varchar(20)  NOT NULL,
        EntityId      int          NOT NULL,
        EmailHash     binary(32)   NOT NULL,
        Status        tinyint      NOT NULL,
        Attempts      int          NOT NULL CONSTRAINT DF_CfrSyncUserState_Attempts DEFAULT (0),
        NextAttemptAt datetime2(3) NULL,
        SyncedAt      datetime2(3) NULL,
        UpdatedAt     datetime2(3) NOT NULL CONSTRAINT DF_CfrSyncUserState_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_CfrSyncUserState PRIMARY KEY CLUSTERED (EntityType, EntityId),
        CONSTRAINT CK_CfrSyncUserState_Status CHECK (Status IN (0, 1)),
        CONSTRAINT CK_CfrSyncUserState_EntityType CHECK (EntityType IN ('DioceseUser', 'ParishUser'))
    );
END
GO

-- Seed once from the audit: users whose latest real push was accepted (their e-mail at this moment is taken as the pushed one).
INSERT INTO ParishAcutis.CfrSyncUserState (EntityType, EntityId, EmailHash, Status, Attempts, NextAttemptAt, SyncedAt)
SELECT s.EntityType, s.EntityId, HASHBYTES('SHA2_256', LOWER(LTRIM(RTRIM(ISNULL(s.Email, N''))))), 1, 0, NULL, l.ProcessedDate
FROM ParishAcutis.vw_CfrSyncSource AS s
INNER JOIN ParishAcutis.vw_CfrSyncLatest AS l ON l.EntityType = s.EntityType AND l.EntityId = s.EntityId AND l.Identifier = s.Identifier AND l.Success = 1
WHERE s.Stage IN (4, 5)
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.CfrSyncUserState AS st WHERE st.EntityType = s.EntityType AND st.EntityId = s.EntityId);
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_CfrSyncUser_Manage
    @ActionId     int,
    @Kind         tinyint = NULL,
    @BatchSize    int     = NULL,
    @MaxAttempts  int     = NULL,
    @EntityTypeId tinyint = NULL,
    @EntityId     int     = NULL,
    @Success      bit     = NULL,
    @Attempts     int     = NULL,
    @DelayMinutes int     = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1   -- users to push
    BEGIN
        IF @Kind IS NULL OR @Kind NOT IN (1, 2) OR @BatchSize IS NULL OR @BatchSize < 1 OR @MaxAttempts IS NULL OR @MaxAttempts < 1
            THROW 50160, 'Kind, batch size or maximum attempts is not valid.', 1;

        DECLARE @Now datetime2(3) = SYSUTCDATETIME();

        SELECT TOP (@BatchSize) s.EntityType, s.EntityId,
               CASE WHEN st.EntityId IS NOT NULL AND st.EmailHash = h.EmailHash THEN st.Attempts ELSE 0 END AS Attempts
        FROM ParishAcutis.vw_CfrSyncSource AS s
        CROSS APPLY (VALUES (HASHBYTES('SHA2_256', LOWER(LTRIM(RTRIM(ISNULL(s.Email, N''))))))) AS h (EmailHash)
        CROSS APPLY (VALUES (CASE s.Stage WHEN 4 THEN 'Diocese' WHEN 5 THEN CASE WHEN s.MainParishId IS NULL THEN 'Parish' ELSE 'Mission' END END)) AS pt (ParentType)
        CROSS APPLY (SELECT TOP (1) pa.Success
                     FROM ParishAcutis.CfrSyncAudit AS pa
                     WHERE pa.EntityType = pt.ParentType AND pa.EntityId = s.OrgId AND pa.Identifier = CAST(s.OrgId AS varchar(50)) AND pa.DryRun = 0
                     ORDER BY pa.ProcessedDate DESC, pa.Id DESC) AS pl
        LEFT JOIN ParishAcutis.CfrSyncUserState AS st ON st.EntityType = s.EntityType AND st.EntityId = s.EntityId
        WHERE s.Stage = CASE @Kind WHEN 1 THEN 4 ELSE 5 END
          AND pl.Success = 1
          AND (   st.EntityId IS NULL
               OR st.EmailHash <> h.EmailHash
               OR (st.Status = 0 AND st.Attempts < @MaxAttempts AND st.NextAttemptAt <= @Now))
        ORDER BY s.EntityId
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- record the result of a push
    BEGIN
        DECLARE @TypeName varchar(20) = CASE @EntityTypeId WHEN 4 THEN 'DioceseUser' WHEN 5 THEN 'ParishUser' END;
        IF @TypeName IS NULL OR @EntityId IS NULL OR @Success IS NULL
            THROW 50160, 'The result of the user push is incomplete.', 1;

        DECLARE @Hash binary(32) = (SELECT TOP (1) HASHBYTES('SHA2_256', LOWER(LTRIM(RTRIM(ISNULL(s.Email, N'')))))
                                    FROM ParishAcutis.vw_CfrSyncSource AS s WHERE s.EntityType = @TypeName AND s.EntityId = @EntityId);
        IF @Hash IS NULL
        BEGIN
            SELECT CAST(0 AS int) AS RowsAffected;
            RETURN;
        END

        DECLARE @Stamp datetime2(3) = SYSUTCDATETIME();
        MERGE ParishAcutis.CfrSyncUserState AS target
        USING (SELECT @TypeName AS EntityType, @EntityId AS EntityId) AS source
        ON target.EntityType = source.EntityType AND target.EntityId = source.EntityId
        WHEN MATCHED THEN
            UPDATE SET EmailHash = @Hash,
                       Status = CASE WHEN @Success = 1 THEN 1 ELSE 0 END,
                       Attempts = CASE WHEN @Success = 1 THEN 0 ELSE ISNULL(@Attempts, 0) + 1 END,
                       NextAttemptAt = CASE WHEN @Success = 1 THEN NULL ELSE DATEADD(MINUTE, ISNULL(@DelayMinutes, 1), @Stamp) END,
                       SyncedAt = CASE WHEN @Success = 1 THEN @Stamp ELSE target.SyncedAt END,
                       UpdatedAt = @Stamp
        WHEN NOT MATCHED THEN
            INSERT (EntityType, EntityId, EmailHash, Status, Attempts, NextAttemptAt, SyncedAt)
            VALUES (@TypeName, @EntityId, @Hash, CASE WHEN @Success = 1 THEN 1 ELSE 0 END, CASE WHEN @Success = 1 THEN 0 ELSE ISNULL(@Attempts, 0) + 1 END,
                    CASE WHEN @Success = 1 THEN NULL ELSE DATEADD(MINUTE, ISNULL(@DelayMinutes, 1), @Stamp) END, CASE WHEN @Success = 1 THEN @Stamp END);

        SELECT CAST(1 AS int) AS RowsAffected;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
