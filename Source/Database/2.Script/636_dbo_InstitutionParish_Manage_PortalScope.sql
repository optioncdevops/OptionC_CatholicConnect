-- Institutions, phase IN1 (the switch-over): dbo.usp_InstitutionParish_Manage version 2, the supporting parishes of an institution (decision IN12) for the three owner
-- portals. Copied from 624 (version 1, Diocese only); the actions, parameters and results are unchanged, the caller's portal is new (from the token, never the request):
--   Diocese caller        @DioceseId. Reads the links of every institution of the diocese; writes those of kinds 1 and 4 (as 624).
--   Parish caller         @DioceseId and @UserParishId (the parish with its mission parishes, IN24). Reads the links of an institution the parish reads (owned, located in,
--                         supported: the rule of dbo.usp_Institution_Manage version 2, script 635); writes those of an institution of kind 2 the parish owns.
--   Congregation caller   @CongregationId with @ProvinceId / @HouseId of the token. Reads and writes the links of an institution of kind 3 owned by one of the presences of
--                         Congregation.fn_PortalScope (443: the province of a Provincial).
-- The supporting parish (@ParishId) must be a live parish of the institution's diocese. A write on an institution the caller does not own answers -3.
-- Actions (@ActionId, DefaultNumber in C#): 1 insert, 2 end, 3 delete (soft), 4 list; results as 624.
-- Unknown ActionId: THROW 50001.
-- Depends on: 624 (replaced), 620, 460 (dbo.CongregationPresence). Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: as 624, plus IX_Parish_MainParishId and IX_InstitutionParish_ParishId (parish scope).

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_InstitutionParish_Manage
    @ActionId      int,
    @DioceseId     int           = NULL,
    @UserParishId  int           = NULL,
    @CongregationId int          = NULL,
    @ProvinceId    int           = NULL,
    @HouseId       int           = NULL,
    @Id            int           = NULL,
    @InstitutionId int           = NULL,
    @ParishId      int           = NULL,
    @StartedOn     date          = NULL,
    @EndedOn       date          = NULL,
    @Notes         nvarchar(500) = NULL,
    @CreatedBy     int           = NULL,
    @UpdatedBy     int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 4
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Kind tinyint, @OwnerParishId int, @RowStartedOn date;

    -- An end or delete works on a link; its institution is taken from the row.
    IF @ActionId IN (2, 3)
        SELECT @InstitutionId = ip.InstitutionId, @RowStartedOn = ip.StartedOn
        FROM dbo.InstitutionParish AS ip
        WHERE ip.Id = @Id AND ip.IsDeleted = 0 AND (@ActionId = 3 OR ip.EndedOn IS NULL);

    -- The caller's portal (from the token): 1 diocese, 2 parish (with its missions, IN24), 3 congregation.
    DECLARE @Caller tinyint = CASE WHEN @CongregationId > 0 THEN 3 WHEN @UserParishId > 0 THEN 2 ELSE 1 END;
    DECLARE @Parishes TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @Owned bit, @RowDioceseId int;

    IF @Caller = 2
        INSERT INTO @Parishes (Id)
        SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId AND IsDeleted = 0 AND (Id = @UserParishId OR MainParishId = @UserParishId);

    SELECT @Kind = i.SponsorKind, @OwnerParishId = i.SponsorParishId, @RowDioceseId = i.DioceseId,
           @Owned = CASE WHEN (@Caller = 1 AND i.SponsorKind IN (1, 4))
                              OR (@Caller = 2 AND i.SponsorKind = 2 AND EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.SponsorParishId))
                              OR @Caller = 3 THEN 1 ELSE 0 END
    FROM dbo.Institution AS i
    WHERE i.Id = @InstitutionId AND i.IsDeleted = 0
      AND (   (@Caller = 1 AND i.DioceseId = @DioceseId)
           OR (@Caller = 2 AND i.DioceseId = @DioceseId
               AND (EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.SponsorParishId OR x.Id = i.LocatedInParishId)
                    OR EXISTS (SELECT 1 FROM dbo.InstitutionParish AS l INNER JOIN @Parishes AS x ON x.Id = l.ParishId
                               WHERE l.InstitutionId = i.Id AND l.IsDeleted = 0 AND l.EndedOn IS NULL)))
           OR (@Caller = 3 AND i.SponsorKind = 3
               AND EXISTS (SELECT 1 FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s WHERE s.PresenceId = i.SponsorPresenceId)));

    SET @DioceseId = @RowDioceseId;

    IF @Kind IS NULL
    BEGIN
        IF @ActionId = 4
            SELECT TOP (0) CAST(0 AS int) AS Id;
        ELSE
            SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2, 3) AND @Owned = 0
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @ParishId = @OwnerParishId
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        BEGIN TRY
            INSERT INTO dbo.InstitutionParish (InstitutionId, ParishId, StartedOn, Notes, CreatedBy)
            VALUES (@InstitutionId, @ParishId, @StartedOn, @Notes, @CreatedBy);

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
    ELSE IF @ActionId = 2   -- end
    BEGIN
        IF @EndedOn IS NULL OR @EndedOn < @RowStartedOn
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE dbo.InstitutionParish
        SET EndedOn = @EndedOn, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND IsDeleted = 0 AND EndedOn IS NULL;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        UPDATE dbo.InstitutionParish
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE                    -- 4 = list
    BEGIN
        SELECT ip.Id, ip.InstitutionId, ip.ParishId, pa.Name AS ParishName, ip.StartedOn, ip.EndedOn, ip.Notes,
               CAST(CASE WHEN ip.EndedOn IS NULL THEN 1 ELSE 0 END AS bit) AS IsCurrent
        FROM dbo.InstitutionParish AS ip
        INNER JOIN dbo.Parish AS pa ON pa.Id = ip.ParishId
        WHERE ip.InstitutionId = @InstitutionId AND ip.IsDeleted = 0
        ORDER BY CASE WHEN ip.EndedOn IS NULL THEN 0 ELSE 1 END, ip.StartedOn DESC, ip.Id DESC;
    END
END
GO
