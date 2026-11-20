-- Owner decision 2026-11-19 (Doc/Migration/OptionCDioceseApi/03-implementation-plan.md, Inventory G): Scholarships is left out for now (the legacy
-- Scholarship module answers errors on real data, its file actions use the wrong id and its import is not limited to the diocese). Feature 56
-- "Scholarships" is hidden (IsActive 0): it is not drawn and cannot be granted; its id, place and existing rights stay, so a later script can show it again.
-- No procedure, no index. Depends on 142. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

UPDATE Diocese.ModuleFeature SET IsActive = 0 WHERE Id = 56 AND IsActive = 1;
GO
