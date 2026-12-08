-- Database test of script 752 (Job Portal JP7: JobPortal.usp_Invitation_Manage).
-- Cases I1 to I4, I8 to I10 of .claude/phases/JobPortal/phase-7-talent-search/TEST.md (and the notice effect of I7). Fictional rows (e-mails at example.invalid,
-- organization ids 990751 to 990759, jobs titled "JP7 ...") inside one transaction that is rolled back at the end. The invite form, Sent Invitations, My
-- Invitations and Blocked Employers answer several result sets, which INSERT ... EXEC cannot take: their rows, reasons and shown statuses are checked by the
-- end-to-end script (e2e-phase7.ps1); their refusals and effects are checked here.
-- Run: sqlcmd -C -I -b -i db-test-752-invitation.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @R TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Result int);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @P1 int, @V1 int, @D1 int, @D2 int;
SELECT TOP (1) @P1 = p.Id, @V1 = p.VicariateId, @D1 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.VicariateId IS NOT NULL ORDER BY p.Id;
SELECT TOP (1) @D2 = d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND d.Id <> @D1 ORDER BY d.Id;

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp7-i-op@example.invalid', 3, 990751, N'Otto', N'Org', 2, 4, NULL, NULL, NULL, 990751, N'JP7 I Org', 1, 1, @Now),
       (N'jp7-i-op2@example.invalid', 3, 990752, N'Olga', N'Org', 2, 4, NULL, NULL, NULL, 990751, N'JP7 I Org', 1, 1, @Now),
       (N'jp7-i-oq@example.invalid', 3, 990753, N'Quin', N'Other', 2, 4, NULL, NULL, NULL, 990753, N'JP7 I Other', 1, 1, @Now),
       (N'jp7-i-s1@example.invalid', 3, 990754, N'Sam', N'One', 3, 1, @D1, @V1, @P1, NULL, NULL, 1, 1, @Now),
       (N'jp7-i-s2@example.invalid', 3, 990755, N'Sue', N'Two', 3, 1, @D1, @V1, @P1, NULL, NULL, 1, 1, @Now),
       (N'jp7-i-s3@example.invalid', 3, 990756, N'Sid', N'Three', 3, 1, @D1, @V1, @P1, NULL, NULL, 1, 1, @Now),
       (N'jp7-i-s4@example.invalid', 3, 990757, N'Sky', N'Four', 3, 1, @D1, @V1, @P1, NULL, NULL, 1, 1, @Now);
DECLARE @OP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-i-op@example.invalid'), @OP2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-i-op2@example.invalid'),
        @OQ int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-i-oq@example.invalid'),
        @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-i-s1@example.invalid'), @S2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-i-s2@example.invalid'),
        @S3 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-i-s3@example.invalid'), @S4 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-i-s4@example.invalid');
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) VALUES (@S1, 1, @Now), (@S2, 1, @Now), (@S3, 1, @Now), (@S4, 1, @Now);

-- jobs of the unit (organization 990751): J1 Open (Everyone), J2 Open but seen only in D2, J3 past its closing date, J4 deleted, J5 and J6 Open, J7 to J9 Open;
-- JQ Open of the other unit
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy, IsDeleted)
SELECT 3, v.Owner, 3, v.Owner, N'JP7 I Org', v.Title, @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, v.Days, @Today), 2, DATEADD(MINUTE, -10, @Now), 1, 2, 2, 1,
       CASE WHEN v.Owner = 990751 THEN @OP ELSE @OQ END, v.Deleted
FROM (VALUES (990751, N'JP7 I J1', 30, 0), (990751, N'JP7 I J2', 30, 0), (990751, N'JP7 I J3', -5, 0), (990751, N'JP7 I J4', 30, 1), (990751, N'JP7 I J5', 30, 0),
             (990751, N'JP7 I J6', 30, 0), (990751, N'JP7 I J7', 30, 0), (990751, N'JP7 I J8', 30, 0), (990751, N'JP7 I J9', 30, 0), (990753, N'JP7 I JQ', 30, 0)) AS v (Owner, Title, Days, Deleted);
DECLARE @J1 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 I J1'), @J2 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 I J2'),
        @J3 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 I J3'), @J4 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 I J4'),
        @J5 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 I J5'), @J6 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 I J6'),
        @J7 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 I J7'), @J8 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 I J8'),
        @J9 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 I J9'), @JQ int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 I JQ');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
