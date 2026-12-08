-- Database test of script 705 (Job Portal JP3: JobPortal.usp_Resume_Manage).
-- Cases R1 to R10 of .claude/phases/JobPortal/phase-3-seeker-profile/TEST.md. Fictional rows (e-mails at example.invalid, names "JP3 ...") inside one
-- transaction that is rolled back at the end. No file is written: the stored names are fictional (the API writes and removes the files, e2e-phase3.ps1).
-- Run: sqlcmd -C -I -b -i db-test-705-resume.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max), @i int;
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int, OldFileName nvarchar(100));
DECLARE @L TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Id int, Name nvarchar(100), FileType varchar(4), SizeBytes int, IsDefault bit, UploadedAt datetime2(3));
DECLARE @G TABLE (Id int, Name nvarchar(100), FileName nvarchar(100), FileType varchar(4));

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp3-r1@example.invalid', 3, 990321, N'JP3', N'Seeker', 3, 1, 990321, N'JP3 Organization', 1, 1, SYSUTCDATETIME()),
       (N'jp3-r2@example.invalid', 3, 990322, N'JP3', N'Other', 3, 1, 990321, N'JP3 Organization', 1, 1, SYSUTCDATETIME()),
       (N'jp3-r3@example.invalid', 3, 990323, N'JP3', N'Poster', 3, 3, 990321, N'JP3 Organization', 1, 1, SYSUTCDATETIME()),
       (N'jp3-r4@example.invalid', 3, 990324, N'JP3', N'Gone', 3, 1, 990321, N'JP3 Organization', 1, 0, SYSUTCDATETIME());
DECLARE @A1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-r1@example.invalid'),
        @A2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-r2@example.invalid'),
        @AP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-r3@example.invalid'),
        @AX int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-r4@example.invalid');

-- R1 five uploads: ids returned, the first is the default, the others are not
SET @i = 1;
WHILE @i <= 5
BEGIN
    DECLARE @Nm nvarchar(100) = CONCAT(N'JP3 CV ', @i), @Fn nvarchar(100) = CONCAT(N'jp3test', @i, N'.pdf');
    INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 1, @AccountId = @A1, @Name = @Nm, @FileName = @Fn, @FileType = 'pdf', @SizeBytes = 1000;
    SET @i += 1;
END
SET @Case = N'R1 five uploads: 5 new ids, only the first is the default';
SELECT @Got = CONCAT(COUNT(1), N' ids') FROM @R WHERE Result > 0;
SET @Ok = CASE WHEN @Got = N'5 ids' AND (SELECT Name FROM JobPortal.Resume WHERE AccountId = @A1 AND IsDefault = 1) = N'JP3 CV 1'
                AND (SELECT COUNT(1) FROM JobPortal.Resume WHERE AccountId = @A1) = 5 THEN 1 ELSE 0 END;
