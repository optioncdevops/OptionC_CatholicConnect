-- Database test of scripts 764 and 766 (Job Portal JP6 notice digest for JP7: JobPortal.usp_AlertRun_Manage 4 never mails a kind-10 invitation notice to a
-- person who is not listed now (764), and mails nothing of any kind to a person under 18 by the live parish birth date (766); PHASE.md D7-3, D7-10, D6-16). Cases G1 to G3 of .claude/phases/JobPortal/phase-7-talent-search/TEST.md.
--   G1 the claim stamps MailedAt on every claimed notice, the dropped kind-10 ones included (the claim takes only MailedAt NULL rows: not retried).
--   G2 the recipients and notices of the claim (printed and read, an INSERT ... EXEC cannot take three result sets): recipients Lee Listed (kind 10) and Oli
--      OpenOff (kind 4 only: the kind-10 notice is dropped, 764); no row for Mel LiveMinor or Nia LiveMinorTwo (stored adult, under 18 by the parish record
--      now: no mail of any kind, 766; their notices are stamped and stay in-app).
--   G3 a person who is listed keeps the kind-10 notice in the mail (Lee, read in G2) and the dropped notices stay unread in the app.
-- Accounts: a listed adult (source 3), a source-1 account stored adult whose parish record says 10 years old now, a source-2 parishioner born 12 years ago
-- stored adult, an adult with Open to Work off. Inside a transaction that is rolled back (the parish birth dates are changed for the test only; every other
-- unmailed notice is stamped first so only the test's notices are claimed; the two source rows get fictional e-mails and the parishioner
-- loses its sign-in row, so both accounts are current). E-mails at example.invalid, organization id 990891.
-- Run: sqlcmd -C -I -b -i db-test-764-digest-talent.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Lease varchar(50) = 'JobPortalWorker';
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);

BEGIN TRANSACTION;
UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = @Lease;
UPDATE JobPortal.Notice SET MailedAt = @Now WHERE MailedAt IS NULL;        -- only the test's notices are claimed (rolled back)
-- current source accounts (fn_AccountCurrent): a live, unlocked source-1 user with its member row, and a live source-2 parishioner (both e-mails set below)
DECLARE @U1 int, @U1Email nvarchar(255), @U1Role int, @U1Parish int, @M2 int, @M2Email nvarchar(255), @M2Parish int;
SELECT TOP (1) @U1 = u.Id, @U1Email = u.Email, @U1Role = u.PrimaryRoleId, @U1Parish = u.ParishId
FROM dbo.UserDetails AS u
WHERE u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.Email IS NOT NULL
  AND EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.UserId = u.Id AND m.IsDeleted = 0)
  AND NOT EXISTS (SELECT 1 FROM JobPortal.Account AS a WHERE a.SourceKind = 1 AND a.SourceId = u.Id)
ORDER BY u.Id;
SELECT TOP (1) @M2 = m.Id, @M2Email = m.Email, @M2Parish = m.ParishId FROM Parish.Member AS m
WHERE m.UserId <> @U1 AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND m.ParishId IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM JobPortal.Account AS a WHERE a.SourceKind = 2 AND a.SourceId = m.Id)
ORDER BY m.Id;
-- the two source rows get fictional e-mails for the test (rolled back), so no real address is printed by the claim
SELECT @U1Email = N'jp7-g-live1@example.invalid', @M2Email = N'jp7-g-live2@example.invalid';
UPDATE dbo.UserDetails SET Email = @U1Email WHERE Id = @U1;
-- every member of this database has a sign-in row (UserId), and a source-2 account is current only without one: the test parishioner loses it (rolled back)
UPDATE Parish.Member SET Email = @M2Email, UserId = NULL WHERE Id = @M2;
UPDATE Parish.Member SET DateOfBirth = DATEADD(YEAR, -10, @Today) WHERE UserId = @U1 AND IsDeleted = 0;
UPDATE Parish.Member SET DateOfBirth = DATEADD(YEAR, -12, @Today) WHERE Id = @M2;

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, ParishId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp7-g-listed@example.invalid', 3, 990891, N'Lee', N'Listed', 3, 1, NULL, 990891, N'JP7 G Seekers', 1, 1, @Now),
       (@U1Email, 1, @U1, N'Mel', N'LiveMinor', @U1Role, 1, @U1Parish, NULL, NULL, 1, 1, @Now),
       (@M2Email, 2, @M2, N'Nia', N'LiveMinorTwo', NULL, 1, @M2Parish, NULL, NULL, 1, 1, @Now),
       (N'jp7-g-off@example.invalid', 3, 990892, N'Oli', N'OpenOff', 3, 1, NULL, 990891, N'JP7 G Seekers', 1, 1, @Now);
