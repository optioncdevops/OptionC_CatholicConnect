-- Database test of script 727 (Job Portal JP6 tables), named in its header. Cases T1 to T6 of .claude/phases/JobPortal/phase-6-alerts/TEST.md: the five tables
-- and their indexes, the Notice column, CK_Notice_Kind takes kind 9 (1 to 9; 750 of JP7 later widens it to 10, so the check reads the range, not the text),
-- FK_Notice_JobAlert does not cascade (NO ACTION: the second cascade path, error 1785), the JobLease seed row, and the alert cascades (types and sent rows go
-- with the alert, the alert with the account). The test does not apply 727 again: a re-run after 750 would narrow CK_Notice_Kind back to 1 to 9 (727 drops a
-- check whose text has no "(9)"); the twice-run of 727 itself is in TEST.md (2026-12-07 13:37). This test writes only inside one transaction that is rolled
-- back, so it can run any number of times with the same result (run twice).
-- Run: sqlcmd -C -I -b -i db-test-727-tables.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);

-- T1 the tables, the Notice column and every index 727 creates
SET @Case = N'T1 five tables, Notice.JobAlertId and the 727 indexes exist';
SET @Got = CONCAT((SELECT COUNT(1) FROM (VALUES (N'JobPortal.JobAlert'), (N'JobPortal.JobAlertEmploymentType'), (N'JobPortal.JobAlertWorkplaceType'), (N'JobPortal.JobAlertSent'),
                                                (N'JobPortal.JobLease')) AS t (Name) WHERE OBJECT_ID(t.Name, N'U') IS NOT NULL), N'|',
                  CASE WHEN COL_LENGTH(N'JobPortal.Notice', N'JobAlertId') IS NULL THEN 0 ELSE 1 END, N'|',
                  (SELECT COUNT(1) FROM sys.indexes AS i
                   JOIN (VALUES (N'JobPortal.JobAlert', N'UX_JobAlert_AccountId_Name'), (N'JobPortal.JobAlert', N'IX_JobAlert_Due'), (N'JobPortal.JobAlert', N'IX_JobAlert_CategoryId'),
                                (N'JobPortal.JobAlertEmploymentType', N'IX_JobAlertEmploymentType_EmploymentTypeId'),
                                (N'JobPortal.JobAlertWorkplaceType', N'IX_JobAlertWorkplaceType_WorkplaceTypeId'),
                                (N'JobPortal.JobAlertSent', N'IX_JobAlertSent_JobAlertId_SentAt'), (N'JobPortal.JobAlertSent', N'IX_JobAlertSent_JobId'),
                                (N'JobPortal.JobAlertSent', N'IX_JobAlertSent_SentAt'), (N'JobPortal.Notice', N'IX_Notice_JobAlertId'), (N'JobPortal.Notice', N'IX_Notice_ReadAt'),
                                (N'JobPortal.Notice', N'IX_Notice_Unmailed'), (N'JobPortal.Job', N'IX_Job_PublishAt')) AS x (TableName, IndexName)
                     ON i.object_id = OBJECT_ID(x.TableName) AND i.name = x.IndexName));
SET @Ok = CASE WHEN @Got = N'5|1|12' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- T2 FK_Notice_JobAlert exists and does not cascade (delete_referential_action 0 = NO ACTION); the type and sent tables cascade from the alert
SET @Case = N'T2 FK_Notice_JobAlert NO ACTION; FK_JobAlert_Account, the two type keys and FK_JobAlertSent_JobAlert cascade; FK_JobAlertSent_Job does not';
SET @Got = CONCAT((SELECT delete_referential_action FROM sys.foreign_keys WHERE name = N'FK_Notice_JobAlert'), N'|',
                  (SELECT COUNT(1) FROM sys.foreign_keys WHERE delete_referential_action = 1
                     AND name IN (N'FK_JobAlert_Account', N'FK_JobAlertEmploymentType_JobAlert', N'FK_JobAlertWorkplaceType_JobAlert', N'FK_JobAlertSent_JobAlert')), N'|',
                  (SELECT delete_referential_action FROM sys.foreign_keys WHERE name = N'FK_JobAlertSent_Job'));
