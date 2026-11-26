-- Diocese.usp_Program_Manage, usp_Activity_Manage, usp_Meeting_Manage and usp_MinistryGroup_Manage, new versions: the Programs, Activities (of a ministry or a program), Minutes Of Meeting
-- and My Groups grids are searched on every column they show, not only the start of the title or name. @Search matches, anywhere in the text and in any case:
--   Programs (usp_Program_Manage 5)       name, establishment date (MM/DD/YYYY), status text (Pending / In Progress / Completed).
--   Activities (usp_Activity_Manage 5)    title, date and time as the grid shows it (MM/DD/YYYY h:mm AM/PM, as stored), the Headed By names, sponsored by, expenses as shown (1,250.00), status text.
--   Meetings (usp_Meeting_Manage 5)       name, date and time as shown, venue, attendees, action item count, attachment count (the counts as text).
--   My Groups (usp_MinistryGroup_Manage)  1 groups: name, type (Association / Council / Commission / Community), establishment date, member count, activity count, status text;
--                                         3 members: member name, role, joining date, exit date, status text (Active / Inactive / Exit); 4 activities: as Activities above;
--                                         5 minutes: name, start and end date and time as shown.
-- The person pickers of usp_Activity_Manage 6 and usp_Meeting_Manage 6 match the first name, last name or full name anywhere in the text (and, where the picker shows "Name (Group)", the group: Clergy / Administrator / Staff). The wildcards of the typed text are escaped (same
-- approach as 168_Diocese_Parish_SearchAllColumns.sql); the page and the count of every list use the same predicate. The date-time text is built from the stored value without a time zone
-- conversion, which is what the grid shows when the API sends the stored value. Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in scripts
-- 090, 091 and 092.
-- Cost: a contains-match cannot use an index seek; every list is limited to one diocese, one ministry or one program first (IX_Activity_Ministry_List, IX_MinutesOfMeeting_Ministry_List, the
-- ministry key), so the scan is bounded to the rows of one body (up to a few thousand activities or meetings); the count sub-selects run per candidate row after the cheaper columns.
-- Depends on: 090_Diocese_Activity.sql, 091_Diocese_Meeting.sql, 092_Diocese_MinistryGroup.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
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

    DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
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
        WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND (@Pattern IS NULL OR p.Name LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR CASE p.Status WHEN 1 THEN N'Pending' WHEN 2 THEN N'In Progress' WHEN 3 THEN N'Completed' END LIKE @Pattern)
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
        WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND (@Pattern IS NULL OR p.Name LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR CASE p.Status WHEN 1 THEN N'Pending' WHEN 2 THEN N'In Progress' WHEN 3 THEN N'Completed' END LIKE @Pattern)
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

    DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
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
              AND (@Pattern IS NULL OR a.Title LIKE @Pattern OR CONVERT(varchar(10), a.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, a.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, a.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, a.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, a.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @Pattern OR EXISTS (SELECT 1 FROM Diocese.ActivityOrganizer AS so INNER JOIN dbo.UserDetails AS su ON su.Id = so.UserId WHERE so.ActivityId = a.Id AND LTRIM(RTRIM(su.FirstName + N' ' + ISNULL(su.LastName, N''))) LIKE @Pattern) OR a.SponsoredBy LIKE @Pattern OR CONVERT(varchar(30), CAST(a.Expenses AS money), 1) LIKE @Pattern OR CASE a.Status WHEN 1 THEN N'Planned' WHEN 2 THEN N'Pending' WHEN 3 THEN N'In Progress' WHEN 4 THEN N'Completed' WHEN 5 THEN N'Postponed' WHEN 6 THEN N'Cancelled' END LIKE @Pattern)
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
          AND (@Pattern IS NULL OR a.Title LIKE @Pattern OR CONVERT(varchar(10), a.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, a.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, a.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, a.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, a.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @Pattern OR EXISTS (SELECT 1 FROM Diocese.ActivityOrganizer AS so INNER JOIN dbo.UserDetails AS su ON su.Id = so.UserId WHERE so.ActivityId = a.Id AND LTRIM(RTRIM(su.FirstName + N' ' + ISNULL(su.LastName, N''))) LIKE @Pattern) OR a.SponsoredBy LIKE @Pattern OR CONVERT(varchar(30), CAST(a.Expenses AS money), 1) LIKE @Pattern OR CASE a.Status WHEN 1 THEN N'Planned' WHEN 2 THEN N'Pending' WHEN 3 THEN N'In Progress' WHEN 4 THEN N'Completed' WHEN 5 THEN N'Postponed' WHEN 6 THEN N'Cancelled' END LIKE @Pattern)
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
          AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @Pattern OR CASE WHEN u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociateRoleId, @AssistantRoleId) THEN N'Clergy' WHEN u.PrimaryRoleId = @AdminRoleId THEN N'Administrator' ELSE N'Staff' END LIKE @Pattern)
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

