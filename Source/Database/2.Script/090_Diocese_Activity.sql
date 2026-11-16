-- The programs and the activities of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md rows 4.6 and 4.9, phase 6). Replaces the legacy dbo.ProgramDetails with
-- [dbo].[ManageProgramDetails] (a read, update and soft delete by bare id with the diocese filter commented out; no guard when activities exist; the program page's expense
-- amounts failed to bind) and dbo.Activties with [dbo].[GetActivties], [dbo].[SaveActivties], [dbo].[DeleteActivties] (a delete that matched the activity of ANY diocese
-- when ParishId was 0, a duplicate title check on the wrong scope, the headed-by list stored as a comma list of user ids and matched with LIKE over the whole user table,
-- the start time stored as the text of a JavaScript Date, a program's "ministry" choice that no rule ever validated). The Parish portal's equivalent (branch
-- origin/rea_diocese, scripts 084 and 085) is Parish.ParishProgram and Parish.Activity with Parish.ActivityOrganizer; this is the same design in the Diocese schema,
-- scoped by DioceseId.
-- Tables:
--   Diocese.Program           one program of a diocese: Name unique per diocese among the live rows, EstablishedOn, Status (1 Pending, 2 In Progress, 3 Completed), Vision, Mission,
--                             Description (500 characters each), soft delete. The legacy table was shared with the parish programs (ParishId 0 = diocese): not here.
--   Diocese.Activity          one activity. The owner is EITHER a ministry (MinistryId -> Diocese.Ministry, any kind 1 to 4) OR a program (ProgramId -> Diocese.Program): two
--                             nullable foreign keys with a CHECK that exactly one is set, so a row can never point at nothing or at two owners (decision D16; the alternative
--                             Kind + ParentId pair of the Parish table cannot be a foreign key). The legacy "ministry of a program activity" is not kept: no rule ever validated it.
--                             Title (100; the legacy page allowed 50 but the column 100), StartsAt (datetime2(0): the date and the start time in one column instead of a text),
--                             Status (1 Planned, 2 Pending, 3 In Progress, 4 Completed, 5 Postponed, 6 Cancelled), Objective and ResultsAchieved (plain text, 2000), SponsoredBy
--                             (50), the participants (men, women, children; 0 to 9,999), Expenses decimal(18,2) (a number, never text with a thousands separator), soft delete.
--                             One live activity per owner, title and day (the legacy -99 rule, now an index).
--   Diocese.ActivityOrganizer the people that head an activity, one row per user (typed ids, a primary key; the legacy comma list).
-- Diocese.usp_Program_Manage: @DioceseId is the signed-in user's. @ActionId in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)   Result: the new Id, or -99 the name exists in the diocese
--   2 = update (Two)                 Result: 1, 0 not found, -99 (the row itself excluded)
--   3 = delete (Three)               soft delete; Result: 1, 0 not found, -4 the program has live activities
--   4 = get by id (Four)             one row (Id, Name, EstablishedOn, Status, Vision, Mission, Description), or none
--   5 = list (Five)                  one page (search: prefix of the name; sort name (default), establishedOn, status; Id is the tie-breaker) then TotalCount
-- Diocese.usp_Activity_Manage: @OwnerKind 1 association, 2 council, 3 commission, 4 community (a ministry of that kind) or 6 program (else THROW 50002); @OwnerId is the ministry or the
-- program; @Organizers is a JSON array of user ids [12, 15] (else THROW 50003). @ActionId in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)   Result: the new Id, or 0 the owner is not a live one of the diocese and kind, -7 the ministry is inactive (its activities are read only),
--                                    -4 the start is before the owner's establishment date, -10 no organizer, -2 an organizer is not allowed (a ministry's organizers are its
--                                    ACTIVE members; a program's are the active people of the diocese: clergy, staff, the administrator), -99 the owner has an activity with the
--                                    title on that day
--   2 = update (Two)                 @Id; Result: 1, 0 (the activity is not of the diocese and kind), -7, -4, -10, -2, -99 (the row itself excluded); the owner is the row's
--                                    (an update never moves an activity to another owner); the organizers are replaced in the transaction
--   3 = delete (Three)               @Id; soft delete; Result: 1, 0, -7
--   4 = get by id (Four)             @Id; two result sets: the activity with the owner's name, establishment date and IsActive (both empty when not found); its organizers
--                                    (UserId, Name)
--   5 = list (Five)                  @OwnerId; one page of the activities of one owner (search: prefix of the title; sort startsAt (default, latest first), title, status; Id is
--                                    the tie-breaker) with OrganizerNames, then TotalCount
--   6 = options (Six)                @OwnerId; result 1: the owner (Name, EstablishedOn, IsActive; empty when not found); result 2: the Headed By choices (Id, Name, PersonGroup),
--                                    at most @PageSize rows, filtered by the prefix @Search of the first or last name
-- Depends on: 003_dbo_Diocese.sql, 005_dbo_UserDetails.sql, 086_Diocese_Staff.sql, 089_Diocese_Ministry.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: UX_Program_DioceseId_Name (the name rule), IX_Program_DioceseId_EstablishedOn (the list), UX_Activity_Ministry_Title and UX_Activity_Program_Title (the duplicate rule),
-- IX_Activity_Ministry_List and IX_Activity_Program_List (the list, the count and the delete guards of a ministry and a program), IX_ActivityOrganizer_UserId.
-- Plan check: see .claude/phases/Diocese/phase-6-ministry-activity/db-plan-090-activity.sql (100,000 rolled-back activities of one ministry and of one program); results in LOG.md.

