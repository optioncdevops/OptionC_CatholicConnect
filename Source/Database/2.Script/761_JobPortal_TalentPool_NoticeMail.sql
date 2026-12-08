-- 761_JobPortal_TalentPool_NoticeMail.sql
-- Job Portal, phase JP7 (2026-12-07, .claude/phases/JobPortal/phase-7-talent-search/PHASE.md D7-10; security review). 757 is applied and not edited.
--
-- Why: the kind-10 notices ("invited you to apply") of a person who is no longer listed (not adult, inactive, no longer a Job Seeker, Open to Work off) were
-- still mailed by the notice digest of JP6.
--   JobPortal.TR_Account_TalentPool, TR_Preference_TalentPool  re-created from 757 with one more statement each: after the pool row is written, the unread and
--                               unmailed kind-10 notices of an account whose pool row is no longer listed get MailedAt stamped (the digest of
--                               usp_AlertRun_Manage 4 claims only rows with MailedAt NULL), in the same transaction. The notices stay in the app. A person whose
--                               parish birth date was corrected to under 18 is caught when the account is next refreshed (the sign-in sets IsAdult); until then
--                               the digest's own adult check (the stored flag) applies, an open item for usp_AlertRun_Manage (JP6).
-- Check: db-test-757-talent-pool.sql (P6). Depends on: 757. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- the account side of the pool row, in the transaction of every Account write
CREATE OR ALTER TRIGGER JobPortal.TR_Account_TalentPool ON JobPortal.Account
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted)
        RETURN;
    IF NOT (UPDATE(FirstName) OR UPDATE(LastName) OR UPDATE(DioceseId) OR UPDATE(VicariateId) OR UPDATE(ParishId) OR UPDATE(PortalRole) OR UPDATE(IsActive) OR UPDATE(IsAdult))
        RETURN;

    UPDATE p
    SET FirstName = i.FirstName, LastName = i.LastName, DioceseId = i.DioceseId, VicariateId = i.VicariateId, ParishId = i.ParishId,
        IsSeekerOk = CAST(CASE WHEN i.PortalRole = 1 AND i.IsActive = 1 AND i.IsAdult = 1 THEN 1 ELSE 0 END AS bit)
    FROM JobPortal.TalentPool AS p
    JOIN inserted AS i ON i.Id = p.AccountId;

    INSERT INTO JobPortal.TalentPool (AccountId, FirstName, LastName, DioceseId, VicariateId, ParishId, IsSeekerOk, OpenToWork, OpenToWorkSince)
    SELECT i.Id, i.FirstName, i.LastName, i.DioceseId, i.VicariateId, i.ParishId,
           CAST(CASE WHEN i.PortalRole = 1 AND i.IsActive = 1 AND i.IsAdult = 1 THEN 1 ELSE 0 END AS bit), 0, NULL
    FROM inserted AS i
    WHERE NOT EXISTS (SELECT 1 FROM JobPortal.TalentPool AS p WHERE p.AccountId = i.Id);
    -- (761) a person who is no longer listed: the unread kind-10 notices are stamped so the mail digest skips them (they stay in-app)
    UPDATE n SET MailedAt = SYSUTCDATETIME()
    FROM inserted AS i
    JOIN JobPortal.TalentPool AS p ON p.AccountId = i.Id
    JOIN JobPortal.Notice AS n ON n.AccountId = i.Id
    WHERE NOT (p.IsSeekerOk = 1 AND p.OpenToWork = 1) AND n.Kind = 10 AND n.MailedAt IS NULL AND n.ReadAt IS NULL;
END
GO

-- the Open to Work side of the pool row, in the transaction of every Preference write
CREATE OR ALTER TRIGGER JobPortal.TR_Preference_TalentPool ON JobPortal.Preference
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted)
        RETURN;

    -- a deleted preference row (no inserted row for the account): Open to Work off
    UPDATE p SET OpenToWork = 0, OpenToWorkSince = NULL
    FROM JobPortal.TalentPool AS p
    JOIN deleted AS d ON d.AccountId = p.AccountId
    WHERE NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.AccountId = d.AccountId);

    UPDATE p SET OpenToWork = i.OpenToWork, OpenToWorkSince = ISNULL(i.UpdatedAt, i.CreatedAt)
    FROM JobPortal.TalentPool AS p
    JOIN inserted AS i ON i.AccountId = p.AccountId;

    -- a pool row missing for the account (not expected after the fill): taken from the account
    INSERT INTO JobPortal.TalentPool (AccountId, FirstName, LastName, DioceseId, VicariateId, ParishId, IsSeekerOk, OpenToWork, OpenToWorkSince)
    SELECT a.Id, a.FirstName, a.LastName, a.DioceseId, a.VicariateId, a.ParishId,
           CAST(CASE WHEN a.PortalRole = 1 AND a.IsActive = 1 AND a.IsAdult = 1 THEN 1 ELSE 0 END AS bit), i.OpenToWork, ISNULL(i.UpdatedAt, i.CreatedAt)
    FROM inserted AS i
    JOIN JobPortal.Account AS a ON a.Id = i.AccountId
    WHERE NOT EXISTS (SELECT 1 FROM JobPortal.TalentPool AS p WHERE p.AccountId = i.AccountId);
    -- (761) a person who is no longer listed: the unread kind-10 notices are stamped so the mail digest skips them (they stay in-app)
    UPDATE n SET MailedAt = SYSUTCDATETIME()
    FROM JobPortal.TalentPool AS p
    JOIN JobPortal.Notice AS n ON n.AccountId = p.AccountId
    WHERE p.AccountId IN (SELECT i.AccountId FROM inserted AS i UNION SELECT d.AccountId FROM deleted AS d)
      AND NOT (p.IsSeekerOk = 1 AND p.OpenToWork = 1) AND n.Kind = 10 AND n.MailedAt IS NULL AND n.ReadAt IS NULL;
END
GO
