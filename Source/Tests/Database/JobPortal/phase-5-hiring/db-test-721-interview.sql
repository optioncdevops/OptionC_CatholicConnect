-- Database test of scripts 721 and 723 (Job Portal JP5: JobPortal.usp_Interview_Manage; the seeker's reads of usp_Application_Manage 4 and 5).
-- Cases I1 to I12 of .claude/phases/JobPortal/phase-5-hiring/TEST.md. Fictional rows (e-mails at example.invalid, titles "JP5 ...", organization ids 990541 to
-- 990543) inside one transaction that is rolled back at the end. The seeker's reads return several result sets: they are run and printed (read in TEST.md).
-- The races (accept against accept, accept against cancel, two proposals) are db-test-721-race-session-a.sql / -b.sql.
-- Run: sqlcmd -C -I -b -i db-test-721-interview.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int);
DECLARE @RR TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int, ResumeRecorded bit);
DECLARE @In3 datetime2(0) = DATEADD(DAY, 3, @Now);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp5-i-pa1@example.invalid', 3, 990551, N'Ann', N'PosterA', 3, 4, 990541, N'JP5 Org A', 1, 1, @Now),
       (N'jp5-i-pa2@example.invalid', 3, 990552, N'Ben', N'PosterA', 3, 4, 990541, N'JP5 Org A', 1, 1, @Now),
       (N'jp5-i-pb@example.invalid', 3, 990553, N'Cid', N'PosterB', 3, 4, 990542, N'JP5 Org B', 1, 1, @Now),
       (N'jp5-i-s1@example.invalid', 3, 990554, N'Dora', N'Seeker', 3, 1, 990543, N'JP5 Seekers', 1, 1, @Now),
       (N'jp5-i-s2@example.invalid', 3, 990555, N'Eve', N'Other', 3, 1, 990543, N'JP5 Seekers', 1, 1, @Now);
DECLARE @PA1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-i-pa1@example.invalid'), @PA2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-i-pa2@example.invalid'),
        @PB int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-i-pb@example.invalid'), @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-i-s1@example.invalid'),
        @S2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-i-s2@example.invalid');
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990541, 3, 990541, N'JP5 Org A', N'JP5 I J1', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 1, NULL, 2, 2, 1, @PA1);
DECLARE @J1 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @PA1 AND Title = N'JP5 I J1');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@J1, 0, 0);
INSERT INTO @RR EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @S1, @JobId = @J1, @CoverLetter = N'x';
INSERT INTO @RR EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @S2, @JobId = @J1, @CoverLetter = N'y';
DECLARE @App1 int = (SELECT Id FROM JobPortal.Application WHERE JobId = @J1 AND AccountId = @S1), @App2 int = (SELECT Id FROM JobPortal.Application WHERE JobId = @J1 AND AccountId = @S2);
DELETE FROM @RR;

