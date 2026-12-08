-- Institutions, phase IN1: checks of scripts 702 to 706 (items IN1-4 and IN1-5: congregation assignments of kind 2 Institution point at the register dbo.Institution with a job role
-- of that institution, kind 3 is retired, and a current kind 2 assignment keeps one dbo.InstitutionStaff row, IN25). Procedures checked: dbo.usp_CongregationAssignment_Manage v5
-- (704), dbo.usp_CongregationAssignment_StaffSync (703), Congregation.usp_Assignment_Manage v3 (705), dbo.usp_CongregationApproval_Manage v5 (706).
-- Everything runs inside one transaction that is rolled back: no row is left behind. Fictional data only; it uses an existing diocese, an existing congregation that is not yet
-- present there and an existing religious person who is not a live member of a congregation, and creates the presence, the member and the institutions it needs.
-- Run after applying 619 to 706:  sqlcmd -C -I -b -S <server> -d optionccom_parish -U <user> -i db-test-702-706-assignments.sql   (password in SQLCMDPASSWORD)
-- Each check prints PASS or FAIL; the last line gives the totals. NOT RUN YET (no database in the session that wrote it).

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @R int, @A1 int, @A2 int, @P1 int, @P2 int, @Own int;
DECLARE @Out TABLE (Result int);
DECLARE @Roles TABLE (Id int, Name nvarchar(100));
DECLARE @Check TABLE (Name nvarchar(200), Ok bit);
DECLARE @Today date = CAST(GETDATE() AS date);
DECLARE @Start date = DATEADD(DAY, -30, CAST(GETDATE() AS date));

DECLARE @DioceseId int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 ORDER BY d.Id);
DECLARE @CongregationId int, @CongregationType tinyint;
SELECT TOP (1) @CongregationId = c.Id, @CongregationType = c.CongregationType
FROM dbo.Congregation AS c
WHERE NOT EXISTS (SELECT 1 FROM dbo.CongregationPresence AS p WHERE p.CongregationId = c.Id AND p.DioceseId = @DioceseId AND p.IsDeleted = 0)
ORDER BY c.Id;
DECLARE @PersonId int = (SELECT TOP (1) rp.Id FROM dbo.ReligiousPerson AS rp
                         WHERE NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS m WHERE m.ReligiousPersonId = rp.Id AND m.IsDeleted = 0) ORDER BY rp.Id);
DECLARE @Presence int, @Member int, @InstA int, @InstB int, @PrincipalA int, @TeacherA int, @RoleB int, @OwnRole int;

IF @DioceseId IS NULL OR @CongregationId IS NULL OR @PersonId IS NULL
    THROW 50000, 'The test needs a diocese, a congregation not present in it and a religious person who is not a live member.', 1;

BEGIN TRANSACTION;

-- Fixture: an active presence, one member, two diocese-owned schools of the register (their job roles come from the templates of script 621).
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, Status, CreatedBy) VALUES (@DioceseId, @CongregationId, 1, 1);
SET @Presence = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, CreatedBy) VALUES (@Presence, @PersonId, 1);
SET @Member = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz Assign Test School A', @InstitutionTypeId = 1, @SponsorKind = 1, @CreatedBy = 1;
SELECT @InstA = Result FROM @Out; DELETE @Out;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz Assign Test School B', @InstitutionTypeId = 1, @SponsorKind = 1, @CreatedBy = 1;
SELECT @InstB = Result FROM @Out; DELETE @Out;
SELECT @PrincipalA = Id FROM Institution.JobRole WHERE InstitutionId = @InstA AND SystemCode = N'PRINCIPAL' AND IsDeleted = 0;
SELECT @TeacherA = Id FROM Institution.JobRole WHERE InstitutionId = @InstA AND SystemCode = N'TEACHER' AND IsDeleted = 0;
SELECT @RoleB = Id FROM Institution.JobRole WHERE InstitutionId = @InstB AND SystemCode = N'PRINCIPAL' AND IsDeleted = 0;
INSERT INTO @Check SELECT N'fixture: two institutions with their job roles', CASE WHEN @InstA > 0 AND @InstB > 0 AND @PrincipalA > 0 AND @TeacherA > 0 AND @RoleB > 0 THEN 1 ELSE 0 END;

-- 702: the kinds and the target CHECK.
INSERT INTO @Check SELECT N'702 CK_CongregationAssignment_Kind refuses kind 3',
    CASE WHEN EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_CongregationAssignment_Kind' AND definition NOT LIKE '%BETWEEN%') THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'702 no assignment of kind 3 or of the old work kind is left',
    CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.CongregationAssignment WHERE AssignmentKind = 3 OR (AssignmentKind = 2 AND InstitutionId IS NULL)) THEN 1 ELSE 0 END;

