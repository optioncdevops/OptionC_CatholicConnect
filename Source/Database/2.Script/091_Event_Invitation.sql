-- Event phase 4 (Ticketing and Registration Setup), part 4: the e-mail invitations of an event and the event header of the marketing (share) page. Tables
-- Event.Invitation and Event.InvitationRecipient, procedure Event.usp_Invitation_Manage. Replaces the legacy procedure [EMS].[SaveSendInvitation] (1 get, 2 save),
-- whose body is not available: the rules are re-specified from the callers (EMS_SendInvitationsController, sent-invitations.js, SendInvitations.cshtml,
-- Marketing.cshtml) and recorded as decisions of .claude/phases/Event/phase-4-ticketing-and-registration-setup/PHASE.md (P4-18 to P4-22).
-- An invitation is a subject (150), a message (2000, optional) and 1 to 50 recipients (the validator); each recipient row keeps its e-mail, its status (1 Not Sent,
-- 2 Sent) and when it was sent. Mail sending is off (SMTPMailConfig:SendMailFlag = 0, decision EV8): the invitation is stored with every recipient Not Sent and the
-- service marks the recipients the shared mail service did send (ActionId 2). An e-mail is invited to an event at most once (the legacy page refused an address of
-- the "Invitation already sent to" list).
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data.
-- Result codes (one result set, one row: Result): > 0 the new invitation id, 1 done, 0 the event is not found in the parish, -1 a recipient is already invited to the
-- event, -6 the event is Completed (the legacy hid the Promotions menu of a Completed event).
-- Event.usp_Invitation_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)          @Subject, @Message, @Recipients (the e-mails, comma separated); locks the event row (UPDLOCK); Result = the new id, or 0 / -1 / -6
--   2 = mark sent (Two)                     @Id (the invitation), @Recipients (the e-mails the mail service sent); Result = the rows marked (0 when the invitation is not of
--                                           the event of the parish)
--   3 = list (Three)                        three result sets: the event header (EventName, IsCompleted, IsModuleEnabled = 1: no module switch; no row when the event is
--                                           not of the parish), one page of the recipients (prefix search on the e-mail; sort createdAt (newest first, the default) or
--                                           email), the total count
--   4 = share header (Four)                 one row: EventName, IsCompleted; no row when the event is not of the parish (the share links are built by the service)
-- Indexes: UX_InvitationRecipient_EventId_Email (EventId, Email) (the once-per-event rule, the e-mail sort and the prefix search), IX_InvitationRecipient_EventId_Id
-- (EventId, Id) (newest first), both covering the list; IX_InvitationRecipient_InvitationId and IX_Invitation_EventId (the foreign keys).
-- Writes: SET XACT_ABORT ON, one transaction, UPDLOCK + HOLDLOCK on the once-per-event check, the unique-index errors 2601 / 2627 answered -1.
-- Depends on: 082_dbo_Event.sql, 083_Event_Event.sql. Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-13, scratch database CcEventScratch, 100,000 recipients of one event plus 3 of another, inserted inside a transaction that was rolled back;
-- SET STATISTICS IO ON, actual plans):
--   ActionId 3, default (newest first), page 1:   InvitationRecipient 3 reads (Index Seek IX_InvitationRecipient_EventId_Id ORDERED BACKWARD + Top, no Sort),
--                                                 Invitation 20 (10 primary-key seeks); total count 704 reads (seek of the event range).
--   createdAt ascending / email ascending / email descending, page 1: 3 reads each (IX_..._EventId_Id forward, UX_..._EventId_Email forward / backward), no Sort.
--   search "r00012" (10 matches):                 page 4 reads, count 4 reads (range seek of UX_InvitationRecipient_EventId_Email).
--   last page (10,000):                           700 reads (the index read to the offset), count 704.
--   another event (3 recipients):                 page 3, count 3 reads.

IF OBJECT_ID(N'Event.Invitation', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Invitation
    (
        Id        int            IDENTITY (1, 1) NOT NULL,
        EventId   int            NOT NULL,
        Subject   nvarchar(150)  NOT NULL,
        Message   nvarchar(2000) NULL,
        CreatedBy int            NULL,
        CreatedAt datetime2(3)   NOT NULL CONSTRAINT DF_Invitation_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Invitation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Invitation_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id)
    );
    CREATE INDEX IX_Invitation_EventId ON Event.Invitation (EventId);
