-- Congregation.usp_Assignment_Manage version 2: the Assignments grid of the Congregation portal is searched on every column it shows, not only the member name and the place prefix.
-- ActionId 6 (list): @Search matches the member ("Last, First" and "First Last"), diocese, kind text (Residence, Congregation Work, Parish Institution, Parish Ministry, Diocesan Institution Or Office,
-- Other / External), place (name, detail, country, as the grid joins them with a comma), role ("Role (Note)"), Yes / No for Temporary, the start, expected-end and end dates (MM/DD/YYYY), the status text
-- (Current, Ending Soon, Overdue, Ended), the approval text (Pending / Approved / Declined) and the diocese note. The step that removed the non-matching rows used NOT (... LIKE ...), which kept a row
-- when every compared column was NULL; it is now a CASE test, so such a row is removed. The page and the count (the rows of @Rows) use the same rows.
-- @Search matches anywhere in the text and in any case (the typed text is trimmed and its wildcards % _ [ are escaped, so they are ordinary characters). Action 7 (target picker) still passes @Search
-- to dbo.usp_CongregationAssignment_Manage, which is a separate procedure. Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in script 450.
-- Cost: a contains-match cannot use an index seek. The scope (presences in scope, the members, then the status and approval filters) fills @Rows first and the search runs on that set only
-- (the assignments of one congregation: thousands at most); check the plan on realistic volume (backend-api-standards 0.28).
-- Depends on: 450_Congregation_Assignment_Manage.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Congregation.usp_Assignment_Manage
    @ActionId            int,
    @CongregationId      int,
    @ProvinceId          int            = NULL,
    @HouseId             int            = NULL,
    @Id                  int            = NULL,
    @PresenceId          int            = NULL,
    @MemberId            int            = NULL,
    @AssignmentKind      tinyint        = NULL,
    @TargetHouseId       int            = NULL,
    @WorkId              int            = NULL,
    @ParishInstitutionId int            = NULL,
    @ParishId            int            = NULL,
    @PlaceName           nvarchar(200)  = NULL,
    @PlaceCity           nvarchar(100)  = NULL,
    @PlaceCountryId      int            = NULL,
    @RoleId              int            = NULL,
    @RoleNote            nvarchar(100)  = NULL,
    @IsTemporary         bit            = NULL,
    @ExpectedEndDate     date           = NULL,
    @StartDate           date           = NULL,
    @EndDate             date           = NULL,
    @Notes               nvarchar(1000) = NULL,
    @Status              tinyint        = NULL,
    @ApprovalStatus      tinyint        = NULL,
    @CreatedBy           int            = NULL,
    @UpdatedBy           int            = NULL,
    @PageNumber          int            = 1,
    @PageSize            int            = 10,
    @Search              nvarchar(100)  = NULL,
    @SortBy              nvarchar(50)   = NULL,
    @SortDescending      bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Pattern nvarchar(202) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    IF @ActionId NOT BETWEEN 1 AND 7
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @DioceseId int, @CongregationType tinyint, @Result int, @OwnTransaction bit;
    DECLARE @OldKind tinyint, @OldHouseId int, @OldWorkId int, @OldInstitutionId int, @OldParishId int, @OldPlaceName nvarchar(200), @OldRoleId int, @OldStartDate date,
            @OldApprovalStatus tinyint;
    DECLARE @Out TABLE (Result int NOT NULL);

    IF @ActionId = 1        -- the member must be in scope; a Provincial only
        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType
        FROM dbo.CongregationMember AS m
        INNER JOIN Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s ON s.PresenceId = m.PresenceId
        WHERE m.Id = @MemberId AND m.IsDeleted = 0 AND @HouseId IS NULL;
    ELSE IF @ActionId IN (2, 3, 4)   -- the row's member must be in scope; a Provincial only
        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType, @OldKind = a.AssignmentKind, @OldHouseId = a.HouseId, @OldWorkId = a.WorkId,
               @OldInstitutionId = a.ParishInstitutionId, @OldParishId = a.ParishId, @OldPlaceName = a.PlaceName, @OldRoleId = a.RoleId, @OldStartDate = a.StartDate,
               @OldApprovalStatus = a.ApprovalStatus
        FROM dbo.CongregationAssignment AS a
        INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId AND m.IsDeleted = 0
        INNER JOIN Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s ON s.PresenceId = m.PresenceId
        WHERE a.Id = @Id AND a.IsDeleted = 0 AND @HouseId IS NULL;
    ELSE IF @ActionId = 7
        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType
        FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
        WHERE s.PresenceId = @PresenceId;

    IF @ActionId IN (1, 2, 3, 4) AND @DioceseId IS NULL
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)  -- insert / update through the Diocese procedure, then the approval status, one transaction
    BEGIN
        SET @OwnTransaction = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
        IF @OwnTransaction = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION PortalAssignmentSave;

        INSERT INTO @Out (Result)
        EXEC dbo.usp_CongregationAssignment_Manage @ActionId = @ActionId, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @Id = @Id, @MemberId = @MemberId,
             @AssignmentKind = @AssignmentKind, @HouseId = @TargetHouseId, @WorkId = @WorkId, @ParishInstitutionId = @ParishInstitutionId, @ParishId = @ParishId,
             @PlaceName = @PlaceName, @PlaceCity = @PlaceCity, @PlaceCountryId = @PlaceCountryId, @RoleId = @RoleId, @RoleNote = @RoleNote, @IsTemporary = @IsTemporary,
             @ExpectedEndDate = @ExpectedEndDate, @StartDate = @StartDate, @Notes = @Notes, @CreatedBy = @CreatedBy, @UpdatedBy = @UpdatedBy;
        SELECT @Result = Result FROM @Out;

        IF @ActionId = 1 AND @Result > 0 AND @AssignmentKind IN (3, 4, 5)
            UPDATE dbo.CongregationAssignment SET ApprovalStatus = 1 WHERE Id = @Result;
        ELSE IF @ActionId = 2 AND @Result = 1
        BEGIN
            DECLARE @NewApproval tinyint = CASE WHEN @AssignmentKind NOT IN (3, 4, 5) THEN NULL
                                                WHEN @OldApprovalStatus IS NULL OR @OldKind <> @AssignmentKind OR ISNULL(@OldHouseId, 0) <> ISNULL(@TargetHouseId, 0)
                                                     OR ISNULL(@OldWorkId, 0) <> ISNULL(@WorkId, 0) OR ISNULL(@OldInstitutionId, 0) <> ISNULL(@ParishInstitutionId, 0)
                                                     OR ISNULL(@OldParishId, 0) <> ISNULL(@ParishId, 0) OR ISNULL(@OldPlaceName, N'') <> ISNULL(@PlaceName, N'')
                                                     OR @OldRoleId <> @RoleId OR @OldStartDate <> @StartDate THEN 1
                                                ELSE @OldApprovalStatus END;
            -- A status set back to Pending, or cleared, drops the earlier decision.
            DECLARE @DropDecision bit = CASE WHEN @NewApproval IS NULL OR (@NewApproval = 1 AND ISNULL(@OldApprovalStatus, 0) <> 1) THEN 1 ELSE 0 END;

            UPDATE dbo.CongregationAssignment
            SET ApprovalStatus = @NewApproval,
                ApprovalNote = CASE WHEN @DropDecision = 1 THEN NULL ELSE ApprovalNote END,
                ApprovedBy = CASE WHEN @DropDecision = 1 THEN NULL ELSE ApprovedBy END,
                ApprovedAt = CASE WHEN @DropDecision = 1 THEN NULL ELSE ApprovedAt END
            WHERE Id = @Id;
        END

        IF @OwnTransaction = 1
            COMMIT TRANSACTION;

        SELECT ISNULL(@Result, 0) AS Result;
        RETURN;
    END

    IF @ActionId IN (3, 4)  -- end / delete: the Diocese action of the same number
    BEGIN
        EXEC dbo.usp_CongregationAssignment_Manage @ActionId = @ActionId, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @Id = @Id, @EndDate = @EndDate,
             @UpdatedBy = @UpdatedBy;
        RETURN;
    END

    IF @ActionId = 7        -- target options of the presence's diocese
    BEGIN
        IF @DioceseId IS NULL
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
           CASE a.AssignmentKind WHEN 1 THEN h.Name WHEN 2 THEN w.Name WHEN 3 THEN i.Name WHEN 4 THEN pa.Name ELSE a.PlaceName END, r.Name,
           CASE WHEN a.EndDate IS NOT NULL THEN 4 WHEN a.ExpectedEndDate < @Today THEN 3 WHEN a.ExpectedEndDate <= DATEADD(DAY, 30, @Today) THEN 2 ELSE 1 END
    FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
    INNER JOIN dbo.CongregationMember AS m ON m.PresenceId = s.PresenceId AND m.IsDeleted = 0
    INNER JOIN dbo.CongregationAssignment AS a ON a.MemberId = m.Id AND a.IsDeleted = 0
    INNER JOIN dbo.CongregationRole AS r ON r.Id = a.RoleId
    LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
    LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
    LEFT JOIN dbo.CongregationHouse AS h ON h.Id = a.HouseId
    LEFT JOIN dbo.CongregationWork AS w ON w.Id = a.WorkId
    LEFT JOIN Parish.Institution AS i ON i.Id = a.ParishInstitutionId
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
        LEFT JOIN dbo.CongregationWork AS w ON w.Id = a.WorkId
        LEFT JOIN dbo.CongregationPresence AS wp ON wp.Id = w.PresenceId
        LEFT JOIN dbo.Congregation AS wc ON wc.Id = wp.CongregationId
        LEFT JOIN Parish.Institution AS i ON i.Id = a.ParishInstitutionId
        LEFT JOIN dbo.Parish AS ipa ON ipa.Id = i.ParishId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = a.ParishId
        WHERE CASE WHEN ((@MemberId IS NULL AND (LTRIM(RTRIM(CONCAT(x.LastName, N', ', x.FirstName))) LIKE @Pattern OR LTRIM(RTRIM(CONCAT(x.FirstName, N' ', x.LastName))) LIKE @Pattern OR x.DioceseName LIKE @Pattern)) OR CASE x.AssignmentKind WHEN 1 THEN N'Residence' WHEN 2 THEN N'Congregation Work' WHEN 3 THEN N'Parish Institution' WHEN 4 THEN N'Parish Ministry' WHEN 5 THEN N'Diocesan Institution Or Office' WHEN 6 THEN N'Other / External' ELSE N'' END LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(x.TargetName, N''), NULLIF(CASE x.AssignmentKind WHEN 3 THEN ipa.Name WHEN 4 THEN pa.City WHEN 1 THEN h.City WHEN 2 THEN ISNULL(wc.Abbreviation, wc.Name) ELSE a.PlaceCity END, N''), NULLIF(co.Name, N'')) LIKE @Pattern OR CASE WHEN a.RoleNote IS NULL OR a.RoleNote = N'' THEN x.RoleName ELSE CONCAT(x.RoleName, N' (', a.RoleNote, N')') END LIKE @Pattern OR CASE WHEN a.IsTemporary = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern OR CONVERT(varchar(10), a.StartDate, 101) LIKE @Pattern OR CONVERT(varchar(10), a.ExpectedEndDate, 101) LIKE @Pattern OR CONVERT(varchar(10), a.EndDate, 101) LIKE @Pattern OR CASE x.RowStatus WHEN 1 THEN N'Current' WHEN 2 THEN N'Ending Soon' WHEN 3 THEN N'Overdue' WHEN 4 THEN N'Ended' ELSE N'' END LIKE @Pattern OR CASE a.ApprovalStatus WHEN 1 THEN N'Pending' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Declined' ELSE N'' END LIKE @Pattern OR a.ApprovalNote LIKE @Pattern) THEN 1 ELSE 0 END = 0;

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

    SELECT a.Id, a.MemberId, m.PresenceId, r.DioceseName, r.FirstName, r.LastName, a.AssignmentKind, a.HouseId, a.WorkId, a.ParishInstitutionId, a.ParishId, a.PlaceName,
           a.PlaceCity, a.PlaceCountryId, co.Name AS PlaceCountryName, r.TargetName,
           CASE a.AssignmentKind WHEN 3 THEN ipa.Name WHEN 4 THEN pa.City WHEN 1 THEN h.City WHEN 2 THEN ISNULL(wc.Abbreviation, wc.Name) ELSE a.PlaceCity END AS TargetDetail,
           a.RoleId, r.RoleName, a.RoleNote, a.IsTemporary, a.ExpectedEndDate, a.StartDate, a.EndDate, a.Notes, r.RowStatus AS AssignmentStatus, a.ApprovalStatus, a.ApprovalNote
    FROM @Page AS pg
    INNER JOIN @Rows AS r ON r.Id = pg.Id
    INNER JOIN dbo.CongregationAssignment AS a ON a.Id = pg.Id
    INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
    LEFT JOIN dbo.Country AS co ON co.Id = a.PlaceCountryId
    LEFT JOIN dbo.CongregationHouse AS h ON h.Id = a.HouseId
    LEFT JOIN dbo.CongregationWork AS w ON w.Id = a.WorkId
    LEFT JOIN dbo.CongregationPresence AS wp ON wp.Id = w.PresenceId
    LEFT JOIN dbo.Congregation AS wc ON wc.Id = wp.CongregationId
    LEFT JOIN Parish.Institution AS i ON i.Id = a.ParishInstitutionId
    LEFT JOIN dbo.Parish AS ipa ON ipa.Id = i.ParishId
    LEFT JOIN dbo.Parish AS pa ON pa.Id = a.ParishId
    ORDER BY pg.RowNo;

    IF @ActionId = 6
        SELECT COUNT(1) AS TotalCount FROM @Rows;
END
GO