SELECT j.Id, CASE WHEN j.Id = @J2 THEN 1 ELSE 0 END, CASE WHEN j.Id = @J2 THEN @D2 ELSE 0 END FROM JobPortal.Job AS j WHERE j.Title LIKE N'JP7 I J%';
-- S2 applied to J5 (an application) and to J6 ("I applied" on the employer's site)
INSERT INTO JobPortal.Application (JobId, AccountId, Status, IsNotQualified, ProfileSnapshot, AppliedAt, StatusChangedAt) VALUES (@J5, @S2, 1, 0, N'{}', @Now, @Now);
INSERT INTO JobPortal.ExternalApply (AccountId, JobId, FirstClickAt, LastClickAt, ClickCount, AppliedAt) VALUES (@S2, @J6, @Now, @Now, 1, @Now);

-- I1 invite: success (id, the kind-10 notice of J1, UnitName copied, the note trimmed); then the refusals in their order
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S1, @JobId = @J1, @Message = N'  Please apply.' ;
DECLARE @I1 int = (SELECT MAX(Result) FROM @R); DELETE FROM @R;
SET @Got = CONCAT(CASE WHEN @I1 > 0 THEN N'id' ELSE CONCAT(@I1, N'') END, N'|',
                  (SELECT CONCAT(i.UnitKind, N':', i.UnitId, N':', i.UnitName, N':', i.Status, N':', i.Message) FROM JobPortal.Invitation AS i WHERE i.Id = @I1), N'|',
                  (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @S1 AND Kind = 10 AND JobId = @J1 AND ReadAt IS NULL AND [Count] = 1));
SET @Case = N'I1a invite: the new id, the unit and its name copied, Pending, the note trimmed; one unread kind-10 notice of the job';
SET @Ok = CASE WHEN @Got = N'id|3:990751:JP7 I Org:1:Please apply.|1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S3, @JobId = @JQ;        -- another unit's job
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S3, @JobId = @J4;        -- deleted
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S3, @JobId = @J3;        -- closed
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S3, @JobId = -5;         -- no such job
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S3, @JobId = @J2;        -- not visible to S3
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S2, @JobId = @J5;        -- applied
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S2, @JobId = @J6;        -- "I applied"
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP2, @SeekerId = @S1, @JobId = @J1;       -- invited (a colleague)
DECLARE @Bell nvarchar(20) = N'Hi' + NCHAR(7), @TooLong nvarchar(600) = REPLICATE(N'a', 501);
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S3, @JobId = @J1, @Message = @Bell;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S3, @JobId = @J1, @Message = @TooLong;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @S3, @SeekerId = @S1, @JobId = @J1;         -- a Job Seeker
SET @Case = N'I1b refusals: job of another unit, deleted, closed, unknown -4; not visible -5; applied (application, "I applied") -6; invited by a colleague -7; note with a control character or 501 characters -3; a Job Seeker -2';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-4,-4,-4,-4,-5,-6,-6,-7,-3,-3,-2' AND (SELECT COUNT(1) FROM JobPortal.Invitation WHERE UnitId = 990751) = 1 THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- a note with a line break and a tab is accepted
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S3, @JobId = @J1, @Message = N'Line one
	line two';
DECLARE @I3 int = (SELECT MAX(Result) FROM @R); DELETE FROM @R;
SET @Case = N'I1c a note with LF and tab is accepted';
SET @Ok = CASE WHEN @I3 > 0 THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + CONCAT(@I3, N''); END

-- I2 the limits with low parameters (the unit has sent 2: OP to S1 and to S3)
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S4, @JobId = @J7, @PerPosterMax = 2;        -- OP sent 2
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP2, @SeekerId = @S4, @JobId = @J7, @PerUnitMax = 2;         -- the unit sent 2
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP2, @SeekerId = @S1, @JobId = @J7, @PerPersonUnitMax = 1;   -- S1 got 1 from the unit
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OQ, @SeekerId = @S1, @JobId = @JQ, @PerPersonMax = 1;        -- S1 got 1 in all
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OQ, @SeekerId = @S1, @JobId = @JQ, @PerPersonMax = 2;        -- now allowed
SET @Case = N'I2 limits: per poster -9, per unit -9, per person per unit -11, per person received -12, then allowed under a higher limit';
SELECT @Got = STRING_AGG(CASE WHEN Result > 0 THEN N'id' ELSE CONCAT(Result, N'') END, N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
DECLARE @IQ int = (SELECT MAX(Result) FROM @R); DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-9,-9,-11,-12,id' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I3 Not Interested: another person's -1; with the block: Status 2, the notice read, the block row; again -8; the unit no longer reaches S1 (profile, form and
-- invite -1); a Poster -2. OQ's invitation of S1 stays answerable.
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 2, @AccountId = @S3, @Id = @I1, @BlockEmployer = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 2, @AccountId = @OP, @Id = @I1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 2, @AccountId = @S1, @Id = @I1, @BlockEmployer = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 2, @AccountId = @S1, @Id = @I1, @BlockEmployer = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @OP2, @Id = @S1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 4, @AccountId = @OP2, @SeekerId = @S1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP2, @SeekerId = @S1, @JobId = @J8;
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|',
                     (SELECT CONCAT(Status, N':', CASE WHEN AnsweredAt IS NOT NULL THEN N'answered' END) FROM JobPortal.Invitation WHERE Id = @I1), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @S1 AND Kind = 10 AND JobId = @J1 AND ReadAt IS NOT NULL), N'|',
                     (SELECT CONCAT(UnitKind, N':', UnitId, N':', UnitName) FROM JobPortal.InvitationBlock WHERE SeekerAccountId = @S1), N'|',
                     (SELECT COUNT(1) FROM JobPortal.fn_TalentReach(@OQ, NULL, NULL) WHERE AccountId = @S1)) FROM @R; DELETE FROM @R;