END
GO

IF OBJECT_ID(N'Event.InvitationRecipient', N'U') IS NULL
BEGIN
    CREATE TABLE Event.InvitationRecipient
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        InvitationId int           NOT NULL,
        EventId      int           NOT NULL,
        Email        nvarchar(255) NOT NULL,
        Status       tinyint       NOT NULL CONSTRAINT DF_InvitationRecipient_Status DEFAULT (1),
        SentAt       datetime2(3)  NULL,
        CONSTRAINT PK_InvitationRecipient PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_InvitationRecipient_Invitation FOREIGN KEY (InvitationId) REFERENCES Event.Invitation (Id),
        CONSTRAINT FK_InvitationRecipient_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_InvitationRecipient_Status CHECK (Status IN (1, 2))
    );
    CREATE UNIQUE INDEX UX_InvitationRecipient_EventId_Email ON Event.InvitationRecipient (EventId, Email) INCLUDE (InvitationId, Status, SentAt);
    CREATE INDEX IX_InvitationRecipient_EventId_Id ON Event.InvitationRecipient (EventId, Id) INCLUDE (InvitationId, Email, Status, SentAt);
    CREATE INDEX IX_InvitationRecipient_InvitationId ON Event.InvitationRecipient (InvitationId);
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Invitation_Manage
    @ActionId       int,
    @ParishId       int            = NULL,
    @UserId         int            = NULL,
    @EventId        int            = NULL,
    @Id             int            = NULL,
    @Subject        nvarchar(150)  = NULL,
    @Message        nvarchar(2000) = NULL,
    @Recipients     nvarchar(max)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;
    DECLARE @List TABLE (Email nvarchar(255) NOT NULL PRIMARY KEY);

    SET @Subject = LTRIM(RTRIM(@Subject));
    SET @Message = NULLIF(LTRIM(RTRIM(@Message)), N'');
    IF @ActionId IN (1, 2)
        INSERT INTO @List (Email)
        SELECT DISTINCT CAST(LTRIM(RTRIM(s.value)) AS nvarchar(255)) FROM STRING_SPLIT(@Recipients, N',') AS s WHERE LTRIM(RTRIM(s.value)) <> N'';

    IF @ActionId = 1        -- insert the invitation and its recipients (all Not Sent)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0;
            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF Event.fn_EventIsCompleted(@EventId) = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.InvitationRecipient AS r WITH (UPDLOCK, HOLDLOCK) INNER JOIN @List AS l ON l.Email = r.Email WHERE r.EventId = @EventId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            INSERT INTO Event.Invitation (EventId, Subject, Message, CreatedBy) VALUES (@EventId, @Subject, @Message, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Event.InvitationRecipient (InvitationId, EventId, Email) SELECT @NewId, @EventId, l.Email FROM @List AS l;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- mark the recipients the mail service sent
    BEGIN
        UPDATE r
        SET Status = 2, SentAt = SYSUTCDATETIME()
        FROM Event.InvitationRecipient AS r
        INNER JOIN @List AS l ON l.Email = r.Email
        WHERE r.InvitationId = @Id AND r.EventId = @EventId
          AND EXISTS (SELECT 1 FROM dbo.Event AS e WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0);

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 3   -- list: the event header, one page of the recipients, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(1 AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

        -- One statement per sort and direction, so each reads one index in its order (no sort operator); the page rows are joined to their invitation by its
        -- primary key for the subject and the date. An unknown sort falls back to the newest first.
        IF @SortBy = N'email' AND @SortDescending = 1
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR r.Email LIKE @Search + N'%')
                  ORDER BY r.Email DESC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Email DESC
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'email'
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR r.Email LIKE @Search + N'%')
                  ORDER BY r.Email ASC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Email ASC
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'createdAt' AND @SortDescending = 0
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR r.Email LIKE @Search + N'%')
                  ORDER BY r.Id ASC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Id ASC
            OPTION (RECOMPILE);
        ELSE
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR r.Email LIKE @Search + N'%')
                  ORDER BY r.Id DESC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Id DESC
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.InvitationRecipient AS r
        WHERE r.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR r.Email LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 4   -- the event header of the share page
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted
        FROM dbo.Event AS e
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
