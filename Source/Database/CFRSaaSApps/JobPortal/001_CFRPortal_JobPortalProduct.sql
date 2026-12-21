-- =====================================================================================================================
-- Job Portal (CFRSaaSApps) script 001: register the product "Job Portal" in CFR.
-- Runs on: the CFR master database (CFRPortal on the development server). NOT on CFRSaaSApps: the trigger
--          core.trg_Product_SyncToCFRSaaSApps copies the product row to CFRSaaSApps.core.Product with the same ProductId.
-- Depends on: core.Product, core.ProductEnvironment (CFR).
-- Phase: JP11 (move of the Job Portal to CFRSaaSApps, owner decision 2026-12-17), step C0.
--
-- What it does (insert only, re-runnable; a row staff changed later in CFR is never overwritten):
--   1. core.Product row "Job Portal", fixed ProductId D81C34C8-17A8-4D77-A5FD-4A69C60D6FD8 (the API setting
--      CfrLaunch:ProductId uses the same value).
--      ProductStatus 1 (live), ProductAccess 3 (entity level: every enabled member of a diocese, parish or school that
--      holds an active lic.OrganizationProduct row for the product may open it), LicenceType 2 (licensed / bought).
--   2. core.ProductEnvironment rows Development, Staging, Pilot and Live, launch route /sso/authorization of the
--      job-portal app (dev port 5190), the same host pattern as OptionC Parish (allnewoptionc / newoptionc / optionc).
--
-- Not done here (on purpose): no core.ProductRole rows (Job Portal has no roles of its own: posters are chosen by the
-- role a user holds in another product, decision C-D4), no sync.ProductSyncTarget (the Job Portal reads
-- CFRSaaSApps.auth.UserProduct directly), no sec.ApiClient (a client secret is never written in a script: it is added
-- in CFR and kept in user secrets or environment variables only).
-- =====================================================================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'core.Product', N'U') IS NULL OR OBJECT_ID(N'core.ProductEnvironment', N'U') IS NULL
    THROW 50001, N'Run this script on the CFR master database (CFRPortal): core.Product was not found.', 1;
GO

DECLARE @ProductId uniqueidentifier = 'D81C34C8-17A8-4D77-A5FD-4A69C60D6FD8';

BEGIN TRY
    BEGIN TRANSACTION;

    IF NOT EXISTS (SELECT 1 FROM core.Product WHERE ProductId = @ProductId)
        INSERT INTO core.Product
            (ProductId, ProductName, ShortName, SubCategoryName, ProdDescription, ExternalPageUrl, IsActive, IsDeleted,
             ProductStatus, NavigationTarget, AllowPublicRegistration, RequestAccessType, DisplayOrder, ProductAccess,
             LicenceType, ShowInAvailableApps)
        VALUES
            (@ProductId, N'Job Portal', N'JP', N'Careers & Hiring',
             N'Post jobs and find work across dioceses, parishes and schools. Each job is shown only to the people its poster chooses.',
             N'https://job.newoptionc.com/', 1, 0,
             1, N'same-tab', 1, 1, 21, 3,
             2, 1);

    MERGE core.ProductEnvironment AS t
    USING (VALUES
        (N'Development', N'http://localhost:5190/sso/authorization',            N'Development environment for Job Portal (Catholic Connect job-portal app).'),
        (N'Staging',     N'https://job.allnewoptionc.com/sso/authorization',    N'Staging environment for Job Portal (Catholic Connect job-portal app).'),
        (N'Pilot',       N'https://job.newoptionc.com/sso/authorization',       N'Pilot environment for Job Portal (Catholic Connect job-portal app).'),
        (N'Live',        N'https://job.optionc.com/sso/authorization',          N'Live environment for Job Portal (Catholic Connect job-portal app).')
    ) AS s (EnvironmentName, BaseUrl, Description)
       ON t.ProductId = @ProductId AND t.EnvironmentName = s.EnvironmentName AND t.IsDeleted = 0
    WHEN NOT MATCHED BY TARGET THEN
        INSERT (EnvironmentName, BaseUrl, IsActive, IsDeleted, Description, ProductId)
        VALUES (s.EnvironmentName, s.BaseUrl, 1, 0, s.Description, @ProductId);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT p.ProductName, p.ProductStatus, p.ProductAccess, p.LicenceType, COUNT(e.ProductEnvironmentId) AS Environments
FROM core.Product AS p
LEFT JOIN core.ProductEnvironment AS e ON e.ProductId = p.ProductId AND e.IsDeleted = 0
WHERE p.ProductId = @ProductId
GROUP BY p.ProductName, p.ProductStatus, p.ProductAccess, p.LicenceType;
GO
