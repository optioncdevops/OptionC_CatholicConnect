-- =====================================================================================================================
-- Job Portal (CFRSaaSApps) script 007: every CFR user may open the Job Portal.
-- Runs on: the CFR master database (CFRPortal), like script 001. Depends on: 001.
-- Phase: JP11. Project manager decision 2026-12-18:
--   * Who may open the Job Portal and look for jobs: every CFR user, like Support Center -> ProductAccess 4 ("default
--     product": auth.HasProductAccess grants it to anyone with an enabled membership of a per-user product).
--   * Who may post: only a place (diocese, parish, school) that bought the Job Portal, each place for itself; a diocese
--     purchase does not let its parishes post (checked by JobPortal.fn_UnitLicensed, CFRSaaSApps script 005).
--   * Who sees a job: by the place hierarchy, not by the purchase (a member of a parish that did not buy sees the jobs
--     of its diocese; the visibility rule of step C2).
-- LicenceType stays 2 (bought): the purchase rows in lic.OrganizationProduct still decide who posts.
-- Changes only ProductAccess, and only while it still holds the value script 001 wrote (3), so a later change made in
-- CFR is not overwritten. Re-runnable.
-- =====================================================================================================================
SET NOCOUNT ON;

IF OBJECT_ID(N'core.Product', N'U') IS NULL
    THROW 50001, N'Run this script on the CFR master database (CFRPortal): core.Product was not found.', 1;

IF NOT EXISTS (SELECT 1 FROM core.Product WHERE ProductId = 'D81C34C8-17A8-4D77-A5FD-4A69C60D6FD8')
    THROW 50002, N'The product Job Portal is missing: run script 001 first.', 1;
GO

UPDATE core.Product
SET ProductAccess = 4, UpdatedDate = SYSUTCDATETIME()
WHERE ProductId = 'D81C34C8-17A8-4D77-A5FD-4A69C60D6FD8' AND ProductAccess = 3;

SELECT ProductName, ProductAccess, LicenceType FROM core.Product WHERE ProductId = 'D81C34C8-17A8-4D77-A5FD-4A69C60D6FD8';
GO
