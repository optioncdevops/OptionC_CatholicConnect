-- Event: a participant account needs only a name, an e-mail address and a password (test report 2026-11-19, issue 10: "Free event needs a full account with address ... Checkout forces sign-up with
-- Address Line 1, City, Zip"). The phone number and the address were NOT NULL; they become optional, so a person who only wants a free ticket is not asked for them.
--   * Event.Participant.Phone, AddressLine1, City and ZipCode become NULL-able (existing values are kept as they are).
--   * Event.usp_Participant_Manage needs no change: ActionId 1 (sign up) writes LTRIM(RTRIM(@Phone)) and the other texts, which are NULL when the parameter is NULL; the reads return the columns as they are.
-- The API validator no longer requires them (each is still checked for length when it is given). Run ONLY against optionccom_ed, after 111. Re-runnable (each step is guarded by the current setting).
-- Run with sqlcmd -C -I -b -d optionccom_ed.
GO
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Event.Participant') AND name = N'Phone' AND is_nullable = 0)
    ALTER TABLE Event.Participant ALTER COLUMN Phone nvarchar(20) NULL;
GO
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Event.Participant') AND name = N'AddressLine1' AND is_nullable = 0)
    ALTER TABLE Event.Participant ALTER COLUMN AddressLine1 nvarchar(100) NULL;
GO
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Event.Participant') AND name = N'City' AND is_nullable = 0)
    ALTER TABLE Event.Participant ALTER COLUMN City nvarchar(50) NULL;
GO
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Event.Participant') AND name = N'ZipCode' AND is_nullable = 0)
    ALTER TABLE Event.Participant ALTER COLUMN ZipCode nvarchar(10) NULL;
GO
