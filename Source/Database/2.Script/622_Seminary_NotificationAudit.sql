-- Seminary Portal: notifications (bell and email) and the audit log of the portal. URD sections 7.14, 9.2 (audit), 3.3.1 (every action records the permission group used);
-- Fields and Pages sections 8 (Audit log) and 10. Depends on 612 to 616 (the recipient and the actor are Seminary.UserAccount logins). Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.
--
-- Codes
--   Notification.NotificationType  1 Task Assigned, 2 Due Date Near, 3 Evaluation Sent Back, 4 Evaluation Released, 5 Acknowledgment Received, 6 Petition Submitted, 7 Sponsor Decision,
--                                  8 Status Change, 9 Application Received.
--   Notification.Channel           1 In Portal, 2 Email, 3 Both. EmailStatus 0 Not Needed, 1 Pending, 2 Sent, 3 Failed (EmailAttempts counts the tries).
--   RecordType                     as in Seminary.Document (script 616): 1 Application, 2 Seminarian, 3 Evaluation, 4 Placement, 5 Petition, 6 Status Change, 7 Supervisor Evaluation,
--                                  plus 8 Seminary, 9 Staff, 10 Course, 11 Semester (audit and notifications only).
--   AuditLog.Action                1 Create, 2 Edit, 3 Delete, 4 Release, 5 Confidential View, 6 Refused Request, 7 Sign In, 8 Status Change, 9 Export.
--   AuditLog.PermissionGroup       1 Administration, 2 Formation Decisions (NULL when the action needs no Admin group).
-- The audit log is append-only: the procedures only insert into it.

IF OBJECT_ID(N'Seminary.Notification', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.Notification
    (
        Id               bigint         IDENTITY (1, 1) NOT NULL,
        SeminaryId       int            NOT NULL,
        RecipientUserId  int            NOT NULL,
        NotificationType tinyint        NOT NULL,
        Title            nvarchar(200)  NOT NULL,
        Message          nvarchar(1000) NULL,
        RecordType       tinyint        NULL,
        RecordId         int            NULL,
        Channel          tinyint        NOT NULL CONSTRAINT DF_Notification_Channel DEFAULT (1),
        EmailStatus      tinyint        NOT NULL CONSTRAINT DF_Notification_EmailStatus DEFAULT (0),
        EmailAttempts    tinyint        NOT NULL CONSTRAINT DF_Notification_EmailAttempts DEFAULT (0),
        EmailSentAt      datetime2(3)   NULL,
        ReadAt           datetime2(3)   NULL,
        CreatedAt        datetime2(3)   NOT NULL CONSTRAINT DF_Notification_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Notification PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Notification_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_Notification_Recipient FOREIGN KEY (RecipientUserId) REFERENCES Seminary.UserAccount (Id),
        CONSTRAINT CK_Notification_Type CHECK (NotificationType BETWEEN 1 AND 9),
        CONSTRAINT CK_Notification_Channel CHECK (Channel BETWEEN 1 AND 3),
        CONSTRAINT CK_Notification_EmailStatus CHECK (EmailStatus BETWEEN 0 AND 3),
        CONSTRAINT CK_Notification_RecordType CHECK (RecordType IS NULL OR RecordType BETWEEN 1 AND 11)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Notification') AND name = N'IX_Notification_Recipient')
    CREATE NONCLUSTERED INDEX IX_Notification_Recipient ON Seminary.Notification (RecipientUserId, SeminaryId, Id DESC) INCLUDE (NotificationType, Title, ReadAt, RecordType, RecordId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Notification') AND name = N'IX_Notification_Unread')
    CREATE NONCLUSTERED INDEX IX_Notification_Unread ON Seminary.Notification (RecipientUserId, SeminaryId) WHERE ReadAt IS NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Notification') AND name = N'IX_Notification_EmailQueue')
    CREATE NONCLUSTERED INDEX IX_Notification_EmailQueue ON Seminary.Notification (Id) INCLUDE (EmailAttempts) WHERE EmailStatus IN (1, 3);
GO

IF OBJECT_ID(N'Seminary.AuditLog', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.AuditLog
    (
        Id              bigint         IDENTITY (1, 1) NOT NULL,
        SeminaryId      int            NULL,
        UserId          int            NULL,
        PermissionGroup tinyint        NULL,
        Page            nvarchar(100)  NOT NULL,
        RecordType      tinyint        NULL,
        RecordId        int            NULL,
        Action          tinyint        NOT NULL,
        Detail          nvarchar(1000) NULL,
        CreatedAt       datetime2(3)   NOT NULL CONSTRAINT DF_AuditLog_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_AuditLog PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_AuditLog_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_AuditLog_User FOREIGN KEY (UserId) REFERENCES Seminary.UserAccount (Id),
        CONSTRAINT CK_AuditLog_Group CHECK (PermissionGroup IS NULL OR PermissionGroup IN (1, 2)),
        CONSTRAINT CK_AuditLog_Action CHECK (Action BETWEEN 1 AND 9),
        CONSTRAINT CK_AuditLog_RecordType CHECK (RecordType IS NULL OR RecordType BETWEEN 1 AND 11)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.AuditLog') AND name = N'IX_AuditLog_Seminary')
    CREATE NONCLUSTERED INDEX IX_AuditLog_Seminary ON Seminary.AuditLog (SeminaryId, CreatedAt DESC, Id DESC) INCLUDE (UserId, Action, Page, RecordType, RecordId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.AuditLog') AND name = N'IX_AuditLog_Record')
    CREATE NONCLUSTERED INDEX IX_AuditLog_Record ON Seminary.AuditLog (RecordType, RecordId, Id DESC) WHERE RecordType IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.AuditLog') AND name = N'IX_AuditLog_User')
    CREATE NONCLUSTERED INDEX IX_AuditLog_User ON Seminary.AuditLog (UserId, CreatedAt DESC, Id DESC) WHERE UserId IS NOT NULL;
GO