DECLARE @AL int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-g-listed@example.invalid'), @AM int = (SELECT Id FROM JobPortal.Account WHERE SourceKind = 1 AND SourceId = @U1),
        @AN int = (SELECT Id FROM JobPortal.Account WHERE SourceKind = 2 AND SourceId = @M2), @AO int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-g-off@example.invalid');
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) VALUES (@AL, 1, @Now), (@AM, 1, @Now), (@AN, 1, @Now), (@AO, 0, @Now);
-- the Preference trigger (761) stamps the kind-10 notices of a person no longer listed only on a write; the notices are written after it, as an invite that
-- happened before the birth date was corrected
INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, [Count], CreatedAt)
VALUES (@AL, 10, NULL, 1, @Now), (@AM, 10, NULL, 1, @Now), (@AM, 4, NULL, 1, @Now), (@AN, 10, NULL, 1, @Now), (@AN, 4, NULL, 1, @Now), (@AO, 10, NULL, 1, @Now), (@AO, 4, NULL, 1, @Now);

DECLARE @Msg nvarchar(600) = CONCAT(N'-- G2 the mail claim (expected: Result 1; accounts ', @AL, N' Lee, ', @AM, N' Mel, ', @AN, N' Nia, ', @AO,
                                    N' Oli; recipients Lee and Oli only (not Mel, not Nia); notices: Lee kind 10, Oli kind 4 only; current: ',
                                    (SELECT COUNT(1) FROM JobPortal.fn_AccountCurrent() WHERE AccountId IN (@AL, @AM, @AN, @AO)), N' of 4; source-1 member found ', CASE WHEN @U1 IS NULL THEN N'no' ELSE N'yes' END, N', source-2 member found ',
                                    CASE WHEN @M2 IS NULL THEN N'no' ELSE N'yes' END, N')');
PRINT @Msg;
EXEC JobPortal.usp_AlertRun_Manage @ActionId = 4, @Name = @Lease, @Holder = 'G764', @LeaseMinutes = 10, @BatchSize = 100, @MaxAgeHours = 24;
PRINT N'-- end of G2';

SET @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId IN (@AL, @AM, @AN, @AO) AND MailedAt IS NOT NULL), N'|',
                  (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId IN (@AL, @AM, @AN, @AO) AND ReadAt IS NULL));
SET @Case = N'G1 every claimed notice is stamped (the dropped kind-10 ones too), and stays unread in the app (the claim takes only MailedAt NULL rows, so none is retried)';
SET @Ok = CASE WHEN @Got = N'7|7' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- the live rule the claim uses: Lee listed, Mel, Nia and Oli not
SET @Got = (SELECT STRING_AGG(CONCAT(t.AccountId, N''), N',') FROM JobPortal.fn_TalentAccount() AS t WHERE t.AccountId IN (@AL, @AM, @AN, @AO));
SET @Case = N'G3 fn_TalentAccount lists Lee only (Mel and Nia under 18 by the parish record, Oli Open to Work off)';
SET @Ok = CASE WHEN @Got = CONCAT(@AL, N'') THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END
ROLLBACK TRANSACTION;

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed. Read G2 above.');
IF @Fail > 0 THROW 50000, N'db-test-764-digest-talent failed.', 1;
