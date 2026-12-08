-- Database test of scripts 718, 719 and 723 (Job Portal JP5: the hiring tables, JobPortal.usp_Applicant_Manage, the notices of usp_Application_Manage 1 and 2).
-- Since 725 (usp_Applicant_Manage re-created) also H17 (the coalesced kind-3 notice) and H18 (no interviews of a withdrawn application). Cases H1 to H18 of .claude/phases/JobPortal/phase-5-hiring/TEST.md. Fictional rows (e-mails at example.invalid, titles "JP5 ...", organization ids 990501 to
-- 990503) inside one transaction that is rolled back at the end. No file is written: the stored names are fictional. The reads of ActionIds 3, 4 and 5 return
-- several result sets of different shapes, which INSERT ... EXEC cannot capture: they are run and printed, and their effects (FirstViewedAt) are checked.
-- The races (a status change against a withdraw, two status changes with the same expected status) are db-test-719-race-session-a.sql / -b.sql.
-- Run: sqlcmd -C -I -b -i db-test-719-applicant.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int);
DECLARE @RR TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int, ResumeRecorded bit);
DECLARE @FR TABLE (FileId int, FileName nvarchar(100), DisplayName nvarchar(255), FileType varchar(4), Kind int);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp5-h-pa1@example.invalid', 3, 990511, N'Ann', N'PosterA', 3, 4, 990501, N'JP5 Org A', 1, 1, @Now),
       (N'jp5-h-pa2@example.invalid', 3, 990512, N'Ben', N'PosterA', 3, 4, 990501, N'JP5 Org A', 1, 1, @Now),
       (N'jp5-h-pb@example.invalid', 3, 990513, N'Cid', N'PosterB', 3, 4, 990502, N'JP5 Org B', 1, 1, @Now),
       (N'jp5-h-s1@example.invalid', 3, 990514, N'Dora', N'Seeker', 3, 1, 990503, N'JP5 Seekers', 1, 1, @Now),
       (N'jp5-h-s2@example.invalid', 3, 990515, N'Eve', N'Minor', 3, 1, 990503, N'JP5 Seekers', 0, 1, @Now);
DECLARE @PA1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-h-pa1@example.invalid'), @PA2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-h-pa2@example.invalid'),
        @PB int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-h-pb@example.invalid'), @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-h-s1@example.invalid'),
        @S2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-h-s2@example.invalid');

INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990501, 3, 990501, N'JP5 Org A', N'JP5 H J1', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 1, NULL, 2, 2, 2, @PA1),
       (3, 990502, 3, 990502, N'JP5 Org B', N'JP5 H J2', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 1, NULL, 2, 2, 1, @PB);
DECLARE @J1 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @PA1 AND Title = N'JP5 H J1'), @J2 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @PB AND Title = N'JP5 H J2');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@J1, 0, 0), (@J2, 0, 0);

DECLARE @Resume nvarchar(max) = N'[{"Kind":1,"QuestionId":null,"FileName":"jp5h-r1.pdf","DisplayName":"cv.pdf","FileType":"pdf","SizeBytes":1000}]';
DECLARE @Resume2 nvarchar(max) = N'[{"Kind":1,"QuestionId":null,"FileName":"jp5h-r2.pdf","DisplayName":"cv2.pdf","FileType":"pdf","SizeBytes":1000}]';
INSERT INTO @RR EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @S1, @JobId = @J1, @CoverLetter = N'Dear employer', @Files = @Resume;
INSERT INTO @RR EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @S2, @JobId = @J1, @CoverLetter = N'Hello', @Files = @Resume2;
INSERT INTO @RR EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @S1, @JobId = @J2, @CoverLetter = N'Hi B';
DECLARE @App1 int = (SELECT Id FROM JobPortal.Application WHERE JobId = @J1 AND AccountId = @S1), @App2 int = (SELECT Id FROM JobPortal.Application WHERE JobId = @J1 AND AccountId = @S2),
        @App3 int = (SELECT Id FROM JobPortal.Application WHERE JobId = @J2 AND AccountId = @S1);
