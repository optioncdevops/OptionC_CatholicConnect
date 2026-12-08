-- =============================================================================================================
-- Script      : 737_dbo_Institution_AllDiocesesIndexes.sql
-- Database    : optionccom_parish
-- Schema      : dbo
-- Purpose     : Institutions, phase IN4 (item IN4-4; Doc/Migration/Institution/README.md section 7: ParishAcutis "an all-dioceses institution list for the platform
--               admin (read only)"). The indexes of dbo.Institution created by 620 all lead with DioceseId (the portals read one diocese). The Acutis list
--               (ParishAcutis.usp_Institution_Get, script 738) reads every diocese, sorted by name by default and searched by the prefix of the name or of the code,
--               so it gets two filtered indexes of its own:
--   IX_Institution_Name  (Name, Id) INCLUDE (Code, DioceseId, SponsorKind, InstitutionTypeId, IsActive) WHERE IsDeleted = 0: the default sort (name, then id, the
--                        unique tie-breaker) and the SARGable name prefix search across all dioceses, the filters (owner kind, type, status, diocese) answered from
--                        the included columns.
--   IX_Institution_Code  (Code) INCLUDE (Name, DioceseId) WHERE IsDeleted = 0 AND Code IS NOT NULL: the SARGable code prefix search.
-- Depends on  : 620_dbo_Institution.sql.
-- Re-runnable : yes (each index is created only when it is missing). Run with sqlcmd -C -I -b (the -I flag is needed for the filtered indexes).
-- Plan check  : to run on 100,000 institutions over 200 dioceses with 738 (Source/Tests/Database/Institution/phase-4-reports-and-dashboards, to write): the list
--               with no filter and with a name prefix must seek IX_Institution_Name, a code prefix IX_Institution_Code.
-- Status      : written 2026-12-02, NOT applied (no database in the session). No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Institution') AND name = N'IX_Institution_Name')
    CREATE INDEX IX_Institution_Name ON dbo.Institution (Name, Id) INCLUDE (Code, DioceseId, SponsorKind, InstitutionTypeId, IsActive) WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Institution') AND name = N'IX_Institution_Code')
    CREATE INDEX IX_Institution_Code ON dbo.Institution (Code) INCLUDE (Name, DioceseId) WHERE IsDeleted = 0 AND Code IS NOT NULL;
GO
