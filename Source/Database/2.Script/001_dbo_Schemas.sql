-- Creates the schema of each API service (ParishAcutis, EventAcutis, Diocese, Parish, Event, Donor).
-- Objects common to all services stay in dbo, which already exists; every other object lives in the schema of its owning service.
-- Depends on: nothing. Safe to run more than once.
-- Run against the CatholicConnect database.

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'ParishAcutis')
    EXEC (N'CREATE SCHEMA ParishAcutis AUTHORIZATION dbo');
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'EventAcutis')
    EXEC (N'CREATE SCHEMA EventAcutis AUTHORIZATION dbo');
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'Diocese')
    EXEC (N'CREATE SCHEMA Diocese AUTHORIZATION dbo');
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'Parish')
    EXEC (N'CREATE SCHEMA Parish AUTHORIZATION dbo');
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'Event')
    EXEC (N'CREATE SCHEMA Event AUTHORIZATION dbo');
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'Donor')
    EXEC (N'CREATE SCHEMA Donor AUTHORIZATION dbo');
GO