-- 704 action 8 (job roles). Action 7 (the institution picker) returns three result sets of different shapes, so INSERT ... EXEC cannot capture it: run it by hand
-- (@AssignmentKind = 2, @Search = N'Zz Assign Test') and see both test schools in the first set and empty roles in the second.
INSERT INTO @Roles EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 8, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @PresenceId = @Presence,
     @InstitutionId = @InstA;
INSERT INTO @Check SELECT N'704 action 8 lists the job roles of institution A only',
    CASE WHEN EXISTS (SELECT 1 FROM @Roles WHERE Id = @PrincipalA) AND NOT EXISTS (SELECT 1 FROM @Roles WHERE Id = @RoleB) THEN 1 ELSE 0 END;

-- 704 kind 2 insert adds the staff row (IN25).
INSERT INTO @Out EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @MemberId = @Member, @AssignmentKind = 2,
     @InstitutionId = @InstA, @InstitutionJobRoleId = @PrincipalA, @StartDate = @Start, @CreatedBy = 1;
SELECT @A1 = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'704 kind 2 insert returns the new id and derives RoleId 11 (Principal)',
    CASE WHEN @A1 > 0 AND EXISTS (SELECT 1 FROM dbo.CongregationAssignment WHERE Id = @A1 AND RoleId = 11 AND InstitutionId = @InstA AND InstitutionJobRoleId = @PrincipalA) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'704/701 kind 2 insert adds one current staff row (person, role, start, assignment)',
    CASE WHEN (SELECT COUNT(1) FROM dbo.InstitutionStaff WHERE CongregationAssignmentId = @A1 AND DateTo IS NULL AND IsDeleted = 0 AND IsActive = 1 AND InstitutionId = @InstA
               AND JobRoleId = @PrincipalA AND ReligiousPersonId = @PersonId AND UserId IS NULL AND DateFrom = @Start) = 1 THEN 1 ELSE 0 END;

-- 704 refusals.
INSERT INTO @Out EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @MemberId = @Member, @AssignmentKind = 3,
     @InstitutionId = @InstA, @InstitutionJobRoleId = @PrincipalA, @StartDate = @Start, @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'704 kind 3 is refused (-5)', CASE WHEN @R = -5 THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @MemberId = @Member, @AssignmentKind = 2,
     @InstitutionId = @InstA, @InstitutionJobRoleId = @RoleB, @StartDate = @Start, @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'704 a job role of another institution is refused (-8)', CASE WHEN @R = -8 THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @MemberId = @Member, @AssignmentKind = 2,
     @InstitutionId = @InstA, @InstitutionJobRoleId = @PrincipalA, @StartDate = @Start, @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'704 a second current assignment with the same job role is refused (-96)', CASE WHEN @R = -96 THEN 1 ELSE 0 END;

-- 704 update: a role change ends the old staff row and adds a new one (IN29 history).
INSERT INTO @Out EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 2, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @Id = @A1, @AssignmentKind = 2,
     @InstitutionId = @InstA, @InstitutionJobRoleId = @TeacherA, @StartDate = @Start, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'704 role change: updated (1)', CASE WHEN @R = 1 THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'704/701 role change: the Principal row is ended (DateTo today, inactive)',
    CASE WHEN EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE CongregationAssignmentId = @A1 AND JobRoleId = @PrincipalA AND DateTo = @Today AND IsActive = 0) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'704/701 role change: one current Teacher row starts today',
    CASE WHEN (SELECT COUNT(1) FROM dbo.InstitutionStaff WHERE CongregationAssignmentId = @A1 AND DateTo IS NULL AND IsDeleted = 0 AND JobRoleId = @TeacherA AND DateFrom = @Today) = 1
         THEN 1 ELSE 0 END;

-- 704 end: the staff row gets the end date.
INSERT INTO @Out EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 3, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @Id = @A1, @EndDate = @Today, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'704 end: ended (1)', CASE WHEN @R = 1 THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'704/701 end: no current staff row is left, the Teacher row has DateTo = EndDate',
    CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE CongregationAssignmentId = @A1 AND DateTo IS NULL AND IsDeleted = 0)
              AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE CongregationAssignmentId = @A1 AND JobRoleId = @TeacherA AND DateTo = @Today AND IsActive = 0) THEN 1 ELSE 0 END;

-- 704 delete: the staff row is ended (soft), not deleted.
INSERT INTO @Out EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @MemberId = @Member, @AssignmentKind = 2,
     @InstitutionId = @InstB, @InstitutionJobRoleId = @RoleB, @StartDate = @Start, @CreatedBy = 1;
SELECT @A2 = Result FROM @Out; DELETE @Out;
INSERT INTO @Out EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 4, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @Id = @A2, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'704/701 delete: the staff row stays, ended today and inactive',
    CASE WHEN @A2 > 0 AND @R = 1 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE CongregationAssignmentId = @A2 AND IsDeleted = 0 AND DateTo = @Today AND IsActive = 0)
         THEN 1 ELSE 0 END;