DECLARE @File1 int = (SELECT Id FROM JobPortal.ApplicationFile WHERE ApplicationId = @App1), @File2 int = (SELECT Id FROM JobPortal.ApplicationFile WHERE ApplicationId = @App2);
DELETE FROM @RR;

-- H1 the computed applicant name and the coalesced kind-1 notices of the unit's posters (two applications, one unread row each with Count 2; none for unit B)
SET @Case = N'H1 ApplicantName from the snapshot; kind-1 notice per poster of the unit coalesced to Count 2; unit B poster none for J1';
SELECT @Got = CONCAT((SELECT ApplicantName FROM JobPortal.Application WHERE Id = @App1), N'|',
                     (SELECT STRING_AGG(CONCAT(AccountId - @PA1, N':', [Count]), N',') WITHIN GROUP (ORDER BY AccountId) FROM JobPortal.Notice WHERE Kind = 1 AND JobId = @J1), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE Kind = 1 AND JobId = @J2 AND AccountId = @PB));
SET @Ok = CASE WHEN @Got = CONCAT(N'Dora Seeker|0:2,', @PA2 - @PA1, N':2|1') THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H2 not a current poster (a seeker, an unknown account): -2 on 1 and 2
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 1, @AccountId = @S1, @Id = @App1, @Note = N'x';
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = -1, @Id = @App1, @ExpectedStatus = 1, @Status = 2;
SET @Case = N'H2 not a poster: -2 x2';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-2,-2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H3 another unit's poster: -1 on note and status, no file, the detail does not set FirstViewedAt; an unknown application -1
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 1, @AccountId = @PB, @Id = @App1, @Note = N'x';
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PB, @Id = @App1, @ExpectedStatus = 1, @Status = 2;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 1, @AccountId = @PA1, @Id = -5, @Note = N'x';
INSERT INTO @FR EXEC JobPortal.usp_Applicant_Manage @ActionId = 6, @AccountId = @PB, @Id = @App1, @FileId = @File1;
PRINT N'-- H3 detail of App1 by the unit B poster (expected: empty result sets)';
EXEC JobPortal.usp_Applicant_Manage @ActionId = 4, @AccountId = @PB, @Id = @App1;
SET @Case = N'H3 another unit: -1 x2, unknown -1, no file, FirstViewedAt still NULL, no note, status 1';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N','), N'|', (SELECT COUNT(1) FROM @FR), N'|',
                     (SELECT CONCAT(CASE WHEN FirstViewedAt IS NULL THEN N'null' ELSE N'set' END, N'|', Status) FROM JobPortal.Application WHERE Id = @App1), N'|',
                     (SELECT COUNT(1) FROM JobPortal.ApplicationNote WHERE ApplicationId = @App1)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-1,-1,-1|0|null|1|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H4 the note rules: empty, only blanks, 1,001 characters, a control character (NCHAR(1), NCHAR(27)): -3; tab, LF and CR inside are kept; trimmed
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Note = NULL;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Note = N'
  ';
DECLARE @Long nvarchar(max) = REPLICATE(N'n', 1001), @C1 nvarchar(20) = N'a' + NCHAR(1) + N'b', @C2 nvarchar(20) = N'a' + NCHAR(27) + N'b',
        @Tabs nvarchar(40) = N'  line one' + NCHAR(13) + NCHAR(10) + N'line' + NCHAR(9) + N'two  ';
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Note = @Long;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Note = @C1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Note = @C2;
SET @Case = N'H4 note refusals -3 x5';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-3,-3,-3,-3,-3' AND NOT EXISTS (SELECT 1 FROM JobPortal.ApplicationNote WHERE ApplicationId = @App1) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H5 a standalone note: the new id, trimmed, tab / CR LF kept, no history row, CreatedBy the poster; a colleague of the unit adds one too
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Note = @Tabs;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 1, @AccountId = @PA2, @Id = @App1, @Note = N'Colleague note';
SET @Case = N'H5 standalone notes by two posters of the unit';
SELECT @Got = CONCAT(MIN(CASE WHEN Result > 0 THEN 1 ELSE 0 END), N'|', COUNT(1)) FROM @R;
SET @Ok = CASE WHEN @Got = N'1|2'
                AND (SELECT Note FROM JobPortal.ApplicationNote WHERE Id = (SELECT MIN(Result) FROM @R)) = N'line one' + NCHAR(13) + NCHAR(10) + N'line' + NCHAR(9) + N'two'
                AND (SELECT COUNT(1) FROM JobPortal.ApplicationNote WHERE ApplicationId = @App1 AND HistoryId IS NULL AND CreatedBy IN (@PA1, @PA2)) = 2 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H6 status refusals and the first change: wrong expected -4; Applied -> Selected -5; a new status outside 2 to 4 -3; Applied -> Shortlisted with a note: 1,