CREATE OR ALTER PROCEDURE Diocese.usp_Meeting_Manage
    @ActionId         int,
    @DioceseId        int,
    @OwnerKind        tinyint,
    @OwnerId          int            = NULL,
    @Id               int            = NULL,
    @Name             nvarchar(100)  = NULL,
    @Venue            nvarchar(100)  = NULL,
    @Attendees        smallint       = 0,
    @StartsAt         datetime2(0)   = NULL,
    @EndsAt           datetime2(0)   = NULL,
    @Agenda           nvarchar(4000) = NULL,
    @Proceedings      nvarchar(4000) = NULL,
    @Remarks          nvarchar(4000) = NULL,
    @ActionItems      nvarchar(max)  = NULL,
    @AttachmentId     int            = NULL,
    @OriginalFileName nvarchar(255)  = NULL,
    @StoredFileName   nvarchar(100)  = NULL,
    @SizeBytes        int            = 0,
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

    DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 10
        THROW 50001, 'Unknown ActionId.', 1;

    IF @OwnerKind NOT IN (1, 2, 3, 4)
        THROW 50002, 'Unknown OwnerKind.', 1;

    IF @ActionItems IS NOT NULL AND (ISJSON(@ActionItems) = 0 OR LEFT(LTRIM(@ActionItems), 1) <> N'[')
        THROW 50003, 'ActionItems is not a JSON array.', 1;

    DECLARE @MaxAttachments int = 5;

    -- The meeting an update, delete, get or attachment action names: of the diocese and of the kind; its ministry is the row's own.
    DECLARE @MeetingMinistryId int;
    IF @ActionId IN (2, 3, 4, 7, 8, 9, 10)
    BEGIN
        SELECT @MeetingMinistryId = g.MinistryId
        FROM Diocese.MinutesOfMeeting AS g
        WHERE g.Id = @Id AND g.DioceseId = @DioceseId AND g.IsDeleted = 0
          AND EXISTS (SELECT 1 FROM Diocese.Ministry AS m WHERE m.Id = g.MinistryId AND m.DioceseId = @DioceseId AND m.Kind = @OwnerKind AND m.IsDeleted = 0);

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId = 4
            BEGIN
                -- Three empty result sets: the shapes the repository reads.
                SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
                SELECT CAST(NULL AS int) AS RowNo WHERE 1 = 0;
                SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
            END
            ELSE IF @ActionId = 8
                SELECT CAST(0 AS int) AS Result, CAST(NULL AS nvarchar(100)) AS StoredFileName;
            ELSE IF @ActionId = 9
                SELECT CAST(NULL AS nvarchar(100)) AS StoredFileName, CAST(NULL AS nvarchar(255)) AS OriginalFileName WHERE 1 = 0;
            ELSE IF @ActionId = 10
                SELECT CAST(NULL AS nvarchar(100)) AS StoredFileName WHERE 1 = 0;
            ELSE
                SELECT 0 AS Result;
            RETURN;
        END
    END

    DECLARE @MinistryId int = CASE WHEN @ActionId IN (2, 3, 4, 7, 8, 9, 10) THEN @MeetingMinistryId ELSE @OwnerId END;
    DECLARE @MinistryName nvarchar(100), @Established date, @MinistryActive bit;
    SELECT @MinistryName = m.Name, @Established = m.EstablishedOn, @MinistryActive = m.IsActive
    FROM Diocese.Ministry AS m
    WHERE m.Id = @MinistryId AND m.DioceseId = @DioceseId AND m.Kind = @OwnerKind AND m.IsDeleted = 0;

    DECLARE @MinistryFound bit = CASE WHEN @MinistryName IS NULL THEN 0 ELSE 1 END;

    -- Get.
    IF @ActionId = 4
    BEGIN
        SELECT g.Id, g.Name, g.Venue, g.Attendees, g.StartsAt, g.EndsAt, g.Agenda, g.Proceedings, g.Remarks,
               @MinistryName AS MinistryName, @Established AS MinistryEstablishedOn, @MinistryActive AS MinistryIsActive
        FROM Diocese.MinutesOfMeeting AS g
        WHERE g.Id = @Id AND g.DioceseId = @DioceseId AND g.IsDeleted = 0;

        SELECT i.RowNo, i.Item, i.ResponsibleUserId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS ResponsibleName, i.Deadline
        FROM Diocese.MeetingActionItem AS i
        INNER JOIN dbo.UserDetails AS u ON u.Id = i.ResponsibleUserId
        WHERE i.MeetingId = @Id
        ORDER BY i.RowNo;

        SELECT a.Id, a.OriginalFileName, a.SizeBytes
        FROM Diocese.MeetingAttachment AS a
        WHERE a.MeetingId = @Id
        ORDER BY a.Id;
        RETURN;
    END

    -- List.
    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @MinistryFound = 1
            INSERT INTO @Page (Id)
            SELECT g.Id
            FROM Diocese.MinutesOfMeeting AS g
            WHERE g.MinistryId = @MinistryId AND g.IsDeleted = 0 AND (@Pattern IS NULL OR g.Name LIKE @Pattern OR CONVERT(varchar(10), g.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, g.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, g.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, g.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, g.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @Pattern OR g.Venue LIKE @Pattern OR CAST(g.Attendees AS varchar(10)) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM Diocese.MeetingActionItem AS si WHERE si.MeetingId = g.Id) AS varchar(10)) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM Diocese.MeetingAttachment AS sa WHERE sa.MeetingId = g.Id) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN g.Name END ASC,
                     CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                     CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN g.StartsAt END ASC,
                     CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 1 THEN g.StartsAt END DESC,
                     CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'name', N'startsAt') THEN g.StartsAt END DESC,
                     g.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT g.Id, g.Name, g.Venue, g.Attendees, g.StartsAt, g.EndsAt,
               (SELECT COUNT(1) FROM Diocese.MeetingActionItem AS i WHERE i.MeetingId = g.Id) AS ActionItemCount,
               (SELECT COUNT(1) FROM Diocese.MeetingAttachment AS a WHERE a.MeetingId = g.Id) AS AttachmentCount
        FROM @Page AS pg
        INNER JOIN Diocese.MinutesOfMeeting AS g ON g.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.MinutesOfMeeting AS g
        WHERE @MinistryFound = 1 AND g.MinistryId = @MinistryId AND g.IsDeleted = 0 AND (@Pattern IS NULL OR g.Name LIKE @Pattern OR CONVERT(varchar(10), g.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, g.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, g.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, g.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, g.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @Pattern OR g.Venue LIKE @Pattern OR CAST(g.Attendees AS varchar(10)) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM Diocese.MeetingActionItem AS si WHERE si.MeetingId = g.Id) AS varchar(10)) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM Diocese.MeetingAttachment AS sa WHERE sa.MeetingId = g.Id) AS varchar(10)) LIKE @Pattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    -- Options.
    IF @ActionId = 6
    BEGIN
        SELECT @MinistryName AS Name, @Established AS EstablishedOn, @MinistryActive AS IsActive WHERE @MinistryFound = 1;

        SELECT TOP (@PageSize) u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name
        FROM dbo.UserDetails AS u
        WHERE @MinistryFound = 1 AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND EXISTS (SELECT 1 FROM Diocese.MinistryMember AS mm WHERE mm.MinistryId = @MinistryId AND mm.UserId = u.Id AND mm.IsDeleted = 0 AND mm.Status = 1)
          AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @Pattern)
        ORDER BY Name, u.Id;
        RETURN;
    END

    -- Attachment file and file names (read-only).
    IF @ActionId = 9
    BEGIN
        SELECT a.StoredFileName, a.OriginalFileName
        FROM Diocese.MeetingAttachment AS a
        WHERE a.Id = @AttachmentId AND a.MeetingId = @Id;
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        SELECT a.StoredFileName FROM Diocese.MeetingAttachment AS a WHERE a.MeetingId = @Id ORDER BY a.Id;
        RETURN;
    END

    -- Delete.
    IF @ActionId = 3
    BEGIN
        IF @MinistryActive = 0
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE Diocese.MinutesOfMeeting SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    -- Attachment add and remove.
    IF @ActionId = 7
    BEGIN
        IF @MinistryActive = 0
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            -- Serialise two uploads to one meeting so the limit holds.
            DECLARE @LockedMeeting int;
            SELECT @LockedMeeting = g.Id FROM Diocese.MinutesOfMeeting AS g WITH (UPDLOCK, HOLDLOCK) WHERE g.Id = @Id;

            IF (SELECT COUNT(1) FROM Diocese.MeetingAttachment WHERE MeetingId = @Id) >= @MaxAttachments
            BEGIN
                -- Nothing was changed: commit (not roll back) the empty transaction, so a caller's own transaction is never undone.
                COMMIT TRANSACTION;
                SELECT -12 AS Result;
                RETURN;
            END

            INSERT INTO Diocese.MeetingAttachment (MeetingId, OriginalFileName, StoredFileName, SizeBytes, CreatedBy)
            VALUES (@Id, @OriginalFileName, @StoredFileName, @SizeBytes, @CreatedBy);
            DECLARE @NewAttachmentId int = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewAttachmentId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        IF @MinistryActive = 0
        BEGIN
            SELECT CAST(-7 AS int) AS Result, CAST(NULL AS nvarchar(100)) AS StoredFileName;
            RETURN;
        END

        DECLARE @Removed TABLE (StoredFileName nvarchar(100) NOT NULL);
        DELETE FROM Diocese.MeetingAttachment OUTPUT deleted.StoredFileName INTO @Removed WHERE Id = @AttachmentId AND MeetingId = @Id;

        SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS int) AS Result, (SELECT TOP (1) StoredFileName FROM @Removed) AS StoredFileName;
        RETURN;
    END

    -- Writes (1 insert, 2 update): the ministry must exist, be active, and be established before the start.
    IF @MinistryFound = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF @MinistryActive = 0
    BEGIN
        SELECT -7 AS Result;
        RETURN;
    END

    IF @StartsAt IS NULL OR CAST(@StartsAt AS date) < @Established
    BEGIN
        SELECT -4 AS Result;
        RETURN;
    END

    IF @EndsAt IS NULL OR @EndsAt <= @StartsAt
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END

    DECLARE @Items TABLE (RowNo smallint NOT NULL PRIMARY KEY, Item nvarchar(100) NOT NULL, ResponsibleUserId int NULL, Deadline date NULL);
    IF @ActionItems IS NOT NULL
        INSERT INTO @Items (RowNo, Item, ResponsibleUserId, Deadline)
        SELECT CAST(ROW_NUMBER() OVER (ORDER BY CAST(j.[key] AS int)) AS smallint), r.Item, r.ResponsibleUserId, r.Deadline
        FROM OPENJSON(@ActionItems) AS j
        CROSS APPLY OPENJSON(j.value) WITH (Item nvarchar(100) '$.Item', ResponsibleUserId int '$.ResponsibleUserId', Deadline date '$.Deadline') AS r;

    IF EXISTS (SELECT 1
               FROM @Items AS i
               WHERE i.ResponsibleUserId IS NULL
                  OR NOT EXISTS (SELECT 1
                                 FROM dbo.UserDetails AS u
                                 WHERE u.Id = i.ResponsibleUserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                                   AND EXISTS (SELECT 1 FROM Diocese.MinistryMember AS mm WHERE mm.MinistryId = @MinistryId AND mm.UserId = u.Id AND mm.IsDeleted = 0 AND mm.Status = 1)))
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM @Items AS i WHERE i.Deadline IS NULL OR i.Deadline < CAST(@StartsAt AS date))
    BEGIN
        SELECT -5 AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM Diocese.MinutesOfMeeting AS g WHERE g.MinistryId = @MinistryId AND g.Name = @Name AND g.IsDeleted = 0 AND (@Id IS NULL OR g.Id <> @Id))
    BEGIN
        SELECT -99 AS Result;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 1
        BEGIN
            INSERT INTO Diocese.MinutesOfMeeting (DioceseId, MinistryId, Name, Venue, Attendees, StartsAt, EndsAt, Agenda, Proceedings, Remarks, CreatedBy)
            VALUES (@DioceseId, @MinistryId, @Name, @Venue, @Attendees, @StartsAt, @EndsAt, @Agenda, @Proceedings, @Remarks, @CreatedBy);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
        BEGIN
            UPDATE Diocese.MinutesOfMeeting
            SET Name = @Name, Venue = @Venue, Attendees = @Attendees, StartsAt = @StartsAt, EndsAt = @EndsAt, Agenda = @Agenda, Proceedings = @Proceedings, Remarks = @Remarks,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;
        END

        IF @ActionItems IS NOT NULL
        BEGIN
            DELETE FROM Diocese.MeetingActionItem WHERE MeetingId = @Id;
            INSERT INTO Diocese.MeetingActionItem (MeetingId, RowNo, Item, ResponsibleUserId, Deadline)
            SELECT @Id, i.RowNo, i.Item, i.ResponsibleUserId, i.Deadline FROM @Items AS i;
        END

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

