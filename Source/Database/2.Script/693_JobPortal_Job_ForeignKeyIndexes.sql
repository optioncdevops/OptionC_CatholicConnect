-- 693_JobPortal_Job_ForeignKeyIndexes.sql
-- Job Portal phase JP1a, standards review of 691 (2026-12-04; .claude/phases/JobPortal/phase-1a-job-post/): an index on every foreign-key column of
-- JobPortal.Job and JobPortal.Employer that 691 left without one (rule 0.28.7), so a delete or key change of a lookup row or an account checks its references
-- with a seek. Filtered on live rows where the column is optional. No procedure change.
--   JobPortal.Job:      IX_Job_CategoryId, IX_Job_EmploymentTypeId, IX_Job_ExperienceLevelId, IX_Job_EducationLevelId, IX_Job_WorkplaceTypeId, IX_Job_CreatedBy,
--                       IX_Job_UpdatedBy
--   JobPortal.Employer: IX_Employer_CreatedBy, IX_Employer_UpdatedBy
-- Depends on 691. Safe to run more than once. Run with sqlcmd -C -I -b.
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Job') AND name = N'IX_Job_CategoryId')
    CREATE INDEX IX_Job_CategoryId ON JobPortal.Job (CategoryId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Job') AND name = N'IX_Job_EmploymentTypeId')
    CREATE INDEX IX_Job_EmploymentTypeId ON JobPortal.Job (EmploymentTypeId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Job') AND name = N'IX_Job_ExperienceLevelId')
    CREATE INDEX IX_Job_ExperienceLevelId ON JobPortal.Job (ExperienceLevelId) WHERE ExperienceLevelId IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Job') AND name = N'IX_Job_EducationLevelId')
    CREATE INDEX IX_Job_EducationLevelId ON JobPortal.Job (EducationLevelId) WHERE EducationLevelId IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Job') AND name = N'IX_Job_WorkplaceTypeId')
    CREATE INDEX IX_Job_WorkplaceTypeId ON JobPortal.Job (WorkplaceTypeId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Job') AND name = N'IX_Job_CreatedBy')
    CREATE INDEX IX_Job_CreatedBy ON JobPortal.Job (CreatedBy);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Job') AND name = N'IX_Job_UpdatedBy')
    CREATE INDEX IX_Job_UpdatedBy ON JobPortal.Job (UpdatedBy) WHERE UpdatedBy IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Employer') AND name = N'IX_Employer_CreatedBy')
    CREATE INDEX IX_Employer_CreatedBy ON JobPortal.Employer (CreatedBy);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Employer') AND name = N'IX_Employer_UpdatedBy')
    CREATE INDEX IX_Employer_UpdatedBy ON JobPortal.Employer (UpdatedBy) WHERE UpdatedBy IS NOT NULL;
GO