SET @Ok = CASE WHEN @Got = N'0|4|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- T3 the lease seed row
SET @Case = N'T3 the JobLease row JobPortalWorker exists (once)';
SET @Got = CONVERT(nvarchar(10), (SELECT COUNT(1) FROM JobPortal.JobLease WHERE Name = 'JobPortalWorker'));
SET @Ok = CASE WHEN @Got = N'1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

BEGIN TRANSACTION;
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Err int;
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp6-t-s@example.invalid', 3, 990731, N'Tia', N'Tables', 3, 1, 990721, N'JP6 Seekers', 1, 1, @Now);
DECLARE @S int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-t-s@example.invalid');
INSERT INTO JobPortal.JobAlert (AccountId, Name, Frequency, WatermarkAt, NextRunAt) VALUES (@S, N'T', 1, @Now, DATEADD(DAY, 1, @Now));
DECLARE @A int = (SELECT Id FROM JobPortal.JobAlert WHERE AccountId = @S);
INSERT INTO JobPortal.JobAlertEmploymentType (JobAlertId, EmploymentTypeId) SELECT TOP (1) @A, Id FROM JobPortal.EmploymentType ORDER BY Id;

-- T4 CK_Notice_Kind: kind 9 with its alert is stored; kind 0 is refused (547)
INSERT INTO JobPortal.Notice (AccountId, Kind, JobAlertId, [Count], CreatedAt) VALUES (@S, 9, @A, 1, @Now);
SET XACT_ABORT OFF;        -- a refused row ends the statement only, so the transaction goes on (and is rolled back at the end)
SET @Err = 0;
BEGIN TRY
    INSERT INTO JobPortal.Notice (AccountId, Kind, [Count], CreatedAt) VALUES (@S, 0, 1, @Now);
END TRY
BEGIN CATCH
    SET @Err = ERROR_NUMBER();
END CATCH
SET @Case = N'T4 CK_Notice_Kind takes kind 9 and refuses kind 0 (547)';
SET @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @S AND Kind = 9), N'|', @Err);
SET @Ok = CASE WHEN @Got = N'1|547' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- T5 the alert cannot be deleted while its notice exists (NO ACTION, 547); after the notice is gone the delete takes its types with it (cascade)
SET @Err = 0;
BEGIN TRY
    DELETE FROM JobPortal.JobAlert WHERE Id = @A;
END TRY
BEGIN CATCH
    SET @Err = ERROR_NUMBER();
END CATCH
DECLARE @Kept int = (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE Id = @A);
DELETE FROM JobPortal.Notice WHERE JobAlertId = @A;
DELETE FROM JobPortal.JobAlert WHERE Id = @A;
SET @Case = N'T5 the alert with a notice is refused (547) and kept; without it the alert and its types are deleted';
SET @Got = CONCAT(@Err, N'|', @Kept, N'|', (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE Id = @A), N'|', (SELECT COUNT(1) FROM JobPortal.JobAlertEmploymentType WHERE JobAlertId = @A));
SET @Ok = CASE WHEN @Got = N'547|1|0|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- T6 an alert goes with its account (cascade)
INSERT INTO JobPortal.JobAlert (AccountId, Name, Frequency, WatermarkAt, NextRunAt) VALUES (@S, N'T2', 1, @Now, DATEADD(DAY, 1, @Now));
DELETE FROM JobPortal.Account WHERE Id = @S;
SET @Case = N'T6 deleting the account deletes its alerts';
SET @Got = CONVERT(nvarchar(10), (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE AccountId = @S));
SET @Ok = CASE WHEN @Got = N'0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

ROLLBACK TRANSACTION;
SET XACT_ABORT ON;
SET @Case = N'TC nothing left (rolled back)';
SET @Got = CONVERT(nvarchar(10), (SELECT COUNT(1) FROM JobPortal.Account WHERE Email = N'jp6-t-s@example.invalid'));
SET @Ok = CASE WHEN @Got = N'0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
