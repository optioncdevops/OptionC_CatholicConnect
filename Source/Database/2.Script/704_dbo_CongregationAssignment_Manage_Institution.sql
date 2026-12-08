-- Institutions, phase IN1 (items IN1-4 and IN1-5; Doc/Migration/Institution/README.md decisions IN1, IN25, IN29, IN32): dbo.usp_CongregationAssignment_Manage version 5
-- (versions 1 to 4: scripts 303, 307, 333 and 376, applied, not edited; the header of 303 describes every action, parameter and result code). Built from the text of version 4
-- (script 376, the latest definition). Kind 2 is now "Institution" (the register dbo.Institution), kind 3 "Parish Institution" is retired; kinds 1, 4, 5 and 6 are unchanged.
-- Parameters: @WorkId and @ParishInstitutionId are removed (the columns are no longer read or written; they are dropped at the end of IN1); new:
--   @InstitutionId         kind 2: a live (IsDeleted 0), active (IsActive 1) institution of @DioceseId, whoever owns it; NULL for every other kind.
--   @InstitutionJobRoleId  kind 2: a live, active Institution.JobRole of THAT institution (IN32); NULL for every other kind.
--   @SyncStaff             1 (default) keeps the staff row of the assignment in line (dbo.usp_CongregationAssignment_StaffSync, script 703) in the same transaction;
--                          Congregation.usp_Assignment_Manage (script 705) passes 0 on an insert or update and syncs itself after it has set the approval status.
-- @ActionId, in order with no gap (DefaultNumber in C#):
--   1 = insert, 2 = update   the shape check: kind 2 has @InstitutionId and @InstitutionJobRoleId and no other target, every other kind has neither; kind 3 (or any value
--                            outside 1, 2, 4, 5, 6) fails the shape check: -5, as an invalid kind always did. Kind 2: the institution must be a live, active institution of the
--                            diocese, else -5; the job role must be a live, active job role of that institution, else -8 (new). For kind 2 @RoleId is not used: RoleId is
--                            derived from the job role (the nearest dbo.CongregationRole Ministry role: Principal 11, Chaplain 10, Teacher 12 for teaching roles, Nurse 14,
--                            Pastoral Associate 15 for campus ministers and retreat leaders, Director Of Religious Education 16 for the director of a religious education
--                            center, Administrator 13 for any other head role (category 1), else Other 19, which needs no note for kind 2), so every reader that joins
--                            dbo.CongregationRole (scripts 713, 716) keeps the row; the role shown for kind 2 is the job role's name. Kinds 1, 4, 5, 6: the role rule
--                            of version 4 (-6). New -96: a kind 2 assignment that would be current would give the member a second current staff row with the same job role in
--                            the institution (UX_InstitutionStaff_Current; another assignment or a row the institution entered). The insert or update and the staff row
--                            (IN25) are one transaction; a unique violation of a staff index answers -96, of the residence index -98 (as before).
--   3 = end                  as version 4 (1, 0, -7, -97); the staff row of the assignment gets DateTo = EndDate and IsActive 0, same transaction.
--   4 = delete               as version 4 (1, 0); the staff row of the assignment is ended (DateTo today, IsActive 0; the staff row is not deleted), same transaction.
--   5 = get by id, 6 = list  columns: InstitutionId and InstitutionJobRoleId replace WorkId and ParishInstitutionId. Kind 2: TargetName = the institution's name, TargetDetail =
--                            its type and city, RoleName = the job role's name (also for the search and the role sort). Every other column, filter, sort and paging as version 4.
--   7 = target options       kind 2: at most @PageSize live, active institutions of the diocese (any owner) by name prefix (@Search), Detail = type and city; the roles result
--                            is empty for kind 2 (the job roles come from action 8) and for the retired kind 3; kind 3 has no targets. Kinds 1, 4, 5, 6 as version 4.
--   8 = job roles (new)      @PresenceId (a live presence of the diocese and type, as action 7), @InstitutionId: the live, active job roles of that institution when it is a live
--                            institution of the diocese (Id, Name; by DisplayOrder, Name, Id); otherwise no row.
--   Unknown ActionId: THROW 50001.
-- Depends on: 376_dbo_CongregationAssignment_Manage_V4.sql (replaced), 620, 621, 622, 702_dbo_CongregationAssignment_Institution.sql, 703_dbo_CongregationAssignment_StaffSync.sql.
-- Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of version 4 (except the CongregationWork and Parish.Institution ones), PK_Institution and UX_Institution_DioceseId_Name (kind 2 check and options by
-- name prefix), IX_JobRole_List (action 8), PK_JobRole, UX_InstitutionStaff_Current (-96), UX_InstitutionStaff_CongregationAssignmentId (script 702).
-- Changes to this unapplied script (standards review, IN1):
--   - Action 2: the "active institution" (Institution.IsActive = 1, else -5) and "active job role" (JobRole.IsActive = 1, else -8) checks apply only when @InstitutionId or
--     @InstitutionJobRoleId differs from the stored row (an insert always checks them), so an edit of other fields of an assignment at an institution that has since been closed,
--     or with a job role since made inactive, still saves; the live (IsDeleted 0), same-diocese and job-role-of-that-institution checks still apply on every insert and update.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CongregationAssignment_Manage
    @ActionId             int,
    @DioceseId            int,
    @CongregationType     tinyint,
    @Id                   int            = NULL,
    @PresenceId           int            = NULL,
    @MemberId             int            = NULL,
    @AssignmentKind       tinyint        = NULL,
    @HouseId              int            = NULL,
    @InstitutionId        int            = NULL,
    @InstitutionJobRoleId int            = NULL,
    @ParishId             int            = NULL,
    @PlaceName            nvarchar(200)  = NULL,
    @PlaceCity            nvarchar(100)  = NULL,
    @PlaceCountryId       int            = NULL,
    @RoleId               int            = NULL,
    @RoleNote             nvarchar(100)  = NULL,
    @IsTemporary          bit            = NULL,
    @ExpectedEndDate      date           = NULL,
    @StartDate            date           = NULL,
    @EndDate              date           = NULL,
    @Notes                nvarchar(1000) = NULL,
    @Status               tinyint        = NULL,
    @CreatedBy            int            = NULL,
    @UpdatedBy            int            = NULL,
    @PageNumber           int            = 1,
    @PageSize             int            = 10,
    @Search               nvarchar(100)  = NULL,
    @SortBy               nvarchar(50)   = NULL,
    @SortDescending       bit            = 0,
    @SyncStaff            bit            = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 8
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @CurrentStartDate date, @CurrentEndDate date, @CurrentInstitutionId int, @CurrentJobRoleId int, @Result int, @PersonKey nvarchar(260), @CheckTargetActive bit = 1;
    DECLARE @OwnTransaction bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END, @SyncUserId int = ISNULL(@UpdatedBy, @CreatedBy);

    -- The row of an update, end, delete or get must belong to a live member of a live presence of the diocese and type; the member and the presence come from the row.
    IF @ActionId IN (2, 3, 4, 5)
    BEGIN
        SELECT @MemberId = a.MemberId, @PresenceId = m.PresenceId, @CurrentStartDate = a.StartDate, @CurrentEndDate = a.EndDate,
               @CurrentInstitutionId = a.InstitutionId, @CurrentJobRoleId = a.InstitutionJobRoleId
        FROM dbo.CongregationAssignment AS a
        INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE a.Id = @Id AND a.IsDeleted = 0 AND m.IsDeleted = 0 AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;
        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId = 5
                SELECT TOP (0) CAST(0 AS int) AS Id;
            ELSE
                SELECT 0 AS Result;
            RETURN;
        END
    END
    ELSE IF @ActionId = 1 OR (@ActionId = 6 AND @MemberId IS NOT NULL)
    BEGIN
        SELECT @PresenceId = m.PresenceId
        FROM dbo.CongregationMember AS m
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE m.Id = @MemberId AND m.IsDeleted = 0 AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;
        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId = 1
                SELECT 0 AS Result;
            ELSE
            BEGIN
                SELECT TOP (0) CAST(0 AS int) AS Id;
                SELECT 0 AS TotalCount;
            END
            RETURN;
        END
    END
    ELSE IF @ActionId IN (6, 7, 8)
    BEGIN
        IF NOT EXISTS (SELECT 1
                       FROM dbo.CongregationPresence AS p
                       INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
                       WHERE p.Id = @PresenceId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType)
            SET @PresenceId = NULL;

        IF @PresenceId IS NULL AND @ActionId = 6
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id;
            SELECT 0 AS TotalCount;
            RETURN;
        END
    END

    IF @ActionId IN (1, 2)
    BEGIN
        -- An update that keeps the stored institution and job role does not check that they are still active (a closed institution keeps its current staff).
        IF @ActionId = 2 AND @CurrentInstitutionId = @InstitutionId AND @CurrentJobRoleId = @InstitutionJobRoleId
            SET @CheckTargetActive = 0;

        IF NOT ((@AssignmentKind = 1 AND @HouseId IS NOT NULL AND @InstitutionId IS NULL AND @InstitutionJobRoleId IS NULL AND @ParishId IS NULL AND @PlaceName IS NULL AND @PlaceCity IS NULL AND @PlaceCountryId IS NULL)
             OR (@AssignmentKind = 2 AND @HouseId IS NULL AND @InstitutionId IS NOT NULL AND @InstitutionJobRoleId IS NOT NULL AND @ParishId IS NULL AND @PlaceName IS NULL AND @PlaceCity IS NULL AND @PlaceCountryId IS NULL)
             OR (@AssignmentKind = 4 AND @HouseId IS NULL AND @InstitutionId IS NULL AND @InstitutionJobRoleId IS NULL AND @ParishId IS NOT NULL AND @PlaceName IS NULL AND @PlaceCity IS NULL AND @PlaceCountryId IS NULL)
             OR (@AssignmentKind = 5 AND @HouseId IS NULL AND @InstitutionId IS NULL AND @InstitutionJobRoleId IS NULL AND @ParishId IS NULL AND @PlaceName IS NOT NULL AND @PlaceCountryId IS NULL)
             OR (@AssignmentKind = 6 AND @HouseId IS NULL AND @InstitutionId IS NULL AND @InstitutionJobRoleId IS NULL AND @ParishId IS NULL AND @PlaceName IS NOT NULL))
           OR (@AssignmentKind = 1 AND NOT EXISTS (SELECT 1 FROM dbo.CongregationHouse WHERE Id = @HouseId AND PresenceId = @PresenceId AND IsDeleted = 0))
           OR (@AssignmentKind = 2 AND NOT EXISTS (SELECT 1 FROM dbo.Institution WHERE Id = @InstitutionId AND DioceseId = @DioceseId AND IsDeleted = 0 AND (IsActive = 1 OR @CheckTargetActive = 0)))
           OR (@AssignmentKind = 4 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND DioceseId = @DioceseId AND IsDeleted = 0))
           OR (@PlaceCountryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @PlaceCountryId AND IsActive = 1))
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @AssignmentKind = 2
        BEGIN
            -- The job role must be a live role of the chosen institution, and active unless the update keeps it; the congregation role is derived from it.
            SET @RoleId = NULL;
            SELECT @RoleId = CASE WHEN jr.SystemCode = N'PRINCIPAL' THEN 11
                                  WHEN jr.SystemCode = N'CHAPLAIN' THEN 10
                                  WHEN jr.SystemCode IN (N'TEACHER', N'FACULTY', N'COUNSELOR', N'CATECHIST') THEN 12
                                  WHEN jr.SystemCode = N'NURSE' THEN 14
                                  WHEN jr.SystemCode IN (N'CAMPUS_MINISTER', N'RETREAT_LEADER') THEN 15
                                  WHEN jr.SystemCode = N'DIRECTOR' AND i.InstitutionTypeId = 13 THEN 16
                                  WHEN jr.RoleCategoryId = 1 THEN 13
                                  ELSE 19 END
            FROM Institution.JobRole AS jr
            INNER JOIN dbo.Institution AS i ON i.Id = jr.InstitutionId
            WHERE jr.Id = @InstitutionJobRoleId AND jr.InstitutionId = @InstitutionId AND jr.IsDeleted = 0 AND (jr.IsActive = 1 OR @CheckTargetActive = 0);

            IF @RoleId IS NULL
            BEGIN
                SELECT -8 AS Result;
                RETURN;
            END
        END
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.CongregationRole WHERE Id = @RoleId AND IsActive = 1 AND AppliesTo = CASE WHEN @AssignmentKind = 1 THEN 1 ELSE 2 END)
           OR (@RoleId = 19 AND NULLIF(LTRIM(RTRIM(@RoleNote)), N'') IS NULL)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF ISNULL(@IsTemporary, 0) = 0
            SET @ExpectedEndDate = NULL;

        IF @StartDate IS NULL OR (@IsTemporary = 1 AND (@ExpectedEndDate IS NULL OR @ExpectedEndDate < @StartDate))
           OR (@ActionId = 2 AND @CurrentEndDate IS NOT NULL AND @CurrentEndDate < @StartDate)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF @AssignmentKind = 1 AND (@ActionId = 1 OR @CurrentEndDate IS NULL)
           AND EXISTS (SELECT 1 FROM dbo.CongregationAssignment
                       WHERE MemberId = @MemberId AND AssignmentKind = 1 AND EndDate IS NULL AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END

        -- IN25: a current kind 2 assignment adds a staff row; the member may not already hold the job role in the institution through another row.
        IF @AssignmentKind = 2 AND (@ActionId = 1 OR @CurrentEndDate IS NULL)
        BEGIN
            SELECT @PersonKey = CASE WHEN ReligiousPersonId IS NOT NULL THEN N'R' + CAST(ReligiousPersonId AS nvarchar(12)) ELSE N'U' + CAST(UserId AS nvarchar(12)) END
            FROM dbo.CongregationMember
            WHERE Id = @MemberId;

            IF EXISTS (SELECT 1 FROM dbo.InstitutionStaff
                       WHERE InstitutionId = @InstitutionId AND PersonKey = @PersonKey AND JobRoleId = @InstitutionJobRoleId AND DateTo IS NULL AND IsDeleted = 0
                         AND (CongregationAssignmentId IS NULL OR @ActionId = 1 OR CongregationAssignmentId <> @Id))
            BEGIN
                SELECT -96 AS Result;
                RETURN;
            END
        END
    END

    IF @ActionId IN (1, 2, 3, 4)   -- the writes: the assignment and its staff row (IN25) in one transaction
    BEGIN
        IF @ActionId = 3 AND @CurrentEndDate IS NOT NULL
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        IF @ActionId = 3 AND (@EndDate IS NULL OR @EndDate < @CurrentStartDate)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        BEGIN TRY
            IF @OwnTransaction = 1
                BEGIN TRANSACTION;

            IF @ActionId = 1        -- insert
            BEGIN
                INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, InstitutionId, InstitutionJobRoleId, ParishId, PlaceName, PlaceCity, PlaceCountryId,
                                                        RoleId, RoleNote, IsTemporary, ExpectedEndDate, StartDate, EndDate, Notes, CreatedBy)
                VALUES (@MemberId, @AssignmentKind, @HouseId, @InstitutionId, @InstitutionJobRoleId, @ParishId, @PlaceName, @PlaceCity, @PlaceCountryId, @RoleId, @RoleNote,
                        ISNULL(@IsTemporary, 0), @ExpectedEndDate, @StartDate, NULL, @Notes, @CreatedBy);

                SET @Result = CAST(SCOPE_IDENTITY() AS int);
                SET @Id = @Result;
            END
            ELSE IF @ActionId = 2   -- update
            BEGIN
                UPDATE dbo.CongregationAssignment
                SET AssignmentKind = @AssignmentKind, HouseId = @HouseId, InstitutionId = @InstitutionId, InstitutionJobRoleId = @InstitutionJobRoleId, ParishId = @ParishId,
                    PlaceName = @PlaceName, PlaceCity = @PlaceCity, PlaceCountryId = @PlaceCountryId, RoleId = @RoleId, RoleNote = @RoleNote,
                    IsTemporary = ISNULL(@IsTemporary, 0), ExpectedEndDate = @ExpectedEndDate, StartDate = @StartDate, Notes = @Notes, UpdatedBy = @UpdatedBy,
                    UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND MemberId = @MemberId AND IsDeleted = 0;

                SET @Result = @@ROWCOUNT;
            END
            ELSE IF @ActionId = 3   -- end
            BEGIN
                UPDATE dbo.CongregationAssignment
                SET EndDate = @EndDate, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND MemberId = @MemberId AND IsDeleted = 0 AND EndDate IS NULL;

                SET @Result = @@ROWCOUNT;
            END
            ELSE                    -- 4 = delete
            BEGIN
                UPDATE dbo.CongregationAssignment
                SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND MemberId = @MemberId AND IsDeleted = 0;

                SET @Result = @@ROWCOUNT;
            END

            IF @Result > 0 AND (@SyncStaff = 1 OR @ActionId IN (3, 4))
                EXEC dbo.usp_CongregationAssignment_StaffSync @AssignmentId = @Id, @UserId = @SyncUserId;

            IF @OwnTransaction = 1
                COMMIT TRANSACTION;

            SELECT @Result AS Result;
        END TRY
        BEGIN CATCH
            IF @OwnTransaction = 1 AND XACT_STATE() <> 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_InstitutionStaff%' THEN -96 ELSE -98 END AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId IN (5, 6)   -- get by id, or get list (one page, then the total count)
    BEGIN
        DECLARE @Rows TABLE
        (
            Id                   int           NOT NULL PRIMARY KEY,
            FirstName            nvarchar(100) NOT NULL,
            LastName             nvarchar(100) NOT NULL,
            AssignmentKind       tinyint       NOT NULL,
            HouseId              int           NULL,
            InstitutionId        int           NULL,
            ParishId             int           NULL,
            TargetName           nvarchar(500) NULL,
            RoleName             nvarchar(100) NOT NULL,
            RowStatus            tinyint       NOT NULL
        );

        -- The rows of one member or of the members of one presence are few: they are read once by the member indexes, then searched, sorted and paged. The place names are
        -- looked up per row below only when the search or the place sort needs them, and otherwise for the page rows only. Kind 2 shows the institution's job role.
        INSERT INTO @Rows (Id, FirstName, LastName, AssignmentKind, HouseId, InstitutionId, ParishId, TargetName, RoleName, RowStatus)
        SELECT a.Id, ISNULL(COALESCE(rp.FirstName, u.FirstName), N''), ISNULL(COALESCE(rp.LastName, u.LastName), N''), a.AssignmentKind, a.HouseId, a.InstitutionId, a.ParishId,
               a.PlaceName, CASE WHEN a.AssignmentKind = 2 AND jr.Name IS NOT NULL THEN jr.Name ELSE r.Name END,
               CASE WHEN a.EndDate IS NOT NULL THEN 4 WHEN a.ExpectedEndDate < @Today THEN 3 WHEN a.ExpectedEndDate <= DATEADD(DAY, 30, @Today) THEN 2 ELSE 1 END
        FROM dbo.CongregationMember AS m
        INNER JOIN dbo.CongregationAssignment AS a ON a.MemberId = m.Id AND a.IsDeleted = 0
        INNER JOIN dbo.CongregationRole AS r ON r.Id = a.RoleId
        LEFT JOIN Institution.JobRole AS jr ON jr.Id = a.InstitutionJobRoleId
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE m.IsDeleted = 0
          AND ((@ActionId = 5 AND a.Id = @Id AND m.Id = @MemberId)
            OR (@ActionId = 6 AND ((@MemberId IS NOT NULL AND m.Id = @MemberId) OR (@MemberId IS NULL AND m.PresenceId = @PresenceId))
                AND (@AssignmentKind IS NULL OR a.AssignmentKind = @AssignmentKind)
                AND (@Status IS NULL
                     OR (@Status = 1 AND a.EndDate IS NULL)
                     OR (@Status = 2 AND a.EndDate IS NULL AND a.ExpectedEndDate >= @Today AND a.ExpectedEndDate <= DATEADD(DAY, 30, @Today))
                     OR (@Status = 3 AND a.EndDate IS NULL AND a.IsTemporary = 1 AND a.ExpectedEndDate < @Today)
                     OR (@Status = 4 AND a.EndDate IS NOT NULL))))
        OPTION (RECOMPILE);

        IF @ActionId = 5 OR @Search IS NOT NULL OR @SortBy = N'place'
            UPDATE r
            SET TargetName = CASE r.AssignmentKind WHEN 1 THEN (SELECT h.Name FROM dbo.CongregationHouse AS h WHERE h.Id = r.HouseId)
                                                   WHEN 2 THEN (SELECT i.Name FROM dbo.Institution AS i WHERE i.Id = r.InstitutionId)
                                                   WHEN 4 THEN (SELECT pa.Name FROM dbo.Parish AS pa WHERE pa.Id = r.ParishId)
                                                   ELSE r.TargetName END
            FROM @Rows AS r
            OPTION (RECOMPILE);

        IF @ActionId = 6 AND @Search IS NOT NULL
            DELETE FROM @Rows WHERE NOT (FirstName LIKE @Search + N'%' OR LastName LIKE @Search + N'%' OR TargetName LIKE @Search + N'%');

        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM @Rows AS r
        INNER JOIN dbo.CongregationAssignment AS a ON a.Id = r.Id
        ORDER BY CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN a.AssignmentKind END ASC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN a.AssignmentKind END DESC,
                 CASE WHEN @SortBy = N'place' AND @SortDescending = 0 THEN r.TargetName END ASC,
                 CASE WHEN @SortBy = N'place' AND @SortDescending = 1 THEN r.TargetName END DESC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 0 THEN r.RoleName END ASC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 1 THEN r.RoleName END DESC,
                 CASE WHEN @SortBy = N'startDate' AND @SortDescending = 0 THEN a.StartDate END ASC,
                 CASE WHEN @SortBy = N'startDate' AND @SortDescending = 1 THEN a.StartDate END DESC,
                 CASE WHEN @SortBy = N'expectedEndDate' AND @SortDescending = 0 THEN a.ExpectedEndDate END ASC,
                 CASE WHEN @SortBy = N'expectedEndDate' AND @SortDescending = 1 THEN a.ExpectedEndDate END DESC,
                 CASE WHEN @SortBy = N'endDate' AND @SortDescending = 0 THEN a.EndDate END ASC,
                 CASE WHEN @SortBy = N'endDate' AND @SortDescending = 1 THEN a.EndDate END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.RowStatus END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.RowStatus END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'member') NOT IN (N'kind', N'place', N'role', N'startDate', N'expectedEndDate', N'endDate', N'status') THEN r.LastName END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'member') NOT IN (N'kind', N'place', N'role', N'startDate', N'expectedEndDate', N'endDate', N'status') THEN r.FirstName END DESC,
                 r.LastName ASC, r.FirstName ASC, a.StartDate DESC, r.Id ASC
        OFFSET (CASE WHEN @ActionId = 5 THEN 0 ELSE (@PageNumber - 1) * @PageSize END) ROWS FETCH NEXT (CASE WHEN @ActionId = 5 THEN 1 ELSE @PageSize END) ROWS ONLY;

        SELECT a.Id, a.MemberId, m.PresenceId, r.FirstName, r.LastName, a.AssignmentKind, a.HouseId, a.InstitutionId, a.InstitutionJobRoleId, a.ParishId, a.PlaceName,
               a.PlaceCity, a.PlaceCountryId, co.Name AS PlaceCountryName,
               CASE a.AssignmentKind WHEN 1 THEN h.Name WHEN 2 THEN ins.Name WHEN 4 THEN pa.Name ELSE a.PlaceName END AS TargetName,
               CASE a.AssignmentKind WHEN 4 THEN pa.City WHEN 1 THEN h.City WHEN 2 THEN CONCAT_WS(N', ', it.Name, ins.City) ELSE a.PlaceCity END AS TargetDetail,
               a.RoleId, r.RoleName, a.RoleNote, a.IsTemporary, a.ExpectedEndDate, a.StartDate, a.EndDate, a.Notes, r.RowStatus AS AssignmentStatus,
               a.ApprovalStatus, a.ApprovalNote
        FROM @Page AS pg
        INNER JOIN @Rows AS r ON r.Id = pg.Id
        INNER JOIN dbo.CongregationAssignment AS a ON a.Id = pg.Id
        INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
        LEFT JOIN dbo.Country AS co ON co.Id = a.PlaceCountryId
        LEFT JOIN dbo.CongregationHouse AS h ON h.Id = a.HouseId
        LEFT JOIN dbo.Institution AS ins ON ins.Id = a.InstitutionId
        LEFT JOIN dbo.InstitutionType AS it ON it.Id = ins.InstitutionTypeId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = a.ParishId
        ORDER BY pg.RowNo
        OPTION (RECOMPILE);

        IF @ActionId = 6
            SELECT COUNT(1) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 7   -- target options of a kind, the roles of the kind, the countries (kind 6)
    BEGIN
        IF @AssignmentKind = 1
            SELECT h.Id, h.Name, h.City AS Detail
            FROM dbo.CongregationHouse AS h
            WHERE h.PresenceId = @PresenceId AND h.IsDeleted = 0 AND h.IsActive = 1
            ORDER BY h.Name, h.Id;
        ELSE IF @AssignmentKind = 2 AND @PresenceId IS NOT NULL
            SELECT TOP (@PageSize) i.Id, i.Name, CONCAT_WS(N', ', t.Name, i.City) AS Detail
            FROM dbo.Institution AS i
            INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
            WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0 AND i.IsActive = 1
              AND (@Search IS NULL OR i.Name LIKE @Search + N'%')
            ORDER BY i.Name, i.Id
            OPTION (RECOMPILE);
        ELSE IF @AssignmentKind = 4 AND @PresenceId IS NOT NULL
            SELECT TOP (@PageSize) pa.Id, pa.Name, pa.City AS Detail
            FROM dbo.Parish AS pa
            WHERE pa.DioceseId = @DioceseId AND pa.IsDeleted = 0
              AND (@Search IS NULL OR pa.Name LIKE @Search + N'%')
            ORDER BY pa.Name, pa.Id
            OPTION (RECOMPILE);
        ELSE
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(500)) AS Name, CAST(NULL AS nvarchar(500)) AS Detail;

        SELECT Id, Name
        FROM dbo.CongregationRole
        WHERE IsActive = 1 AND @AssignmentKind IN (1, 4, 5, 6) AND AppliesTo = CASE WHEN @AssignmentKind = 1 THEN 1 ELSE 2 END
        ORDER BY Id;

        SELECT Id, Name FROM dbo.Country WHERE IsActive = 1 AND @AssignmentKind = 6 ORDER BY Name, Id;
    END
    ELSE                    -- 8 = the job roles of an institution of the diocese (kind 2)
    BEGIN
        SELECT jr.Id, jr.Name
        FROM dbo.Institution AS i
        INNER JOIN Institution.JobRole AS jr ON jr.InstitutionId = i.Id
        WHERE @PresenceId IS NOT NULL AND i.Id = @InstitutionId AND i.DioceseId = @DioceseId AND i.IsDeleted = 0 AND jr.IsDeleted = 0 AND jr.IsActive = 1
        ORDER BY jr.DisplayOrder, jr.Name, jr.Id;
    END
END
GO
