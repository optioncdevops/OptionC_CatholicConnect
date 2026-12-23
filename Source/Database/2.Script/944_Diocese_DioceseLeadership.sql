-- Diocese Details, Leadership history (owner request 2026-12-22): the Bishop, the Bishop's Secretary, the Vicar General and the Administrator are kept as a history, not only as the
-- current holder. dbo.Diocese.BishopId, BishopSecretaryId, VicarGeneralId and AdministratorId stay the CURRENT holder (the Parish Acutis service and every other reader are not
-- touched); Diocese.LeadershipHistory holds every holder of the four offices with the date joined, the date ended, and a note.
-- Diocese.LeadershipHistory   one row per holder: DioceseId, RoleKind (1 Bishop, 2 Bishop's Secretary, 3 Vicar General, 4 Administrator), PersonId (a user of the system, NULL for a
--                             past holder who is only a name), PersonName (the name shown), StartDate (joined on, NULL when not recorded), EndDate (ended on, NULL = the current
--                             holder), Notes (up to 500 characters), soft delete and audit columns. A filtered unique index allows one open row (the current holder) per diocese and role.
-- Seed: every current holder of dbo.Diocese gets one open row with StartDate NULL ("Not recorded"); nothing is rewritten when the script is run again.
-- Diocese.usp_DioceseLeadership_Record (new)   called only by Diocese.usp_Diocese_UpdateProfile inside its transaction: when a holder changed, the previous open row ends on the
--                             date the new holder joined (today when none is given) and a new open row starts; a holder with no history row yet is recorded with the given date (or NULL).
--                             @Result 1 recorded, -5 the date is before the previous holder's start date or inside another holder's period.
-- Diocese.usp_Diocese_UpdateProfile version 4 (version 3: script 941) takes @BishopJoinedOn, @BishopSecretaryJoinedOn, @VicarGeneralJoinedOn and @AdministratorJoinedOn (default NULL;
--                             used only for a holder that changed) and calls the procedure above; a new result -5 means the joined date conflicts with the history. Every other parameter
--                             and result (1 updated, 0 no such diocese, -2 person, -3 state outside the country, -4 name conflict) is unchanged.
-- Diocese.usp_DioceseLeadership_Manage (new), @ActionId in order with no gap (DefaultNumber in C#):
--   1 = list (One)      every history row of @DioceseId, bounded (four offices): Id, RoleKind, PersonId, PersonName, StartDate, EndDate, Notes, IsCurrent; current rows first per role.
--   2 = add (Two)       a PAST holder: @RoleKind, @PersonName, @StartDate, @EndDate, @Notes. Result: the new Id, or -3 the end date is before the start date, -5 the period overlaps
--                       another holder of the same office. The current holder is changed on the Diocese Details form, never here.
--   3 = update (Three)  @Id and the same fields. The current holder row (EndDate NULL) accepts only StartDate and Notes (a request to give it an EndDate is -6); a past row accepts
--                       PersonName, StartDate, EndDate and Notes. Result 1, 0 not found, -3, -5, -6.
--   4 = delete (Four)   soft delete of a past row. Result 1, 0 not found, -6 the row is the current holder.
--   Any other @ActionId: THROW 50001. The diocese always comes from @DioceseId (the token's diocese), never from the request.
-- Depends on: 003_dbo_Diocese.sql, 005_dbo_UserDetails.sql, 941_Diocese_Diocese_LandlineCountryCode.sql. Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.
-- Indexes: UX_LeadershipHistory_Open (one current holder per office), IX_LeadershipHistory_List (the list of a diocese by office and date).

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'Diocese.LeadershipHistory', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.LeadershipHistory
    (
        Id         int           IDENTITY (1, 1) NOT NULL,
        DioceseId  int           NOT NULL,
        RoleKind   tinyint       NOT NULL,
        PersonId   int           NULL,
        PersonName nvarchar(200) NOT NULL,
        StartDate  date          NULL,
        EndDate    date          NULL,
        Notes      nvarchar(500) NULL,
        IsDeleted  bit           NOT NULL CONSTRAINT DF_LeadershipHistory_IsDeleted DEFAULT (0),
        CreatedBy  int           NULL,
        CreatedAt  datetime2(3)  NOT NULL CONSTRAINT DF_LeadershipHistory_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy  int           NULL,
        UpdatedAt  datetime2(3)  NULL,
        CONSTRAINT PK_LeadershipHistory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_LeadershipHistory_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_LeadershipHistory_UserDetails FOREIGN KEY (PersonId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_LeadershipHistory_RoleKind CHECK (RoleKind BETWEEN 1 AND 4),
        CONSTRAINT CK_LeadershipHistory_Dates CHECK (StartDate IS NULL OR EndDate IS NULL OR EndDate >= StartDate)
    );
    CREATE UNIQUE INDEX UX_LeadershipHistory_Open ON Diocese.LeadershipHistory (DioceseId, RoleKind) WHERE EndDate IS NULL AND IsDeleted = 0;
    CREATE INDEX IX_LeadershipHistory_List ON Diocese.LeadershipHistory (DioceseId, RoleKind, StartDate) INCLUDE (PersonId, PersonName, EndDate, Notes) WHERE IsDeleted = 0;
END
GO

-- Seed: one open row per current holder, the date joined not recorded.
INSERT INTO Diocese.LeadershipHistory (DioceseId, RoleKind, PersonId, PersonName, StartDate, EndDate, Notes, CreatedBy)
SELECT d.Id, r.RoleKind, u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), NULL, NULL, NULL, NULL
FROM dbo.Diocese AS d
CROSS APPLY (VALUES (CAST(1 AS tinyint), d.BishopId), (CAST(2 AS tinyint), d.BishopSecretaryId), (CAST(3 AS tinyint), d.VicarGeneralId), (CAST(4 AS tinyint), d.AdministratorId)) AS r (RoleKind, PersonId)
INNER JOIN dbo.UserDetails AS u ON u.Id = r.PersonId
WHERE d.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM Diocese.LeadershipHistory AS h WHERE h.DioceseId = d.Id AND h.RoleKind = r.RoleKind AND h.EndDate IS NULL AND h.IsDeleted = 0);
GO

CREATE OR ALTER PROCEDURE Diocese.usp_DioceseLeadership_Record
    @DioceseId int,
    @RoleKind  tinyint,
    @PersonId  int  = NULL,
    @Changed   bit,
    @JoinedOn  date = NULL,
    @ByUserId  int  = NULL,
    @Result    int  OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SET @Result = 1;
    DECLARE @OpenId int, @OpenStart date;

    SELECT TOP (1) @OpenId = h.Id, @OpenStart = h.StartDate
    FROM Diocese.LeadershipHistory AS h
    WHERE h.DioceseId = @DioceseId AND h.RoleKind = @RoleKind AND h.EndDate IS NULL AND h.IsDeleted = 0
    ORDER BY h.Id DESC;

    IF @Changed = 0
    BEGIN
        -- The holder did not change: a holder who has no history row yet is recorded, with the date given (or not recorded).
        IF @OpenId IS NULL AND @PersonId IS NOT NULL
            INSERT INTO Diocese.LeadershipHistory (DioceseId, RoleKind, PersonId, PersonName, StartDate, CreatedBy)
            SELECT @DioceseId, @RoleKind, u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), @JoinedOn, @ByUserId
            FROM dbo.UserDetails AS u
            WHERE u.Id = @PersonId;
        RETURN;
    END

    DECLARE @Effective date = ISNULL(@JoinedOn, CAST(SYSUTCDATETIME() AS date));

    IF @OpenId IS NOT NULL AND @OpenStart IS NOT NULL AND @Effective < @OpenStart
    BEGIN
        SET @Result = -5;
        RETURN;
    END

    IF @PersonId IS NOT NULL
       AND EXISTS (SELECT 1 FROM Diocese.LeadershipHistory AS h
                   WHERE h.DioceseId = @DioceseId AND h.RoleKind = @RoleKind AND h.IsDeleted = 0 AND h.EndDate IS NOT NULL AND h.EndDate > @Effective)
    BEGIN
        SET @Result = -5;
        RETURN;
    END

    IF @OpenId IS NOT NULL
        UPDATE Diocese.LeadershipHistory
        SET EndDate = @Effective, UpdatedBy = @ByUserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @OpenId;

    IF @PersonId IS NOT NULL
        INSERT INTO Diocese.LeadershipHistory (DioceseId, RoleKind, PersonId, PersonName, StartDate, CreatedBy)
        SELECT @DioceseId, @RoleKind, u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), @Effective, @ByUserId
        FROM dbo.UserDetails AS u
        WHERE u.Id = @PersonId;
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Diocese_UpdateProfile
    @DioceseId         int,
    @Name              nvarchar(250),
    @Motto             nvarchar(50)  = NULL,
    @BishopId          int           = NULL,
    @BishopSecretaryId int           = NULL,
    @VicarGeneralId    int           = NULL,
    @AdministratorId   int           = NULL,
    @StartedOn         date,
    @EstablishedOn     date,
    @AddressLine1      nvarchar(255),
    @AddressLine2      nvarchar(255) = NULL,
    @City              nvarchar(50),
    @StateId           int,
    @ZipCode           nvarchar(10),
    @CountryId         int,
    @Email             nvarchar(255),
    @Mobile            nvarchar(20),
    @LandlineCountryCode nvarchar(5) = NULL,
    @Phone             nvarchar(20)  = NULL,
    @Fax               nvarchar(15)  = NULL,
    @Website           nvarchar(255) = NULL,
    @History           nvarchar(max) = NULL,
    @Notes             nvarchar(max) = NULL,
    @BishopJoinedOn    date          = NULL,
    @BishopSecretaryJoinedOn date    = NULL,
    @VicarGeneralJoinedOn date       = NULL,
    @AdministratorJoinedOn date      = NULL,
    @UpdatedBy         int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @BishopRoleId int = 4, @PastorRoleId int = 6;
    DECLARE @CurrentBishopId int, @CurrentSecretaryId int, @CurrentVicarGeneralId int, @CurrentAdministratorId int;

    SELECT @CurrentBishopId = BishopId, @CurrentSecretaryId = BishopSecretaryId, @CurrentVicarGeneralId = VicarGeneralId, @CurrentAdministratorId = AdministratorId
    FROM dbo.Diocese
    WHERE Id = @DioceseId AND IsDeleted = 0;

    IF @@ROWCOUNT = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    DECLARE @Person TABLE (PersonId int NOT NULL, RoleId int NOT NULL);
    INSERT INTO @Person (PersonId, RoleId)
    SELECT p.PersonId, p.RoleId
    FROM (VALUES (@BishopId, @CurrentBishopId, @BishopRoleId),
                 (@AdministratorId, @CurrentAdministratorId, @BishopRoleId),
                 (@BishopSecretaryId, @CurrentSecretaryId, @PastorRoleId),
                 (@VicarGeneralId, @CurrentVicarGeneralId, @PastorRoleId)) AS p (PersonId, CurrentId, RoleId)
    WHERE p.PersonId IS NOT NULL AND (p.CurrentId IS NULL OR p.PersonId <> p.CurrentId);

    IF EXISTS (SELECT 1
               FROM @Person AS p
               WHERE NOT EXISTS (SELECT 1
                                 FROM dbo.UserDetails AS u
                                 WHERE u.Id = p.PersonId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                                   AND (u.PrimaryRoleId = p.RoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = p.RoleId))))
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.Id = @StateId AND s.CountryId = @CountryId)
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF EXISTS (SELECT 1 FROM dbo.Diocese WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND IsDeleted = 0 AND Id <> @DioceseId)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE dbo.Diocese
        SET Name = @Name, Motto = @Motto, BishopId = @BishopId, BishopSecretaryId = @BishopSecretaryId, VicarGeneralId = @VicarGeneralId,
            AdministratorId = @AdministratorId, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1,
            AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Email = @Email,
            Mobile = @Mobile, LandlineCountryCode = @LandlineCountryCode, Phone = @Phone, Fax = @Fax, Website = @Website, History = @History, Notes = @Notes,
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @DioceseId AND IsDeleted = 0;

        -- The leadership history follows the four offices: a changed holder ends the previous row and starts a new one (script 944).
        DECLARE @Changed bit, @Recorded int;

        SET @Changed = CASE WHEN ISNULL(@BishopId, 0) <> ISNULL(@CurrentBishopId, 0) THEN 1 ELSE 0 END;
        EXEC Diocese.usp_DioceseLeadership_Record @DioceseId = @DioceseId, @RoleKind = 1, @PersonId = @BishopId, @Changed = @Changed, @JoinedOn = @BishopJoinedOn, @ByUserId = @UpdatedBy, @Result = @Recorded OUTPUT;
        IF @Recorded <> 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -5 AS Result;
            RETURN;
        END

        SET @Changed = CASE WHEN ISNULL(@BishopSecretaryId, 0) <> ISNULL(@CurrentSecretaryId, 0) THEN 1 ELSE 0 END;
        EXEC Diocese.usp_DioceseLeadership_Record @DioceseId = @DioceseId, @RoleKind = 2, @PersonId = @BishopSecretaryId, @Changed = @Changed, @JoinedOn = @BishopSecretaryJoinedOn, @ByUserId = @UpdatedBy, @Result = @Recorded OUTPUT;
        IF @Recorded <> 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -5 AS Result;
            RETURN;
        END

        SET @Changed = CASE WHEN ISNULL(@VicarGeneralId, 0) <> ISNULL(@CurrentVicarGeneralId, 0) THEN 1 ELSE 0 END;
        EXEC Diocese.usp_DioceseLeadership_Record @DioceseId = @DioceseId, @RoleKind = 3, @PersonId = @VicarGeneralId, @Changed = @Changed, @JoinedOn = @VicarGeneralJoinedOn, @ByUserId = @UpdatedBy, @Result = @Recorded OUTPUT;
        IF @Recorded <> 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -5 AS Result;
            RETURN;
        END

        SET @Changed = CASE WHEN ISNULL(@AdministratorId, 0) <> ISNULL(@CurrentAdministratorId, 0) THEN 1 ELSE 0 END;
        EXEC Diocese.usp_DioceseLeadership_Record @DioceseId = @DioceseId, @RoleKind = 4, @PersonId = @AdministratorId, @Changed = @Changed, @JoinedOn = @AdministratorJoinedOn, @ByUserId = @UpdatedBy, @Result = @Recorded OUTPUT;
        IF @Recorded <> 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -5 AS Result;
            RETURN;
        END

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Diocese_Name%'
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END;

        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_DioceseLeadership_Manage
    @ActionId   int,
    @DioceseId  int,
    @Id         int           = NULL,
    @RoleKind   tinyint       = NULL,
    @PersonName nvarchar(200) = NULL,
    @StartDate  date          = NULL,
    @EndDate    date          = NULL,
    @Notes      nvarchar(500) = NULL,
    @UserId     int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 4
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @RowRoleKind tinyint, @RowEndDate date;

    IF @ActionId = 1        -- list
    BEGIN
        SELECT h.Id, h.RoleKind, h.PersonId, h.PersonName, h.StartDate, h.EndDate, h.Notes, CAST(CASE WHEN h.EndDate IS NULL THEN 1 ELSE 0 END AS bit) AS IsCurrent
        FROM Diocese.LeadershipHistory AS h
        WHERE h.DioceseId = @DioceseId AND h.IsDeleted = 0
        ORDER BY h.RoleKind, CASE WHEN h.EndDate IS NULL THEN 0 ELSE 1 END, h.StartDate DESC, h.Id DESC;
        RETURN;
    END

    IF @ActionId = 2        -- add a past holder
    BEGIN
        IF @EndDate < @StartDate
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Diocese.LeadershipHistory AS h
                   WHERE h.DioceseId = @DioceseId AND h.RoleKind = @RoleKind AND h.IsDeleted = 0 AND h.StartDate IS NOT NULL
                     AND @StartDate <= ISNULL(h.EndDate, CAST('9999-12-31' AS date)) AND h.StartDate <= @EndDate)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        INSERT INTO Diocese.LeadershipHistory (DioceseId, RoleKind, PersonId, PersonName, StartDate, EndDate, Notes, CreatedBy)
        VALUES (@DioceseId, @RoleKind, NULL, LTRIM(RTRIM(@PersonName)), @StartDate, @EndDate, NULLIF(LTRIM(RTRIM(@Notes)), N''), @UserId);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    SELECT @RowRoleKind = h.RoleKind, @RowEndDate = h.EndDate
    FROM Diocese.LeadershipHistory AS h
    WHERE h.Id = @Id AND h.DioceseId = @DioceseId AND h.IsDeleted = 0;

    IF @@ROWCOUNT = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 3        -- update
    BEGIN
        IF @RowEndDate IS NULL AND @EndDate IS NOT NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        -- A past row keeps both dates (an empty end date would make it a second current holder); a date range that ends before it starts is refused.
        IF (@RowEndDate IS NOT NULL AND (@StartDate IS NULL OR @EndDate IS NULL)) OR (@StartDate IS NOT NULL AND @EndDate IS NOT NULL AND @EndDate < @StartDate)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @StartDate IS NOT NULL
           AND EXISTS (SELECT 1 FROM Diocese.LeadershipHistory AS h
                       WHERE h.DioceseId = @DioceseId AND h.RoleKind = @RowRoleKind AND h.IsDeleted = 0 AND h.Id <> @Id AND h.StartDate IS NOT NULL
                         AND @StartDate <= ISNULL(h.EndDate, CAST('9999-12-31' AS date)) AND h.StartDate <= ISNULL(@EndDate, CAST('9999-12-31' AS date)))
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        UPDATE Diocese.LeadershipHistory
        SET PersonName = CASE WHEN @RowEndDate IS NULL THEN PersonName ELSE LTRIM(RTRIM(@PersonName)) END,
            StartDate = @StartDate,
            EndDate = CASE WHEN @RowEndDate IS NULL THEN NULL ELSE @EndDate END,
            Notes = NULLIF(LTRIM(RTRIM(@Notes)), N''),
            UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

        SELECT 1 AS Result;
        RETURN;
    END

    -- 4 = delete (soft): only a past row
    IF @RowEndDate IS NULL
    BEGIN
        SELECT -6 AS Result;
        RETURN;
    END

    UPDATE Diocese.LeadershipHistory
    SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
    WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

    SELECT 1 AS Result;
END
GO
