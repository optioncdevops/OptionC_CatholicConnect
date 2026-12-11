-- Institutions, phase IN1 (items IN1-4 and IN1-5; Doc/Migration/Institution/README.md decisions IN1, IN23, IN25, IN32): Congregation.usp_Assignment_Manage version 3 (version 1:
-- script 450, version 2: script 548, applied, not edited; the header of 450 describes every action, parameter and result). Built from the text of version 2 (script 548, the
-- latest definition). The portal's assignments follow dbo.usp_CongregationAssignment_Manage version 5 (script 801): kind 2 is "Institution" (the register), kind 3 is retired.
-- Parameters: @WorkId and @ParishInstitutionId are removed; new @InstitutionId and @InstitutionJobRoleId (kind 2), passed on to the Diocese procedure.
-- @ActionId, in order with no gap (DefaultNumber in C#; the same numbers as the Diocese procedure):
--   1 = insert, 2 = update   as version 2, through dbo.usp_CongregationAssignment_Manage with @SyncStaff = 0, then the approval status, then the staff row
--                            (dbo.usp_CongregationAssignment_StaffSync, script 800), all in one transaction. Kind 2 also needs the member's presence to be active
--                            (PresenceStatus 1: a congregation assigns only where it is present, IN23), else -5. Approval (RC19, changed): kinds 4 and 5 start Pending as
--                            before, and kind 2 starts Pending unless the institution is the congregation's own (SponsorKind 3 owned by one of its presences); the old kind
--                            3 is gone. An update that changes the kind, the target (house, institution, job role, parish, place name), the role or the start date of a kind
--                            needing approval sets it back to Pending; an update to a kind without approval clears the status. A Pending row has no staff row (IN25): the
--                            approval (script 803) adds it; a row set back to Pending ends its staff row.
--   3 = end, 4 = delete      as version 2 (the Diocese procedure ends the staff row in the same call).
--   5 = get, 6 = list        columns InstitutionId and InstitutionJobRoleId replace WorkId and ParishInstitutionId; kind 2: TargetName = the institution's name, TargetDetail =
--                            its type and city, RoleName = the job role's name. The search of every displayed column reads "Institution" for kind 2 (was Congregation Work)
--                            and no longer knows Parish Institution.
--   7 = target options       as version 2 (the Diocese action 7 for the presence's diocese): kind 2 is the institution picker, the live, active institutions of the diocese of a
--                            presence in scope, searched by name prefix in SQL, at most @PageSize; a presence that is not active (withdrawn) gets three empty sets for kind 2.
--   8 = job roles (new)      @PresenceId (in scope, active), @InstitutionId: the Diocese action 8 (the active job roles of that institution of the presence's diocese: Id,
--                            Name); otherwise one empty set.
--   Unknown ActionId: THROW 50001.
-- Depends on: 548_Congregation_Assignment_SearchAllColumns.sql (replaced), 443_Congregation_PortalScope.sql, 799, 800, 799. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of version 2 (except the CongregationWork and Parish.Institution ones), PK_Institution, PK_CongregationPresence (the own-institution test), PK_JobRole.
-- Changes to this unapplied script (standards review, IN1):
--   - Actions 1 and 2: the transaction (the Diocese procedure, the approval status, the staff row) is wrapped in BEGIN TRY / CATCH. A refusal of the Diocese procedure (0 or a
--     negative code) rolls the transaction back before the code is answered (a unique violation caught inside it leaves the transaction uncommittable). The CATCH rolls back
--     (the transaction, or the save point when a caller owns the transaction and it is still committable); a unique violation (2601, 2627) of a UX_InstitutionStaff% index
--     answers -96 (the member already holds the job role in the institution), as dbo.usp_CongregationAssignment_Manage does; any other error is re-thrown.
--   - The "active institution" and "active job role" checks of an update are in dbo.usp_CongregationAssignment_Manage (script 801), which now applies them only when the
--     institution or the job role changes; this procedure repeats neither check.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Congregation.usp_Assignment_Manage
    @ActionId             int,
    @CongregationId       int,
    @ProvinceId           int            = NULL,
    @HouseId              int            = NULL,
    @Id                   int            = NULL,
    @PresenceId           int            = NULL,
    @MemberId             int            = NULL,
    @AssignmentKind       tinyint        = NULL,
    @TargetHouseId        int            = NULL,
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
    @ApprovalStatus       tinyint        = NULL,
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

    DECLARE @Pattern nvarchar(202) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    IF @ActionId NOT BETWEEN 1 AND 8
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @DioceseId int, @CongregationType tinyint, @PresenceStatus tinyint, @Result int, @OwnTransaction bit, @NeedsApproval bit, @SyncUserId int;
    DECLARE @OldKind tinyint, @OldHouseId int, @OldInstitutionId int, @OldJobRoleId int, @OldParishId int, @OldPlaceName nvarchar(200), @OldRoleId int, @OldStartDate date,
            @OldApprovalStatus tinyint;
    DECLARE @Out TABLE (Result int NOT NULL);

    IF @ActionId = 1        -- the member must be in scope; a Provincial only
        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType, @PresenceStatus = s.PresenceStatus
        FROM dbo.CongregationMember AS m
        INNER JOIN Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s ON s.PresenceId = m.PresenceId
        WHERE m.Id = @MemberId AND m.IsDeleted = 0 AND @HouseId IS NULL;
    ELSE IF @ActionId IN (2, 3, 4)   -- the row's member must be in scope; a Provincial only
        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType, @PresenceStatus = s.PresenceStatus, @OldKind = a.AssignmentKind, @OldHouseId = a.HouseId,
               @OldInstitutionId = a.InstitutionId, @OldJobRoleId = a.InstitutionJobRoleId, @OldParishId = a.ParishId, @OldPlaceName = a.PlaceName, @OldRoleId = a.RoleId,
               @OldStartDate = a.StartDate, @OldApprovalStatus = a.ApprovalStatus
        FROM dbo.CongregationAssignment AS a
        INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId AND m.IsDeleted = 0
        INNER JOIN Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s ON s.PresenceId = m.PresenceId
        WHERE a.Id = @Id AND a.IsDeleted = 0 AND @HouseId IS NULL;
    ELSE IF @ActionId IN (7, 8)
        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType, @PresenceStatus = s.PresenceStatus
        FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
        WHERE s.PresenceId = @PresenceId;

    IF @ActionId IN (1, 2, 3, 4) AND @DioceseId IS NULL
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)  -- insert / update through the Diocese procedure, then the approval status, then the staff row, one transaction
    BEGIN
        IF @AssignmentKind = 2 AND ISNULL(@PresenceStatus, 0) <> 1
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        -- Kinds 4 and 5 need the diocese's approval; kind 2 too, unless the institution is the congregation's own (kind 3 owned by one of its presences).
        SET @NeedsApproval = CASE WHEN @AssignmentKind IN (4, 5) THEN 1
                                  WHEN @AssignmentKind = 2 AND NOT EXISTS (SELECT 1
                                                                           FROM dbo.Institution AS i
                                                                           INNER JOIN dbo.CongregationPresence AS ip ON ip.Id = i.SponsorPresenceId
                                                                           WHERE i.Id = @InstitutionId AND i.SponsorKind = 3 AND ip.CongregationId = @CongregationId) THEN 1
                                  ELSE 0 END;
        SET @SyncUserId = ISNULL(@UpdatedBy, @CreatedBy);

        SET @OwnTransaction = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

        BEGIN TRY
            IF @OwnTransaction = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION PortalAssignmentSave;

            INSERT INTO @Out (Result)
            EXEC dbo.usp_CongregationAssignment_Manage @ActionId = @ActionId, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @Id = @Id, @MemberId = @MemberId,
                 @AssignmentKind = @AssignmentKind, @HouseId = @TargetHouseId, @InstitutionId = @InstitutionId, @InstitutionJobRoleId = @InstitutionJobRoleId, @ParishId = @ParishId,
                 @PlaceName = @PlaceName, @PlaceCity = @PlaceCity, @PlaceCountryId = @PlaceCountryId, @RoleId = @RoleId, @RoleNote = @RoleNote, @IsTemporary = @IsTemporary,
                 @ExpectedEndDate = @ExpectedEndDate, @StartDate = @StartDate, @Notes = @Notes, @CreatedBy = @CreatedBy, @UpdatedBy = @UpdatedBy, @SyncStaff = 0;
            SELECT @Result = Result FROM @Out;

            -- A refusal wrote nothing; a unique violation caught inside the Diocese procedure (-98) leaves the transaction uncommittable: undo it and answer the code.
            IF ISNULL(@Result, 0) <= 0
            BEGIN
                IF @OwnTransaction = 1 AND @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;
                ELSE IF @OwnTransaction = 0 AND XACT_STATE() = 1
                    ROLLBACK TRANSACTION PortalAssignmentSave;

                SELECT ISNULL(@Result, 0) AS Result;
                RETURN;
            END

            IF @ActionId = 1 AND @Result > 0
            BEGIN
                IF @NeedsApproval = 1
                    UPDATE dbo.CongregationAssignment SET ApprovalStatus = 1 WHERE Id = @Result;

                EXEC dbo.usp_CongregationAssignment_StaffSync @AssignmentId = @Result, @UserId = @SyncUserId;
            END
            ELSE IF @ActionId = 2 AND @Result = 1
            BEGIN
                DECLARE @NewApproval tinyint = CASE WHEN @NeedsApproval = 0 THEN NULL
                                                    WHEN @OldApprovalStatus IS NULL OR @OldKind <> @AssignmentKind OR ISNULL(@OldHouseId, 0) <> ISNULL(@TargetHouseId, 0)
                                                         OR ISNULL(@OldInstitutionId, 0) <> ISNULL(@InstitutionId, 0) OR ISNULL(@OldJobRoleId, 0) <> ISNULL(@InstitutionJobRoleId, 0)
                                                         OR ISNULL(@OldParishId, 0) <> ISNULL(@ParishId, 0) OR ISNULL(@OldPlaceName, N'') <> ISNULL(@PlaceName, N'')
                                                         OR (@AssignmentKind <> 2 AND @OldRoleId <> @RoleId) OR @OldStartDate <> @StartDate THEN 1
                                                    ELSE @OldApprovalStatus END;
                -- A status set back to Pending, or cleared, drops the earlier decision.
                DECLARE @DropDecision bit = CASE WHEN @NewApproval IS NULL OR (@NewApproval = 1 AND ISNULL(@OldApprovalStatus, 0) <> 1) THEN 1 ELSE 0 END;

                UPDATE dbo.CongregationAssignment
                SET ApprovalStatus = @NewApproval,
                    ApprovalNote = CASE WHEN @DropDecision = 1 THEN NULL ELSE ApprovalNote END,
                    ApprovedBy = CASE WHEN @DropDecision = 1 THEN NULL ELSE ApprovedBy END,
                    ApprovedAt = CASE WHEN @DropDecision = 1 THEN NULL ELSE ApprovedAt END
                WHERE Id = @Id;

                EXEC dbo.usp_CongregationAssignment_StaffSync @AssignmentId = @Id, @UserId = @SyncUserId;
            END

            IF @OwnTransaction = 1
                COMMIT TRANSACTION;

            SELECT ISNULL(@Result, 0) AS Result;
            RETURN;
        END TRY
        BEGIN CATCH
            IF @OwnTransaction = 1 AND @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            ELSE IF @OwnTransaction = 0 AND XACT_STATE() = 1
                ROLLBACK TRANSACTION PortalAssignmentSave;

            -- The member already holds the job role in the institution through another current staff row (UX_InstitutionStaff_Current): -96, as the Diocese procedure answers.
            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_InstitutionStaff%'
            BEGIN
                SELECT -96 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END

    IF @ActionId IN (3, 4)  -- end / delete: the Diocese action of the same number (it ends the staff row)
    BEGIN
        EXEC dbo.usp_CongregationAssignment_Manage @ActionId = @ActionId, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @Id = @Id, @EndDate = @EndDate,
             @UpdatedBy = @UpdatedBy;
        RETURN;
    END

    IF @ActionId = 7        -- target options of the presence's diocese (kind 2: the institution picker, only where the congregation is present)
    BEGIN
        IF @DioceseId IS NULL OR (@AssignmentKind = 2 AND ISNULL(@PresenceStatus, 0) <> 1)
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(500)) AS Name, CAST(NULL AS nvarchar(500)) AS Detail;
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(100)) AS Name;
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(200)) AS Name;
            RETURN;
        END

        EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 7, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @PresenceId = @PresenceId,
             @AssignmentKind = @AssignmentKind, @PageSize = @PageSize, @Search = @Search;
        RETURN;
    END

    IF @ActionId = 8        -- the job roles of an institution of the presence's diocese
    BEGIN
        IF @DioceseId IS NULL OR ISNULL(@PresenceStatus, 0) <> 1
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(100)) AS Name;
            RETURN;
        END

        EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 8, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @PresenceId = @PresenceId,
             @InstitutionId = @InstitutionId;
        RETURN;
    END

    -- 5 = get, 6 = list: the rows of the members in scope (a Local Superior: the current residents of the house).
    DECLARE @Rows TABLE
    (
        Id             int           NOT NULL PRIMARY KEY,
        DioceseName    nvarchar(250) NOT NULL,
        FirstName      nvarchar(100) NOT NULL,
        LastName       nvarchar(100) NOT NULL,
        AssignmentKind tinyint       NOT NULL,
        TargetName     nvarchar(500) NULL,
        RoleName       nvarchar(100) NOT NULL,
        RowStatus      tinyint       NOT NULL
    );

    INSERT INTO @Rows (Id, DioceseName, FirstName, LastName, AssignmentKind, TargetName, RoleName, RowStatus)
    SELECT a.Id, s.DioceseName, ISNULL(COALESCE(rp.FirstName, u.FirstName), N''), ISNULL(COALESCE(rp.LastName, u.LastName), N''), a.AssignmentKind,
           CASE a.AssignmentKind WHEN 1 THEN h.Name WHEN 2 THEN ins.Name WHEN 4 THEN pa.Name ELSE a.PlaceName END,
           CASE WHEN a.AssignmentKind = 2 AND jr.Name IS NOT NULL THEN jr.Name ELSE r.Name END,
           CASE WHEN a.EndDate IS NOT NULL THEN 4 WHEN a.ExpectedEndDate < @Today THEN 3 WHEN a.ExpectedEndDate <= DATEADD(DAY, 30, @Today) THEN 2 ELSE 1 END
    FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
    INNER JOIN dbo.CongregationMember AS m ON m.PresenceId = s.PresenceId AND m.IsDeleted = 0
    INNER JOIN dbo.CongregationAssignment AS a ON a.MemberId = m.Id AND a.IsDeleted = 0
    INNER JOIN dbo.CongregationRole AS r ON r.Id = a.RoleId
    LEFT JOIN Institution.JobRole AS jr ON jr.Id = a.InstitutionJobRoleId
    LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
    LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
    LEFT JOIN dbo.CongregationHouse AS h ON h.Id = a.HouseId
    LEFT JOIN dbo.Institution AS ins ON ins.Id = a.InstitutionId
    LEFT JOIN dbo.Parish AS pa ON pa.Id = a.ParishId
    WHERE ((@ActionId = 5 AND a.Id = @Id)
        OR (@ActionId = 6 AND (@MemberId IS NULL OR m.Id = @MemberId) AND (@PresenceId IS NULL OR s.PresenceId = @PresenceId)
            AND (@AssignmentKind IS NULL OR a.AssignmentKind = @AssignmentKind)
            AND (@ApprovalStatus IS NULL OR a.ApprovalStatus = @ApprovalStatus)
            AND (@Status IS NULL
                 OR (@Status = 1 AND a.EndDate IS NULL)
                 OR (@Status = 2 AND a.EndDate IS NULL AND a.ExpectedEndDate >= @Today AND a.ExpectedEndDate <= DATEADD(DAY, 30, @Today))
                 OR (@Status = 3 AND a.EndDate IS NULL AND a.IsTemporary = 1 AND a.ExpectedEndDate < @Today)
                 OR (@Status = 4 AND a.EndDate IS NOT NULL))))
      AND (@HouseId IS NULL OR EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS cr
                                       WHERE cr.MemberId = m.Id AND cr.AssignmentKind = 1 AND cr.HouseId = @HouseId AND cr.EndDate IS NULL AND cr.IsDeleted = 0))
    OPTION (RECOMPILE);

    IF @ActionId = 6 AND @Pattern IS NOT NULL
        -- The rows the grid shows are matched on every displayed column; CASE keeps a row whose matching columns are NULL from surviving by NOT (unknown).
        DELETE x
        FROM @Rows AS x
        INNER JOIN dbo.CongregationAssignment AS a ON a.Id = x.Id
        LEFT JOIN dbo.Country AS co ON co.Id = a.PlaceCountryId
        LEFT JOIN dbo.CongregationHouse AS h ON h.Id = a.HouseId
        LEFT JOIN dbo.Institution AS ins ON ins.Id = a.InstitutionId
        LEFT JOIN dbo.InstitutionType AS it ON it.Id = ins.InstitutionTypeId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = a.ParishId
        WHERE CASE WHEN ((@MemberId IS NULL AND (LTRIM(RTRIM(CONCAT(x.LastName, N', ', x.FirstName))) LIKE @Pattern OR LTRIM(RTRIM(CONCAT(x.FirstName, N' ', x.LastName))) LIKE @Pattern OR x.DioceseName LIKE @Pattern)) OR CASE x.AssignmentKind WHEN 1 THEN N'Residence' WHEN 2 THEN N'Institution' WHEN 4 THEN N'Parish Ministry' WHEN 5 THEN N'Diocesan Institution Or Office' WHEN 6 THEN N'Other / External' ELSE N'' END LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(x.TargetName, N''), NULLIF(CASE x.AssignmentKind WHEN 4 THEN pa.City WHEN 1 THEN h.City WHEN 2 THEN CONCAT_WS(N', ', it.Name, ins.City) ELSE a.PlaceCity END, N''), NULLIF(co.Name, N'')) LIKE @Pattern OR CASE WHEN a.RoleNote IS NULL OR a.RoleNote = N'' THEN x.RoleName ELSE CONCAT(x.RoleName, N' (', a.RoleNote, N')') END LIKE @Pattern OR CASE WHEN a.IsTemporary = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern OR CONVERT(varchar(10), a.StartDate, 101) LIKE @Pattern OR CONVERT(varchar(10), a.ExpectedEndDate, 101) LIKE @Pattern OR CONVERT(varchar(10), a.EndDate, 101) LIKE @Pattern OR CASE x.RowStatus WHEN 1 THEN N'Current' WHEN 2 THEN N'Ending Soon' WHEN 3 THEN N'Overdue' WHEN 4 THEN N'Ended' ELSE N'' END LIKE @Pattern OR CASE a.ApprovalStatus WHEN 1 THEN N'Pending' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Declined' ELSE N'' END LIKE @Pattern OR a.ApprovalNote LIKE @Pattern) THEN 1 ELSE 0 END = 0;

    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

    INSERT INTO @Page (Id)
    SELECT r.Id
    FROM @Rows AS r
    INNER JOIN dbo.CongregationAssignment AS a ON a.Id = r.Id
    ORDER BY CASE WHEN @SortBy = N'diocese' AND @SortDescending = 0 THEN r.DioceseName END ASC,
             CASE WHEN @SortBy = N'diocese' AND @SortDescending = 1 THEN r.DioceseName END DESC,
             CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN a.AssignmentKind END ASC,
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
             CASE WHEN @SortBy = N'approval' AND @SortDescending = 0 THEN a.ApprovalStatus END ASC,
             CASE WHEN @SortBy = N'approval' AND @SortDescending = 1 THEN a.ApprovalStatus END DESC,
             CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'member') NOT IN (N'diocese', N'kind', N'place', N'role', N'startDate', N'expectedEndDate', N'endDate', N'status', N'approval') THEN r.LastName END DESC,
             CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'member') NOT IN (N'diocese', N'kind', N'place', N'role', N'startDate', N'expectedEndDate', N'endDate', N'status', N'approval') THEN r.FirstName END DESC,
             r.LastName ASC, r.FirstName ASC, a.StartDate DESC, r.Id ASC
    OFFSET (CASE WHEN @ActionId = 5 THEN 0 ELSE (@PageNumber - 1) * @PageSize END) ROWS FETCH NEXT (CASE WHEN @ActionId = 5 THEN 1 ELSE @PageSize END) ROWS ONLY;

    SELECT a.Id, a.MemberId, m.PresenceId, r.DioceseName, r.FirstName, r.LastName, a.AssignmentKind, a.HouseId, a.InstitutionId, a.InstitutionJobRoleId, a.ParishId, a.PlaceName,
           a.PlaceCity, a.PlaceCountryId, co.Name AS PlaceCountryName, r.TargetName,
           CASE a.AssignmentKind WHEN 4 THEN pa.City WHEN 1 THEN h.City WHEN 2 THEN CONCAT_WS(N', ', it.Name, ins.City) ELSE a.PlaceCity END AS TargetDetail,
           a.RoleId, r.RoleName, a.RoleNote, a.IsTemporary, a.ExpectedEndDate, a.StartDate, a.EndDate, a.Notes, r.RowStatus AS AssignmentStatus, a.ApprovalStatus, a.ApprovalNote
    FROM @Page AS pg
    INNER JOIN @Rows AS r ON r.Id = pg.Id
    INNER JOIN dbo.CongregationAssignment AS a ON a.Id = pg.Id
    INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
    LEFT JOIN dbo.Country AS co ON co.Id = a.PlaceCountryId
    LEFT JOIN dbo.CongregationHouse AS h ON h.Id = a.HouseId
    LEFT JOIN dbo.Institution AS ins ON ins.Id = a.InstitutionId
    LEFT JOIN dbo.InstitutionType AS it ON it.Id = ins.InstitutionTypeId
    LEFT JOIN dbo.Parish AS pa ON pa.Id = a.ParishId
    ORDER BY pg.RowNo;

    IF @ActionId = 6
        SELECT COUNT(1) AS TotalCount FROM @Rows;
END
GO
