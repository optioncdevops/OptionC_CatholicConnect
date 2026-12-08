-- Institutions, phase IN1 (item IN1-5; Doc/Migration/Institution/README.md decisions IN25 and IN29): dbo.usp_CongregationAssignment_StaffSync, a purpose procedure (one task, no
-- @ActionId) that keeps the dbo.InstitutionStaff row of one congregation assignment in line with the assignment. It is called in the caller's transaction by
-- dbo.usp_CongregationAssignment_Manage (script 704: insert, update, end, delete), Congregation.usp_Assignment_Manage (script 705: insert and update, after the approval status
-- is set) and dbo.usp_CongregationApproval_Manage (script 706: approve, decline). It returns NO result set (its callers run inside INSERT ... EXEC), only the return value 0.
--   @AssignmentId   the assignment (dbo.CongregationAssignment.Id).
--   @UserId         the signed-in user (CreatedBy / UpdatedBy of the staff row).
-- Rule (IN25): the assignment WANTS a staff row when it is live (IsDeleted 0), of kind 2 Institution, current (EndDate NULL) and approved or without approval
-- (ISNULL(ApprovalStatus, 2) = 2: a portal proposal waiting for the diocese adds no row until it is approved). The row: InstitutionId and JobRoleId of the assignment
-- (InstitutionJobRoleId), the member as the person (dbo.CongregationMember.ReligiousPersonId, else UserId for a pastor: the PersonKey of script 622 is then R{id} or U{id}),
-- DateFrom = the assignment's StartDate, CongregationAssignmentId = the assignment, IsActive 1; the names stay NULL (the person is the source).
--   * a current row with the same institution and job role is kept (only DateFrom follows a changed start date);
--   * otherwise the current row (if any) is ended: DateTo = the assignment's EndDate when it is ended, else today (the server date), never before DateFrom; IsActive 0. This
--     covers an ended, deleted, declined or re-kinded assignment and a change of institution or job role (IN29: the history is never overwritten);
--   * then, when the assignment wants a row and none is current, a new row is added. After a change of institution or role the new row starts today (or the assignment's
--     start when that is later), so the old and the new row do not overlap.
-- The callers check UX_InstitutionStaff_Current (one current row per institution, person and job role) before they write (-96 / -3); a race still raises 2601 here.
-- Depends on: 622_dbo_InstitutionStaff.sql, 702_dbo_CongregationAssignment_Institution.sql (InstitutionId, InstitutionJobRoleId, the current-row index of the assignment).
-- Indexes relied on: PK_CongregationAssignment, PK_CongregationMember, UX_InstitutionStaff_CongregationAssignmentId (script 702). Safe to run more than once.
-- Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CongregationAssignment_StaffSync
    @AssignmentId int,
    @UserId       int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Kind tinyint, @InstitutionId int, @JobRoleId int, @StartDate date, @EndDate date, @IsDeleted bit, @ApprovalStatus tinyint, @ReligiousPersonId int,
            @PersonUserId int;
    DECLARE @StaffId int, @StaffInstitutionId int, @StaffJobRoleId int, @StaffDateFrom date, @Wanted bit;

    SELECT @Kind = a.AssignmentKind, @InstitutionId = a.InstitutionId, @JobRoleId = a.InstitutionJobRoleId, @StartDate = a.StartDate, @EndDate = a.EndDate,
           @IsDeleted = a.IsDeleted, @ApprovalStatus = a.ApprovalStatus, @ReligiousPersonId = m.ReligiousPersonId, @PersonUserId = m.UserId
    FROM dbo.CongregationAssignment AS a
    INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
    WHERE a.Id = @AssignmentId;

    IF @@ROWCOUNT = 0
        RETURN 0;

    SET @Wanted = CASE WHEN @IsDeleted = 0 AND @Kind = 2 AND @EndDate IS NULL AND ISNULL(@ApprovalStatus, 2) = 2 AND @InstitutionId IS NOT NULL AND @JobRoleId IS NOT NULL
                       THEN 1 ELSE 0 END;

    SELECT @StaffId = st.Id, @StaffInstitutionId = st.InstitutionId, @StaffJobRoleId = st.JobRoleId, @StaffDateFrom = st.DateFrom
    FROM dbo.InstitutionStaff AS st
    WHERE st.CongregationAssignmentId = @AssignmentId AND st.DateTo IS NULL AND st.IsDeleted = 0;

    IF @StaffId IS NOT NULL AND @Wanted = 1 AND @StaffInstitutionId = @InstitutionId AND @StaffJobRoleId = @JobRoleId
    BEGIN
        IF @StaffDateFrom <> @StartDate
            UPDATE dbo.InstitutionStaff
            SET DateFrom = @StartDate, IsActive = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @StaffId;
        RETURN 0;
    END

    IF @StaffId IS NOT NULL
        UPDATE dbo.InstitutionStaff
        SET DateTo = CASE WHEN ISNULL(@EndDate, @Today) < DateFrom THEN DateFrom ELSE ISNULL(@EndDate, @Today) END,
            IsActive = 0, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @StaffId;

    IF @Wanted = 1
        INSERT INTO dbo.InstitutionStaff (InstitutionId, ReligiousPersonId, UserId, JobRoleId, DateFrom, IsActive, CongregationAssignmentId, CreatedBy)
        VALUES (@InstitutionId, @ReligiousPersonId, CASE WHEN @ReligiousPersonId IS NULL THEN @PersonUserId END, @JobRoleId,
                CASE WHEN @StaffId IS NOT NULL AND @StartDate < @Today THEN @Today ELSE @StartDate END, 1, @AssignmentId, @UserId);

    RETURN 0;
END
GO
