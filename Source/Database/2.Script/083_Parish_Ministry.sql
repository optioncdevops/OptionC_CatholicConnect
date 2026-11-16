-- The councils, associations and communities of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 7.1, 7.2 and 7.4, phase 7 step A; decisions P39 to
-- P42). Replaces the legacy Parish.CouncilDetails / CouncilMemberDetails, Parish.AssociateGroup / AssociateGroupMember and dbo.Communities / CommunityMembers
-- (three copies of one table pair), [Parish].[GetCouncilDetails], [ManageCouncilDetails], [ManageGroupDetails] and [ManageCommunities] (members deleted and
-- re-inserted from comma lists in a WHILE loop, no transaction, reads and deletes by bare id with no parish check, the creator overwritten on an edit).
--
-- Tables
--   Parish.Ministry        one council (Kind 2), association (1) or community (4) of a parish (the legacy type numbers): the name unique per parish and kind
--                          among the live rows, the establishment date, the status, vision, mission and description, soft delete, audit.
--   Parish.MinistryMember  a member of a ministry: the person (the institution office-bearer types: 10 a member of the parish, 6 a pastor of the diocese, 8 / 9 a
--                          religious person of the parish; one of MemberId, UserId, ReligiousPersonId), the management role (dbo.ManagementRole), the date of
--                          joining, the status (1 Active, 2 Inactive, 3 Exit) and the exit date, present exactly when the status is Exit; one live row per
--                          ministry, role and person.
--
-- Parish.usp_Ministry_Manage, @ActionId in ascending order with no gaps; @Kind is the controller's, every action is scoped to the parish and the kind:
--   1 = insert (DefaultNumber.One)    Result: the new Id, or 0 parish gone, -99 the name exists for the kind in the parish
--   2 = update (Two)                  Result: 1, 0 not found, -99
--   3 = delete (Three)                soft delete of the ministry and its members in one transaction; Result: 1, 0 not found
--   4 = get by id (Four)              one row with the active member count, or none
--   5 = get list (Five)               one page (search: prefix of the name; sort name (default) / establishedOn / status), with the active directors and the active
--                                     member count, then the count
--   6 = options (Six)                 1 the management roles, 2 the person types (dbo.Role 10, 6, 8, 9)
-- Parish.usp_MinistryMember_Manage, @ActionId in ascending order with no gaps:
--   1 = insert (One)                  Result: the new Id, or 0 ministry not found in the parish and kind, -7 the ministry is inactive, -2 the person is not of the type in
--                                     the parish (a pastor: in the diocese), -3 role not valid, -4 joining before the establishment date, -5 exit before joining, -6 an
--                                     exit date without the Exit status or the reverse, -99 the person already holds this role in the ministry
--   2 = update (Two)                  Result: 1, 0, -7, -2, -3, -4, -5, -6, -99 (the row itself excluded)
--   3 = delete (Three)                soft delete; Result: 1, 0, -7
--   4 = get by id (Four)              one row with the person and role names, or none
--   5 = list (Five)                   the members of one ministry (bounded), the active first, by role order and name
-- The member search is Parish.usp_Person_Search (script 074).
-- Depends on: 013_dbo_Parish.sql, 064_Parish_People.sql, 072_dbo_ReligiousPerson.sql, 073_dbo_ManagementRole.sql, 074_Parish_Institution.sql. Safe to run more
-- than once. Run with sqlcmd -I.
-- Indexes: UX_Ministry_Name (the name rule), IX_Ministry_List (the list and the count), UX_MinistryMember_Live (the duplicate rule), IX_MinistryMember_MinistryId
-- (the list, the directors, the counts and the cascade).
-- Plan check (2026-11-13, 100,000 councils of one parish with 300,000 members inserted and rolled back): page 1 by name 3 reads plus 90 for the directors and the
-- counts of the ten rows and 590 for the total count (1.4 s with the first compile), a prefix search 3 + 90 + 5 (267 ms), page 2,500 by the establishment date
-- 958 + 90 + 590 (291 ms). A parish holds a handful of ministries of a kind.

