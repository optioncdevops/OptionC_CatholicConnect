-- Disables the legacy SSO trigger dbo.EDV_SSOUserInsert on dbo.UserDetails in optionccom_ed (Donor phase 1, PHASE.md 1.1 owner decision 1,
-- 2026-11-16). The trigger (AFTER UPDATE) copies an account to optionccom_sso and writes passwords into optionccom, optionccom_ffis,
-- OPTIONCMM, optionccom_chms and optionccom_catholicsoft whenever Email, FirstName, LastName, Password, OrgId or IsDeleted change. Donor is
-- a standalone system and never writes to those databases; phase 1 updates names and IsDeleted (donor profile, delete, reactivation), so the
-- trigger is switched off before the first such procedure exists. It is disabled, not dropped: the definition stays in the database.
-- To re-enable (only with the owner's approval): ENABLE TRIGGER dbo.EDV_SSOUserInsert ON dbo.UserDetails;
-- The second legacy trigger dbo.SSOUserInsert was already disabled and is not touched.
-- Objects: the state of dbo.EDV_SSOUserInsert. ActionIds: none. Indexes relied on: none. Plan check: not applicable (DDL only).
-- Depends on: the legacy dbo.UserDetails and its trigger. Safe to run more than once: the trigger is disabled only while it is enabled.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;

IF EXISTS (SELECT 1 FROM sys.triggers WHERE name = N'EDV_SSOUserInsert' AND parent_id = OBJECT_ID(N'dbo.UserDetails') AND is_disabled = 0)
BEGIN
    DISABLE TRIGGER dbo.EDV_SSOUserInsert ON dbo.UserDetails;
    PRINT 'dbo.EDV_SSOUserInsert disabled.';
END
ELSE
    PRINT 'dbo.EDV_SSOUserInsert is already disabled (or does not exist).';
GO
