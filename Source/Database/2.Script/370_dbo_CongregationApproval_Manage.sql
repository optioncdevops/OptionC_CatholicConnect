-- Religious Congregations, phase RC8 (Doc/Migration/ReligiousCongregation/README.md section 10, decision RC19): the Diocese Approvals inbox over the diocesan posts (assignments of
-- kinds 3 Parish Institution, 4 Parish Ministry, 5 Diocesan Institution Or Office) and the parish links (Serves In / Entrusted) proposed from the Congregation portal.
-- Depends on: 390_dbo_CongregationApproval.sql and 403_dbo_CongregationApproval_V2.sql (phase RC7, branch rc7-portal-members, applied to the development database before this script;
-- they add ApprovalStatus (1 Pending, 2 Approved, 3 Declined, NULL = no approval needed), ApprovalNote, ApprovedBy, ApprovedAt to dbo.CongregationAssignment and dbo.CongregationParish),
-- 302_dbo_CongregationAssignment.sql, 149_dbo_CongregationHouse.sql, 153_dbo_CongregationMember.sql. Merge order: RC7 before RC8. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes (new, filtered on the rows that carry an approval status, so the RC0 to RC5 rows cost nothing):
--   IX_CongregationAssignment_Approval (MemberId) INCLUDE (ApprovalStatus, AssignmentKind, CreatedAt) WHERE ApprovalStatus IS NOT NULL AND IsDeleted = 0
--   IX_CongregationParish_Approval     (PresenceId) INCLUDE (ApprovalStatus, ParishId, CreatedAt) WHERE ApprovalStatus IS NOT NULL AND IsDeleted = 0
-- dbo.usp_CongregationApproval_Manage. Scope (RC3): @DioceseId and @CongregationType come from the server (the token and the controller); an item of a presence of another diocese or
-- of the other type answers "not found". An item is identified by @ItemKind (1 Assignment, 2 Parish Link) and @Id (the row of that table).
-- @ActionId, in order with no gap (DefaultNumber in C#):
--   1 = list (One)          one page, then the total count. Rows: every live item with an approval status of the live presences of the diocese and type (of @PresenceId when given).
--                           Filters @ItemKind, @ApprovalStatus, @AssignmentKind (assignments only). @Search: prefix of the member's first or last name, the congregation name or
--                           abbreviation, or the place (institution, parish, office) name. @SortBy kind, congregation, member, place, proposedOn, startDate, status; default (and
--                           tie-breaker): pending first, then the newest proposal (CreatedAt DESC), then ItemKind, Id.
--                           Columns: ItemKind, Id, PresenceId, CongregationName, CongregationAbbreviation, MemberId, FirstName, LastName, AssignmentKind, LinkKind, PlaceName,
--                           PlaceDetail, RoleName, StartDate, ProposedOn, ApprovalStatus, ApprovalNote, ApprovedAt, ApprovedByName.
--   2 = get (Two)           one row (none when not found): the list columns plus RoleNote, IsTemporary, ExpectedEndDate, EndDate, AgreementValidTo, Notes.
--   3 = approve (Three)     only a Pending row: ApprovalStatus 2, ApprovalNote = @ApprovalNote (optional), ApprovedBy = @UpdatedBy, ApprovedAt = SYSUTCDATETIME(), UpdatedBy, UpdatedAt.
--   4 = decline (Four)      only a Pending row, @ApprovalNote required: ApprovalStatus 3, the same columns. The row stays (not current, RC7 rule ISNULL(ApprovalStatus, 2) = 2).
--   5 = pending counts (Five) one row per live presence of the diocese and type that has pending items: PresenceId, PendingCount.
--   Results of 3 and 4 (one row, Result): 1 done, 0 not found (another diocese, type, deleted, or no approval status), -1 not pending (already approved or declined),
--   -2 the note is missing (decline). 3 and 4 run in one transaction with UPDLOCK on the row.
--   Unknown ActionId: THROW 50001.
-- Indexes relied on: IX_CongregationPresence_List / PK_CongregationPresence, IX_CongregationMember_List, the two indexes above, PK_CongregationAssignment, PK_CongregationParish,
-- PK_Parish, PK of Parish.Institution, PK_CongregationRole, PK_UserDetails. Plan check at 100,000 items: db-plan-370-congregation-approval.sql (RC8 TEST.md).

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CongregationAssignment_Approval' AND object_id = OBJECT_ID('dbo.CongregationAssignment'))
    CREATE INDEX IX_CongregationAssignment_Approval ON dbo.CongregationAssignment (MemberId) INCLUDE (ApprovalStatus, AssignmentKind, CreatedAt)
        WHERE ApprovalStatus IS NOT NULL AND IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CongregationParish_Approval' AND object_id = OBJECT_ID('dbo.CongregationParish'))
    CREATE INDEX IX_CongregationParish_Approval ON dbo.CongregationParish (PresenceId) INCLUDE (ApprovalStatus, ParishId, CreatedAt)
        WHERE ApprovalStatus IS NOT NULL AND IsDeleted = 0;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CongregationApproval_Manage
    @ActionId         int,
    @DioceseId        int,
    @CongregationType tinyint,
    @ItemKind         tinyint        = NULL,
    @Id               int            = NULL,
    @PresenceId       int            = NULL,
    @ApprovalStatus   tinyint        = NULL,
    @AssignmentKind   tinyint        = NULL,
    @ApprovalNote     nvarchar(1000) = NULL,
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

    IF @ActionId NOT BETWEEN 1 AND 5
        THROW 50001, 'Unknown ActionId.', 1;

    SET @ApprovalNote = NULLIF(LTRIM(RTRIM(@ApprovalNote)), N'');

    -- The presences of the diocese and type: few (one per congregation present in the diocese).
    DECLARE @Scope TABLE (Id int NOT NULL PRIMARY KEY, CongregationName nvarchar(250) NOT NULL, Abbreviation nvarchar(20) NULL);

    INSERT INTO @Scope (Id, CongregationName, Abbreviation)
    SELECT p.Id, c.Name, c.Abbreviation
    FROM dbo.CongregationPresence AS p
    INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
    WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType
      AND (@PresenceId IS NULL OR @ActionId <> 1 OR p.Id = @PresenceId);

    IF @ActionId IN (3, 4)
    BEGIN
        DECLARE @CurrentStatus tinyint;

        IF @ActionId = 4 AND @ApprovalNote IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;

        IF @ItemKind = 1
            SELECT @CurrentStatus = a.ApprovalStatus
            FROM dbo.CongregationAssignment AS a WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
            INNER JOIN @Scope AS s ON s.Id = m.PresenceId
            WHERE a.Id = @Id AND a.IsDeleted = 0 AND m.IsDeleted = 0 AND a.ApprovalStatus IS NOT NULL;
        ELSE IF @ItemKind = 2
            SELECT @CurrentStatus = l.ApprovalStatus
            FROM dbo.CongregationParish AS l WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN @Scope AS s ON s.Id = l.PresenceId
            WHERE l.Id = @Id AND l.IsDeleted = 0 AND l.ApprovalStatus IS NOT NULL;

        IF @CurrentStatus IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result;
            RETURN;
        END

        IF @CurrentStatus <> 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -1 AS Result;
            RETURN;
        END

        IF @ItemKind = 1
            UPDATE dbo.CongregationAssignment
            SET ApprovalStatus = CASE WHEN @ActionId = 3 THEN 2 ELSE 3 END, ApprovalNote = @ApprovalNote, ApprovedBy = @UpdatedBy, ApprovedAt = SYSUTCDATETIME(),
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ApprovalStatus = 1;
        ELSE
            UPDATE dbo.CongregationParish
            SET ApprovalStatus = CASE WHEN @ActionId = 3 THEN 2 ELSE 3 END, ApprovalNote = @ApprovalNote, ApprovedBy = @UpdatedBy, ApprovedAt = SYSUTCDATETIME(),
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ApprovalStatus = 1;

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT x.PresenceId, SUM(x.Cnt) AS PendingCount
        FROM (SELECT m.PresenceId, COUNT(1) AS Cnt
              FROM @Scope AS s
              INNER JOIN dbo.CongregationMember AS m ON m.PresenceId = s.Id AND m.IsDeleted = 0
              INNER JOIN dbo.CongregationAssignment AS a ON a.MemberId = m.Id AND a.ApprovalStatus = 1 AND a.IsDeleted = 0
              GROUP BY m.PresenceId
              UNION ALL
              SELECT l.PresenceId, COUNT(1)
              FROM @Scope AS s
              INNER JOIN dbo.CongregationParish AS l ON l.PresenceId = s.Id AND l.ApprovalStatus = 1 AND l.IsDeleted = 0
              GROUP BY l.PresenceId) AS x
        GROUP BY x.PresenceId
        ORDER BY x.PresenceId;
        RETURN;
    END

    -- 1 list, 2 get
    DECLARE @Rows TABLE
    (
        ItemKind       tinyint       NOT NULL,
        Id             int           NOT NULL,
        PresenceId     int           NOT NULL,
        FirstName      nvarchar(100) NULL,
        LastName       nvarchar(100) NULL,
        RefId          int           NULL,
        RefKind        tinyint       NOT NULL,
        PlaceName      nvarchar(500) NULL,
        ProposedOn     datetime2(3)  NOT NULL,
        ApprovalStatus tinyint       NOT NULL,
        PRIMARY KEY (ItemKind, Id)
    );

    -- RefKind: the assignment kind (3, 4, 5) of an assignment, 0 for a parish link; RefId: the institution (3) or parish (4, link) of the place.
    IF ISNULL(@ItemKind, 1) = 1
        INSERT INTO @Rows (ItemKind, Id, PresenceId, FirstName, LastName, RefId, RefKind, PlaceName, ProposedOn, ApprovalStatus)
        SELECT 1, a.Id, m.PresenceId, COALESCE(rp.FirstName, u.FirstName), COALESCE(rp.LastName, u.LastName),
               CASE a.AssignmentKind WHEN 3 THEN a.ParishInstitutionId WHEN 4 THEN a.ParishId END, a.AssignmentKind, a.PlaceName, a.CreatedAt, a.ApprovalStatus
        FROM @Scope AS s
        INNER JOIN dbo.CongregationMember AS m ON m.PresenceId = s.Id AND m.IsDeleted = 0
        INNER JOIN dbo.CongregationAssignment AS a ON a.MemberId = m.Id AND a.ApprovalStatus IS NOT NULL AND a.IsDeleted = 0
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE (@ActionId = 2 AND a.Id = @Id)
           OR (@ActionId = 1 AND (@ApprovalStatus IS NULL OR a.ApprovalStatus = @ApprovalStatus) AND (@AssignmentKind IS NULL OR a.AssignmentKind = @AssignmentKind))
        OPTION (RECOMPILE);

    IF ISNULL(@ItemKind, 2) = 2 AND (@ActionId = 2 OR @AssignmentKind IS NULL)
        INSERT INTO @Rows (ItemKind, Id, PresenceId, RefId, RefKind, ProposedOn, ApprovalStatus)
        SELECT 2, l.Id, l.PresenceId, l.ParishId, 0, l.CreatedAt, l.ApprovalStatus
        FROM @Scope AS s
        INNER JOIN dbo.CongregationParish AS l ON l.PresenceId = s.Id AND l.ApprovalStatus IS NOT NULL AND l.IsDeleted = 0
        WHERE (@ActionId = 2 AND l.Id = @Id)
           OR (@ActionId = 1 AND (@ApprovalStatus IS NULL OR l.ApprovalStatus = @ApprovalStatus))
        OPTION (RECOMPILE);

    -- The place names are read per row only when the search or the place sort needs them (otherwise for the page rows only, in the final select).
    IF @ActionId = 2 OR @Search IS NOT NULL OR @SortBy = N'place'
        UPDATE r
        SET PlaceName = CASE r.RefKind WHEN 3 THEN (SELECT i.Name FROM Parish.Institution AS i WHERE i.Id = r.RefId)
                                       WHEN 5 THEN r.PlaceName
                                       ELSE (SELECT pa.Name FROM dbo.Parish AS pa WHERE pa.Id = r.RefId) END
        FROM @Rows AS r
        OPTION (RECOMPILE);

    IF @ActionId = 1 AND @Search IS NOT NULL
        DELETE r
        FROM @Rows AS r
        INNER JOIN @Scope AS s ON s.Id = r.PresenceId
        WHERE NOT (r.FirstName LIKE @Search + N'%' OR r.LastName LIKE @Search + N'%' OR r.PlaceName LIKE @Search + N'%'
                   OR s.CongregationName LIKE @Search + N'%' OR s.Abbreviation LIKE @Search + N'%');

    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, ItemKind tinyint NOT NULL, Id int NOT NULL);

    INSERT INTO @Page (ItemKind, Id)
    SELECT r.ItemKind, r.Id
    FROM @Rows AS r
    INNER JOIN @Scope AS s ON s.Id = r.PresenceId
    ORDER BY CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN r.ItemKind END ASC,
             CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN r.ItemKind END DESC,
             CASE WHEN @SortBy = N'congregation' AND @SortDescending = 0 THEN s.CongregationName END ASC,
             CASE WHEN @SortBy = N'congregation' AND @SortDescending = 1 THEN s.CongregationName END DESC,
             CASE WHEN @SortBy = N'member' AND @SortDescending = 0 THEN r.LastName END ASC,
             CASE WHEN @SortBy = N'member' AND @SortDescending = 1 THEN r.LastName END DESC,
             CASE WHEN @SortBy = N'member' AND @SortDescending = 0 THEN r.FirstName END ASC,
             CASE WHEN @SortBy = N'member' AND @SortDescending = 1 THEN r.FirstName END DESC,
             CASE WHEN @SortBy = N'place' AND @SortDescending = 0 THEN r.PlaceName END ASC,
             CASE WHEN @SortBy = N'place' AND @SortDescending = 1 THEN r.PlaceName END DESC,
             CASE WHEN @SortBy = N'proposedOn' AND @SortDescending = 0 THEN r.ProposedOn END ASC,
             CASE WHEN @SortBy = N'proposedOn' AND @SortDescending = 1 THEN r.ProposedOn END DESC,
             CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.ApprovalStatus END ASC,
             CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.ApprovalStatus END DESC,
             r.ApprovalStatus ASC, r.ProposedOn DESC, r.ItemKind ASC, r.Id ASC
    OFFSET (CASE WHEN @ActionId = 2 THEN 0 ELSE (@PageNumber - 1) * @PageSize END) ROWS FETCH NEXT (CASE WHEN @ActionId = 2 THEN 1 ELSE @PageSize END) ROWS ONLY;

    SELECT r.ItemKind, r.Id, r.PresenceId, s.CongregationName, s.Abbreviation AS CongregationAbbreviation,
           a.MemberId, r.FirstName, r.LastName, a.AssignmentKind, l.LinkKind,
           CASE WHEN r.ItemKind = 2 THEN lp.Name WHEN a.AssignmentKind = 3 THEN i.Name WHEN a.AssignmentKind = 4 THEN ap.Name ELSE a.PlaceName END AS PlaceName,
           CASE WHEN r.ItemKind = 2 THEN lp.City WHEN a.AssignmentKind = 3 THEN ip.Name WHEN a.AssignmentKind = 4 THEN ap.City ELSE a.PlaceCity END AS PlaceDetail,
           ro.Name AS RoleName, COALESCE(a.StartDate, l.StartedOn) AS StartDate, r.ProposedOn, r.ApprovalStatus,
           COALESCE(a.ApprovalNote, l.ApprovalNote) AS ApprovalNote, COALESCE(a.ApprovedAt, l.ApprovedAt) AS ApprovedAt,
           NULLIF(LTRIM(RTRIM(CONCAT(ub.FirstName, N' ', ub.LastName))), N'') AS ApprovedByName,
           a.RoleNote, a.IsTemporary, a.ExpectedEndDate, COALESCE(a.EndDate, l.EndedOn) AS EndDate, l.AgreementValidTo, COALESCE(a.Notes, l.Notes) AS Notes
    FROM @Page AS pg
    INNER JOIN @Rows AS r ON r.ItemKind = pg.ItemKind AND r.Id = pg.Id
    INNER JOIN @Scope AS s ON s.Id = r.PresenceId
    LEFT JOIN dbo.CongregationAssignment AS a ON r.ItemKind = 1 AND a.Id = r.Id
    LEFT JOIN dbo.CongregationRole AS ro ON ro.Id = a.RoleId
    LEFT JOIN Parish.Institution AS i ON i.Id = a.ParishInstitutionId
    LEFT JOIN dbo.Parish AS ip ON ip.Id = i.ParishId
    LEFT JOIN dbo.Parish AS ap ON ap.Id = a.ParishId
    LEFT JOIN dbo.CongregationParish AS l ON r.ItemKind = 2 AND l.Id = r.Id
    LEFT JOIN dbo.Parish AS lp ON lp.Id = l.ParishId
    LEFT JOIN dbo.UserDetails AS ub ON ub.Id = COALESCE(a.ApprovedBy, l.ApprovedBy)
    ORDER BY pg.RowNo
    OPTION (RECOMPILE);

    IF @ActionId = 1
        SELECT COUNT(1) AS TotalCount FROM @Rows;
END
GO