-- I1 the roles: a seeker cannot propose or cancel, a poster cannot answer: -2
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @S1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 3, @Location = N'Call';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 3, @AccountId = @S1, @Id = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 2, @AccountId = @PA1, @Id = 1, @Answer = 2;
SET @Case = N'I1 roles -2 x3';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-2,-2,-2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I2 the value rules: 30 minutes ahead, 181 days ahead, no time zone, 65 characters of time zone, 10 and 481 minutes, mode 4, mode 1 without a place, mode 2 with
-- http, with a space, with a tab, without a link, a 301-character place, a note with NCHAR(2): -3 each
DECLARE @Soon datetime2(0) = DATEADD(MINUTE, 30, @Now), @Far datetime2(0) = DATEADD(DAY, 181, @Now), @Tz65 varchar(100) = REPLICATE('z', 65),
        @Tab nvarchar(50) = N'https://example.invalid/a' + NCHAR(9) + N'b', @P301 nvarchar(max) = REPLICATE(N'p', 301), @NoteC nvarchar(20) = N'a' + NCHAR(2);
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @Soon, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 3, @Location = N'Call';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @Far, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 3, @Location = N'Call';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = ' ', @DurationMinutes = 30, @Mode = 3, @Location = N'Call';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = @Tz65, @DurationMinutes = 30, @Mode = 3, @Location = N'Call';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 10, @Mode = 3, @Location = N'Call';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 481, @Mode = 3, @Location = N'Call';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 4, @Location = N'Call';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 1, @MeetingLink = N'https://example.invalid/m';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 2, @MeetingLink = N'http://example.invalid/m';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 2, @MeetingLink = N'https://example.invalid/a b';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 2, @MeetingLink = @Tab;
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 2, @Location = N'Office';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 1, @Location = @P301;
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 3, @Location = N'Call', @Note = @NoteC;
SET @Case = N'I2 value refusals -3 x14';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = REPLACE(SPACE(13), N' ', N'-3,') + N'-3' AND NOT EXISTS (SELECT 1 FROM JobPortal.Interview WHERE ApplicationId = @App1) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I3 state: another unit -1; an Applied application -5 (only Shortlisted, README flow 4)
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PB, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 3, @Location = N'Call';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 3, @Location = N'Call';
SET @Case = N'I3 another unit -1, not Shortlisted -5';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-1,-5' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I4 shortlisted, a proposal online (a place sent with mode 2 is not stored): the id, status 1, the seeker's kind-5 notice with the interview; a second -7
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App1, @ExpectedStatus = 1, @Status = 2;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'Europe/Rome', @DurationMinutes = 45, @Mode = 2,
                                                            @MeetingLink = N' https://example.invalid/meet ', @Location = N'ignored', @Note = N'Bring your papers';
DECLARE @I1 int = (SELECT MAX(Result) FROM @R);
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA2, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 3, @Location = N'Call';
SET @Case = N'I4 propose: id, link trimmed, place not stored, kind-5 notice; second proposal -7';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(CASE WHEN Result > 0 THEN 1 ELSE Result END, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|',
                     (SELECT CONCAT(Status, N':', MeetingLink, N':', ISNULL(Location, N'null'), N':', TimeZoneId, N':', DurationMinutes, N':', CASE WHEN ProposedBy = @PA1 THEN N'pa1' END) FROM JobPortal.Interview WHERE Id = @I1), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @S1 AND Kind = 5 AND InterviewId = @I1 AND ApplicationId = @App1)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'1,-7|1:https://example.invalid/meet:null:Europe/Rome:45:pa1|1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I5 answers: another seeker -1; another time without a note -3; accept 1 (the kind-6 notice of both posters); a second accept -8; another time now -8
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 2, @AccountId = @S2, @Id = @I1, @Answer = 2;
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 2, @AccountId = @S1, @Id = @I1, @Answer = 3, @Note = N'  ';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 2, @AccountId = @S1, @Id = @I1, @Answer = 4;
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 2, @AccountId = @S1, @Id = @I1, @Answer = 2, @Note = N'ignored';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 2, @AccountId = @S1, @Id = @I1, @Answer = 2;
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 2, @AccountId = @S1, @Id = @I1, @Answer = 3, @Note = N'Later please';
SET @Case = N'I5 answer: -1, -3, -3, accept 1 (kind-6 notices to both posters), -8, -8';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|',
                     (SELECT CONCAT(Status, N':', ISNULL(AnswerNote, N'null'), N':', CASE WHEN AnsweredAt IS NULL THEN N'null' ELSE N'set' END) FROM JobPortal.Interview WHERE Id = @I1), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE Kind = 6 AND InterviewId = @I1 AND AccountId IN (@PA1, @PA2)), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE Kind = 6 AND InterviewId = @I1 AND AccountId = @PB)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-1,-3,-3,1,-8,-8|2:null:set|2|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I6 cancel: another unit -1; a colleague cancels the accepted interview with a note: 1 (status 4, CancelledBy, CancelNote, the seeker's kind-8 notice); again -8
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 3, @AccountId = @PB, @Id = @I1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 3, @AccountId = @PA2, @Id = @I1, @Note = N'The room is taken';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 3, @AccountId = @PA1, @Id = @I1;
SET @Case = N'I6 cancel: -1, 1 with note and kind-8 notice, -8';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|',
                     (SELECT CONCAT(Status, N':', CancelNote, N':', CASE WHEN CancelledBy = @PA2 THEN N'pa2' END) FROM JobPortal.Interview WHERE Id = @I1), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE Kind = 8 AND InterviewId = @I1 AND AccountId = @S1)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-1,1,-8|4:The room is taken:pa2|1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I7 propose again, the seeker asks for another time (kind-7 notices), the poster proposes again (the old rows stay listed)
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 1, @Location = N'Parish office';
DECLARE @I2 int = (SELECT MAX(Result) FROM @R);
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 2, @AccountId = @S1, @Id = @I2, @Answer = 3, @Note = N' Mornings suit me ';
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 3, @Location = N'We call you';
DECLARE @I3 int = (SELECT MAX(Result) FROM @R);
SET @Case = N'I7 another time asked (note trimmed, kind-7 to both posters), proposed again; three rows';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(CASE WHEN Result > 0 THEN 1 ELSE Result END, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|',
                     (SELECT CONCAT(Status, N':', AnswerNote) FROM JobPortal.Interview WHERE Id = @I2), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE Kind = 7 AND InterviewId = @I2), N'|',
                     (SELECT STRING_AGG(CONCAT(Status, N''), N',') WITHIN GROUP (ORDER BY Id) FROM JobPortal.Interview WHERE ApplicationId = @App1)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'1,1,1|3:Mornings suit me|2|4,3,1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I8 a proposal whose start has passed can no longer be answered or cancelled: -8, -8
