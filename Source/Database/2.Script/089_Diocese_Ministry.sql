-- The ministry bodies of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md rows 4.1 to 4.5, phase 5): Council, Commissions, Communities, Associations with their
-- members, and the process tracking of an association. Replaces ten legacy tables of three different shapes (Parish.CouncilDetails / CouncilMemberDetails,
-- dbo.Commission / Commissioners, dbo.Communities / CommunityMembers, Parish.AssociateGroup / AssociateGroupMember, dbo.AssociationProcessTrackingXref; the diocese rows were
-- told apart from the parish rows by ParishId = 0) and their procedures ([Diocese].[GetDioceseCouncilDetails], [Parish].[ManageCouncilDetails], [dbo].[ManageCommission],
-- [dbo].[ManageCommunities], [Diocese].[ManageGroupAssociationDetails], [dbo].[GetAssociationprocessTracking], [dbo].[SaveAssociationProcess]): members were deleted and
-- re-inserted from comma-joined strings in a WHILE loop, no transaction, reads and deletes by bare id with no diocese check, the creator overwritten on every edit, the name
-- unique across all dioceses (council) or only per diocese (the others), ids typed Int16. The Parish portal's equivalent (branch origin/rea_diocese, script 083) is ONE table
-- pair with a Kind column; this is the same design in the Diocese schema, scoped by DioceseId.
-- Tables:
--   Diocese.Ministry            one body of a diocese. Kind: 1 association, 2 council, 3 commission, 4 community (the legacy ActivityFor / categoryId numbering of
--                               C_ministries.md section 0.4; the remote Parish table uses 1, 2 and 4 with the same meaning). Name unique per diocese and kind among
--                               the live rows. IsActive = the legacy status (1 Active, 2 Inactive). AllowPriestNun and AllowStaff are the association settings
--                               (true = allowed; the legacy screen stored them as Yes = 0 / No = 1 and then ignored them: here a person of a refused group cannot be
--                               added). Vision, Mission, Description 500 characters.
--   Diocese.MinistryMember      a member: the diocese account (dbo.UserDetails: pastors, associates, assistants, bishop, staff, the administrator), the office-bearer role
--                               (dbo.ManagementRole, script 088), the date of joining, the status (1 Active, 2 Inactive, 3 Exit) and the exit date, present exactly when the
--                               status is Exit. One live row per ministry, role and person. Follow-up for the merge with origin/rea_diocese: religious people live there in
--                               dbo.ReligiousPerson, which this branch does not have; a ReligiousPersonId column and the person-type rule are added with that merge.
--   Diocese.AssociationProcess  the process tracking of an association (item 4.5) as real rows (the legacy joined titles and HTML descriptions with commas, so a comma in a
--                               description corrupted every following field, and the table was empty in the legacy database). At most one active process per association.
--                               The description is plain text (the legacy page stored HTML and rendered it unsanitised).
-- Diocese.usp_Ministry_Manage: @Kind (1 to 4, else THROW 50002) chooses the body; @DioceseId is the signed-in user's, never from the browser. @ActionId in ascending order, no gaps:
--   1 = insert (DefaultNumber.One)    @Members is an optional JSON array [{ Id, UserId, ManagementRoleId, DateFrom, DateTo, Status }] saved in the same transaction.
--                                     Result (and ErrorRow, the 1-based position of the offending member): the new Id, or 0 diocese gone, -99 the name exists for the kind,
--                                     -2 a member is not an active account of the diocese (or belongs to a group the association refuses), -3 role not valid, -4 joined before the
--                                     establishment date, -5 exit before joining, -6 an exit date without the Exit status or the reverse, -8 the same person twice in one role,
--                                     -9 a parallel change collided (nothing saved), -10 a member Id that is not a member of this body
--   2 = update (Two)                  the same codes, 1 done, 0 not found; @Members NULL leaves the members as they are, a JSON array makes it the new full list (rows with an
--                                     Id are updated, rows without one are inserted, live rows missing from the list are removed), the history of the kept rows is not lost
--   3 = delete (Three)                soft delete of the body and its members in one transaction; Result 1, 0 not found
--   4 = get (Four)                    result 1: the body (Id, Kind, Name, EstablishedOn, IsActive, Vision, Mission, Description, AllowPriestNun, AllowStaff); result 2: its live
--                                     members (Id, UserId, PersonName, PersonGroup, ManagementRoleId, ManagementRoleName, DateFrom, DateTo, Status); both empty when not found
--   5 = list (Five)                   one page (search: prefix of the name; sort name (default), establishedOn, status; Id is the tie-breaker) with DirectorNames (the active
--                                     Directors, role 1) and ActiveMemberCount, then TotalCount
--   6 = options (Six)                 result 1: the management roles; result 2: the people that may be members (active accounts of the diocese: clergy of roles 4, 6, 11, 12,
--                                     staff, the administrator), at most @PageSize rows, filtered by the prefix @Search of the first or last name: Id, Name, PersonGroup
--   7 = member add (Seven)            @Id = the body, @UserId, @ManagementRoleId, @DateFrom, @DateTo, @Status; Result the new member Id, or 0 body not found, -7 the body is inactive,
--                                     -2 to -6 and -8 as above
--   8 = member update (Eight)         @MemberId; Result 1, 0 not found, -7, -2 to -6, -8 (the row itself excluded)
--   9 = member remove (Nine)          @MemberId; soft delete; Result 1, 0 not found, -7
-- Diocese.usp_AssociationProcess_Manage: @ActionId in ascending order, no gaps (@MinistryId is the association; every action is scoped to the diocese and Kind 1):
--   1 = insert (One)  Result the new Id, 0 association not found, -99 the title exists in the association   2 = update (Two)  1, 0, -99
--   3 = delete (Three) soft delete; 1, 0, -4 the process is the active one   4 = list (Four) the live processes of the association, the active one first
--   5 = activate (Five) this one becomes the active process and the others are switched off in one transaction; 1, 0   6 = deactivate (Six)  1, 0
-- Depends on: 003_dbo_Diocese.sql, 005_dbo_UserDetails.sql, 086_Diocese_Staff.sql, 088_dbo_ManagementRole.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: UX_Ministry_DioceseId_Kind_Name (the name rule), IX_Ministry_DioceseId_Kind_EstablishedOn (the list and the count), UX_MinistryMember_Live (the duplicate rule),
-- IX_MinistryMember_MinistryId (the members, the directors, the counts and the cascade), IX_MinistryMember_UserId (a later "person is referred" guard),
-- UX_AssociationProcess_Active, IX_AssociationProcess_MinistryId.
-- Plan check: see .claude/phases/Diocese/phase-5-ministry-bodies/db-plan-089-ministry.sql (100,000 rolled-back ministries and 300,000 members); results recorded in LOG.md.

