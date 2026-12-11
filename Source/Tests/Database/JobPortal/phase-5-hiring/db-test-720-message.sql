-- Database test of script 720 (Job Portal JP5: JobPortal.usp_ApplicationMessage_Manage).
-- Since 726 (the procedure re-created) also M12 (IsNew of the thread; the account row lock of the send is proven by the two-session test R6,
-- db-test-720-race-session-a/-b.sql). Cases M1 to M12 of .claude/phases/JobPortal/phase-5-hiring/TEST.md. Fictional rows (e-mails at example.invalid, titles "JP5 ...", organization ids 990521 to
-- 990523) inside one transaction that is rolled back at the end. The thread (ActionId 2) returns three result sets, which INSERT ... EXEC cannot capture: it is run
-- and printed, and its effects (ReadAt of the messages and of the kind-4 notices) are checked.
-- Run: sqlcmd -C -I -b -i db-test-720-message.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int);
DECLARE @RR TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int, ResumeRecorded bit);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp5-m-pa1@example.invalid', 3, 990531, N'Ann', N'PosterA', 3, 4, 990521, N'JP5 Org A', 1, 1, @Now),
       (N'jp5-m-pa2@example.invalid', 3, 990532, N'Ben', N'PosterA', 3, 4, 990521, N'JP5 Org A', 1, 1, @Now),
       (N'jp5-m-pb@example.invalid', 3, 990533, N'Cid', N'PosterB', 3, 4, 990522, N'JP5 Org B', 1, 1, @Now),
       (N'jp5-m-s1@example.invalid', 3, 990534, N'Dora', N'Seeker', 3, 1, 990523, N'JP5 Seekers', 1, 1, @Now),
       (N'jp5-m-s2@example.invalid', 3, 990535, N'Eve', N'Other', 3, 1, 990523, N'JP5 Seekers', 1, 1, @Now);
DECLARE @PA1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-m-pa1@example.invalid'), @PA2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-m-pa2@example.invalid'),
        @PB int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-m-pb@example.invalid'), @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-m-s1@example.invalid'),
        @S2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-m-s2@example.invalid');
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990521, 3, 990521, N'JP5 Org A', N'JP5 M J1', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 1, NULL, 2, 2, 1, @PA1);
DECLARE @J1 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @PA1 AND Title = N'JP5 M J1');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@J1, 0, 0);
INSERT INTO @RR EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @S1, @JobId = @J1, @CoverLetter = N'x';
INSERT INTO @RR EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @S2, @JobId = @J1, @CoverLetter = N'y';
DECLARE @App1 int = (SELECT Id FROM JobPortal.Application WHERE JobId = @J1 AND AccountId = @S1), @App2 int = (SELECT Id FROM JobPortal.Application WHERE JobId = @J1 AND AccountId = @S2);
DELETE FROM @RR;