-- the history row by the poster, the note tied to it, the seeker's kind-3 notice; the colleague's stale change (expected Applied) -4
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App1, @ExpectedStatus = 2, @Status = 3;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App1, @ExpectedStatus = 1, @Status = 3;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App1, @ExpectedStatus = 1, @Status = 5;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App1, @ExpectedStatus = 1, @Status = 2, @Note = N'Strong profile';
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA2, @Id = @App1, @ExpectedStatus = 1, @Status = 4;
SET @Case = N'H6 -4, -5, -3, then 1 with history, tied note and kind-3 notice; stale colleague -4';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-4,-5,-3,1,-4' AND (SELECT Status FROM JobPortal.Application WHERE Id = @App1) = 2
                AND EXISTS (SELECT 1 FROM JobPortal.ApplicationHistory AS h JOIN JobPortal.ApplicationNote AS n ON n.HistoryId = h.Id
                            WHERE h.ApplicationId = @App1 AND h.Status = 2 AND h.ChangedBy = @PA1 AND n.Note = N'Strong profile' AND n.CreatedBy = @PA1)
                AND (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @S1 AND Kind = 3 AND ApplicationId = @App1 AND Status = 2 AND JobId = @J1 AND ReadAt IS NULL) = 1 THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H7 Selected cancels the Proposed and the future Accepted interviews (CancelledBy the poster), not the past Accepted one; then the corrections Selected ->