IF OBJECT_ID(N'Diocese.Program', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.Program
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        DioceseId     int           NOT NULL,
        Name          nvarchar(100) NOT NULL,
        EstablishedOn date          NOT NULL,
        Status        tinyint       NOT NULL,
        Vision        nvarchar(500) NULL,
        Mission       nvarchar(500) NULL,
        Description   nvarchar(500) NULL,
        IsDeleted     bit           NOT NULL CONSTRAINT DF_Program_IsDeleted DEFAULT (0),
        CreatedBy     int           NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_Program_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int           NULL,
        UpdatedAt     datetime2(3)  NULL,
        CONSTRAINT PK_Program PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Program_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT CK_Program_Status CHECK (Status IN (1, 2, 3))
    );
    CREATE UNIQUE INDEX UX_Program_DioceseId_Name ON Diocese.Program (DioceseId, Name) INCLUDE (EstablishedOn, Status) WHERE IsDeleted = 0;
    CREATE INDEX IX_Program_DioceseId_EstablishedOn ON Diocese.Program (DioceseId, EstablishedOn) INCLUDE (Name, Status) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Diocese.Activity', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.Activity
    (
        Id                   int            IDENTITY (1, 1) NOT NULL,
        DioceseId            int            NOT NULL,
        MinistryId           int            NULL,
        ProgramId            int            NULL,
        Title                nvarchar(100)  NOT NULL,
        StartsAt             datetime2(0)   NOT NULL,
        StartDate            AS CAST(StartsAt AS date) PERSISTED,
        Status               tinyint        NOT NULL,
        Objective            nvarchar(2000) NULL,
        SponsoredBy          nvarchar(50)   NULL,
        ParticipantsMen      smallint       NOT NULL CONSTRAINT DF_Activity_ParticipantsMen DEFAULT (0),
        ParticipantsWomen    smallint       NOT NULL CONSTRAINT DF_Activity_ParticipantsWomen DEFAULT (0),
        ParticipantsChildren smallint       NOT NULL CONSTRAINT DF_Activity_ParticipantsChildren DEFAULT (0),
        Expenses             decimal(18, 2) NOT NULL CONSTRAINT DF_Activity_Expenses DEFAULT (0),
        ResultsAchieved      nvarchar(2000) NULL,
        IsDeleted            bit            NOT NULL CONSTRAINT DF_Activity_IsDeleted DEFAULT (0),
        CreatedBy            int            NULL,
        CreatedAt            datetime2(3)   NOT NULL CONSTRAINT DF_Activity_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy            int            NULL,
        UpdatedAt            datetime2(3)   NULL,
        CONSTRAINT PK_Activity PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Activity_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Activity_Ministry FOREIGN KEY (MinistryId) REFERENCES Diocese.Ministry (Id),
        CONSTRAINT FK_Activity_Program FOREIGN KEY (ProgramId) REFERENCES Diocese.Program (Id),
        CONSTRAINT CK_Activity_Owner CHECK ((MinistryId IS NOT NULL AND ProgramId IS NULL) OR (MinistryId IS NULL AND ProgramId IS NOT NULL)),
        CONSTRAINT CK_Activity_Status CHECK (Status BETWEEN 1 AND 6),
        CONSTRAINT CK_Activity_Participants CHECK (ParticipantsMen >= 0 AND ParticipantsWomen >= 0 AND ParticipantsChildren >= 0),
        CONSTRAINT CK_Activity_Expenses CHECK (Expenses >= 0)
    );
    CREATE UNIQUE INDEX UX_Activity_Ministry_Title ON Diocese.Activity (MinistryId, Title, StartDate) WHERE IsDeleted = 0 AND MinistryId IS NOT NULL;
    CREATE UNIQUE INDEX UX_Activity_Program_Title ON Diocese.Activity (ProgramId, Title, StartDate) WHERE IsDeleted = 0 AND ProgramId IS NOT NULL;
    CREATE INDEX IX_Activity_Ministry_List ON Diocese.Activity (MinistryId, StartsAt DESC, Id DESC) INCLUDE (Title, Status) WHERE IsDeleted = 0 AND MinistryId IS NOT NULL;
    CREATE INDEX IX_Activity_Program_List ON Diocese.Activity (ProgramId, StartsAt DESC, Id DESC) INCLUDE (Title, Status) WHERE IsDeleted = 0 AND ProgramId IS NOT NULL;