UPDATE JobPortal.Interview SET StartsAt = DATEADD(MINUTE, -5, @Now) WHERE Id = @I3;
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 2, @AccountId = @S1, @Id = @I3, @Answer = 2;
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 3, @AccountId = @PA1, @Id = @I3;
SET @Case = N'I8 past proposal -8 x2';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-8,-8' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I9 the interview limit (the API passes @InterviewsMax 20; 3 here): with the past proposal closed by hand, a fourth -11
UPDATE JobPortal.Interview SET Status = 4, CancelledBy = @PA1, CancelledAt = @Now WHERE Id = @I3;
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 3, @Location = N'Call', @InterviewsMax = 3;
SET @Case = N'I9 interview limit -11';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-11' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I10 a withdrawn application: propose -6 (App2 withdrawn by its seeker)
INSERT INTO @RR EXEC JobPortal.usp_Application_Manage @ActionId = 2, @AccountId = @S2, @Id = @App2;
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App2, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 3, @Location = N'Call';
SET @Case = N'I10 withdrawn -6';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-6' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- I11 (723) the seeker's reads: my application with UnreadMessages, CanMessage and the interviews (CanAnswer); My Applications with UnreadMessages and
-- HasProposedInterview. A proposal and an employer message are added first
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 3, @Location = N'Call', @InterviewsMax = 20;
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Body = N'See you soon';
DELETE FROM @R;
PRINT N'-- I11 my application App1 (UnreadMessages 1, CanMessage 1; four interviews, the last CanAnswer 1)';
EXEC JobPortal.usp_Application_Manage @ActionId = 4, @AccountId = @S1, @Id = @App1;
PRINT N'-- I11 My Applications of S1 (UnreadMessages 1, HasProposedInterview 1)';
EXEC JobPortal.usp_Application_Manage @ActionId = 5, @AccountId = @S1, @PageNumber = 1, @PageSize = 20;
SET @Pass += 1; PRINT N'PASS I11 the seeker reads run (result sets above, read in TEST.md)';

-- I12 an unknown ActionId THROWs 50001
SET @Case = N'I12 unknown ActionId THROW 50001';
BEGIN TRY
    EXEC JobPortal.usp_Interview_Manage @ActionId = 4, @AccountId = @PA1;
    SET @Got = N'no error';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
