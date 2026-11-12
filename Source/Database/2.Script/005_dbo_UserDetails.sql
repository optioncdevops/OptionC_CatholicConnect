-- dbo.UserDetails and dbo.UserRole: the sign-in accounts of every portal (priests, religious, staff, administrators), common to all
-- services. Replaces the sign-in part of the legacy CHMS table of the same name (dbo.UserDetails of optionccom_chms, 119 columns); the
-- profile columns of members (address, photo, ordination ...) are added with the Members phase. Email is the login and is unique among
-- accounts that are not deleted.
-- PasswordEncrypted (right after Email, mandatory) is the password encrypted in SQL Server with PasswordKey: dbo.usp_Password_Encrypt
-- writes it and dbo.fn_PasswordMatches checks it (script 042, which creates the key; an account cannot exist without a password).
-- Until 2026-11-11 the table also had PasswordHash (a PBKDF2 hash made in C#, retired by script 049) and PasswordEncrypted was added
-- last and nullable by script 042; script 050 rebuilds such an older table into the shape created here. No trigger: the legacy EDV /
-- SSO sync triggers are deferred (decision D4).
-- Also adds the foreign keys of dbo.Diocese to dbo.UserDetails (bishop, secretary, vicar general, administrator).
-- The table was named dbo.UserAccount until 2026-11-11 (owner decision): on a database built before then, the first two batches rename
-- the table and every key, default, check and index named after it (the later scripts of this folder, run again in number order,
-- re-create the procedures that named the old table).
-- Depends on: 004_dbo_Role.sql. Safe to run more than once. Run against the CatholicConnect database.

IF OBJECT_ID(N'dbo.UserAccount', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.UserDetails', N'U') IS NULL
    EXEC sys.sp_rename @objname = N'dbo.UserAccount', @newname = N'UserDetails', @objtype = N'OBJECT';
GO

IF OBJECT_ID(N'dbo.UserDetails', N'U') IS NOT NULL
BEGIN
    DECLARE @OldName nvarchar(776), @NewName sysname, @ObjectType varchar(13);
    DECLARE RenameCursor CURSOR LOCAL STATIC FOR
        SELECT QUOTENAME(SCHEMA_NAME(o.schema_id)) + N'.' + QUOTENAME(o.name), REPLACE(o.name, N'UserAccount', N'UserDetails'), 'OBJECT'
        FROM sys.objects AS o
        WHERE o.name LIKE N'%[_]UserAccount%'
          AND (o.parent_object_id = OBJECT_ID(N'dbo.UserDetails')
               OR o.object_id IN (SELECT fk.object_id FROM sys.foreign_keys AS fk WHERE fk.referenced_object_id = OBJECT_ID(N'dbo.UserDetails')))
        UNION ALL
        SELECT N'dbo.UserDetails.' + QUOTENAME(i.name), REPLACE(i.name, N'UserAccount', N'UserDetails'), 'INDEX'
        FROM sys.indexes AS i
        WHERE i.object_id = OBJECT_ID(N'dbo.UserDetails') AND i.name LIKE N'%[_]UserAccount%' AND i.is_primary_key = 0 AND i.is_unique_constraint = 0;
    OPEN RenameCursor;
    FETCH NEXT FROM RenameCursor INTO @OldName, @NewName, @ObjectType;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        EXEC sys.sp_rename @objname = @OldName, @newname = @NewName, @objtype = @ObjectType;
        FETCH NEXT FROM RenameCursor INTO @OldName, @NewName, @ObjectType;
    END
    CLOSE RenameCursor;
    DEALLOCATE RenameCursor;
END
GO

IF OBJECT_ID(N'dbo.UserDetails', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserDetails
    (
        Id                int            IDENTITY (1, 1) NOT NULL,
        DioceseId         int            NULL,
        ParishId          int            NULL,
        Email             nvarchar(255)  NOT NULL,
        PasswordEncrypted varbinary(512) NOT NULL,
        FirstName         nvarchar(100)  NOT NULL,
        LastName          nvarchar(100)  NULL,
        PrimaryRoleId     int            NOT NULL,
        IsActive          bit            NOT NULL CONSTRAINT DF_UserDetails_IsActive DEFAULT (1),
        IsLocked          bit            NOT NULL CONSTRAINT DF_UserDetails_IsLocked DEFAULT (0),
        IsDeleted         bit            NOT NULL CONSTRAINT DF_UserDetails_IsDeleted DEFAULT (0),
        CreatedBy         int            NULL,
        CreatedAt         datetime2(3)   NOT NULL CONSTRAINT DF_UserDetails_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int            NULL,
        UpdatedAt         datetime2(3)   NULL,
        CONSTRAINT PK_UserDetails PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_UserDetails_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_UserDetails_Role FOREIGN KEY (PrimaryRoleId) REFERENCES dbo.Role (Id)
    );
    CREATE UNIQUE INDEX UX_UserDetails_Email ON dbo.UserDetails (Email) INCLUDE (PasswordEncrypted, DioceseId, PrimaryRoleId, IsActive, IsLocked) WHERE IsDeleted = 0;
    CREATE INDEX IX_UserDetails_DioceseId_PrimaryRoleId ON dbo.UserDetails (DioceseId, PrimaryRoleId) INCLUDE (FirstName, LastName, IsActive) WHERE IsDeleted = 0;
    CREATE INDEX IX_UserDetails_PrimaryRoleId ON dbo.UserDetails (PrimaryRoleId);
END
GO

IF OBJECT_ID(N'dbo.UserRole', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserRole
    (
        UserId    int          NOT NULL,
        RoleId    int          NOT NULL,
        CreatedBy int          NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_UserRole_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_UserRole PRIMARY KEY CLUSTERED (UserId, RoleId),
        CONSTRAINT FK_UserRole_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_UserRole_Role FOREIGN KEY (RoleId) REFERENCES dbo.Role (Id)
    );
    CREATE INDEX IX_UserRole_RoleId ON dbo.UserRole (RoleId) INCLUDE (UserId);
END
GO

IF OBJECT_ID(N'dbo.FK_Diocese_Bishop', N'F') IS NULL
    ALTER TABLE dbo.Diocese ADD CONSTRAINT FK_Diocese_Bishop FOREIGN KEY (BishopId) REFERENCES dbo.UserDetails (Id);
GO
IF OBJECT_ID(N'dbo.FK_Diocese_BishopSecretary', N'F') IS NULL
    ALTER TABLE dbo.Diocese ADD CONSTRAINT FK_Diocese_BishopSecretary FOREIGN KEY (BishopSecretaryId) REFERENCES dbo.UserDetails (Id);
GO
IF OBJECT_ID(N'dbo.FK_Diocese_VicarGeneral', N'F') IS NULL
    ALTER TABLE dbo.Diocese ADD CONSTRAINT FK_Diocese_VicarGeneral FOREIGN KEY (VicarGeneralId) REFERENCES dbo.UserDetails (Id);
GO
IF OBJECT_ID(N'dbo.FK_Diocese_Administrator', N'F') IS NULL
    ALTER TABLE dbo.Diocese ADD CONSTRAINT FK_Diocese_Administrator FOREIGN KEY (AdministratorId) REFERENCES dbo.UserDetails (Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_BishopId' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_BishopId ON dbo.Diocese (BishopId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_BishopSecretaryId' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_BishopSecretaryId ON dbo.Diocese (BishopSecretaryId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_VicarGeneralId' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_VicarGeneralId ON dbo.Diocese (VicarGeneralId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_AdministratorId' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_AdministratorId ON dbo.Diocese (AdministratorId);
GO
