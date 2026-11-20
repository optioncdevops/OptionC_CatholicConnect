-- Religious Congregations, phase RC2 (Doc/Migration/ReligiousCongregation/README.md section 5.3, decisions RC4, RC5, RC9): the members of a congregation present in a diocese.
-- Every object is in dbo (RC4); the rows are written by the Diocese portal through DPCommon (dbo.usp_CongregationMember_Manage, script 154) and by the approval of a request that
-- carries a LegacyInstituteId (dbo.usp_CongregationRequest_Manage version 3, script 156, RC10).
--   dbo.CongregationMember   a member is an existing person (RC5): one dbo.ReligiousPerson (Men: RoleId 8 religious man or 35 seminarian, Women: RoleId 9 religious woman) or
--                            one pastor (dbo.UserDetails.Id with PrimaryRoleId 4, 6, 11 or 12, Men only). Exactly one of ReligiousPersonId and UserId is set (CHECK); the type
--                            and the diocese of the person are checked by the procedure. PersonKey (computed, persisted) is ReligiousPersonId, or -UserId for a pastor, so one
--                            filtered unique index keeps a person in one live congregation at a time (UX one live congregation per person). The entry, first profession and
--                            perpetual profession dates are in that order when present (CHECK). MemberStatus 1 Active, 2 In Formation, 3 Retired, 4 Infirm, 5 Exclaustrated,
--                            6 Left The Congregation, 7 Deceased (CHECK), with the date of the status. Notes are plain text. Soft delete (an unlink) frees the person.
-- Common columns: IsDeleted, CreatedBy, CreatedAt (UTC default), UpdatedBy, UpdatedAt.
-- Indexes: UX_CongregationMember_PersonKey (one live congregation per person), IX_CongregationMember_List (PresenceId, MemberStatus) for the Members tab, the counts and the
-- presence delete guard, IX_CongregationMember_ReligiousPersonId and IX_CongregationMember_UserId for the Congregation column of the person lists (scripts 157, 158).
-- Depends on: 005_dbo_UserDetails.sql, 072_dbo_ReligiousPerson.sql, 142_dbo_Congregation.sql. Safe to run more than once. Run with sqlcmd -C -I -b (QUOTED_IDENTIFIER ON is needed
-- by the index on the computed column).

IF OBJECT_ID(N'dbo.CongregationMember', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationMember
    (
        Id                      int            IDENTITY (1, 1) NOT NULL,
        PresenceId              int            NOT NULL,
        ReligiousPersonId       int            NULL,
        UserId                  int            NULL,
        PersonKey               AS (ISNULL(ReligiousPersonId, -UserId)) PERSISTED,
        EntryDate               date           NULL,
        FirstProfessionDate     date           NULL,
        PerpetualProfessionDate date           NULL,
        MemberStatus            tinyint        NOT NULL CONSTRAINT DF_CongregationMember_MemberStatus DEFAULT (1),
        StatusDate              date           NULL,
        Notes                   nvarchar(2000) NULL,
        IsDeleted               bit            NOT NULL CONSTRAINT DF_CongregationMember_IsDeleted DEFAULT (0),
        CreatedBy               int            NULL,
        CreatedAt               datetime2(3)   NOT NULL CONSTRAINT DF_CongregationMember_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy               int            NULL,
        UpdatedAt               datetime2(3)   NULL,
        CONSTRAINT PK_CongregationMember PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CongregationMember_CongregationPresence FOREIGN KEY (PresenceId) REFERENCES dbo.CongregationPresence (Id),
        CONSTRAINT FK_CongregationMember_ReligiousPerson FOREIGN KEY (ReligiousPersonId) REFERENCES dbo.ReligiousPerson (Id),
        CONSTRAINT FK_CongregationMember_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_CongregationMember_OnePerson CHECK ((ReligiousPersonId IS NOT NULL AND UserId IS NULL) OR (ReligiousPersonId IS NULL AND UserId IS NOT NULL)),
        CONSTRAINT CK_CongregationMember_MemberStatus CHECK (MemberStatus BETWEEN 1 AND 7),
        CONSTRAINT CK_CongregationMember_Dates CHECK ((FirstProfessionDate IS NULL OR EntryDate IS NULL OR FirstProfessionDate >= EntryDate)
                                                       AND (PerpetualProfessionDate IS NULL OR FirstProfessionDate IS NULL OR PerpetualProfessionDate >= FirstProfessionDate)
                                                       AND (PerpetualProfessionDate IS NULL OR EntryDate IS NULL OR PerpetualProfessionDate >= EntryDate))
    );
    CREATE UNIQUE INDEX UX_CongregationMember_PersonKey ON dbo.CongregationMember (PersonKey) INCLUDE (PresenceId) WHERE IsDeleted = 0;
    CREATE INDEX IX_CongregationMember_List ON dbo.CongregationMember (PresenceId, MemberStatus)
        INCLUDE (ReligiousPersonId, UserId, EntryDate, FirstProfessionDate, PerpetualProfessionDate, StatusDate) WHERE IsDeleted = 0;
    CREATE INDEX IX_CongregationMember_ReligiousPersonId ON dbo.CongregationMember (ReligiousPersonId) INCLUDE (PresenceId, MemberStatus, IsDeleted) WHERE ReligiousPersonId IS NOT NULL;
    CREATE INDEX IX_CongregationMember_UserId ON dbo.CongregationMember (UserId) INCLUDE (PresenceId, MemberStatus, IsDeleted) WHERE UserId IS NOT NULL;
END
GO