IF OBJECT_ID(N'Diocese.Ministry', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.Ministry
    (
        Id             int           IDENTITY (1, 1) NOT NULL,
        DioceseId      int           NOT NULL,
        Kind           tinyint       NOT NULL,
        Name           nvarchar(100) NOT NULL,
        EstablishedOn  date          NOT NULL,
        IsActive       bit           NOT NULL CONSTRAINT DF_Ministry_IsActive DEFAULT (1),
        Vision         nvarchar(500) NULL,
        Mission        nvarchar(500) NULL,
        Description    nvarchar(500) NULL,
        AllowPriestNun bit           NOT NULL CONSTRAINT DF_Ministry_AllowPriestNun DEFAULT (1),
        AllowStaff     bit           NOT NULL CONSTRAINT DF_Ministry_AllowStaff DEFAULT (1),
        IsDeleted      bit           NOT NULL CONSTRAINT DF_Ministry_IsDeleted DEFAULT (0),
        CreatedBy      int           NULL,
        CreatedAt      datetime2(3)  NOT NULL CONSTRAINT DF_Ministry_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int           NULL,
        UpdatedAt      datetime2(3)  NULL,
        CONSTRAINT PK_Ministry PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Ministry_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT CK_Ministry_Kind CHECK (Kind IN (1, 2, 3, 4))
    );
    CREATE UNIQUE INDEX UX_Ministry_DioceseId_Kind_Name ON Diocese.Ministry (DioceseId, Kind, Name) WHERE IsDeleted = 0;
    CREATE INDEX IX_Ministry_DioceseId_Kind_EstablishedOn ON Diocese.Ministry (DioceseId, Kind, EstablishedOn) INCLUDE (Name, IsActive) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Diocese.MinistryMember', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.MinistryMember
    (
        Id               int          IDENTITY (1, 1) NOT NULL,
        MinistryId       int          NOT NULL,
        UserId           int          NOT NULL,
        ManagementRoleId int          NOT NULL,
        DateFrom         date         NOT NULL,
        DateTo           date         NULL,
        Status           tinyint      NOT NULL CONSTRAINT DF_MinistryMember_Status DEFAULT (1),
        IsDeleted        bit          NOT NULL CONSTRAINT DF_MinistryMember_IsDeleted DEFAULT (0),
        CreatedBy        int          NULL,
        CreatedAt        datetime2(3) NOT NULL CONSTRAINT DF_MinistryMember_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy        int          NULL,
        UpdatedAt        datetime2(3) NULL,
        CONSTRAINT PK_MinistryMember PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MinistryMember_Ministry FOREIGN KEY (MinistryId) REFERENCES Diocese.Ministry (Id),
        CONSTRAINT FK_MinistryMember_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_MinistryMember_ManagementRole FOREIGN KEY (ManagementRoleId) REFERENCES dbo.ManagementRole (Id),
        CONSTRAINT CK_MinistryMember_Status CHECK (Status IN (1, 2, 3)),
        CONSTRAINT CK_MinistryMember_Exit CHECK ((Status = 3 AND DateTo IS NOT NULL AND DateTo >= DateFrom) OR (Status <> 3 AND DateTo IS NULL))
    );
    CREATE UNIQUE INDEX UX_MinistryMember_Live ON Diocese.MinistryMember (MinistryId, ManagementRoleId, UserId) WHERE IsDeleted = 0;
    CREATE INDEX IX_MinistryMember_MinistryId ON Diocese.MinistryMember (MinistryId) INCLUDE (UserId, ManagementRoleId, DateFrom, DateTo, Status) WHERE IsDeleted = 0;
    CREATE INDEX IX_MinistryMember_UserId ON Diocese.MinistryMember (UserId) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Diocese.AssociationProcess', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.AssociationProcess
    (
        Id          int            IDENTITY (1, 1) NOT NULL,
        MinistryId  int            NOT NULL,
        Title       nvarchar(150)  NOT NULL,
        Description nvarchar(4000) NOT NULL,
        IsActive    bit            NOT NULL CONSTRAINT DF_AssociationProcess_IsActive DEFAULT (0),
        IsDeleted   bit            NOT NULL CONSTRAINT DF_AssociationProcess_IsDeleted DEFAULT (0),
        CreatedBy   int            NULL,
        CreatedAt   datetime2(3)   NOT NULL CONSTRAINT DF_AssociationProcess_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int            NULL,
        UpdatedAt   datetime2(3)   NULL,
        CONSTRAINT PK_AssociationProcess PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_AssociationProcess_Ministry FOREIGN KEY (MinistryId) REFERENCES Diocese.Ministry (Id)
    );
    CREATE UNIQUE INDEX UX_AssociationProcess_Active ON Diocese.AssociationProcess (MinistryId) WHERE IsActive = 1 AND IsDeleted = 0;
    CREATE UNIQUE INDEX UX_AssociationProcess_Title ON Diocese.AssociationProcess (MinistryId, Title) WHERE IsDeleted = 0;
    CREATE INDEX IX_AssociationProcess_MinistryId ON Diocese.AssociationProcess (MinistryId) INCLUDE (Title, IsActive, CreatedAt) WHERE IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Ministry_Manage
    @ActionId         int,
    @DioceseId        int,
    @Kind             tinyint,
    @Id               int            = NULL,
    @Name             nvarchar(100)  = NULL,
    @EstablishedOn    date           = NULL,
    @IsActive         bit            = 1,
    @Vision           nvarchar(500)  = NULL,
    @Mission          nvarchar(500)  = NULL,
    @Description      nvarchar(500)  = NULL,
    @AllowPriestNun   bit            = 1,
    @AllowStaff       bit            = 1,
    @Members          nvarchar(max)  = NULL,
    @MemberId         int            = NULL,
    @UserId           int            = NULL,
    @ManagementRoleId int            = NULL,
    @DateFrom         date           = NULL,
    @DateTo           date           = NULL,
    @Status           tinyint        = 1,
    @CreatedBy        int            = NULL,
    @UpdatedBy        int            = NULL,
    @PageNumber       int            = 1,
    @PageSize         int            = 10,
    @Search           nvarchar(100)  = NULL,
    @SortBy           nvarchar(50)   = NULL,
    @SortDescending   bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 9
        THROW 50001, 'Unknown ActionId.', 1;

    IF @Kind NOT IN (1, 2, 3, 4)
        THROW 50002, 'Unknown Kind.', 1;

    IF @Members IS NOT NULL AND (ISJSON(@Members) = 0 OR LEFT(LTRIM(@Members), 1) <> N'[')
        THROW 50003, 'Members is not a JSON array.', 1;

    DECLARE @DirectorRoleId int = 1, @AdminRoleId int = 1, @BishopRoleId int = 4, @PastorRoleId int = 6, @AssociateRoleId int = 11, @AssistantRoleId int = 12;

    -- Read actions first (they need no member checks).
    IF @ActionId = 4
    BEGIN
        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive, g.Vision, g.Mission, g.Description, g.AllowPriestNun, g.AllowStaff
        FROM Diocese.Ministry AS g
        WHERE g.Id = @Id AND g.DioceseId = @DioceseId AND g.Kind = @Kind AND g.IsDeleted = 0;

        SELECT m.Id, m.UserId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS PersonName,
               CASE WHEN u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociateRoleId, @AssistantRoleId) THEN N'Clergy'
                    WHEN u.PrimaryRoleId = @AdminRoleId THEN N'Administrator' ELSE N'Staff' END AS PersonGroup,
               m.ManagementRoleId, mr.Name AS ManagementRoleName, m.DateFrom, m.DateTo, m.Status
        FROM Diocese.Ministry AS g
        INNER JOIN Diocese.MinistryMember AS m ON m.MinistryId = g.Id AND m.IsDeleted = 0
        INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
        WHERE g.Id = @Id AND g.DioceseId = @DioceseId AND g.Kind = @Kind AND g.IsDeleted = 0
        ORDER BY CASE m.Status WHEN 1 THEN 1 WHEN 2 THEN 2 ELSE 3 END, mr.SortOrder, PersonName, m.Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT g.Id
        FROM Diocese.Ministry AS g
        WHERE g.DioceseId = @DioceseId AND g.Kind = @Kind AND g.IsDeleted = 0
          AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN g.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN g.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN g.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN g.IsActive END DESC,
                 CASE WHEN ISNULL(@SortBy, N'name') = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                 g.Name ASC,
                 g.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT g.Id, g.Name, g.EstablishedOn, g.IsActive,
               (SELECT STRING_AGG(LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), N'; ')
                FROM Diocese.MinistryMember AS m
                INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1 AND m.ManagementRoleId = @DirectorRoleId) AS DirectorNames,
               (SELECT COUNT(1) FROM Diocese.MinistryMember AS m WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount
        FROM @Page AS pg
        INNER JOIN Diocese.Ministry AS g ON g.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Ministry AS g
        WHERE g.DioceseId = @DioceseId AND g.Kind = @Kind AND g.IsDeleted = 0
          AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT r.Id, r.Name FROM dbo.ManagementRole AS r WHERE r.IsActive = 1 ORDER BY r.SortOrder, r.Id;

        SELECT TOP (@PageSize) u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name,
               CASE WHEN u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociateRoleId, @AssistantRoleId) THEN N'Clergy'
                    WHEN u.PrimaryRoleId = @AdminRoleId THEN N'Administrator' ELSE N'Staff' END AS PersonGroup
        FROM dbo.UserDetails AS u
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociateRoleId, @AssistantRoleId, @AdminRoleId)
               OR EXISTS (SELECT 1 FROM Diocese.Staff AS s WHERE s.UserId = u.Id AND s.DioceseId = @DioceseId AND s.IsDeleted = 0))
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
        ORDER BY Name, u.Id;
        RETURN;
    END

    -- Delete.
    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Diocese.Ministry WHERE Id = @Id AND DioceseId = @DioceseId AND Kind = @Kind AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Diocese.MinistryMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE MinistryId = @Id AND IsDeleted = 0;
            UPDATE Diocese.AssociationProcess SET IsDeleted = 1, IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE MinistryId = @Id AND IsDeleted = 0;
            UPDATE Diocese.Ministry SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId AND Kind = @Kind AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS int) AS ErrorRow;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    -- Member remove.
    IF @ActionId = 9
    BEGIN
        DECLARE @RemoveMinistryActive bit;
        SELECT @RemoveMinistryActive = g.IsActive
        FROM Diocese.MinistryMember AS m
        INNER JOIN Diocese.Ministry AS g ON g.Id = m.MinistryId AND g.DioceseId = @DioceseId AND g.Kind = @Kind AND g.IsDeleted = 0
        WHERE m.Id = @MemberId AND m.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        IF @RemoveMinistryActive = 0
        BEGIN
            SELECT -7 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        UPDATE Diocese.MinistryMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @MemberId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result, CAST(NULL AS int) AS ErrorRow;
        RETURN;
    END

    -- Writes (1 insert, 2 update, 7 member add, 8 member update): context of the body.
    DECLARE @MinistryId int, @Established date, @MinistryActive bit, @AllowClergy bit, @AllowStaffGroup bit;

    IF @ActionId = 1
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @DioceseId)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        SELECT @Established = @EstablishedOn, @MinistryActive = @IsActive,
               @AllowClergy = CASE WHEN @Kind = 1 THEN @AllowPriestNun ELSE 1 END, @AllowStaffGroup = CASE WHEN @Kind = 1 THEN @AllowStaff ELSE 1 END;
    END
    ELSE IF @ActionId = 2
    BEGIN
        SET @MinistryId = @Id;
        IF NOT EXISTS (SELECT 1 FROM Diocese.Ministry WHERE Id = @Id AND DioceseId = @DioceseId AND Kind = @Kind AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        SELECT @Established = @EstablishedOn, @MinistryActive = @IsActive,
               @AllowClergy = CASE WHEN @Kind = 1 THEN @AllowPriestNun ELSE 1 END, @AllowStaffGroup = CASE WHEN @Kind = 1 THEN @AllowStaff ELSE 1 END;
    END
    ELSE IF @ActionId = 7
    BEGIN
        SET @MinistryId = @Id;
        SELECT @Established = g.EstablishedOn, @MinistryActive = g.IsActive,
               @AllowClergy = CASE WHEN g.Kind = 1 THEN g.AllowPriestNun ELSE 1 END, @AllowStaffGroup = CASE WHEN g.Kind = 1 THEN g.AllowStaff ELSE 1 END
        FROM Diocese.Ministry AS g
        WHERE g.Id = @Id AND g.DioceseId = @DioceseId AND g.Kind = @Kind AND g.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END
    END
    ELSE    -- 8
    BEGIN
        SELECT @MinistryId = g.Id, @Established = g.EstablishedOn, @MinistryActive = g.IsActive,
               @AllowClergy = CASE WHEN g.Kind = 1 THEN g.AllowPriestNun ELSE 1 END, @AllowStaffGroup = CASE WHEN g.Kind = 1 THEN g.AllowStaff ELSE 1 END
        FROM Diocese.MinistryMember AS m
        INNER JOIN Diocese.Ministry AS g ON g.Id = m.MinistryId AND g.DioceseId = @DioceseId AND g.Kind = @Kind AND g.IsDeleted = 0
        WHERE m.Id = @MemberId AND m.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END
    END

    IF (@ActionId = 7 OR @ActionId = 8) AND @MinistryActive = 0
    BEGIN
        SELECT -7 AS Result, CAST(NULL AS int) AS ErrorRow;
        RETURN;
    END

    IF (@ActionId = 1 OR @ActionId = 2)
       AND EXISTS (SELECT 1 FROM Diocese.Ministry WHERE DioceseId = @DioceseId AND Kind = @Kind AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
    BEGIN
        SELECT -99 AS Result, CAST(NULL AS int) AS ErrorRow;
        RETURN;
    END

    -- The members to check: the JSON list (1, 2) or the one row of the call (7, 8).
    DECLARE @M TABLE (RowNo int NOT NULL PRIMARY KEY, Id int NULL, UserId int NULL, ManagementRoleId int NULL, DateFrom date NULL, DateTo date NULL, Status tinyint NULL);

    IF @ActionId = 1 OR @ActionId = 2
        INSERT INTO @M (RowNo, Id, UserId, ManagementRoleId, DateFrom, DateTo, Status)
        SELECT ROW_NUMBER() OVER (ORDER BY CAST(j.[key] AS int)), r.Id, r.UserId, r.ManagementRoleId, r.DateFrom, r.DateTo, r.Status
        FROM OPENJSON(ISNULL(@Members, N'[]')) AS j
        CROSS APPLY OPENJSON(j.value) WITH (Id int '$.Id', UserId int '$.UserId', ManagementRoleId int '$.ManagementRoleId', DateFrom date '$.DateFrom',
                                            DateTo date '$.DateTo', Status tinyint '$.Status') AS r;
    ELSE
        INSERT INTO @M (RowNo, Id, UserId, ManagementRoleId, DateFrom, DateTo, Status)
        VALUES (1, CASE WHEN @ActionId = 8 THEN @MemberId END, @UserId, @ManagementRoleId, @DateFrom, @DateTo, @Status);

    DECLARE @Errors TABLE (RowNo int NOT NULL, Code int NOT NULL);

    -- -3 role, -2 person (only for a new row or a changed person: a member deactivated later does not block an edit), -4, -5, -6, -8, -10.
    INSERT INTO @Errors (RowNo, Code)
    SELECT m.RowNo, -3 FROM @M AS m WHERE m.ManagementRoleId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.ManagementRole AS r WHERE r.Id = m.ManagementRoleId AND r.IsActive = 1);

    INSERT INTO @Errors (RowNo, Code)
    SELECT m.RowNo, -2
    FROM @M AS m
    WHERE m.UserId IS NULL
       OR (NOT EXISTS (SELECT 1 FROM Diocese.MinistryMember AS x WHERE x.Id = m.Id AND x.UserId = m.UserId AND x.IsDeleted = 0 AND x.MinistryId = @MinistryId)
           AND NOT EXISTS (SELECT 1
                           FROM dbo.UserDetails AS u
                           WHERE u.Id = m.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                             AND (   (u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociateRoleId, @AssistantRoleId) AND @AllowClergy = 1)
                                  OR (u.PrimaryRoleId = @AdminRoleId)
                                  OR (u.PrimaryRoleId NOT IN (@BishopRoleId, @PastorRoleId, @AssociateRoleId, @AssistantRoleId, @AdminRoleId) AND @AllowStaffGroup = 1
                                      AND EXISTS (SELECT 1 FROM Diocese.Staff AS s WHERE s.UserId = u.Id AND s.DioceseId = @DioceseId AND s.IsDeleted = 0)))));

    INSERT INTO @Errors (RowNo, Code) SELECT m.RowNo, -4 FROM @M AS m WHERE m.DateFrom IS NULL OR m.DateFrom < @Established;
    INSERT INTO @Errors (RowNo, Code) SELECT m.RowNo, -5 FROM @M AS m WHERE m.DateTo IS NOT NULL AND m.DateFrom IS NOT NULL AND m.DateTo < m.DateFrom;
    INSERT INTO @Errors (RowNo, Code)
    SELECT m.RowNo, -6 FROM @M AS m WHERE m.Status IS NULL OR m.Status NOT IN (1, 2, 3) OR (m.Status = 3 AND m.DateTo IS NULL) OR (m.Status <> 3 AND m.DateTo IS NOT NULL);

    IF @ActionId = 1 OR @ActionId = 2
        INSERT INTO @Errors (RowNo, Code)
        SELECT m.RowNo, -8 FROM @M AS m
        WHERE EXISTS (SELECT 1 FROM @M AS o WHERE o.RowNo < m.RowNo AND o.UserId = m.UserId AND o.ManagementRoleId = m.ManagementRoleId);
    ELSE
        INSERT INTO @Errors (RowNo, Code)
        SELECT m.RowNo, -8 FROM @M AS m
        WHERE EXISTS (SELECT 1 FROM Diocese.MinistryMember AS x
                      WHERE x.MinistryId = @MinistryId AND x.UserId = m.UserId AND x.ManagementRoleId = m.ManagementRoleId AND x.IsDeleted = 0 AND (m.Id IS NULL OR x.Id <> m.Id));

    IF @ActionId = 2
        INSERT INTO @Errors (RowNo, Code)
        SELECT m.RowNo, -10 FROM @M AS m
        WHERE m.Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Diocese.MinistryMember AS x WHERE x.Id = m.Id AND x.MinistryId = @MinistryId AND x.IsDeleted = 0);

    IF EXISTS (SELECT 1 FROM @Errors)
    BEGIN
        SELECT TOP (1) Code AS Result, RowNo AS ErrorRow FROM @Errors ORDER BY RowNo, CASE Code WHEN -3 THEN 1 WHEN -2 THEN 2 WHEN -4 THEN 3 WHEN -5 THEN 4 WHEN -6 THEN 5 WHEN -8 THEN 6 ELSE 7 END;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 1
        BEGIN
            INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive, Vision, Mission, Description, AllowPriestNun, AllowStaff, CreatedBy)
            VALUES (@DioceseId, @Kind, @Name, @EstablishedOn, @IsActive, @Vision, @Mission, @Description, CASE WHEN @Kind = 1 THEN @AllowPriestNun ELSE 1 END,
                    CASE WHEN @Kind = 1 THEN @AllowStaff ELSE 1 END, @CreatedBy);
            SET @MinistryId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
            SELECT @MinistryId, m.UserId, m.ManagementRoleId, m.DateFrom, m.DateTo, m.Status, @CreatedBy FROM @M AS m ORDER BY m.RowNo;

            COMMIT TRANSACTION;
            SELECT @MinistryId AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        IF @ActionId = 2
        BEGIN
            UPDATE Diocese.Ministry
            SET Name = @Name, EstablishedOn = @EstablishedOn, IsActive = @IsActive, Vision = @Vision, Mission = @Mission, Description = @Description,
                AllowPriestNun = CASE WHEN @Kind = 1 THEN @AllowPriestNun ELSE AllowPriestNun END, AllowStaff = CASE WHEN @Kind = 1 THEN @AllowStaff ELSE AllowStaff END,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND DioceseId = @DioceseId AND Kind = @Kind AND IsDeleted = 0;

            IF @Members IS NOT NULL
            BEGIN
                UPDATE x SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                FROM Diocese.MinistryMember AS x
                WHERE x.MinistryId = @Id AND x.IsDeleted = 0 AND NOT EXISTS (SELECT 1 FROM @M AS m WHERE m.Id = x.Id);

                UPDATE x SET UserId = m.UserId, ManagementRoleId = m.ManagementRoleId, DateFrom = m.DateFrom, DateTo = m.DateTo, Status = m.Status,
                             UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                FROM Diocese.MinistryMember AS x
                INNER JOIN @M AS m ON m.Id = x.Id
                WHERE x.MinistryId = @Id AND x.IsDeleted = 0
                  AND (x.UserId <> m.UserId OR x.ManagementRoleId <> m.ManagementRoleId OR x.DateFrom <> m.DateFrom OR x.Status <> m.Status
                       OR ISNULL(x.DateTo, '19000101') <> ISNULL(m.DateTo, '19000101'));

                INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
                SELECT @Id, m.UserId, m.ManagementRoleId, m.DateFrom, m.DateTo, m.Status, @UpdatedBy FROM @M AS m WHERE m.Id IS NULL ORDER BY m.RowNo;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        IF @ActionId = 7
        BEGIN
            INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
            VALUES (@MinistryId, @UserId, @ManagementRoleId, @DateFrom, @DateTo, @Status, @CreatedBy);

            COMMIT TRANSACTION;
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        -- 8
        UPDATE Diocese.MinistryMember
        SET UserId = @UserId, ManagementRoleId = @ManagementRoleId, DateFrom = @DateFrom, DateTo = @DateTo, Status = @Status, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @MemberId AND IsDeleted = 0;

        COMMIT TRANSACTION;
        SELECT 1 AS Result, CAST(NULL AS int) AS ErrorRow;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        -- A unique index refused a row that appeared after the checks (a parallel writer): report it and save nothing.
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Ministry_DioceseId_Kind_Name%' THEN -99 ELSE -9 END AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END;

        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_AssociationProcess_Manage
    @ActionId    int,
    @DioceseId   int,
    @MinistryId  int,
    @Id          int            = NULL,
    @Title       nvarchar(150)  = NULL,
    @Description nvarchar(4000) = NULL,
    @CreatedBy   int            = NULL,
    @UpdatedBy   int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 6
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @AssociationKind tinyint = 1;

    IF NOT EXISTS (SELECT 1 FROM Diocese.Ministry WHERE Id = @MinistryId AND DioceseId = @DioceseId AND Kind = @AssociationKind AND IsDeleted = 0)
    BEGIN
        IF @ActionId = 4
            SELECT CAST(NULL AS int) AS Id, CAST(NULL AS int) AS MinistryId, CAST(NULL AS nvarchar(150)) AS Title, CAST(NULL AS nvarchar(4000)) AS Description,
                   CAST(NULL AS bit) AS IsActive, CAST(NULL AS datetime2(3)) AS CreatedAt WHERE 1 = 0;
        ELSE
            SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT p.Id, p.MinistryId, p.Title, p.Description, p.IsActive, p.CreatedAt
        FROM Diocese.AssociationProcess AS p
        WHERE p.MinistryId = @MinistryId AND p.IsDeleted = 0
        ORDER BY p.IsActive DESC, p.CreatedAt DESC, p.Id DESC;
        RETURN;
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Diocese.AssociationProcess WHERE Id = @Id AND MinistryId = @MinistryId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Diocese.AssociationProcess WHERE MinistryId = @MinistryId AND Title = @Title AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    BEGIN TRY
        IF @ActionId = 1
        BEGIN
            INSERT INTO Diocese.AssociationProcess (MinistryId, Title, Description, CreatedBy) VALUES (@MinistryId, @Title, @Description, @CreatedBy);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END
        ELSE IF @ActionId = 2
        BEGIN
            UPDATE Diocese.AssociationProcess SET Title = @Title, Description = @Description, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND MinistryId = @MinistryId AND IsDeleted = 0;
            SELECT @@ROWCOUNT AS Result;
        END
        ELSE IF @ActionId = 3
        BEGIN
            IF EXISTS (SELECT 1 FROM Diocese.AssociationProcess WHERE Id = @Id AND MinistryId = @MinistryId AND IsDeleted = 0 AND IsActive = 1)
            BEGIN
                SELECT -4 AS Result;
                RETURN;
            END

            UPDATE Diocese.AssociationProcess SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND MinistryId = @MinistryId AND IsDeleted = 0;
            SELECT @@ROWCOUNT AS Result;
        END
        ELSE IF @ActionId = 5
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM Diocese.AssociationProcess WHERE Id = @Id AND MinistryId = @MinistryId AND IsDeleted = 0)
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END

            BEGIN TRANSACTION;
            UPDATE Diocese.AssociationProcess SET IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE MinistryId = @MinistryId AND IsDeleted = 0 AND IsActive = 1 AND Id <> @Id;
            UPDATE Diocese.AssociationProcess SET IsActive = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND MinistryId = @MinistryId AND IsDeleted = 0 AND IsActive = 0;
            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END
        ELSE    -- 6 deactivate
        BEGIN
            UPDATE Diocese.AssociationProcess SET IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND MinistryId = @MinistryId AND IsDeleted = 0;
            SELECT @@ROWCOUNT AS Result;
        END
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
GO
