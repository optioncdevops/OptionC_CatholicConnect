-- Religious Congregations, phase RC7 (README section 10, decision RC18): dbo.CongregationMemberTransfer, the history of the moves of a member between the presences (dioceses) of
-- the congregation. Written only by dbo.usp_CongregationPortalMember_Manage action 6 (TransferMember), read by its action 7 (GetTransferHistory). One row per move; never updated.
-- Columns: MemberId (the membership, which keeps its id), ReligiousPersonId (the person row that moved), FromPresenceId / ToPresenceId, FromDioceseId / ToDioceseId (kept even if a
-- presence is deleted later), TransferDate (the day the old diocese's open assignments end), Notes, CreatedBy (the portal account that moved the member), CreatedAt (UTC).
-- Index: IX_CongregationMemberTransfer_MemberId (MemberId, TransferDate) for the history of one member.
-- Depends on: 153_dbo_CongregationMember.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

IF OBJECT_ID('dbo.CongregationMemberTransfer', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationMemberTransfer
    (
        Id                int            IDENTITY (1, 1) NOT NULL,
        MemberId          int            NOT NULL,
        ReligiousPersonId int            NOT NULL,
        FromPresenceId    int            NOT NULL,
        ToPresenceId      int            NOT NULL,
        FromDioceseId     int            NOT NULL,
        ToDioceseId       int            NOT NULL,
        TransferDate      date           NOT NULL,
        Notes             nvarchar(1000) NULL,
        CreatedBy         int            NULL,
        CreatedAt         datetime2      NOT NULL CONSTRAINT DF_CongregationMemberTransfer_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_CongregationMemberTransfer PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CongregationMemberTransfer_Member FOREIGN KEY (MemberId) REFERENCES dbo.CongregationMember (Id),
        CONSTRAINT FK_CongregationMemberTransfer_ReligiousPerson FOREIGN KEY (ReligiousPersonId) REFERENCES dbo.ReligiousPerson (Id),
        CONSTRAINT FK_CongregationMemberTransfer_FromPresence FOREIGN KEY (FromPresenceId) REFERENCES dbo.CongregationPresence (Id),
        CONSTRAINT FK_CongregationMemberTransfer_ToPresence FOREIGN KEY (ToPresenceId) REFERENCES dbo.CongregationPresence (Id),
        CONSTRAINT FK_CongregationMemberTransfer_FromDiocese FOREIGN KEY (FromDioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_CongregationMemberTransfer_ToDiocese FOREIGN KEY (ToDioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_CongregationMemberTransfer_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_CongregationMemberTransfer_Presences CHECK (FromPresenceId <> ToPresenceId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CongregationMemberTransfer_MemberId' AND object_id = OBJECT_ID('dbo.CongregationMemberTransfer'))
    CREATE INDEX IX_CongregationMemberTransfer_MemberId ON dbo.CongregationMemberTransfer (MemberId, TransferDate);
GO
