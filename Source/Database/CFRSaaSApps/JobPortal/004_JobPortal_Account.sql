-- =====================================================================================================================
-- Job Portal (CFRSaaSApps) script 004: JobPortal.Account, one Job Portal account per CFR person and place.
-- Runs on: CFRSaaSApps. Depends on: 002 (schema JobPortal).
-- Phase: JP11 step C1 (replaces optionccom_parish JobPortal.Account of scripts 674, 675 and 702; the data starts empty).
--
-- A CFR person (auth.User, CFRUserId) has one auth.UserProduct row per product and place. The Job Portal keeps ONE
-- account per person and place (UnitKind + UnitId), whatever the number of products the person has there; the row
-- that gives the most (a poster role first) is the source (SourceId = auth.UserProduct.CFRUserDetailId).
--   UnitKind    1 diocese (core.Diocese.DioceseId), 2 parish (core.Parish.ParishId), 3 school (core.Organization.ID);
--               CFR OrgEntityType 2, 3 and 1.
--   PortalRole  1 Job Seeker, 2 diocese poster, 3 parish poster, 4 school poster (= UnitKind + 1), the same values the
--               API used before the move.
--   DioceseId / ParishId / OrganizationId: the place and the places above it (a parish's diocese; a school's diocese
--               and parish when core.Organization has them), copied at each sign-in for the visibility rules.
--   IsAdult     0 when the CFR date of birth is under 18, or unknown for a member of a group with TreatAsMinor (Student).
-- No password column: sign-in is through the CFR launch only (decision C-D2).
-- Indexes: UX on (CFRUserId, UnitKind, UnitId) for the sign-in merge; IX on the source row; IX per place for the
-- poster lookups (fn_UnitPosterAccount) and the place-based visibility.
-- =====================================================================================================================
SET NOCOUNT ON;

IF SCHEMA_ID(N'JobPortal') IS NULL
    THROW 50001, N'Run script 002 first: schema JobPortal was not found.', 1;
GO

IF OBJECT_ID(N'JobPortal.Account', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.Account
    (
        Id             int              IDENTITY(1, 1) NOT NULL,
        CFRUserId      uniqueidentifier NOT NULL,
        Email          nvarchar(512)    NOT NULL,
        SourceId       int              NOT NULL,
        ProductId      uniqueidentifier NOT NULL,
        SourceRoleId   int              NULL,
        UnitKind       tinyint          NOT NULL,
        UnitId         int              NOT NULL,
        FirstName      nvarchar(100)    NOT NULL,
        LastName       nvarchar(100)    NOT NULL,
        PortalRole     tinyint          NOT NULL,
        DioceseId      int              NULL,
        ParishId       int              NULL,
        OrganizationId int              NULL,
        IsAdult        bit              NOT NULL,
        IsActive       bit              NOT NULL CONSTRAINT DF_Account_IsActive DEFAULT (1),
        LastSignInAt   datetime2(7)     NULL,
        CreatedAt      datetime2(7)     NOT NULL CONSTRAINT DF_Account_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt      datetime2(7)     NULL,
        CONSTRAINT PK_Account PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UX_Account_User_Unit UNIQUE (CFRUserId, UnitKind, UnitId),
        CONSTRAINT CK_Account_UnitKind CHECK (UnitKind BETWEEN 1 AND 3),
        CONSTRAINT CK_Account_PortalRole CHECK (PortalRole BETWEEN 1 AND 4)
    );

    CREATE NONCLUSTERED INDEX IX_Account_SourceId ON JobPortal.Account (SourceId);
    CREATE NONCLUSTERED INDEX IX_Account_DioceseId ON JobPortal.Account (DioceseId, PortalRole) WHERE IsActive = 1;
    CREATE NONCLUSTERED INDEX IX_Account_ParishId ON JobPortal.Account (ParishId, PortalRole) WHERE IsActive = 1;
    CREATE NONCLUSTERED INDEX IX_Account_OrganizationId ON JobPortal.Account (OrganizationId, PortalRole) WHERE IsActive = 1;
END;
GO

SELECT COUNT(*) AS Accounts FROM JobPortal.Account;
GO