SET @Case = N'I3 Not Interested: other person -1, a Poster -2, done with the block, again -8; the blocked unit: profile, form, invite -1; another unit still reaches S1';
SET @Ok = CASE WHEN @Got = N'-1,-2,1,-8,-1,-1,-1|2:answered|1|3:990751:JP7 I Org|1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- Not Interested without a block: no block row; the unit still reaches; a new invitation to the same job is -7 (one per job and person, ever)
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 2, @AccountId = @S3, @Id = @I3, @BlockEmployer = 0;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S3, @JobId = @J1;
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|', (SELECT COUNT(1) FROM JobPortal.InvitationBlock WHERE SeekerAccountId = @S3)) FROM @R; DELETE FROM @R;
SET @Case = N'I3b Not Interested without the block: no block; inviting again to the same job -7';
SET @Ok = CASE WHEN @Got = N'1,-7|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I4 withdraw: invite S4 to J7 and J8; another unit -1; a colleague withdraws J7 (the unread notice deleted); again -8; the seeker's decline -1; J8's notice
-- read first, then withdrawn: the read notice stays; invite again -7; an answered invitation cannot be withdrawn (-8); a Job Seeker -2
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S4, @JobId = @J7;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S4, @JobId = @J8;
DECLARE @I7 int = (SELECT Result FROM @R WHERE Seq = (SELECT MIN(Seq) FROM @R)), @I8 int = (SELECT Result FROM @R WHERE Seq = (SELECT MAX(Seq) FROM @R)); DELETE FROM @R;
UPDATE JobPortal.Notice SET ReadAt = @Now WHERE AccountId = @S4 AND Kind = 10 AND JobId = @J8;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 3, @AccountId = @OQ, @Id = @I7;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 3, @AccountId = @OP2, @Id = @I7;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 3, @AccountId = @OP2, @Id = @I7;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 2, @AccountId = @S4, @Id = @I7;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 3, @AccountId = @OP, @Id = @I8;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S4, @JobId = @J7;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 3, @AccountId = @OP, @Id = @I3;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 3, @AccountId = @S4, @Id = @I8;
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|',
                     (SELECT CONCAT(Status, N':', CASE WHEN WithdrawnBy = @OP2 AND WithdrawnAt IS NOT NULL THEN N'by colleague' END) FROM JobPortal.Invitation WHERE Id = @I7), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @S4 AND Kind = 10 AND JobId = @J7), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @S4 AND Kind = 10 AND JobId = @J8)) FROM @R; DELETE FROM @R;