CREATE OR ALTER PROCEDURE Diocese.usp_MinistryGroup_Manage
    @ActionId       int,
    @DioceseId      int,
    @CallerId       int,
    @MinistryId     int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 5
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @DirectorRoleId int = 1, @PresidentRoleId int = 2, @VicePresidentRoleId int = 3;

    -- The ministries of the caller: active live member rows of live ministries of the diocese (the page of action 1 and the membership test of 2 to 5).
    IF @ActionId = 1
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT g.Id
        FROM Diocese.Ministry AS g
        WHERE g.DioceseId = @DioceseId AND g.IsDeleted = 0
          AND EXISTS (SELECT 1 FROM Diocese.MinistryMember AS m WHERE m.MinistryId = g.Id AND m.UserId = @CallerId AND m.IsDeleted = 0 AND m.Status = 1)
          AND (@Pattern IS NULL OR g.Name LIKE @Pattern OR CASE g.Kind WHEN 1 THEN N'Association' WHEN 2 THEN N'Council' WHEN 3 THEN N'Commission' WHEN 4 THEN N'Community' END LIKE @Pattern OR CONVERT(varchar(10), g.EstablishedOn, 101) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM Diocese.MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1) AS varchar(10)) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM Diocese.Activity AS sa WHERE sa.MinistryId = g.Id AND sa.IsDeleted = 0) AS varchar(10)) LIKE @Pattern OR CASE WHEN g.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN g.Kind END ASC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN g.Kind END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN g.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN g.EstablishedOn END DESC,
                 CASE WHEN ISNULL(@SortBy, N'name') = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                 g.Name ASC,
                 g.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive, g.Description,
               (SELECT COUNT(1) FROM Diocese.MinistryMember AS m WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount,
               (SELECT COUNT(1) FROM Diocese.Activity AS a WHERE a.MinistryId = g.Id AND a.IsDeleted = 0) AS ActivityCount,
               CAST(CASE WHEN g.IsActive = 1
                          AND EXISTS (SELECT 1 FROM Diocese.MinistryMember AS m
                                      WHERE m.MinistryId = g.Id AND m.UserId = @CallerId AND m.IsDeleted = 0 AND m.Status = 1
                                        AND m.ManagementRoleId IN (@DirectorRoleId, @PresidentRoleId, @VicePresidentRoleId))
                     THEN 1 ELSE 0 END AS bit) AS CanEdit
        FROM @Page AS pg
        INNER JOIN Diocese.Ministry AS g ON g.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Ministry AS g
        WHERE g.DioceseId = @DioceseId AND g.IsDeleted = 0
          AND EXISTS (SELECT 1 FROM Diocese.MinistryMember AS m WHERE m.MinistryId = g.Id AND m.UserId = @CallerId AND m.IsDeleted = 0 AND m.Status = 1)
          AND (@Pattern IS NULL OR g.Name LIKE @Pattern OR CASE g.Kind WHEN 1 THEN N'Association' WHEN 2 THEN N'Council' WHEN 3 THEN N'Commission' WHEN 4 THEN N'Community' END LIKE @Pattern OR CONVERT(varchar(10), g.EstablishedOn, 101) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM Diocese.MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1) AS varchar(10)) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM Diocese.Activity AS sa WHERE sa.MinistryId = g.Id AND sa.IsDeleted = 0) AS varchar(10)) LIKE @Pattern OR CASE WHEN g.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    DECLARE @IsMember bit = CASE WHEN EXISTS (SELECT 1
                                              FROM Diocese.Ministry AS g
                                              INNER JOIN Diocese.MinistryMember AS m ON m.MinistryId = g.Id AND m.UserId = @CallerId AND m.IsDeleted = 0 AND m.Status = 1
                                              WHERE g.Id = @MinistryId AND g.DioceseId = @DioceseId AND g.IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 2
    BEGIN
        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive, g.Vision, g.Mission, g.Description,
               CAST(CASE WHEN g.IsActive = 1
                          AND EXISTS (SELECT 1 FROM Diocese.MinistryMember AS m
                                      WHERE m.MinistryId = g.Id AND m.UserId = @CallerId AND m.IsDeleted = 0 AND m.Status = 1
                                        AND m.ManagementRoleId IN (@DirectorRoleId, @PresidentRoleId, @VicePresidentRoleId))
                     THEN 1 ELSE 0 END AS bit) AS CanEdit
        FROM Diocese.Ministry AS g
        WHERE @IsMember = 1 AND g.Id = @MinistryId AND g.DioceseId = @DioceseId AND g.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DECLARE @MemberPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @IsMember = 1
            INSERT INTO @MemberPage (Id)
            SELECT m.Id
            FROM Diocese.MinistryMember AS m
            INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
            INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
            WHERE m.MinistryId = @MinistryId AND m.IsDeleted = 0
              AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @Pattern OR mr.Name LIKE @Pattern OR CONVERT(varchar(10), m.DateFrom, 101) LIKE @Pattern OR CONVERT(varchar(10), m.DateTo, 101) LIKE @Pattern OR CASE m.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Inactive' WHEN 3 THEN N'Exit' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN m.DateFrom END ASC,
                     CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 1 THEN m.DateFrom END DESC,
                     CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN m.Status END ASC,
                     CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN m.Status END DESC,
                     CASE WHEN ISNULL(@SortBy, N'name') = N'name' AND @SortDescending = 1 THEN u.FirstName END DESC,
                     u.FirstName ASC, u.LastName ASC, m.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT m.Id, m.UserId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS PersonName, mr.Name AS ManagementRoleName, m.DateFrom, m.DateTo, m.Status
        FROM @MemberPage AS pg
        INNER JOIN Diocese.MinistryMember AS m ON m.Id = pg.Id
        INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.MinistryMember AS m
        INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
        WHERE @IsMember = 1 AND m.MinistryId = @MinistryId AND m.IsDeleted = 0
          AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @Pattern OR mr.Name LIKE @Pattern OR CONVERT(varchar(10), m.DateFrom, 101) LIKE @Pattern OR CONVERT(varchar(10), m.DateTo, 101) LIKE @Pattern OR CASE m.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Inactive' WHEN 3 THEN N'Exit' END LIKE @Pattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        DECLARE @ActivityPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @IsMember = 1
            INSERT INTO @ActivityPage (Id)
            SELECT a.Id
            FROM Diocese.Activity AS a
            WHERE a.MinistryId = @MinistryId AND a.IsDeleted = 0 AND (@Pattern IS NULL OR a.Title LIKE @Pattern OR CONVERT(varchar(10), a.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, a.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, a.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, a.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, a.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @Pattern OR EXISTS (SELECT 1 FROM Diocese.ActivityOrganizer AS so INNER JOIN dbo.UserDetails AS su ON su.Id = so.UserId WHERE so.ActivityId = a.Id AND LTRIM(RTRIM(su.FirstName + N' ' + ISNULL(su.LastName, N''))) LIKE @Pattern) OR a.SponsoredBy LIKE @Pattern OR CONVERT(varchar(30), CAST(a.Expenses AS money), 1) LIKE @Pattern OR CASE a.Status WHEN 1 THEN N'Planned' WHEN 2 THEN N'Pending' WHEN 3 THEN N'In Progress' WHEN 4 THEN N'Completed' WHEN 5 THEN N'Postponed' WHEN 6 THEN N'Cancelled' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN a.Title END ASC,
                     CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN a.Title END DESC,
                     CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN a.StartsAt END ASC,
                     CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 1 THEN a.StartsAt END DESC,
                     CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'title', N'startsAt') THEN a.StartsAt END DESC,
                     a.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT a.Id, a.Title, a.StartsAt, a.Status, a.SponsoredBy, a.Expenses,
               (SELECT STRING_AGG(LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), N'; ')
                FROM Diocese.ActivityOrganizer AS o
                INNER JOIN dbo.UserDetails AS u ON u.Id = o.UserId
                WHERE o.ActivityId = a.Id) AS OrganizerNames
        FROM @ActivityPage AS pg
        INNER JOIN Diocese.Activity AS a ON a.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Activity AS a
        WHERE @IsMember = 1 AND a.MinistryId = @MinistryId AND a.IsDeleted = 0 AND (@Pattern IS NULL OR a.Title LIKE @Pattern OR CONVERT(varchar(10), a.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, a.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, a.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, a.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, a.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @Pattern OR EXISTS (SELECT 1 FROM Diocese.ActivityOrganizer AS so INNER JOIN dbo.UserDetails AS su ON su.Id = so.UserId WHERE so.ActivityId = a.Id AND LTRIM(RTRIM(su.FirstName + N' ' + ISNULL(su.LastName, N''))) LIKE @Pattern) OR a.SponsoredBy LIKE @Pattern OR CONVERT(varchar(30), CAST(a.Expenses AS money), 1) LIKE @Pattern OR CASE a.Status WHEN 1 THEN N'Planned' WHEN 2 THEN N'Pending' WHEN 3 THEN N'In Progress' WHEN 4 THEN N'Completed' WHEN 5 THEN N'Postponed' WHEN 6 THEN N'Cancelled' END LIKE @Pattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    -- 5 minutes.
    DECLARE @MeetingPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

    IF @IsMember = 1
        INSERT INTO @MeetingPage (Id)
        SELECT g.Id
        FROM Diocese.MinutesOfMeeting AS g
        WHERE g.MinistryId = @MinistryId AND g.IsDeleted = 0 AND (@Pattern IS NULL OR g.Name LIKE @Pattern OR CONVERT(varchar(10), g.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, g.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, g.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, g.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, g.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @Pattern OR CONVERT(varchar(10), g.EndsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, g.EndsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, g.EndsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, g.EndsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, g.EndsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN g.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                 CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN g.StartsAt END ASC,
                 CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 1 THEN g.StartsAt END DESC,
                 CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'name', N'startsAt') THEN g.StartsAt END DESC,
                 g.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

    SELECT g.Id, g.Name, g.StartsAt, g.EndsAt
    FROM @MeetingPage AS pg
    INNER JOIN Diocese.MinutesOfMeeting AS g ON g.Id = pg.Id
    ORDER BY pg.RowNo;

    SELECT COUNT(1) AS TotalCount
    FROM Diocese.MinutesOfMeeting AS g
    WHERE @IsMember = 1 AND g.MinistryId = @MinistryId AND g.IsDeleted = 0 AND (@Pattern IS NULL OR g.Name LIKE @Pattern OR CONVERT(varchar(10), g.StartsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, g.StartsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, g.StartsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, g.StartsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, g.StartsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @Pattern OR CONVERT(varchar(10), g.EndsAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, g.EndsAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, g.EndsAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, g.EndsAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, g.EndsAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @Pattern)
    OPTION (RECOMPILE);
END
GO