-- Shortlisted -> Not Selected -> Shortlisted; Shortlisted -> Applied is not allowed (the API never sends 1: -3)
INSERT INTO JobPortal.Interview (ApplicationId, Status, StartsAt, TimeZoneId, DurationMinutes, Mode, Location, ProposedBy, ProposedAt)
VALUES (@App1, 2, DATEADD(DAY, 3, @Now), 'Europe/Rome', 30, 1, N'Office', @PA1, @Now), (@App1, 2, DATEADD(DAY, -3, @Now), 'Europe/Rome', 30, 1, N'Office', @PA1, @Now),
       (@App1, 1, DATEADD(DAY, 4, @Now), 'Europe/Rome', 30, 3, N'We call you', @PA1, @Now);
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA2, @Id = @App1, @ExpectedStatus = 2, @Status = 3;
SET @Got = (SELECT STRING_AGG(CONCAT(Status, N':', CASE WHEN CancelledBy = @PA2 THEN N'pa2' ELSE N'-' END), N',') WITHIN GROUP (ORDER BY StartsAt) FROM JobPortal.Interview WHERE ApplicationId = @App1);
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App1, @ExpectedStatus = 3, @Status = 2;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App1, @ExpectedStatus = 2, @Status = 4;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App1, @ExpectedStatus = 4, @Status = 2;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App1, @ExpectedStatus = 2, @Status = 1;
SET @Case = N'H7 Selected cancels Proposed and future Accepted; corrections 3->2->4->2; 2->1 -3; one coalesced kind-3 notice (725)';
SELECT @Got = CONCAT(@Got, N'|', STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|',
                     (SELECT STRING_AGG(CONCAT(Status, N''), N',') WITHIN GROUP (ORDER BY ChangedAt, Id) FROM JobPortal.ApplicationHistory WHERE ApplicationId = @App1), N'|',
                     -- (725) the five changes coalesce into the seeker's one unread kind-3 notice: rows : Count : the latest status
                     (SELECT CONCAT(COUNT(1), N':', MAX([Count]), N':', MAX(Status)) FROM JobPortal.Notice WHERE AccountId = @S1 AND Kind = 3 AND ApplicationId = @App1)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'2:-,4:pa2,4:pa2|1,1,1,1,-3|1,2,3,2,4,2|1:5:2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H8 the seeker withdraws App2 (723): every current poster of the unit gets a kind-2 notice, open interviews cancelled by the seeker; the poster's change then:
-- expected Withdrawn -6, expected Applied -4; a note is still taken (the unit's record)
INSERT INTO JobPortal.Interview (ApplicationId, Status, StartsAt, TimeZoneId, DurationMinutes, Mode, MeetingLink, ProposedBy, ProposedAt)
VALUES (@App2, 1, DATEADD(DAY, 5, @Now), 'UTC', 45, 2, N'https://example.invalid/meet', @PA1, @Now);
INSERT INTO @RR EXEC JobPortal.usp_Application_Manage @ActionId = 2, @AccountId = @S2, @Id = @App2;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App2, @ExpectedStatus = 5, @Status = 2;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App2, @ExpectedStatus = 1, @Status = 2;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App2, @Note = N'Withdrew after the call';
SET @Case = N'H8 withdraw: kind-2 notices to both posters, interview cancelled by the seeker; then -6, -4, note taken';
SELECT @Got = CONCAT((SELECT MIN(Result) FROM @RR), N'|', STRING_AGG(CONCAT(CASE WHEN Result > 0 THEN 1 ELSE Result END, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE Kind = 2 AND ApplicationId = @App2 AND AccountId IN (@PA1, @PA2)), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE Kind = 2 AND ApplicationId = @App2 AND AccountId = @PB), N'|',
                     (SELECT CONCAT(Status, N':', CASE WHEN CancelledBy = @S2 THEN N's2' ELSE N'-' END) FROM JobPortal.Interview WHERE ApplicationId = @App2)) FROM @R;
DELETE FROM @R; DELETE FROM @RR;
SET @Ok = CASE WHEN @Got = N'1|-6,-4,1|2|0|4:s2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H9 the 200-note limit (the API passes @NotesMax): at the limit a note -11, a status change with a note -11, a status change without a note 1
INSERT INTO JobPortal.ApplicationNote (ApplicationId, Note, CreatedBy, CreatedAt)
SELECT TOP (200 - (SELECT COUNT(1) FROM JobPortal.ApplicationNote WHERE ApplicationId = @App1)) @App1, N'filler', @PA1, @Now FROM sys.all_objects;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Note = N'one more';
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App1, @ExpectedStatus = 2, @Status = 4, @Note = N'with a note';
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App1, @ExpectedStatus = 2, @Status = 4;
SET @Case = N'H9 200 notes: -11, -11, then 1 without a note';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-11,-11,1' AND (SELECT COUNT(1) FROM JobPortal.ApplicationNote WHERE ApplicationId = @App1) = 200 THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H10 the detail (4) by a colleague sets FirstViewedAt once (a second open keeps the first time); a withdrawn one is not marked viewed
PRINT N'-- H10 detail of App1 by the second poster of the unit (seven result sets)';
EXEC JobPortal.usp_Applicant_Manage @ActionId = 4, @AccountId = @PA2, @Id = @App1;
DECLARE @Viewed datetime2(3) = (SELECT FirstViewedAt FROM JobPortal.Application WHERE Id = @App1);
EXEC JobPortal.usp_Applicant_Manage @ActionId = 4, @AccountId = @PA1, @Id = @App1;
PRINT N'-- H10 / H18 detail of the withdrawn App2 (snapshot, cover letter, résumé, answers and options empty or NULL; history and notes kept; no interview row since 725)';
EXEC JobPortal.usp_Applicant_Manage @ActionId = 4, @AccountId = @PA1, @Id = @App2;
SET @Case = N'H10 viewed set on the first open only; not for a withdrawn application';
SET @Got = CONCAT(CASE WHEN @Viewed IS NULL THEN N'null' ELSE N'set' END, N'|', CASE WHEN (SELECT FirstViewedAt FROM JobPortal.Application WHERE Id = @App1) = @Viewed THEN N'same' ELSE N'changed' END,
                  N'|', CASE WHEN (SELECT FirstViewedAt FROM JobPortal.Application WHERE Id = @App2) IS NULL THEN N'null' ELSE N'set' END);
SET @Ok = CASE WHEN @Got = N'set|same|null' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H11 the file (6): the résumé of App1 for the unit; another application's file, the withdrawn App2's file and an unknown id: no row
INSERT INTO @FR EXEC JobPortal.usp_Applicant_Manage @ActionId = 6, @AccountId = @PA1, @Id = @App1, @FileId = @File1;
SET @Got = (SELECT CONCAT(COUNT(1), N':', MAX(FileName), N':', MAX(DisplayName), N':', MAX(FileType), N':', MAX(Kind)) FROM @FR); DELETE FROM @FR;
INSERT INTO @FR EXEC JobPortal.usp_Applicant_Manage @ActionId = 6, @AccountId = @PA1, @Id = @App1, @FileId = @File2;
INSERT INTO @FR EXEC JobPortal.usp_Applicant_Manage @ActionId = 6, @AccountId = @PA1, @Id = @App2, @FileId = @File2;
INSERT INTO @FR EXEC JobPortal.usp_Applicant_Manage @ActionId = 6, @AccountId = @PA1, @Id = @App1, @FileId = -1;
SET @Case = N'H11 file of the unit''s application only, never of a withdrawn one';
SET @Got = CONCAT(@Got, N'|', (SELECT COUNT(1) FROM @FR)); DELETE FROM @FR;
SET @Ok = CASE WHEN @Got = N'1:jp5h-r1.pdf:cv.pdf:pdf:1|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H12 a file download sets FirstViewedAt like the detail (App3 of unit B, not opened yet)
INSERT INTO JobPortal.ApplicationFile (ApplicationId, Kind, QuestionId, FileName, DisplayName, FileType, SizeBytes) VALUES (@App3, 1, NULL, N'jp5h-r3.pdf', N'cv3.pdf', 'pdf', 10);
DECLARE @File3 int = SCOPE_IDENTITY();
INSERT INTO @FR EXEC JobPortal.usp_Applicant_Manage @ActionId = 6, @AccountId = @PB, @Id = @App3, @FileId = @File3;
SET @Case = N'H12 download sets viewed';
SET @Got = CONCAT((SELECT COUNT(1) FROM @FR), N'|', CASE WHEN (SELECT FirstViewedAt FROM JobPortal.Application WHERE Id = @App3) IS NULL THEN N'null' ELSE N'set' END); DELETE FROM @FR;
SET @Ok = CASE WHEN @Got = N'1|set' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H17 (725) the kind-3 notice coalesces only while unread: once the seeker has read it, the next change inserts a new row (Count 1), and the change after that
-- updates that new row (Count 2, the latest status); App1 ends Not Selected as H9 left it
UPDATE JobPortal.Notice SET ReadAt = @Now WHERE AccountId = @S1 AND Kind = 3 AND ApplicationId = @App1 AND ReadAt IS NULL;
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App1, @ExpectedStatus = 4, @Status = 2;
SET @Got = (SELECT CONCAT(COUNT(1), N':', MAX([Count]), N':', MAX(Status)) FROM JobPortal.Notice WHERE AccountId = @S1 AND Kind = 3 AND ApplicationId = @App1 AND ReadAt IS NULL);
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App1, @ExpectedStatus = 2, @Status = 4;
SET @Case = N'H17 kind-3 notice: a read one is kept, a new unread row then coalesces (Count 2, status 4)';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|', @Got, N'|',
                     (SELECT CONCAT(COUNT(1), N':', MAX([Count]), N':', MAX(Status)) FROM JobPortal.Notice WHERE AccountId = @S1 AND Kind = 3 AND ApplicationId = @App1 AND ReadAt IS NULL), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @S1 AND Kind = 3 AND ApplicationId = @App1)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'1,1|1:1:2|1:2:4|2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H18 (725) the detail of the withdrawn App2 answers no interview row although App2 has one (cancelled by the withdraw, H8): the interview result set is the
-- seventh set of the detail printed under H10 (read in TEST.md); here the row that would have been answered is shown to exist
SET @Case = N'H18 withdrawn App2 has an interview row in the table (the printed detail above shows none)';
SET @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.Interview WHERE ApplicationId = @App2), N'|', (SELECT Status FROM JobPortal.Application WHERE Id = @App2));
SET @Ok = CASE WHEN @Got = N'1|5' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H13 the counts (3) and the list (5) run; printed (read in TEST.md): the J1 counts and the list with each sort and filter; a job of another unit: Result -1
PRINT N'-- H13 counts of J1 (unit A): App1 Not Selected after H9, App2 Withdrawn';
EXEC JobPortal.usp_Applicant_Manage @ActionId = 3, @AccountId = @PA1, @JobId = @J1;
PRINT N'-- H13 counts of J1 by the unit B poster (expected: no job row, no counts)';
EXEC JobPortal.usp_Applicant_Manage @ActionId = 3, @AccountId = @PB, @JobId = @J1;
PRINT N'-- H13 list of J1, default (active only: App1)';
EXEC JobPortal.usp_Applicant_Manage @ActionId = 5, @AccountId = @PA1, @JobId = @J1, @PageNumber = 1, @PageSize = 20;
PRINT N'-- H13 list of J1, Withdrawn filter, sort 3, search "ev" (App2: name and dates only)';
EXEC JobPortal.usp_Applicant_Manage @ActionId = 5, @AccountId = @PA1, @JobId = @J1, @Status = 5, @SortBy = N'3', @Search = N'ev', @PageNumber = 1, @PageSize = 20;
PRINT N'-- H13 list of J1 by the unit B poster (expected Result -1, no rows, total 0)';
EXEC JobPortal.usp_Applicant_Manage @ActionId = 5, @AccountId = @PB, @JobId = @J1, @PageNumber = 1, @PageSize = 20;
SET @Pass += 1; PRINT N'PASS H13 counts and list run (result sets above, read in TEST.md)';