IF OBJECT_ID(N'Parish.Ministry', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Ministry
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        ParishId      int           NOT NULL,
        Kind          tinyint       NOT NULL,
        Name          nvarchar(100) NOT NULL,
        EstablishedOn date          NOT NULL,
        IsActive      bit           NOT NULL CONSTRAINT DF_Ministry_IsActive DEFAULT (1),
        Vision        nvarchar(500) NULL,
        Mission       nvarchar(500) NULL,
        Description   nvarchar(500) NULL,
        IsDeleted     bit           NOT NULL CONSTRAINT DF_Ministry_IsDeleted DEFAULT (0),
        CreatedBy     int           NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_Ministry_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int           NULL,
        UpdatedAt     datetime2(3)  NULL,
        CONSTRAINT PK_Ministry PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Ministry_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_Ministry_Kind CHECK (Kind IN (1, 2, 4))
    );
    CREATE UNIQUE INDEX UX_Ministry_Name ON Parish.Ministry (ParishId, Kind, Name) WHERE IsDeleted = 0;
    CREATE INDEX IX_Ministry_List ON Parish.Ministry (ParishId, Kind, Name) INCLUDE (EstablishedOn, IsActive) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.MinistryMember', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MinistryMember
    (
        Id                int          IDENTITY (1, 1) NOT NULL,
        MinistryId        int          NOT NULL,
        PersonType        int          NOT NULL,
        MemberId          int          NULL,
        UserId            int          NULL,
        ReligiousPersonId int          NULL,
        PersonId          AS COALESCE(MemberId, UserId, ReligiousPersonId) PERSISTED,
        ManagementRoleId  int          NOT NULL,
        DateFrom          date         NOT NULL,
        DateTo            date         NULL,
        Status            tinyint      NOT NULL CONSTRAINT DF_MinistryMember_Status DEFAULT (1),
        IsDeleted         bit          NOT NULL CONSTRAINT DF_MinistryMember_IsDeleted DEFAULT (0),
        CreatedBy         int          NULL,
        CreatedAt         datetime2(3) NOT NULL CONSTRAINT DF_MinistryMember_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int          NULL,
        UpdatedAt         datetime2(3) NULL,
        CONSTRAINT PK_MinistryMember PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MinistryMember_Ministry FOREIGN KEY (MinistryId) REFERENCES Parish.Ministry (Id),
        CONSTRAINT FK_MinistryMember_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT FK_MinistryMember_User FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_MinistryMember_ReligiousPerson FOREIGN KEY (ReligiousPersonId) REFERENCES dbo.ReligiousPerson (Id),
        CONSTRAINT FK_MinistryMember_ManagementRole FOREIGN KEY (ManagementRoleId) REFERENCES dbo.ManagementRole (Id),
        CONSTRAINT CK_MinistryMember_Person CHECK ((PersonType = 10 AND MemberId IS NOT NULL AND UserId IS NULL AND ReligiousPersonId IS NULL)
                                                OR (PersonType = 6 AND UserId IS NOT NULL AND MemberId IS NULL AND ReligiousPersonId IS NULL)
                                                OR (PersonType IN (8, 9) AND ReligiousPersonId IS NOT NULL AND MemberId IS NULL AND UserId IS NULL)),
        CONSTRAINT CK_MinistryMember_Status CHECK (Status IN (1, 2, 3)),
        CONSTRAINT CK_MinistryMember_Exit CHECK ((Status = 3 AND DateTo IS NOT NULL AND DateTo >= DateFrom) OR (Status <> 3 AND DateTo IS NULL))
    );
    CREATE UNIQUE INDEX UX_MinistryMember_Live ON Parish.MinistryMember (MinistryId, ManagementRoleId, PersonType, PersonId) WHERE IsDeleted = 0;
    CREATE INDEX IX_MinistryMember_MinistryId ON Parish.MinistryMember (MinistryId) INCLUDE (PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, Status) WHERE IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Ministry_Manage
    @ActionId       int,
    @ParishId       int,
    @Kind           tinyint,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @EstablishedOn  date          = NULL,
    @IsActive       bit           = 1,
    @Vision         nvarchar(500) = NULL,
    @Mission        nvarchar(500) = NULL,
    @Description    nvarchar(500) = NULL,
    @CreatedBy      int           = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DirectorRoleId int = 1;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Ministry WHERE Id = @Id AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Ministry WHERE ParishId = @ParishId AND Kind = @Kind AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        INSERT INTO Parish.Ministry (ParishId, Kind, Name, EstablishedOn, IsActive, Vision, Mission, Description, CreatedBy)
        VALUES (@ParishId, @Kind, @Name, @EstablishedOn, @IsActive, @Vision, @Mission, @Description, @CreatedBy);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        UPDATE Parish.Ministry
        SET Name = @Name, EstablishedOn = @EstablishedOn, IsActive = @IsActive, Vision = @Vision, Mission = @Mission, Description = @Description,
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Ministry WHERE Id = @Id AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Parish.MinistryMember
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE MinistryId = @Id AND IsDeleted = 0;

            UPDATE Parish.Ministry
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive, g.Vision, g.Mission, g.Description,
               (SELECT COUNT(1) FROM Parish.MinistryMember AS m WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount
        FROM Parish.Ministry AS g
        WHERE g.Id = @Id AND g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT g.Id
        FROM Parish.Ministry AS g
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0
          AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN g.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN g.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN g.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN g.IsActive END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                 g.Name ASC,
                 g.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive,
               (SELECT STRING_AGG(COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName), N'; ')
                FROM Parish.MinistryMember AS m
                     LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1 AND m.ManagementRoleId = @DirectorRoleId) AS DirectorNames,
               (SELECT COUNT(1) FROM Parish.MinistryMember AS m WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount
        FROM @Page AS pg
             INNER JOIN Parish.Ministry AS g ON g.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Ministry AS g
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0
          AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT Id, Name FROM dbo.ManagementRole WHERE IsActive = 1 ORDER BY SortOrder, Id;
        SELECT r.Id, r.Name FROM dbo.Role AS r WHERE r.Id IN (6, 8, 9, 10) ORDER BY CASE r.Id WHEN 10 THEN 1 WHEN 6 THEN 2 WHEN 8 THEN 3 ELSE 4 END;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Ministry_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_MinistryMember_Manage
    @ActionId         int,
    @ParishId         int,
    @Kind             tinyint,
    @MinistryId       int     = NULL,
    @Id               int     = NULL,
    @PersonType       int     = NULL,
    @PersonId         int     = NULL,
    @ManagementRoleId int     = NULL,
    @DateFrom         date    = NULL,
    @DateTo           date    = NULL,
    @Status           tinyint = 1,
    @CreatedBy        int     = NULL,
    @UpdatedBy        int     = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DioceseId int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0);

    IF @ActionId = 2 OR @ActionId = 3 OR @ActionId = 4
    BEGIN
        -- The row must belong to a live ministry of the parish and the kind; its ministry is taken from the row, never from the request.
        SELECT @MinistryId = m.MinistryId
        FROM Parish.MinistryMember AS m
             INNER JOIN Parish.Ministry AS g ON g.Id = m.MinistryId
        WHERE m.Id = @Id AND m.IsDeleted = 0 AND g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId <> 4
                SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2 OR @ActionId = 3
    BEGIN
        DECLARE @EstablishedOn date, @MinistryActive bit;
        SELECT @EstablishedOn = EstablishedOn, @MinistryActive = IsActive
        FROM Parish.Ministry
        WHERE Id = @MinistryId AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MinistryActive = 0
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT (   (@PersonType = 10 AND EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @PersonId AND ParishId = @ParishId AND IsDeleted = 0 AND IsArchived = 0))
                OR (@PersonType IN (8, 9) AND EXISTS (SELECT 1 FROM dbo.ReligiousPerson WHERE Id = @PersonId AND RoleId = @PersonType AND ParishId = @ParishId AND IsDeleted = 0))
                OR (@PersonType = 6 AND EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                                                WHERE u.Id = @PersonId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                                                  AND (u.PrimaryRoleId = 6 OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = 6)))))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.ManagementRole WHERE Id = @ManagementRoleId AND IsActive = 1)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @DateFrom < @EstablishedOn
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF @DateTo IS NOT NULL AND @DateTo < @DateFrom
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF (@Status = 3 AND @DateTo IS NULL) OR (@Status <> 3 AND @DateTo IS NOT NULL) OR @Status NOT IN (1, 2, 3)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.MinistryMember
                   WHERE MinistryId = @MinistryId AND ManagementRoleId = @ManagementRoleId AND PersonType = @PersonType AND PersonId = @PersonId AND IsDeleted = 0
                     AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        INSERT INTO Parish.MinistryMember (MinistryId, PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
        VALUES (@MinistryId, @PersonType,
                CASE WHEN @PersonType = 10 THEN @PersonId END,
                CASE WHEN @PersonType = 6 THEN @PersonId END,
                CASE WHEN @PersonType IN (8, 9) THEN @PersonId END,
                @ManagementRoleId, @DateFrom, @DateTo, @Status, @CreatedBy);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        UPDATE Parish.MinistryMember
        SET PersonType = @PersonType,
            MemberId = CASE WHEN @PersonType = 10 THEN @PersonId END,
            UserId = CASE WHEN @PersonType = 6 THEN @PersonId END,
            ReligiousPersonId = CASE WHEN @PersonType IN (8, 9) THEN @PersonId END,
            ManagementRoleId = @ManagementRoleId, DateFrom = @DateFrom, DateTo = @DateTo, Status = @Status, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.MinistryMember
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4 OR @ActionId = 5
    BEGIN
        IF @ActionId = 5 AND NOT EXISTS (SELECT 1 FROM Parish.Ministry WHERE Id = @MinistryId AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0)
            RETURN;

        SELECT m.Id, m.MinistryId, m.PersonType, r.Name AS PersonTypeName, m.PersonId,
               COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS PersonName,
               m.ManagementRoleId, mr.Name AS ManagementRoleName, m.DateFrom, m.DateTo, m.Status
        FROM Parish.MinistryMember AS m
             INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             INNER JOIN dbo.Role AS r ON r.Id = m.PersonType
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE m.IsDeleted = 0
          AND ((@ActionId = 4 AND m.Id = @Id) OR (@ActionId = 5 AND m.MinistryId = @MinistryId))
        ORDER BY CASE m.Status WHEN 1 THEN 1 WHEN 2 THEN 2 ELSE 3 END, mr.SortOrder, PersonName, m.Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_MinistryMember_Manage: unknown @ActionId.', 1;
END
GO