SET @Case = N'I4 withdraw: other unit -1, a colleague 1, again -8, the seeker -1; unread notice deleted, read one kept; invite again -7; answered -8; Job Seeker -2';
SET @Ok = CASE WHEN @Got = N'-1,1,-8,-1,1,-7,-8,-2|3:by colleague|0|1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I4b an applied invitation cannot be withdrawn or declined (-8): S4 invited to J9, then applies
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @S4, @JobId = @J9;
DECLARE @I9 int = (SELECT MAX(Result) FROM @R); DELETE FROM @R;
INSERT INTO JobPortal.Application (JobId, AccountId, Status, IsNotQualified, ProfileSnapshot, AppliedAt, StatusChangedAt) VALUES (@J9, @S4, 1, 0, N'{}', @Now, @Now);
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 3, @AccountId = @OP, @Id = @I9;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 2, @AccountId = @S4, @Id = @I9;
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Case = N'I4b an invitation the person applied to: withdraw -8, decline -8';
SET @Ok = CASE WHEN @Got = N'-8,-8' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I7 (effect) My Invitations marks the person's kind-10 notices read; a Poster -2
PRINT N'(I7 output of My Invitations follows)';
EXEC JobPortal.usp_Invitation_Manage @ActionId = 6, @AccountId = @S1, @PendingOnly = 0;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 6, @AccountId = @OP;
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N','), N'|', (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @S1 AND Kind = 10 AND ReadAt IS NULL)) FROM @R; DELETE FROM @R;
SET @Case = N'I7 My Invitations marks every kind-10 notice of the person read; a Poster -2';
SET @Ok = CASE WHEN @Got = N'-2|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I8 unblock: the block of S1 removed (1), again -1, a Poster -2; the unit reaches S1 again
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 8, @AccountId = @S1, @EmployerKind = 3, @EmployerId = 990751;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 8, @AccountId = @S1, @EmployerKind = 3, @EmployerId = 990751;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 8, @AccountId = @OP, @EmployerKind = 3, @EmployerId = 990751;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 7, @AccountId = @OP;
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|', (SELECT COUNT(1) FROM JobPortal.fn_TalentReach(@OP, NULL, NULL) WHERE AccountId = @S1)) FROM @R; DELETE FROM @R;
SET @Case = N'I8 unblock 1, again -1; a Poster -2 on unblock and Blocked Employers; the unit reaches the person again';
SET @Ok = CASE WHEN @Got = N'1,-1,-2,-2|1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I10 the cascade: S4 with a block and a TalentView row; its notices deleted first (Notice does not cascade), then the account: its invitations, blocks and views
-- go with it; then the poster-side clean-up order (kind-10 notices of the jobs, TalentView of the posters, invitations of the posters, jobs, accounts) works
INSERT INTO JobPortal.InvitationBlock (SeekerAccountId, UnitKind, UnitId, UnitName, BlockedAt) VALUES (@S4, 3, 990753, N'JP7 I Other', @Now);
INSERT INTO JobPortal.TalentView (PosterAccountId, SeekerAccountId, FirstViewedAt, LastViewedAt, ViewCount) VALUES (@OP, @S4, @Now, @Now, 1);
DELETE FROM JobPortal.Notice WHERE AccountId = @S4;
DELETE FROM JobPortal.Application WHERE AccountId = @S4;
DELETE FROM JobPortal.Account WHERE Id = @S4;
SET @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.Invitation WHERE SeekerAccountId = @S4), N'|', (SELECT COUNT(1) FROM JobPortal.InvitationBlock WHERE SeekerAccountId = @S4), N'|',
                  (SELECT COUNT(1) FROM JobPortal.TalentView WHERE SeekerAccountId = @S4));
DECLARE @Posters TABLE (Id int PRIMARY KEY);
INSERT INTO @Posters (Id) VALUES (@OP), (@OP2), (@OQ);
DELETE FROM JobPortal.Notice WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N'JP7 I J%') OR AccountId IN (@S1, @S2, @S3);
DELETE FROM JobPortal.TalentView WHERE PosterAccountId IN (SELECT Id FROM @Posters);
DELETE FROM JobPortal.Invitation WHERE InvitedBy IN (SELECT Id FROM @Posters) OR WithdrawnBy IN (SELECT Id FROM @Posters);
DELETE FROM JobPortal.Application WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N'JP7 I J%');
DELETE FROM JobPortal.ExternalApply WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N'JP7 I J%');
DELETE FROM JobPortal.JobAudience WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N'JP7 I J%');
DELETE FROM JobPortal.Job WHERE Title LIKE N'JP7 I J%';
DELETE FROM JobPortal.Account WHERE Id IN (@OP, @OP2, @OQ, @S1, @S2, @S3);
SET @Got = CONCAT(@Got, N'|', (SELECT COUNT(1) FROM JobPortal.Account WHERE Email LIKE N'jp7-i-%@example.invalid'));
SET @Case = N'I10 deleting a person removes its invitations, blocks and views; the poster-side clean-up order removes every row';
SET @Ok = CASE WHEN @Got = N'0|0|0|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

ROLLBACK TRANSACTION;

-- I9 an unknown ActionId: THROW 50001 (outside the transaction, which the error would doom)
SET @Got = NULL;
BEGIN TRY
    EXEC JobPortal.usp_Invitation_Manage @ActionId = 9, @AccountId = -1;
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Case = N'I9 unknown ActionId 9: THROW 50001';
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
IF @Fail > 0 THROW 50000, N'db-test-752-invitation failed.', 1;