DECLARE @Id1 int = (SELECT Result FROM @R WHERE Seq = 1), @Id2 int = (SELECT Result FROM @R WHERE Seq = 2), @Id5 int = (SELECT Result FROM @R WHERE Seq = 5);
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R2 the sixth -5 and nothing written; the caller's transaction is still open (COMMIT of the own empty transaction, not ROLLBACK)
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 1, @AccountId = @A1, @Name = N'JP3 CV 6', @FileName = N'jp3test6.pdf', @FileType = 'pdf', @SizeBytes = 1000;
SET @Case = N'R2 sixth résumé -5, still 5, the outer transaction intact';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') FROM @R;
SET @Ok = CASE WHEN @Got = N'-5' AND (SELECT COUNT(1) FROM JobPortal.Resume WHERE AccountId = @A1) = 5 AND @@TRANCOUNT = 1 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R3 insert refusals -3: blank name, name 101, type 'exe', size 0, size 5,242,881, no stored name
DECLARE @N101 nvarchar(max) = REPLICATE(N'n', 101);
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 1, @AccountId = @A2, @Name = N'   ', @FileName = N'a.pdf', @FileType = 'pdf', @SizeBytes = 1;
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 1, @AccountId = @A2, @Name = @N101, @FileName = N'a.pdf', @FileType = 'pdf', @SizeBytes = 1;
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 1, @AccountId = @A2, @Name = N'x', @FileName = N'a.exe', @FileType = 'exe', @SizeBytes = 1;
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 1, @AccountId = @A2, @Name = N'x', @FileName = N'a.pdf', @FileType = 'pdf', @SizeBytes = 0;
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 1, @AccountId = @A2, @Name = N'x', @FileName = N'a.pdf', @FileType = 'pdf', @SizeBytes = 5242881;
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 1, @AccountId = @A2, @Name = N'x', @FileName = N'', @FileType = 'pdf', @SizeBytes = 1;
SET @Case = N'R3 insert: blank name, name 101, exe, 0 bytes, over 5 MB, no stored name: -3 x6';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-3,-3,-3,-3,-3,-3' AND NOT EXISTS (SELECT 1 FROM JobPortal.Resume WHERE AccountId = @A2) THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R4 not a current Job Seeker: Poster, inactive, unknown -> -2 on insert, rename, delete, set default; reads empty
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 1, @AccountId = @AP, @Name = N'x', @FileName = N'a.pdf', @FileType = 'pdf', @SizeBytes = 1;
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 2, @AccountId = @AX, @Id = @Id1, @Name = N'x';
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 3, @AccountId = -1, @Id = @Id1;
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 6, @AccountId = @AP, @Id = @Id1;
INSERT INTO @L (Id, Name, FileType, SizeBytes, IsDefault, UploadedAt) EXEC JobPortal.usp_Resume_Manage @ActionId = 5, @AccountId = @AP;
INSERT INTO @G (Id, Name, FileName, FileType) EXEC JobPortal.usp_Resume_Manage @ActionId = 4, @AccountId = @AX, @Id = @Id1;
SET @Case = N'R4 not a seeker: -2 x4, list and get empty';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-2,-2,-2,-2' AND NOT EXISTS (SELECT 1 FROM @L) AND NOT EXISTS (SELECT 1 FROM @G) THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R5 another account's résumé: -1 on rename, delete, set default; get returns no row; nothing changed
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 2, @AccountId = @A2, @Id = @Id2, @Name = N'Stolen';
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 3, @AccountId = @A2, @Id = @Id2;
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 6, @AccountId = @A2, @Id = @Id2;
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 2, @AccountId = @A1, @Id = 999999999, @Name = N'Unknown';
INSERT INTO @G (Id, Name, FileName, FileType) EXEC JobPortal.usp_Resume_Manage @ActionId = 4, @AccountId = @A2, @Id = @Id2;
SET @Case = N'R5 other account: -1 x3, unknown id -1, get empty, the résumé unchanged';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-1,-1,-1,-1' AND NOT EXISTS (SELECT 1 FROM @G) AND (SELECT Name FROM JobPortal.Resume WHERE Id = @Id2) = N'JP3 CV 2' THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R6 rename (trimmed); blank -3; 101 -3
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 2, @AccountId = @A1, @Id = @Id2, @Name = N'  Teaching CV  ';
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 2, @AccountId = @A1, @Id = @Id2, @Name = N'';
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 2, @AccountId = @A1, @Id = @Id2, @Name = @N101;
SET @Case = N'R6 rename: 1 (trimmed), blank -3, 101 -3';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'1,-3,-3' AND (SELECT Name FROM JobPortal.Resume WHERE Id = @Id2) = N'Teaching CV' THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R7 set the default: one default, the new one
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 6, @AccountId = @A1, @Id = @Id2;
SET @Case = N'R7 set default: 1, exactly one default (the renamed one)';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') FROM @R;
SET @Ok = CASE WHEN @Got = N'1' AND (SELECT STRING_AGG(CONCAT(Id, N''), N',') FROM JobPortal.Resume WHERE AccountId = @A1 AND IsDefault = 1) = CONCAT(@Id2, N'') THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R8 the list: default first, then the newest; no stored name; get one returns the stored name for the download
INSERT INTO @L (Id, Name, FileType, SizeBytes, IsDefault, UploadedAt) EXEC JobPortal.usp_Resume_Manage @ActionId = 5, @AccountId = @A1;
INSERT INTO @G (Id, Name, FileName, FileType) EXEC JobPortal.usp_Resume_Manage @ActionId = 4, @AccountId = @A1, @Id = @Id5;
SET @Case = N'R8 list: 5 rows, default first then newest (id desc on equal times); get one: stored name';
SELECT @Got = STRING_AGG(CONCAT(Id, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @L;
SET @Ok = CASE WHEN (SELECT COUNT(1) FROM @L) = 5 AND (SELECT Id FROM @L WHERE Seq = 1) = @Id2 AND (SELECT IsDefault FROM @L WHERE Seq = 1) = 1
                AND (SELECT Id FROM @L WHERE Seq = 2) = @Id5 AND (SELECT FileName FROM @G) = N'jp3test5.pdf' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R9 delete the default: 1 with the stored name; the newest remaining becomes the default; a sixth upload now succeeds
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 3, @AccountId = @A1, @Id = @Id2;
SET @Case = N'R9 delete default: 1 + stored name, newest remaining is the default, delete again -1';
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 3, @AccountId = @A1, @Id = @Id2;
SELECT @Got = STRING_AGG(CONCAT(Result, N':', ISNULL(OldFileName, N'-')), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'1:jp3test2.pdf,-1:-' AND (SELECT STRING_AGG(CONCAT(Id, N''), N',') FROM JobPortal.Resume WHERE AccountId = @A1 AND IsDefault = 1) = CONCAT(@Id5, N'')
                AND (SELECT COUNT(1) FROM JobPortal.Resume WHERE AccountId = @A1) = 4 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R10 delete a non-default: the default stays; an unknown ActionId THROWs 50001
INSERT INTO @R (Result, OldFileName) EXEC JobPortal.usp_Resume_Manage @ActionId = 3, @AccountId = @A1, @Id = @Id1;
SET @Case = N'R10 delete non-default: 1, default unchanged; unknown ActionId THROW 50001';
BEGIN TRY
    EXEC JobPortal.usp_Resume_Manage @ActionId = 7, @AccountId = @A1;
    SET @Got = N'no error';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Ok = CASE WHEN @Got = N'50001' AND (SELECT Result FROM @R) = 1
                AND (SELECT STRING_AGG(CONCAT(Id, N''), N',') FROM JobPortal.Resume WHERE AccountId = @A1 AND IsDefault = 1) = CONCAT(@Id5, N'') THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
