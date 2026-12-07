-- =============================================================================================================
-- Script      : 655_Institution_InstitutionUser.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN2 (Doc/Migration/Institution/README.md section 5.3, decisions IN8, IN9, IN10, IN19, IN21): the accounts of the Institution portal.
--   Institution.InstitutionUser  one row per account AND institution (IN19: one login, several institutions; unique UserId, InstitutionId). UserId is the account
--                                (dbo.UserDetails with HasInstitutionPortalAccess = 1, script 654); StaffId the dbo.InstitutionStaff row the access comes from
--                                (the Admin named on the create form, IN8, or a staff row with Can Sign In, IN10 / IN3); PortalRole 1 Institution Admin / 2 Staff
--                                (IN9, CHECK; not dbo.Role rows, as dbo.CongregationUser.PortalRole); IsActive (closing or deleting the institution sets 0 on every
--                                row of it, IN21, dbo.usp_Institution_Manage v3, script 662; reopening does not set it back); LastSignInAt (UTC, written by a
--                                successful sign-in into that institution). Rows are never deleted (deactivated).
--   Institution.PasswordReset    the one-time password tokens of the institution accounts (the invitation of IN8 / IN10, forgot password, later the reset by the
--                                Admin): UserId (FK dbo.UserDetails, ON DELETE CASCADE), TokenHash char(64) = SHA-256 of the token in lower-case hexadecimal (the
--                                token itself is never stored), ExpiresAt, UsedAt (NULL = usable), CreatedAt. Same design as dbo.CongregationPasswordReset (351);
--                                a separate table, so an institution token can never reset the password of another portal.
-- Common cols : CreatedBy, CreatedAt (UTC default), UpdatedBy, UpdatedAt (InstitutionUser).
-- Indexes     : UX_InstitutionUser_UserId_InstitutionId (the sign-in and every access check: one seek), IX_InstitutionUser_InstitutionId (the logins of an institution:
--               close / delete, the staff list of IN3), IX_InstitutionUser_StaffId (foreign key, filtered), UX_PasswordReset_TokenHash (one seek),
--               IX_PasswordReset_UserId_CreatedAt (request limit and the invalidation of earlier tokens).
-- Depends on  : 005_dbo_UserDetails.sql, 620_dbo_Institution.sql, 621_Institution_JobRole.sql (schema Institution), 622_dbo_InstitutionStaff.sql, 654.
-- Re-runnable : yes (IF OBJECT_ID ... IS NULL). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-01, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'Institution.InstitutionUser', N'U') IS NULL
BEGIN
    CREATE TABLE Institution.InstitutionUser
    (
        Id            int          IDENTITY (1, 1) NOT NULL,
        UserId        int          NOT NULL,
        InstitutionId int          NOT NULL,
        StaffId       int          NULL,
        PortalRole    tinyint      NOT NULL,
        IsActive      bit          NOT NULL CONSTRAINT DF_InstitutionUser_IsActive DEFAULT (1),
        LastSignInAt  datetime2(3) NULL,
        CreatedBy     int          NULL,
        CreatedAt     datetime2(3) NOT NULL CONSTRAINT DF_InstitutionUser_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int          NULL,
        UpdatedAt     datetime2(3) NULL,
        CONSTRAINT PK_InstitutionUser PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_InstitutionUser_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_InstitutionUser_Institution FOREIGN KEY (InstitutionId) REFERENCES dbo.Institution (Id),
        CONSTRAINT FK_InstitutionUser_InstitutionStaff FOREIGN KEY (StaffId) REFERENCES dbo.InstitutionStaff (Id),
        CONSTRAINT CK_InstitutionUser_PortalRole CHECK (PortalRole IN (1, 2))
    );
    CREATE UNIQUE INDEX UX_InstitutionUser_UserId_InstitutionId ON Institution.InstitutionUser (UserId, InstitutionId) INCLUDE (PortalRole, IsActive, StaffId);
    CREATE INDEX IX_InstitutionUser_InstitutionId ON Institution.InstitutionUser (InstitutionId) INCLUDE (UserId, PortalRole, IsActive);
    CREATE INDEX IX_InstitutionUser_StaffId ON Institution.InstitutionUser (StaffId) WHERE StaffId IS NOT NULL;
END
GO

IF OBJECT_ID(N'Institution.PasswordReset', N'U') IS NULL
BEGIN
    CREATE TABLE Institution.PasswordReset
    (
        Id        int          IDENTITY (1, 1) NOT NULL,
        UserId    int          NOT NULL,
        TokenHash char(64)     NOT NULL,
        ExpiresAt datetime2(3) NOT NULL,
        UsedAt    datetime2(3) NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_PasswordReset_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_PasswordReset PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PasswordReset_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX UX_PasswordReset_TokenHash ON Institution.PasswordReset (TokenHash);
    CREATE INDEX IX_PasswordReset_UserId_CreatedAt ON Institution.PasswordReset (UserId, CreatedAt) INCLUDE (UsedAt);
END
GO
