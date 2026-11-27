-- Religious Congregations, phase RC10 (owner decision 2026-11-23): the schema of the seventh API service, Congregation (the Congregation portal). Rule 0.25 and rule 4 of
-- Source/Database/README.md: an object only the Congregation service uses lives here; the congregation tables and the procedures two services call stay in dbo.
-- Depends on: nothing. Safe to run more than once. Run with sqlcmd -C -I -b.

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'Congregation')
    EXEC (N'CREATE SCHEMA Congregation AUTHORIZATION dbo');
GO