END
GO

IF OBJECT_ID(N'Diocese.ActivityOrganizer', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.ActivityOrganizer
    (
        ActivityId int NOT NULL,
        UserId     int NOT NULL,
        CONSTRAINT PK_ActivityOrganizer PRIMARY KEY CLUSTERED (ActivityId, UserId),
        CONSTRAINT FK_ActivityOrganizer_Activity FOREIGN KEY (ActivityId) REFERENCES Diocese.Activity (Id),
        CONSTRAINT FK_ActivityOrganizer_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id)
    );
    CREATE INDEX IX_ActivityOrganizer_UserId ON Diocese.ActivityOrganizer (UserId);
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Program_Manage
    @ActionId       int,
    @DioceseId      int,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @EstablishedOn  date          = NULL,
    @Status         tinyint       = 1,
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

    IF @ActionId NOT BETWEEN 1 AND 5
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 4
    BEGIN
        SELECT p.Id, p.Name, p.EstablishedOn, p.Status, p.Vision, p.Mission, p.Description
        FROM Diocese.Program AS p
        WHERE p.Id = @Id AND p.DioceseId = @DioceseId AND p.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT p.Id
        FROM Diocese.Program AS p
        WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND (@Search IS NULL OR p.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN p.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN p.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN p.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN p.Status END DESC,
                 CASE WHEN ISNULL(@SortBy, N'name') = N'name' AND @SortDescending = 1 THEN p.Name END DESC,
                 p.Name ASC,
                 p.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT p.Id, p.Name, p.EstablishedOn, p.Status
        FROM @Page AS pg
        INNER JOIN Diocese.Program AS p ON p.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Program AS p
        WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND (@Search IS NULL OR p.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Diocese.Program WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Diocese.Activity WHERE ProgramId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE Diocese.Program SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    -- 1 insert, 2 update.
    IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Diocese.Program WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0)
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM Diocese.Program WHERE DioceseId = @DioceseId AND Name = @Name AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
    BEGIN
        SELECT -99 AS Result;
        RETURN;
    END

    BEGIN TRY
        IF @ActionId = 1
        BEGIN
            INSERT INTO Diocese.Program (DioceseId, Name, EstablishedOn, Status, Vision, Mission, Description, CreatedBy)
            VALUES (@DioceseId, @Name, @EstablishedOn, @Status, @Vision, @Mission, @Description, @CreatedBy);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END
        ELSE
        BEGIN
            UPDATE Diocese.Program
            SET Name = @Name, EstablishedOn = @EstablishedOn, Status = @Status, Vision = @Vision, Mission = @Mission, Description = @Description,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;
            SELECT @@ROWCOUNT AS Result;
        END
    END TRY
    BEGIN CATCH
        -- A unique index refused a row that appeared after the check (a parallel writer).
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END;

        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Activity_Manage
    @ActionId             int,
    @DioceseId            int,
    @OwnerKind            tinyint,
    @OwnerId              int            = NULL,
    @Id                   int            = NULL,
    @Title                nvarchar(100)  = NULL,
    @StartsAt             datetime2(0)   = NULL,
    @Status               tinyint        = 1,
    @Objective            nvarchar(2000) = NULL,
    @SponsoredBy          nvarchar(50)   = NULL,
    @ParticipantsMen      smallint       = 0,
    @ParticipantsWomen    smallint       = 0,
    @ParticipantsChildren smallint       = 0,
    @Expenses             decimal(18, 2) = 0,
    @ResultsAchieved      nvarchar(2000) = NULL,
    @Organizers           nvarchar(max)  = NULL,
    @CreatedBy            int            = NULL,
    @UpdatedBy            int            = NULL,
    @PageNumber           int            = 1,
    @PageSize             int            = 10,
    @Search               nvarchar(100)  = NULL,
    @SortBy               nvarchar(50)   = NULL,
    @SortDescending       bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 6
        THROW 50001, 'Unknown ActionId.', 1;

    IF @OwnerKind NOT IN (1, 2, 3, 4, 6)
        THROW 50002, 'Unknown OwnerKind.', 1;

    IF @Organizers IS NOT NULL AND (ISJSON(@Organizers) = 0 OR LEFT(LTRIM(@Organizers), 1) <> N'[')
        THROW 50003, 'Organizers is not a JSON array.', 1;

    DECLARE @ProgramKind tinyint = 6, @BishopRoleId int = 4, @PastorRoleId int = 6, @AssociateRoleId int = 11, @AssistantRoleId int = 12, @AdminRoleId int = 1;

    -- The row an update, delete or get names: its owner is the row's own (an update never moves an activity), and the row must be of the diocese and the kind.
    DECLARE @ActivityMinistryId int, @ActivityProgramId int;
    IF @ActionId IN (2, 3, 4)
    BEGIN
        SELECT @ActivityMinistryId = a.MinistryId, @ActivityProgramId = a.ProgramId
        FROM Diocese.Activity AS a
        WHERE a.Id = @Id AND a.DioceseId = @DioceseId AND a.IsDeleted = 0
          AND ((@OwnerKind = @ProgramKind AND a.ProgramId IS NOT NULL)
               OR (@OwnerKind <> @ProgramKind AND EXISTS (SELECT 1 FROM Diocese.Ministry AS m WHERE m.Id = a.MinistryId AND m.Kind = @OwnerKind AND m.IsDeleted = 0)));

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId = 4
            BEGIN
                -- Two empty result sets: the shapes the repository reads.
                SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
                SELECT CAST(NULL AS int) AS UserId WHERE 1 = 0;
            END
            ELSE
                SELECT 0 AS Result;
            RETURN;
        END
    END

    -- The owner of the call: the ministry or the program (for get, update and delete the row's own).
    DECLARE @OwnerMinistryId int = CASE WHEN @OwnerKind <> @ProgramKind THEN CASE WHEN @ActionId IN (2, 3, 4) THEN @ActivityMinistryId ELSE @OwnerId END END;
    DECLARE @OwnerProgramId  int = CASE WHEN @OwnerKind = @ProgramKind THEN CASE WHEN @ActionId IN (2, 3, 4) THEN @ActivityProgramId ELSE @OwnerId END END;
    DECLARE @OwnerName nvarchar(100), @OwnerEstablished date, @OwnerActive bit;

    IF @OwnerKind <> @ProgramKind
        SELECT @OwnerName = m.Name, @OwnerEstablished = m.EstablishedOn, @OwnerActive = m.IsActive
        FROM Diocese.Ministry AS m
        WHERE m.Id = @OwnerMinistryId AND m.DioceseId = @DioceseId AND m.Kind = @OwnerKind AND m.IsDeleted = 0;
    ELSE
        SELECT @OwnerName = p.Name, @OwnerEstablished = p.EstablishedOn, @OwnerActive = CAST(1 AS bit)
        FROM Diocese.Program AS p
        WHERE p.Id = @OwnerProgramId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0;

    DECLARE @OwnerFound bit = CASE WHEN @OwnerName IS NULL THEN 0 ELSE 1 END;

    -- Get.
    IF @ActionId = 4
    BEGIN
        SELECT a.Id, a.Title, a.StartsAt, a.Status, a.Objective, a.SponsoredBy, a.ParticipantsMen, a.ParticipantsWomen, a.ParticipantsChildren, a.Expenses, a.ResultsAchieved,
               @OwnerName AS OwnerName, @OwnerEstablished AS OwnerEstablishedOn, @OwnerActive AS OwnerIsActive
        FROM Diocese.Activity AS a
        WHERE a.Id = @Id AND a.DioceseId = @DioceseId AND a.IsDeleted = 0;

        SELECT o.UserId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name
        FROM Diocese.ActivityOrganizer AS o
        INNER JOIN dbo.UserDetails AS u ON u.Id = o.UserId
        WHERE o.ActivityId = @Id
        ORDER BY Name, o.UserId;
        RETURN;
    END

    -- List.
    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @OwnerFound = 1
            INSERT INTO @Page (Id)
            SELECT a.Id
            FROM Diocese.Activity AS a
            WHERE a.IsDeleted = 0
              AND ((@OwnerKind <> @ProgramKind AND a.MinistryId = @OwnerMinistryId) OR (@OwnerKind = @ProgramKind AND a.ProgramId = @OwnerProgramId))
              AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN a.Title END ASC,
                     CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN a.Title END DESC,
                     CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN a.Status END ASC,
                     CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN a.Status END DESC,
                     CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN a.StartsAt END ASC,
                     CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 1 THEN a.StartsAt END DESC,
                     CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'title', N'status', N'startsAt') THEN a.StartsAt END DESC,
                     a.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT a.Id, a.Title, a.StartsAt, a.Status, a.SponsoredBy, a.Expenses,
               (SELECT STRING_AGG(LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), N'; ')
                FROM Diocese.ActivityOrganizer AS o
                INNER JOIN dbo.UserDetails AS u ON u.Id = o.UserId
                WHERE o.ActivityId = a.Id) AS OrganizerNames
        FROM @Page AS pg
        INNER JOIN Diocese.Activity AS a ON a.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Activity AS a
        WHERE @OwnerFound = 1 AND a.IsDeleted = 0
          AND ((@OwnerKind <> @ProgramKind AND a.MinistryId = @OwnerMinistryId) OR (@OwnerKind = @ProgramKind AND a.ProgramId = @OwnerProgramId))
          AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    -- Options.
    IF @ActionId = 6
    BEGIN
        SELECT @OwnerName AS Name, @OwnerEstablished AS EstablishedOn, @OwnerActive AS IsActive WHERE @OwnerFound = 1;

        SELECT TOP (@PageSize) u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name,
               CASE WHEN u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociateRoleId, @AssistantRoleId) THEN N'Clergy'
                    WHEN u.PrimaryRoleId = @AdminRoleId THEN N'Administrator' ELSE N'Staff' END AS PersonGroup
        FROM dbo.UserDetails AS u
        WHERE @OwnerFound = 1 AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
          AND ((@OwnerKind <> @ProgramKind
                AND EXISTS (SELECT 1 FROM Diocese.MinistryMember AS mm WHERE mm.MinistryId = @OwnerMinistryId AND mm.UserId = u.Id AND mm.IsDeleted = 0 AND mm.Status = 1))
               OR (@OwnerKind = @ProgramKind
                   AND (u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociateRoleId, @AssistantRoleId, @AdminRoleId)
                        OR EXISTS (SELECT 1 FROM Diocese.Staff AS s WHERE s.UserId = u.Id AND s.DioceseId = @DioceseId AND s.IsDeleted = 0))))
        ORDER BY Name, u.Id;
        RETURN;
    END

    -- Delete.
    IF @ActionId = 3
    BEGIN
        IF @OwnerFound = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @OwnerActive = 0
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE Diocese.Activity SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    -- Writes (1 insert, 2 update): the owner must exist, be active and be established before the start.
    IF @OwnerFound = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF @OwnerActive = 0
    BEGIN
        SELECT -7 AS Result;
        RETURN;
    END

    IF @StartsAt IS NULL OR CAST(@StartsAt AS date) < @OwnerEstablished
    BEGIN
        SELECT -4 AS Result;
        RETURN;
    END

    DECLARE @O TABLE (UserId int NOT NULL PRIMARY KEY);
    INSERT INTO @O (UserId)
    SELECT DISTINCT TRY_CAST(j.value AS int) FROM OPENJSON(ISNULL(@Organizers, N'[]')) AS j WHERE TRY_CAST(j.value AS int) IS NOT NULL;

    IF NOT EXISTS (SELECT 1 FROM @O) OR (SELECT COUNT(1) FROM OPENJSON(ISNULL(@Organizers, N'[]'))) <> (SELECT COUNT(1) FROM @O)
    BEGIN
        -- None, or an element that is not a number, or the same person twice.
        SELECT -10 AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1
               FROM @O AS o
               WHERE NOT EXISTS (SELECT 1
                                 FROM dbo.UserDetails AS u
                                 WHERE u.Id = o.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                                   AND ((@OwnerKind <> @ProgramKind
                                         AND EXISTS (SELECT 1 FROM Diocese.MinistryMember AS mm WHERE mm.MinistryId = @OwnerMinistryId AND mm.UserId = u.Id AND mm.IsDeleted = 0 AND mm.Status = 1))
                                        OR (@OwnerKind = @ProgramKind
                                            AND (u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociateRoleId, @AssistantRoleId, @AdminRoleId)
                                                 OR EXISTS (SELECT 1 FROM Diocese.Staff AS s WHERE s.UserId = u.Id AND s.DioceseId = @DioceseId AND s.IsDeleted = 0))))))
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1
               FROM Diocese.Activity AS a
               WHERE a.IsDeleted = 0 AND a.Title = @Title AND a.StartDate = CAST(@StartsAt AS date) AND (@Id IS NULL OR a.Id <> @Id)
                 AND ((@OwnerKind <> @ProgramKind AND a.MinistryId = @OwnerMinistryId) OR (@OwnerKind = @ProgramKind AND a.ProgramId = @OwnerProgramId)))
    BEGIN
        SELECT -99 AS Result;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 1
        BEGIN
            INSERT INTO Diocese.Activity (DioceseId, MinistryId, ProgramId, Title, StartsAt, Status, Objective, SponsoredBy, ParticipantsMen, ParticipantsWomen, ParticipantsChildren,
                                          Expenses, ResultsAchieved, CreatedBy)
            VALUES (@DioceseId, @OwnerMinistryId, @OwnerProgramId, @Title, @StartsAt, @Status, @Objective, @SponsoredBy, @ParticipantsMen, @ParticipantsWomen, @ParticipantsChildren,
                    @Expenses, @ResultsAchieved, @CreatedBy);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
        BEGIN
            UPDATE Diocese.Activity
            SET Title = @Title, StartsAt = @StartsAt, Status = @Status, Objective = @Objective, SponsoredBy = @SponsoredBy, ParticipantsMen = @ParticipantsMen,
                ParticipantsWomen = @ParticipantsWomen, ParticipantsChildren = @ParticipantsChildren, Expenses = @Expenses, ResultsAchieved = @ResultsAchieved,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

            DELETE FROM Diocese.ActivityOrganizer WHERE ActivityId = @Id AND UserId NOT IN (SELECT UserId FROM @O);
        END

        INSERT INTO Diocese.ActivityOrganizer (ActivityId, UserId)
        SELECT @Id, o.UserId FROM @O AS o WHERE NOT EXISTS (SELECT 1 FROM Diocese.ActivityOrganizer AS x WHERE x.ActivityId = @Id AND x.UserId = o.UserId);

        COMMIT TRANSACTION;
        SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        -- A unique index refused a row that appeared after the check (a parallel writer): report it, nothing is saved.
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END;

        THROW;
    END CATCH
END
GO