-- M1 not a current seeker or poster: -2
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = -1, @Id = @App1, @Body = N'x';
SET @Case = N'M1 unknown account -2';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- M2 the body rules: NULL, blanks, 2,001 characters, NCHAR(0), NCHAR(7): -3; nothing stored
DECLARE @B1 nvarchar(max) = REPLICATE(N'b', 2001), @B2 nvarchar(20) = N'a' + NCHAR(0) + N'b', @B3 nvarchar(20) = N'a' + NCHAR(7) + N'b';
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Body = NULL;
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Body = N'   ';
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Body = @B1;
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Body = @B2;
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @S1, @Id = @App1, @Body = @B3;
SET @Case = N'M2 body refusals -3 x5';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-3,-3,-3,-3,-3' AND NOT EXISTS (SELECT 1 FROM JobPortal.ApplicationMessage WHERE ApplicationId = @App1) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- M3 out of reach: another unit's poster and another seeker -1
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PB, @Id = @App1, @Body = N'x';
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @S2, @Id = @App1, @Body = N'x';
SET @Case = N'M3 another unit and another seeker -1';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-1,-1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- M4 two posters of the unit write: side 1, trimmed body, the seeker's kind-4 notice coalesced to Count 2
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Body = N'  Hello Dora  ';
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA2, @Id = @App1, @Body = N'Second line';
SET @Case = N'M4 employer messages: ids, side 1, trimmed, one unread kind-4 notice of the seeker with Count 2';
SELECT @Got = CONCAT(MIN(CASE WHEN Result > 0 THEN 1 ELSE 0 END), N'|', (SELECT Body FROM JobPortal.ApplicationMessage WHERE Id = MIN(Result)), N'|',
                     (SELECT STRING_AGG(CONCAT(SenderSide, N''), N',') FROM JobPortal.ApplicationMessage WHERE ApplicationId = @App1), N'|',
                     (SELECT STRING_AGG(CONCAT([Count], N''), N',') FROM JobPortal.Notice WHERE AccountId = @S1 AND Kind = 4 AND ApplicationId = @App1 AND ReadAt IS NULL)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'1|Hello Dora|1,1|2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- M5 the seeker writes three in a row: side 2, kind-4 notices of both posters of the unit (Count 3), none for unit B; the fourth -10; after an employer reply
-- the seeker may write again
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @S1, @Id = @App1, @Body = N'One';
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @S1, @Id = @App1, @Body = N'Two';
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @S1, @Id = @App1, @Body = N'Three';
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @S1, @Id = @App1, @Body = N'Four';
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Body = N'Reply';
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @S1, @Id = @App1, @Body = N'Thanks';
SET @Case = N'M5 seeker side 2, posters notified (Count 3, then 4), fourth in a row -10, after a reply 1';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(CASE WHEN Result > 0 THEN 1 ELSE Result END, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|',
                     (SELECT STRING_AGG(CONCAT(CASE AccountId WHEN @PA1 THEN N'pa1' WHEN @PA2 THEN N'pa2' ELSE N'x' END, N':', [Count]), N',') WITHIN GROUP (ORDER BY AccountId)
                      FROM JobPortal.Notice WHERE Kind = 4 AND ApplicationId = @App1 AND AccountId <> @S1 AND ReadAt IS NULL)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'1,1,1,-10,1,1|pa1:4,pa2:4' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- M6 the per-application rate: PA1 has 2 on App1 in the window; with @PerApplicationMax 4 the third and fourth pass, the fifth is -9
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Body = N'r3', @PerApplicationMax = 4;
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Body = N'r4', @PerApplicationMax = 4;
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Body = N'r5', @PerApplicationMax = 4;
SET @Case = N'M6 per-application rate -9';
SELECT @Got = STRING_AGG(CONCAT(CASE WHEN Result > 0 THEN 1 ELSE Result END, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'1,1,-9' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- M7 the per-account rate across applications: PA2 has 1 message (App1); with @PerAccountMax 2 one on App2 passes, the next on App2 is -9; messages older than
-- the window do not count (an old row moved back 61 minutes frees one)
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA2, @Id = @App2, @Body = N'a2', @PerAccountMax = 2;
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA2, @Id = @App2, @Body = N'b2', @PerAccountMax = 2;
UPDATE JobPortal.ApplicationMessage SET SentAt = DATEADD(MINUTE, -61, SentAt) WHERE SenderAccountId = @PA2 AND ApplicationId = @App1;
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA2, @Id = @App2, @Body = N'c2', @PerAccountMax = 2;
SET @Case = N'M7 per-account rate -9, the window slides';
SELECT @Got = STRING_AGG(CONCAT(CASE WHEN Result > 0 THEN 1 ELSE Result END, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'1,-9,1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- M8 the seeker opens the thread: the employer messages read, the seeker's kind-4 notice read; the seeker's own messages and the posters' notices unread
PRINT N'-- M8 thread of App1 for the seeker, page 1 of 3 (the employer as the hiring name)';
EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 2, @AccountId = @S1, @Id = @App1, @PageNumber = 1, @PageSize = 3;
SET @Case = N'M8 seeker read marks the employer messages and the seeker notice read only';
SET @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.ApplicationMessage WHERE ApplicationId = @App1 AND SenderSide = 1 AND ReadAt IS NULL), N'|',
                  (SELECT COUNT(1) FROM JobPortal.ApplicationMessage WHERE ApplicationId = @App1 AND SenderSide = 2 AND ReadAt IS NULL), N'|',
                  (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @S1 AND Kind = 4 AND ReadAt IS NULL), N'|',
                  (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId IN (@PA1, @PA2) AND Kind = 4 AND ApplicationId = @App1 AND ReadAt IS NULL));
SET @Ok = CASE WHEN @Got = N'0|4|0|2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- M9 a poster opens it: the applicant's messages read, that poster's notice read, the colleague's notice still unread; another unit's poster: Result -1, no mark
PRINT N'-- M9 thread of App1 for the unit B poster (expected Result -1, no rows, total 0)';
EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 2, @AccountId = @PB, @Id = @App1, @PageNumber = 1, @PageSize = 20;
SET @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.ApplicationMessage WHERE ApplicationId = @App1 AND SenderSide = 2 AND ReadAt IS NULL), N'');
PRINT N'-- M9 thread of App1 for poster A1 (colleague names, the applicant by its name)';
EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App1, @PageNumber = 1, @PageSize = 20;
SET @Case = N'M9 poster read: applicant messages read, own notice read, colleague notice unread; unit B no mark';
SET @Got = CONCAT(@Got, N'|', (SELECT COUNT(1) FROM JobPortal.ApplicationMessage WHERE ApplicationId = @App1 AND SenderSide = 2 AND ReadAt IS NULL), N'|',
                  (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @PA1 AND Kind = 4 AND ApplicationId = @App1 AND ReadAt IS NULL), N'|',
                  (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @PA2 AND Kind = 4 AND ApplicationId = @App1 AND ReadAt IS NULL));
SET @Ok = CASE WHEN @Got = N'4|0|0|1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- M12 (726) IsNew: a colleague writes, the seeker opens the thread: the printed page shows IsNew 1 on that message only (it was unread before the open; the
-- seeker's own "Thanks" IsNew 0 and IsRead 1, read by poster A1 in M9); a second open shows IsNew 0 everywhere. The page is printed (read in TEST.md); the
-- check below proves the mark happened in the first open
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA2, @Id = @App1, @Body = N'New one';
DECLARE @NewMsg int = (SELECT MAX(Result) FROM @R); DELETE FROM @R;
PRINT N'-- M12 thread of App1 for the seeker, first open after "New one" (IsNew 1 on "New one" only)';
EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 2, @AccountId = @S1, @Id = @App1, @PageNumber = 1, @PageSize = 3;
SET @Got = CONCAT(CASE WHEN (SELECT ReadAt FROM JobPortal.ApplicationMessage WHERE Id = @NewMsg) IS NULL THEN N'unread' ELSE N'read' END, N'');
PRINT N'-- M12 thread of App1 for the seeker, second open (IsNew 0 everywhere)';
EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 2, @AccountId = @S1, @Id = @App1, @PageNumber = 1, @PageSize = 3;
SET @Case = N'M12 the new message is marked read by the first open (IsNew printed above)';
SET @Ok = CASE WHEN @NewMsg > 0 AND @Got = N'read' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- M10 after a withdraw the thread is closed both ways (-6) and still readable
INSERT INTO @RR EXEC JobPortal.usp_Application_Manage @ActionId = 2, @AccountId = @S1, @Id = @App1;
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @S1, @Id = @App1, @Body = N'After';
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App1, @Body = N'After';
PRINT N'-- M10 thread of the withdrawn App1 for the seeker (readable)';
EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 2, @AccountId = @S1, @Id = @App1, @PageNumber = 2, @PageSize = 5;
SET @Case = N'M10 withdrawn: -6 both sides';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-6,-6' AND (SELECT MIN(Result) FROM @RR) = 1 THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- M11 an unknown ActionId THROWs 50001
SET @Case = N'M11 unknown ActionId THROW 50001';
BEGIN TRY
    EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 3, @AccountId = @PA1;
    SET @Got = N'no error';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
