-- Religious Congregations, phase RC6 (Doc/Migration/ReligiousCongregation/README.md section 10, decisions RC15 to RC17): the accounts of the Congregation portal.
--   dbo.CongregationUser            one row per congregation account (UX on UserId): the account (dbo.UserDetails with HasCongregationPortalAccess = 1, script 350), its congregation,
--                                   PortalRole 1 Provincial / 2 Local Superior (CHECK), ProvinceId (a Provincial: the province of a congregation that has provinces, NULL = every presence
--                                   of the congregation; a Local Superior: the province of the presence of the house, copied by the procedure), HouseId (a Local Superior only, CHECK),
--                                   IsActive (Deactivate sets 0: the sign-in and every portal request are refused), LastSignInAt (UTC, written by a successful sign-in).
--                                   Rules checked by dbo.usp_CongregationUser_Manage (353): a Local Superior's house belongs to a presence of the congregation; a Provincial of a
--                                   congregation with provinces has one of its provinces. Rows are never deleted (deactivated).
--   dbo.CongregationPasswordReset   the one-time password tokens of the congregation accounts (forgot password, invite, reset by a Provincial): Id, UserId (FK to dbo.UserDetails,
--                                   ON DELETE CASCADE), TokenHash char(64) = SHA-256 of the token in lower-case hexadecimal (the token itself is never stored), ExpiresAt, UsedAt (NULL =
--                                   usable), CreatedAt. Same design as Diocese.PasswordReset (097); a separate table so a congregation token can never reset a staff password.
-- Common columns: CreatedBy, CreatedAt (UTC default), UpdatedBy, UpdatedAt.
-- Indexes: UX_CongregationUser_UserId (sign-in join, one row per account), IX_CongregationUser_CongregationId (CongregationId, ProvinceId) for the user lists and the scope checks,
-- IX_CongregationUser_HouseId, IX_CongregationUser_ProvinceId (foreign keys), UX_CongregationPasswordReset_TokenHash (one seek), IX_CongregationPasswordReset_UserId_CreatedAt (rate limit
-- and invalidation of earlier tokens).
-- Depends on: 142_dbo_Congregation.sql, 149_dbo_CongregationHouse.sql, 350_dbo_UserDetails_CongregationPortalAccess.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

IF OBJECT_ID(N'dbo.CongregationUser', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationUser
    (
        Id             int          IDENTITY (1, 1) NOT NULL,
        UserId         int          NOT NULL,
        CongregationId int          NOT NULL,
        ProvinceId     int          NULL,
        HouseId        int          NULL,
        PortalRole     tinyint      NOT NULL,
        IsActive       bit          NOT NULL CONSTRAINT DF_CongregationUser_IsActive DEFAULT (1),
        LastSignInAt   datetime2(3) NULL,
        CreatedBy      int          NULL,
        CreatedAt      datetime2(3) NOT NULL CONSTRAINT DF_CongregationUser_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int          NULL,
        UpdatedAt      datetime2(3) NULL,
        CONSTRAINT PK_CongregationUser PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CongregationUser_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_CongregationUser_Congregation FOREIGN KEY (CongregationId) REFERENCES dbo.Congregation (Id),
        CONSTRAINT FK_CongregationUser_CongregationProvince FOREIGN KEY (ProvinceId) REFERENCES dbo.CongregationProvince (Id),
        CONSTRAINT FK_CongregationUser_CongregationHouse FOREIGN KEY (HouseId) REFERENCES dbo.CongregationHouse (Id),
        CONSTRAINT CK_CongregationUser_PortalRole CHECK (PortalRole IN (1, 2)),
        CONSTRAINT CK_CongregationUser_House CHECK ((PortalRole = 1 AND HouseId IS NULL) OR (PortalRole = 2 AND HouseId IS NOT NULL))
    );
    CREATE UNIQUE INDEX UX_CongregationUser_UserId ON dbo.CongregationUser (UserId);
    CREATE INDEX IX_CongregationUser_CongregationId ON dbo.CongregationUser (CongregationId, ProvinceId) INCLUDE (UserId, PortalRole, HouseId, IsActive, LastSignInAt);
    CREATE INDEX IX_CongregationUser_HouseId ON dbo.CongregationUser (HouseId) WHERE HouseId IS NOT NULL;
    CREATE INDEX IX_CongregationUser_ProvinceId ON dbo.CongregationUser (ProvinceId) WHERE ProvinceId IS NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.CongregationPasswordReset', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationPasswordReset
    (
        Id        int          IDENTITY (1, 1) NOT NULL,
        UserId    int          NOT NULL,
        TokenHash char(64)     NOT NULL,
        ExpiresAt datetime2(3) NOT NULL,
        UsedAt    datetime2(3) NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_CongregationPasswordReset_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_CongregationPasswordReset PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CongregationPasswordReset_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX UX_CongregationPasswordReset_TokenHash ON dbo.CongregationPasswordReset (TokenHash);
    CREATE INDEX IX_CongregationPasswordReset_UserId_CreatedAt ON dbo.CongregationPasswordReset (UserId, CreatedAt) INCLUDE (UsedAt);
END
GO