-- 705 portal: an institution of another owner waits for approval and has no staff row until 706 approves it.
-- The portal procedure runs the Diocese procedure through INSERT ... EXEC itself, so its answer cannot be captured the same way (no nesting): its result set is printed and the
-- new row is found by its columns.
EXEC Congregation.usp_Assignment_Manage @ActionId = 1, @CongregationId = @CongregationId, @MemberId = @Member, @AssignmentKind = 2, @InstitutionId = @InstA,
     @InstitutionJobRoleId = @PrincipalA, @StartDate = @Start, @CreatedBy = 1;
SELECT @P1 = MAX(Id) FROM dbo.CongregationAssignment WHERE MemberId = @Member AND IsDeleted = 0 AND EndDate IS NULL AND InstitutionId = @InstA;
INSERT INTO @Check SELECT N'705 portal kind 2 at a diocese institution starts Pending',
    CASE WHEN @P1 > 0 AND EXISTS (SELECT 1 FROM dbo.CongregationAssignment WHERE Id = @P1 AND ApprovalStatus = 1) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'705 a Pending assignment adds no staff row',
    CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE CongregationAssignmentId = @P1) THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC dbo.usp_CongregationApproval_Manage @ActionId = 3, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @ItemKind = 1, @Id = @P1, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'706 approve: done (1) and the staff row is added',
    CASE WHEN @R = 1 AND (SELECT COUNT(1) FROM dbo.InstitutionStaff WHERE CongregationAssignmentId = @P1 AND DateTo IS NULL AND IsDeleted = 0 AND JobRoleId = @PrincipalA) = 1
         THEN 1 ELSE 0 END;

-- 705 portal: the congregation's own institution (kind 3 of its presence) needs no approval and adds the staff row at once.
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @CongregationId = @CongregationId, @Name = N'Zz Assign Test Own Clinic', @InstitutionTypeId = 5, @SponsorKind = 3,
     @SponsorPresenceId = @Presence, @CreatedBy = 1;
SELECT @Own = Result FROM @Out; DELETE @Out;
SELECT @OwnRole = Id FROM Institution.JobRole WHERE InstitutionId = @Own AND SystemCode = N'NURSE' AND IsDeleted = 0;
EXEC Congregation.usp_Assignment_Manage @ActionId = 1, @CongregationId = @CongregationId, @MemberId = @Member, @AssignmentKind = 2, @InstitutionId = @Own,
     @InstitutionJobRoleId = @OwnRole, @StartDate = @Start, @CreatedBy = 1;
SELECT @P2 = MAX(Id) FROM dbo.CongregationAssignment WHERE MemberId = @Member AND IsDeleted = 0 AND InstitutionId = @Own;
INSERT INTO @Check SELECT N'705 portal kind 2 at its own institution: no approval, staff row added, RoleId 14 (Nurse)',
    CASE WHEN @P2 > 0 AND EXISTS (SELECT 1 FROM dbo.CongregationAssignment WHERE Id = @P2 AND ApprovalStatus IS NULL AND RoleId = 14)
              AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE CongregationAssignmentId = @P2 AND DateTo IS NULL AND IsDeleted = 0 AND JobRoleId = @OwnRole) THEN 1 ELSE 0 END;

SELECT @R = COUNT(1) FROM dbo.CongregationAssignment WHERE MemberId = @Member;
EXEC Congregation.usp_Assignment_Manage @ActionId = 1, @CongregationId = @CongregationId, @MemberId = @Member, @AssignmentKind = 3, @InstitutionId = @InstA,
     @InstitutionJobRoleId = @PrincipalA, @StartDate = @Start, @CreatedBy = 1;   -- prints -5
INSERT INTO @Check SELECT N'705 portal kind 3 is refused (no row added; the printed result is -5)',
    CASE WHEN (SELECT COUNT(1) FROM dbo.CongregationAssignment WHERE MemberId = @Member) = @R THEN 1 ELSE 0 END;

-- 702: the assignment index of the staff rows.
INSERT INTO @Check SELECT N'704 the staff index allows one current row per assignment only (702)',
    CASE WHEN EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_InstitutionStaff_CongregationAssignmentId' AND filter_definition LIKE '%DateTo%') THEN 1 ELSE 0 END;

ROLLBACK TRANSACTION;

SELECT CASE WHEN Ok = 1 THEN N'PASS  ' ELSE N'FAIL  ' END + Name AS Result FROM @Check;
SELECT CONCAT(SUM(CASE WHEN Ok = 1 THEN 1 ELSE 0 END), N' passed, ', SUM(CASE WHEN Ok = 1 THEN 0 ELSE 1 END), N' failed') AS Totals FROM @Check;
