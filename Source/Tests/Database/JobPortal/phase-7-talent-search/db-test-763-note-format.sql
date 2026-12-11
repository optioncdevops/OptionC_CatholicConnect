-- Database test of script 763 (Job Portal JP7: the note of JobPortal.usp_Invitation_Manage 1 refuses the format characters, security review finding 7).
-- Cases F1 to F3 of .claude/phases/JobPortal/phase-7-talent-search/TEST.md. The note is checked before the person, the job and the limits, so a refused note
-- answers -3 and an accepted one goes on to the person check (an unknown person: -1). One fictional Poster (e-mail at example.invalid, organization 990881)
-- inside one transaction that is rolled back at the end.
-- Run: sqlcmd -C -I -b -i db-test-763-note-format.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max), @Note nvarchar(max), @Cp int;
DECLARE @R TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Result int);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp7-f-op@example.invalid', 3, 990881, N'Fay', N'PosterF', 2, 4, 990881, N'JP7 Org F', 1, 1, SYSUTCDATETIME());
DECLARE @OP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-f-op@example.invalid');

-- F1 every BMP format character (Unicode category Cf as .NET 10 reports it) but U+200D, inside a note, answers -3 (one call each)
DECLARE @Cf TABLE (Cp int NOT NULL PRIMARY KEY);
INSERT INTO @Cf (Cp)
SELECT v.Cp FROM (VALUES (0x00AD), (0x0600), (0x0601), (0x0602), (0x0603), (0x0604), (0x0605), (0x061C), (0x06DD), (0x070F), (0x0890), (0x0891), (0x08E2),
                         (0x180E), (0x200B), (0x200C), (0x200E), (0x200F), (0x202A), (0x202B), (0x202C), (0x202D), (0x202E), (0x2060), (0x2061), (0x2062),
                         (0x2063), (0x2064), (0x2066), (0x2067), (0x2068), (0x2069), (0x206A), (0x206B), (0x206C), (0x206D), (0x206E), (0x206F), (0xFEFF),
                         (0xFFF9), (0xFFFA), (0xFFFB)) AS v (Cp);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT Cp FROM @Cf ORDER BY Cp;
OPEN c;
FETCH NEXT FROM c INTO @Cp;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @Note = N'Hello ' + NCHAR(@Cp) + N' there';
    INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = -5, @JobId = -5, @Message = @Note;
    FETCH NEXT FROM c INTO @Cp;
END
CLOSE c;
DEALLOCATE c;
SET @Got = CONCAT((SELECT COUNT(1) FROM @R WHERE Result = -3), N'/', (SELECT COUNT(1) FROM @Cf)); DELETE FROM @R;
SET @Case = N'F1 every BMP format character but U+200D is refused -3 (42 characters)';
SET @Ok = CASE WHEN @Got = N'42/42' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- F2 the zero width joiner U+200D (an emoji sequence), an emoji (a surrogate pair), accented letters, tab, LF and CR pass the note check (-1: the unknown person)
SET @Note = N'Family ' + NCHAR(0xD83D) + NCHAR(0xDC68) + NCHAR(0x200D) + NCHAR(0xD83D) + NCHAR(0xDC69) + N' welcome';
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = -5, @JobId = -5, @Message = @Note;
SET @Note = N'Caf' + NCHAR(0x00E9) + NCHAR(9) + N'line' + NCHAR(13) + NCHAR(10) + N'two';
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = -5, @JobId = -5, @Message = @Note;
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Case = N'F2 U+200D, an emoji, accented letters, tab, LF and CR pass the note check';
SET @Ok = CASE WHEN @Got = N'-1,-1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- F3 the control characters are still refused (717 / 752): U+0000, U+0007 (bell), U+001B (escape)
SET @Note = N'a' + NCHAR(0) + N'b';
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = -5, @JobId = -5, @Message = @Note;
SET @Note = N'a' + NCHAR(7) + N'b';
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = -5, @JobId = -5, @Message = @Note;
SET @Note = N'a' + NCHAR(27) + N'b';
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = -5, @JobId = -5, @Message = @Note;
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Case = N'F3 control characters are still refused -3';
SET @Ok = CASE WHEN @Got = N'-3,-3,-3' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

ROLLBACK TRANSACTION;

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
IF @Fail > 0 THROW 50000, N'db-test-763-note-format failed.', 1;