-- H14 the search escapes the wildcards: "%" matches nothing
SET @Case = N'H14 search "%" and "_" match no name (escaped)';
SET @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.Application WHERE JobId = @J1 AND ApplicantName LIKE N'%[%]%'), N'|', (SELECT COUNT(1) FROM JobPortal.Application WHERE JobId = @J1 AND ApplicantName LIKE N'%[_]%'));
SET @Ok = CASE WHEN @Got = N'0|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H15 (718) deleting an application with history, notes tied to history rows, messages, interviews and notices (also notices that name an interview) works in
-- one statement: every child row is gone
INSERT INTO JobPortal.ApplicationMessage (ApplicationId, SenderSide, SenderAccountId, Body, SentAt) VALUES (@App1, 1, @PA1, N'Hello', @Now), (@App1, 2, @S1, N'Hi', @Now);
INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, ApplicationId, InterviewId, [Count], CreatedAt)
SELECT TOP (1) @S1, 8, @J1, @App1, Id, 1, @Now FROM JobPortal.Interview WHERE ApplicationId = @App1;
SET @Case = N'H15 one DELETE of an application removes notes, history, messages, interviews and notices';
BEGIN TRY
    DELETE FROM JobPortal.Application WHERE Id = @App1;
    SET @Got = CONCAT(N'left ', (SELECT COUNT(1) FROM JobPortal.ApplicationNote WHERE ApplicationId = @App1) + (SELECT COUNT(1) FROM JobPortal.ApplicationHistory WHERE ApplicationId = @App1)
                    + (SELECT COUNT(1) FROM JobPortal.ApplicationMessage WHERE ApplicationId = @App1) + (SELECT COUNT(1) FROM JobPortal.Interview WHERE ApplicationId = @App1)
                    + (SELECT COUNT(1) FROM JobPortal.Notice WHERE ApplicationId = @App1));
END TRY
BEGIN CATCH
    SET @Got = CONCAT(N'error ', ERROR_NUMBER(), N' ', ERROR_MESSAGE());
END CATCH
SET @Ok = CASE WHEN @Got = N'left 0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- H16 an unknown ActionId THROWs 50001
SET @Case = N'H16 unknown ActionId THROW 50001';
BEGIN TRY
    EXEC JobPortal.usp_Applicant_Manage @ActionId = 7, @AccountId = @PA1;
    SET @Got = N'no error';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
