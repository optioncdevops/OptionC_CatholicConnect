-- Job Portal (2026-12-02, script 672): the schema of the JobPortal API service (port 5090, gateway /job-portal). Rule 0.25 and rule 4 of
-- Source/Database/README.md: an object only the JobPortal service uses lives here; an object common to all services stays in dbo.
-- Depends on: nothing. Safe to run more than once. Run with sqlcmd -C -I -b.

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'JobPortal')
    EXEC (N'CREATE SCHEMA JobPortal AUTHORIZATION dbo');
GO
