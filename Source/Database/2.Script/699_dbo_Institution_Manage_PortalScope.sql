-- Institutions, phase IN1 (the switch-over): dbo.usp_Institution_Manage version 2, the institution register for the three owner portals (Doc/Migration/Institution/README.md
-- decisions IN3, IN5, IN6, IN22, IN23, IN24). Copied from 623 (version 1, Diocese only); the actions, their parameters and their results are unchanged, the caller's portal is new.
-- The portal comes from the server (the token), never from the request:
--   Diocese caller        @DioceseId, @ParishId NULL, @CongregationId NULL. Reads every institution of the diocese; writes kinds 1 Diocese and 4 Independent Catholic (as 623).
--   Parish caller         @DioceseId and @ParishId. The parish and, for a main parish, its mission parishes are "the parish" (IN24). Reads the institutions the parish owns
--                         (kind 2), those located in it and those it supports (an open dbo.InstitutionParish row); writes kind 2 owned by the parish (@SponsorParishId: the
--                         parish or one of its missions, else -5). A write on any other row answers -3.
--   Congregation caller   @CongregationId (no diocese: a congregation works in several), with @ProvinceId / @HouseId of the token: the presences come from
--                         Congregation.fn_PortalScope (443), so a Provincial sees only the presences of the province (as every Congregation portal procedure). Reads and writes kind 3 owned by one of its presences (@SponsorPresenceId: an active
--                         dbo.CongregationPresence of the congregation, else -11 "Add The Congregation To This Diocese First.", IN23); the institution's diocese is the
--                         presence's diocese. Similar names (7) and the parish list of the options (6) use the dioceses of its active presences.
-- Changes from 623 per action:
--   1 insert     + @SponsorParishId (parish caller), @SponsorPresenceId (congregation caller); the kind must be the caller's (diocese 1 or 4, parish 2, congregation 3) else -3.
--   2 update     the same owner rules; a parish may move the owner between itself and its missions, a congregation between its presences (the diocese follows the presence).
--   3, 8, 9      only on a row the caller owns, else -3.
--   4, 5, 10     only rows the caller reads (else not found / not listed); CanEdit = the caller owns the row.
--   6 options    result 2 has DioceseId (the congregation caller gets the parishes of every diocese it is present in); new result 5: the owners the caller may choose
--                (parish: itself and its missions; congregation: its active presences, Name = the diocese); empty for the diocese caller.
--   7 similar    the diocese of @SponsorPresenceId for the congregation caller (no presence: no rows).
--   4, 5         + DioceseName (and DioceseId on the list): the Congregation portal lists institutions of several dioceses.
--   5 list       + @ParishRelation (parish caller only, the tabs of the Parish portal page; NULL = everything the parish reads): 1 owned by the parish or one of its
--                missions (kind 2), 2 located in it or a mission, 3 supported by it or a mission (an open dbo.InstitutionParish row). Ignored for the diocese and
--                congregation callers. The page query and the count query carry the same filter. (Added while this script is still unapplied, IN1 parish slice.)
--   5 list       + @SponsorPresenceId as a list filter (every caller; NULL = no filter): only the kind 3 institutions owned by that presence (the Institutions tab of the
--                Diocese Congregation Details page, decision IN6). The same parameter is the owner input of actions 1, 2 and 7; action 5 reuses it as the filter, within the
--                caller's scope (a presence of another diocese gives no rows to a diocese caller). The page query and the count query carry the same filter. (Added while this
--                script is still unapplied, IN1 works slice.)
-- Results unchanged otherwise: -3, -4, -5, -6, -7, -8, -9, -10, -99 as in 623; new: -11 (congregation not present in that diocese).
-- Unknown ActionId: THROW 50001.
-- Depends on: 623 (replaced), 619 to 622, 460 (dbo.CongregationPresence). Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: as 623, plus IX_Institution_SponsorParishId, IX_Institution_LocatedInParishId, IX_InstitutionParish_ParishId (parish scope), IX_Institution_SponsorPresenceId
-- (congregation scope), IX_Parish_MainParishId (the missions of a parish).
-- Plan note (parish caller, actions 4 and 5): the read predicate of a parish caller is an OR of three index paths (IX_Institution_SponsorParishId,
-- IX_Institution_LocatedInParishId, IX_InstitutionParish_ParishId) over the parish and its missions, under OPTION (RECOMPILE). Not yet checked on volume: to be checked with
-- the plan script before IN1 closes.
-- Options result 2 (parishes) for the congregation caller is not paged or searched: it holds the parishes of the dioceses where the congregation has an active presence in
-- its portal scope (Congregation.fn_PortalScope), so it is bounded by those dioceses, as the diocese caller's list is bounded by its diocese (623); it feeds the Located In
-- select of the form and the parish select of Add Supporting Parish, which filter it by the diocese of the owner presence.
-- Changes to this unapplied script (standards review, IN1): the plan note and the options note above (header only, no logic change).

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Institution_Manage
    @ActionId              int,
    @DioceseId             int           = NULL,
    @ParishId              int           = NULL,
    @CongregationId        int           = NULL,
    @ProvinceId            int           = NULL,
    @HouseId               int           = NULL,
    @SponsorParishId       int           = NULL,
    @SponsorPresenceId     int           = NULL,
    @Id                    int           = NULL,
    @Name                  nvarchar(200) = NULL,
    @Code                  nvarchar(20)  = NULL,
    @InstitutionTypeId     int           = NULL,
    @SponsorKind           tinyint       = NULL,
    @LocatedInParishId     int           = NULL,
    @CatholicRecognitionOn date          = NULL,
    @EstablishedOn         date          = NULL,
    @ClosedOn              date          = NULL,
    @ClosedReason          nvarchar(500) = NULL,
    @AdminFirstName        nvarchar(100) = NULL,
    @AdminLastName         nvarchar(100) = NULL,
    @AdminEmail            nvarchar(255) = NULL,
    @IsActive              bit           = NULL,
    @CreatedBy             int           = NULL,
    @UpdatedBy             int           = NULL,
    @PageNumber            int           = 1,
    @PageSize              int           = 10,
    @Search                nvarchar(100) = NULL,
    @SortBy                nvarchar(50)  = NULL,
    @SortDescending        bit           = 0,
    @ParishRelation        tinyint       = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 10
        THROW 50001, 'Unknown ActionId.', 1;

    -- The caller's portal (from the token): 1 diocese, 2 parish (with its missions, IN24), 3 congregation (its presences, IN5).
    DECLARE @Caller tinyint = CASE WHEN @CongregationId > 0 THEN 3 WHEN @ParishId > 0 THEN 2 ELSE 1 END;
    DECLARE @Parishes TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @Presences TABLE (Id int NOT NULL PRIMARY KEY, DioceseId int NOT NULL, IsActive bit NOT NULL);

    IF @Caller = 2
        INSERT INTO @Parishes (Id)
        SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId AND IsDeleted = 0 AND (Id = @ParishId OR MainParishId = @ParishId);
    ELSE IF @Caller = 3
    BEGIN
        SET @DioceseId = NULL;
        INSERT INTO @Presences (Id, DioceseId, IsActive)
        SELECT s.PresenceId, s.DioceseId, CAST(CASE WHEN s.PresenceStatus = 1 THEN 1 ELSE 0 END AS bit)
        FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s;
    END

    DECLARE @RowKind tinyint, @RowEstablishedOn date, @RowClosedOn date, @RowDioceseId int, @RowOwned bit;

    -- The row of an update, delete, close, reopen, get or administrators read must be a live institution the caller reads.
    IF @ActionId IN (2, 3, 4, 8, 9, 10)
    BEGIN
        SELECT @RowKind = i.SponsorKind, @RowEstablishedOn = i.EstablishedOn, @RowClosedOn = i.ClosedOn, @RowDioceseId = i.DioceseId,
               @RowOwned = CASE WHEN (@Caller = 1 AND i.SponsorKind IN (1, 4))
                         OR (@Caller = 2 AND i.SponsorKind = 2 AND EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.SponsorParishId))
                         OR @Caller = 3 THEN 1 ELSE 0 END
        FROM dbo.Institution AS i
        WHERE i.Id = @Id AND i.IsDeleted = 0
          AND (   (@Caller = 1 AND i.DioceseId = @DioceseId)
               OR (@Caller = 2 AND i.DioceseId = @DioceseId
                   AND (EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.SponsorParishId OR x.Id = i.LocatedInParishId)
                        OR EXISTS (SELECT 1 FROM dbo.InstitutionParish AS ip INNER JOIN @Parishes AS x ON x.Id = ip.ParishId
                                   WHERE ip.InstitutionId = i.Id AND ip.IsDeleted = 0 AND ip.EndedOn IS NULL)))
               OR (@Caller = 3 AND i.SponsorKind = 3 AND EXISTS (SELECT 1 FROM @Presences AS x WHERE x.Id = i.SponsorPresenceId)));

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId IN (4, 10)
                SELECT TOP (0) CAST(0 AS int) AS Id;
            ELSE
                SELECT 0 AS Result;
            RETURN;
        END

        -- Each portal writes only what it owns (IN6, IN22).
        IF @ActionId IN (2, 3, 8, 9) AND @RowOwned = 0
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        SET @DioceseId = @RowDioceseId;
    END

    IF @ActionId IN (1, 2)
    BEGIN
        IF (@Caller = 1 AND ISNULL(@SponsorKind, 0) NOT IN (1, 4)) OR (@Caller = 2 AND ISNULL(@SponsorKind, 0) <> 2) OR (@Caller = 3 AND ISNULL(@SponsorKind, 0) <> 3)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @Caller = 2 AND NOT EXISTS (SELECT 1 FROM @Parishes WHERE Id = @SponsorParishId)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @Caller = 3
        BEGIN
            -- The institution lies in the diocese of the presence; a congregation records one only where it is present (IN23).
            SET @DioceseId = NULL;
            SELECT @DioceseId = DioceseId FROM @Presences WHERE Id = @SponsorPresenceId AND IsActive = 1;

            IF @DioceseId IS NULL
            BEGIN
                SELECT -11 AS Result;
                RETURN;
            END
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.InstitutionType WHERE Id = @InstitutionTypeId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @LocatedInParishId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @LocatedInParishId AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @SponsorKind = 4 AND @CatholicRecognitionOn IS NULL
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND @RowClosedOn IS NOT NULL AND @EstablishedOn IS NOT NULL AND @EstablishedOn > @RowClosedOn
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Institution WHERE DioceseId = @DioceseId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert: the institution, its starter job roles, the Admin's staff row
    BEGIN
        IF @AdminEmail IS NOT NULL AND (NULLIF(LTRIM(RTRIM(@AdminFirstName)), N'') IS NULL OR NULLIF(LTRIM(RTRIM(@AdminLastName)), N'') IS NULL)
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        DECLARE @NewId int;

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO dbo.Institution (InstitutionTypeId, Name, Code, SponsorKind, DioceseId, SponsorParishId, SponsorPresenceId, LocatedInParishId, CatholicRecognitionOn,
                                         EstablishedOn, CreatedBy)
            VALUES (@InstitutionTypeId, @Name, @Code, @SponsorKind, @DioceseId, CASE WHEN @SponsorKind = 2 THEN @SponsorParishId END,
                    CASE WHEN @SponsorKind = 3 THEN @SponsorPresenceId END, @LocatedInParishId, CASE WHEN @SponsorKind = 4 THEN @CatholicRecognitionOn END, @EstablishedOn,
                    @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Institution.JobRole (InstitutionId, Name, RoleCategoryId, SystemCode, DisplayOrder, CreatedBy)
            SELECT @NewId, t.Name, t.RoleCategoryId, t.SystemCode, t.DisplayOrder, @CreatedBy
            FROM Institution.JobRoleTemplate AS t
            WHERE t.InstitutionTypeId = @InstitutionTypeId;

            IF @AdminEmail IS NOT NULL
                INSERT INTO dbo.InstitutionStaff (InstitutionId, FirstName, LastName, Email, JobRoleId, DateFrom, IsPortalAdmin, CreatedBy)
                SELECT TOP (1) @NewId, LTRIM(RTRIM(@AdminFirstName)), LTRIM(RTRIM(@AdminLastName)), LTRIM(RTRIM(@AdminEmail)), r.Id, CAST(SYSUTCDATETIME() AS date), 1, @CreatedBy
                FROM Institution.JobRole AS r
                WHERE r.InstitutionId = @NewId AND r.RoleCategoryId = 1 AND r.IsDeleted = 0
                ORDER BY r.DisplayOrder, r.Id;

            COMMIT TRANSACTION;

            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update: the owner fields only (IN22)
    BEGIN
        BEGIN TRY
            UPDATE dbo.Institution
            SET Name = @Name, Code = @Code, InstitutionTypeId = @InstitutionTypeId, SponsorKind = @SponsorKind, DioceseId = @DioceseId,
                SponsorParishId = CASE WHEN @SponsorKind = 2 THEN @SponsorParishId END, SponsorPresenceId = CASE WHEN @SponsorKind = 3 THEN @SponsorPresenceId END,
                LocatedInParishId = @LocatedInParishId, CatholicRecognitionOn = CASE WHEN @SponsorKind = 4 THEN @CatholicRecognitionOn END, EstablishedOn = @EstablishedOn,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND IsDeleted = 0;

            SELECT @@ROWCOUNT AS Result;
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
    ELSE IF @ActionId = 3   -- delete: refused while someone other than the Admin currently works there
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.InstitutionStaff
                   WHERE InstitutionId = @Id AND IsDeleted = 0 AND DateTo IS NULL AND IsPortalAdmin = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        DECLARE @Deleted int;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE dbo.InstitutionStaff
            SET IsDeleted = 1, IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE InstitutionId = @Id AND IsDeleted = 0;

            UPDATE dbo.InstitutionParish
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE InstitutionId = @Id AND IsDeleted = 0;

            UPDATE Institution.JobRole
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE InstitutionId = @Id AND IsDeleted = 0;

            UPDATE dbo.Institution
            SET IsDeleted = 1, IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

            SET @Deleted = @@ROWCOUNT;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH

        SELECT @Deleted AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT i.Id, i.Name, i.Code, i.InstitutionTypeId, t.Name AS InstitutionTypeName, i.SponsorKind, i.DioceseId, i.SponsorParishId, i.SponsorPresenceId,
               CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'Independent Catholic' END AS OwnerName,
               d.Name AS DioceseName, i.LocatedInParishId, lp.Name AS LocatedInParishName, i.CatholicRecognitionOn, i.EstablishedOn, i.ClosedOn, i.ClosedReason, i.IsActive,
               @RowOwned AS CanEdit,
               i.AddressLine1, i.AddressLine2, i.City, i.StateId, s.Name AS StateName, i.ZipCode, i.CountryId, co.Name AS CountryName, i.Phone, i.Email, i.Website,
               i.Motto, i.Vision, i.Mission, i.LogoFileName,
               (SELECT COUNT(1) FROM dbo.InstitutionStaff AS st WHERE st.InstitutionId = i.Id AND st.IsDeleted = 0 AND st.DateTo IS NULL) AS StaffCount,
               (SELECT COUNT(1) FROM dbo.InstitutionDocument AS doc WHERE doc.InstitutionId = i.Id AND doc.IsDeleted = 0) AS DocumentCount,
               (SELECT COUNT(1) FROM dbo.InstitutionParish AS ip WHERE ip.InstitutionId = i.Id AND ip.IsDeleted = 0 AND ip.EndedOn IS NULL) AS SupportingParishCount
        FROM dbo.Institution AS i
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.Parish AS lp ON lp.Id = i.LocatedInParishId
        LEFT JOIN dbo.State AS s ON s.Id = i.StateId
        LEFT JOIN dbo.Country AS co ON co.Id = i.CountryId
        WHERE i.Id = @Id AND i.DioceseId = @DioceseId AND i.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT i.Id
        FROM dbo.Institution AS i
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.Parish AS lp ON lp.Id = i.LocatedInParishId
        WHERE i.IsDeleted = 0
          AND (   (@Caller = 1 AND i.DioceseId = @DioceseId)
               OR (@Caller = 2 AND i.DioceseId = @DioceseId
                   AND (EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.SponsorParishId OR x.Id = i.LocatedInParishId)
                        OR EXISTS (SELECT 1 FROM dbo.InstitutionParish AS ip INNER JOIN @Parishes AS x ON x.Id = ip.ParishId
                                   WHERE ip.InstitutionId = i.Id AND ip.IsDeleted = 0 AND ip.EndedOn IS NULL)))
               OR (@Caller = 3 AND i.SponsorKind = 3 AND EXISTS (SELECT 1 FROM @Presences AS x WHERE x.Id = i.SponsorPresenceId)))
          AND (@SponsorKind IS NULL OR i.SponsorKind = @SponsorKind)
          AND (@SponsorPresenceId IS NULL OR (i.SponsorKind = 3 AND i.SponsorPresenceId = @SponsorPresenceId))
          AND (@InstitutionTypeId IS NULL OR i.InstitutionTypeId = @InstitutionTypeId)
          AND (@IsActive IS NULL OR i.IsActive = @IsActive)
          AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
          AND (@ParishRelation IS NULL OR @Caller <> 2
               OR (@ParishRelation = 1 AND i.SponsorKind = 2 AND EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.SponsorParishId))
               OR (@ParishRelation = 2 AND EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.LocatedInParishId))
               OR (@ParishRelation = 3 AND EXISTS (SELECT 1 FROM dbo.InstitutionParish AS ip INNER JOIN @Parishes AS x ON x.Id = ip.ParishId
                                                   WHERE ip.InstitutionId = i.Id AND ip.IsDeleted = 0 AND ip.EndedOn IS NULL)))
        ORDER BY CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN t.Name END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN t.Name END DESC,
                 CASE WHEN @SortBy = N'owner' AND @SortDescending = 0 THEN CASE i.SponsorKind WHEN 1 THEN N'' WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'~' END END ASC,
                 CASE WHEN @SortBy = N'owner' AND @SortDescending = 1 THEN CASE i.SponsorKind WHEN 1 THEN N'' WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'~' END END DESC,
                 CASE WHEN @SortBy = N'parish' AND @SortDescending = 0 THEN lp.Name END ASC,
                 CASE WHEN @SortBy = N'parish' AND @SortDescending = 1 THEN lp.Name END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN i.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN i.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN i.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN i.IsActive END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'type', N'owner', N'parish', N'establishedOn', N'status') THEN i.Name END DESC,
                 i.Name ASC, i.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT i.Id, i.Name, i.Code, i.InstitutionTypeId, t.Name AS InstitutionTypeName, i.SponsorKind,
               CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'Independent Catholic' END AS OwnerName,
               i.DioceseId, d.Name AS DioceseName, i.LocatedInParishId, lp.Name AS LocatedInParishName, i.EstablishedOn, i.ClosedOn, i.IsActive,
               CAST(CASE WHEN (@Caller = 1 AND i.SponsorKind IN (1, 4))
                         OR (@Caller = 2 AND i.SponsorKind = 2 AND EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.SponsorParishId))
                         OR @Caller = 3 THEN 1 ELSE 0 END AS bit) AS CanEdit,
               (SELECT COUNT(1) FROM dbo.InstitutionStaff AS st WHERE st.InstitutionId = i.Id AND st.IsDeleted = 0 AND st.DateTo IS NULL) AS StaffCount,
               adm.AdminName
        FROM @Page AS pg
        INNER JOIN dbo.Institution AS i ON i.Id = pg.Id
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.Parish AS lp ON lp.Id = i.LocatedInParishId
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(CONCAT(st.FirstName, N' ', st.LastName))) AS AdminName
                     FROM dbo.InstitutionStaff AS st
                     WHERE st.InstitutionId = i.Id AND st.IsDeleted = 0 AND st.DateTo IS NULL AND st.IsPortalAdmin = 1
                     ORDER BY st.DateFrom, st.Id) AS adm
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Institution AS i
        WHERE i.IsDeleted = 0
          AND (   (@Caller = 1 AND i.DioceseId = @DioceseId)
               OR (@Caller = 2 AND i.DioceseId = @DioceseId
                   AND (EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.SponsorParishId OR x.Id = i.LocatedInParishId)
                        OR EXISTS (SELECT 1 FROM dbo.InstitutionParish AS ip INNER JOIN @Parishes AS x ON x.Id = ip.ParishId
                                   WHERE ip.InstitutionId = i.Id AND ip.IsDeleted = 0 AND ip.EndedOn IS NULL)))
               OR (@Caller = 3 AND i.SponsorKind = 3 AND EXISTS (SELECT 1 FROM @Presences AS x WHERE x.Id = i.SponsorPresenceId)))
          AND (@SponsorKind IS NULL OR i.SponsorKind = @SponsorKind)
          AND (@SponsorPresenceId IS NULL OR (i.SponsorKind = 3 AND i.SponsorPresenceId = @SponsorPresenceId))
          AND (@InstitutionTypeId IS NULL OR i.InstitutionTypeId = @InstitutionTypeId)
          AND (@IsActive IS NULL OR i.IsActive = @IsActive)
          AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
          AND (@ParishRelation IS NULL OR @Caller <> 2
               OR (@ParishRelation = 1 AND i.SponsorKind = 2 AND EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.SponsorParishId))
               OR (@ParishRelation = 2 AND EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.LocatedInParishId))
               OR (@ParishRelation = 3 AND EXISTS (SELECT 1 FROM dbo.InstitutionParish AS ip INNER JOIN @Parishes AS x ON x.Id = ip.ParishId
                                                   WHERE ip.InstitutionId = i.Id AND ip.IsDeleted = 0 AND ip.EndedOn IS NULL)))
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- options
    BEGIN
        SELECT Id, Name FROM dbo.InstitutionType WHERE IsActive = 1 ORDER BY SortOrder, Id;

        SELECT pa.Id, pa.Name, mp.Name AS Detail, pa.DioceseId
        FROM dbo.Parish AS pa
        LEFT JOIN dbo.Parish AS mp ON mp.Id = pa.MainParishId
        WHERE pa.IsDeleted = 0
          AND (pa.DioceseId = @DioceseId OR (@Caller = 3 AND pa.DioceseId IN (SELECT DioceseId FROM @Presences WHERE IsActive = 1)))
        ORDER BY pa.Name, pa.Id;

        SELECT Id, Name FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY SortOrder, Id;

        SELECT Id, Name FROM dbo.InstitutionDocumentType WHERE IsActive = 1 ORDER BY SortOrder, Id;

        -- The owners the caller may choose: the parish and its missions, or the congregation's active presences (Name = the diocese, IN23). Empty for the diocese.
        SELECT o.Id, o.Name, o.DioceseId
        FROM (SELECT pa.Id, pa.Name, pa.DioceseId
              FROM @Parishes AS x
              INNER JOIN dbo.Parish AS pa ON pa.Id = x.Id
              UNION ALL
              SELECT x.Id, d.Name, x.DioceseId
              FROM @Presences AS x
              INNER JOIN dbo.Diocese AS d ON d.Id = x.DioceseId
              WHERE x.IsActive = 1) AS o
        ORDER BY o.Name, o.Id;
    END
    ELSE IF @ActionId = 7   -- similar names in the diocese (IN26)
    BEGIN
        IF @Caller = 3
            SELECT @DioceseId = DioceseId FROM @Presences WHERE Id = @SponsorPresenceId;

        DECLARE @Key nvarchar(200) = CAST(LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(N' ' + ISNULL(@Name, N'') + N' ', N' saint ', N' st '),
                                     N'.', N''), N',', N''), N'''', N''), NCHAR(8217), N''), N'-', N''), N'&', N''), N' ', N'')) AS nvarchar(200));
        DECLARE @LooseKey nvarchar(200) = REPLACE(@Key, N's', N'');

        IF LEN(@Key) < 3
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id;
            RETURN;
        END

        SELECT TOP (10) i.Id, i.Name, t.Name AS InstitutionTypeName,
               CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'Independent Catholic' END AS OwnerName,
               CAST(CASE WHEN i.Name = @Name THEN 1 ELSE 0 END AS bit) AS IsExact
        FROM dbo.Institution AS i
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0 AND (@Id IS NULL OR i.Id <> @Id)
          AND (i.NameKey = @Key
               OR REPLACE(i.NameKey, N's', N'') = @LooseKey
               OR (LEN(@Key) >= 6 AND LEN(i.NameKey) >= 6 AND (CHARINDEX(@Key, i.NameKey) > 0 OR CHARINDEX(i.NameKey, @Key) > 0)))
        ORDER BY CASE WHEN i.Name = @Name THEN 0 WHEN i.NameKey = @Key THEN 1 ELSE 2 END, i.Name, i.Id
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 8   -- close (IN21)
    BEGIN
        IF @RowClosedOn IS NOT NULL
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END

        IF @ClosedOn IS NULL OR (@RowEstablishedOn IS NOT NULL AND @ClosedOn < @RowEstablishedOn)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE dbo.Institution
        SET ClosedOn = @ClosedOn, ClosedReason = @ClosedReason, IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 9   -- reopen
    BEGIN
        IF @RowClosedOn IS NULL
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END

        UPDATE dbo.Institution
        SET ClosedOn = NULL, ClosedReason = NULL, IsActive = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE                    -- 10 = administrators
    BEGIN
        SELECT st.Id, st.FirstName, st.LastName, st.Email, r.Name AS JobRoleName, st.DateFrom, st.IsActive,
               CAST(CASE WHEN st.AccountUserId IS NULL THEN 0 ELSE 1 END AS bit) AS HasAccount
        FROM dbo.InstitutionStaff AS st
        INNER JOIN Institution.JobRole AS r ON r.Id = st.JobRoleId
        WHERE st.InstitutionId = @Id AND st.IsDeleted = 0 AND st.DateTo IS NULL AND st.IsPortalAdmin = 1
        ORDER BY st.DateFrom, st.Id;
    END
END
GO
