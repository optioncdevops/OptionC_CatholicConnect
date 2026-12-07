-- =============================================================================================================
-- Script      : 689_Institution_StaffExit_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN5 item IN5-5 (Doc/Migration/Institution/README.md decisions IN29, IN30, section 5.5; phase decisions T2, T5):
--               Institution.usp_StaffExit_Manage, the Exit tab of Staff Details (feature 3 Staff) on Institution.StaffExit (684).
--               The institution (@InstitutionId) and the caller (@UserId) come from the token (UserContextData), never from the request; a staff row or exit of another
--               institution answers 0 (not found). @StaffId is any live staff row of the person here; the exit belongs to the person (PersonKey, T2).
--               Recording an exit ends every current staff row of the person here on @ExitOn and switches the person's login here off, in one transaction, with the
--               rules of 666 (actions 3 and 6) for a row with a login:
--                 - A row added by a congregation assignment (IN25) is read only here: a person with a current congregation row answers -2 (the congregation ends it).
--                 - Only the Admin (an active Institution.InstitutionUser row of @UserId with PortalRole 1) ends a row marked Admin or a row with a login (-1).
--                 - The login is switched off (Institution.InstitutionUser.IsActive 0, unused tokens used) and dbo.UserDetails.HasInstitutionPortalAccess is cleared
--                   when the account has no active login left in any institution (the rule of 661 action 2, 662 and 666).
--                 - At least one active Admin login must remain: the Admin logins are read WITH (UPDLOCK, HOLDLOCK) inside the transaction first and an exit that
--                   leaves none is rolled back (-11).
--               An exit is not undone here: a person who comes back is added again on the Staff page (a new staff row), and leaving again records a new exit on it.
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = insert (One)       @StaffId, @ExitOn (not in the future, not before the Date From of a current row), @ExitReasonId (active), @EligibleToRehire, @Note.
--                          The exit is stored on the newest current row of the person. Result: the new exit Id; 0 the staff row is not found here; -1 not the Admin;
--                          -2 assigned here by the congregation; -4 the reason is not active; -7 the date is invalid; -9 the person has no current row here (already
--                          left); -11 no active Admin login would remain.
--   2 = update (Two)       @Id: @ExitReasonId, @EligibleToRehire, @Note (the date is kept: the staff rows ended on it). Result 1; 0; -4; -1 not the Admin while a row
--                          the exit ended (the person's rows with DateTo = ExitOn) is marked Admin or had a login (an Institution.InstitutionUser row here, active or
--                          not, on the row or on its account): the rule of action 1.
--   3 = get (Three)        @StaffId: one row for the person (none when the staff row is not found here): Id (NULL when no exit yet; else the newest exit), StaffId,
--                          ExitOn, ExitReasonId, ExitReasonName, EligibleToRehire, Note, IsCurrent (the person has a current row here), IsCongregationAssigned
--                          (a current row added by a congregation assignment), AdminOnly (a current row marked Admin or with a login: only the Admin records the exit; for a
--                          person who has left, a row the newest exit ended was marked Admin or had a login: only the Admin edits the exit, action 2).
--   4 = reasons (Four)     the active exit reasons (Id, Name) in SortOrder.
--   Any other @ActionId: THROW 50001.
-- Indexes     : PK_InstitutionStaff, IX_InstitutionStaff_PersonKey (683), UX_InstitutionUser_UserId_InstitutionId, IX_PasswordReset_UserId_CreatedAt,
--               UX_StaffExit_StaffId, PK_StaffExit, PK_ExitReason. A person has a few staff rows: every action is a handful of seeks.
-- Depends on  : 622, 655, 682, 683, 684.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-04, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_StaffExit_Manage
    @ActionId         int,
    @InstitutionId    int,
    @UserId           int           = NULL,
    @Id               int           = NULL,
    @StaffId          int           = NULL,
    @ExitOn           date          = NULL,
    @ExitReasonId     int           = NULL,
    @EligibleToRehire bit           = NULL,
    @Note             nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 4
        THROW 50001, N'Unknown ActionId.', 1;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Today date = CAST(@Now AS date);
    DECLARE @Key nvarchar(260);

    IF @ActionId = 1        -- insert: end every current row of the person and switch the login off
    BEGIN
        SELECT @Key = PersonKey FROM dbo.InstitutionStaff WHERE Id = @StaffId AND InstitutionId = @InstitutionId AND IsDeleted = 0;
        IF @Key IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Institution.ExitReason WHERE Id = @ExitReasonId AND IsActive = 1)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        DECLARE @CallerIsAdmin bit = CASE WHEN EXISTS (SELECT 1 FROM Institution.InstitutionUser
                                                       WHERE UserId = @UserId AND InstitutionId = @InstitutionId AND IsActive = 1 AND PortalRole = 1) THEN 1 ELSE 0 END;
        DECLARE @Rows TABLE (Id int NOT NULL PRIMARY KEY, DateFrom date NOT NULL, AccountUserId int NULL, IsPortalAdmin bit NOT NULL, CongregationAssignmentId int NULL,
                             HasLogin bit NOT NULL);
        DECLARE @Accounts TABLE (UserId int NOT NULL PRIMARY KEY);
        DECLARE @HadAdmin bit, @ExitId int, @ExitStaffId int;

        BEGIN TRY
            BEGIN TRANSACTION;

            -- The Admin logins first (as 666), then the person's current rows, both under lock: a parallel change waits for this transaction or is seen here.
            SET @HadAdmin = CASE WHEN EXISTS (SELECT 1 FROM Institution.InstitutionUser WITH (UPDLOCK, HOLDLOCK)
                                              WHERE InstitutionId = @InstitutionId AND IsActive = 1 AND PortalRole = 1) THEN 1 ELSE 0 END;

            INSERT INTO @Rows (Id, DateFrom, AccountUserId, IsPortalAdmin, CongregationAssignmentId, HasLogin)
            SELECT s.Id, s.DateFrom, s.AccountUserId, s.IsPortalAdmin, s.CongregationAssignmentId,
                   CASE WHEN s.AccountUserId IS NOT NULL
                          OR EXISTS (SELECT 1 FROM Institution.InstitutionUser AS iu WHERE iu.InstitutionId = s.InstitutionId AND iu.StaffId = s.Id AND iu.IsActive = 1)
                        THEN 1 ELSE 0 END
            FROM dbo.InstitutionStaff AS s WITH (UPDLOCK, HOLDLOCK)
            WHERE s.InstitutionId = @InstitutionId AND s.PersonKey = @Key AND s.IsDeleted = 0 AND s.DateTo IS NULL;

            -- A refusal: nothing written yet, so the (inner) transaction is committed (as -6 of 666 action 1) to keep a caller's transaction alive.
            SET @ExitId = CASE WHEN NOT EXISTS (SELECT 1 FROM @Rows) THEN -9
                               WHEN EXISTS (SELECT 1 FROM @Rows WHERE CongregationAssignmentId IS NOT NULL) THEN -2
                               WHEN @CallerIsAdmin = 0 AND EXISTS (SELECT 1 FROM @Rows WHERE IsPortalAdmin = 1 OR HasLogin = 1) THEN -1
                               WHEN @ExitOn IS NULL OR @ExitOn > @Today OR EXISTS (SELECT 1 FROM @Rows WHERE DateFrom > @ExitOn) THEN -7 END;
            IF @ExitId IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT @ExitId AS Result;
                RETURN;
            END

            SELECT TOP (1) @ExitStaffId = Id FROM @Rows ORDER BY DateFrom DESC, Id DESC;

            -- The accounts that lose the login here: the rows' own links and a login whose staff row is one of them.
            INSERT INTO @Accounts (UserId)
            SELECT AccountUserId FROM @Rows WHERE AccountUserId IS NOT NULL
            UNION
            SELECT iu.UserId FROM Institution.InstitutionUser AS iu INNER JOIN @Rows AS r ON r.Id = iu.StaffId
            WHERE iu.InstitutionId = @InstitutionId AND iu.IsActive = 1;

            UPDATE s
            SET s.DateTo = @ExitOn, s.IsActive = 0, s.AccountUserId = NULL, s.UpdatedBy = @UserId, s.UpdatedAt = @Now
            FROM dbo.InstitutionStaff AS s
            INNER JOIN @Rows AS r ON r.Id = s.Id;

            -- Another row of the same account here (a past row) keeps no link either: the login is gone.
            UPDATE s
            SET s.AccountUserId = NULL, s.UpdatedBy = @UserId, s.UpdatedAt = @Now
            FROM dbo.InstitutionStaff AS s
            INNER JOIN @Accounts AS a ON a.UserId = s.AccountUserId
            WHERE s.InstitutionId = @InstitutionId;

            UPDATE iu
            SET iu.IsActive = 0, iu.UpdatedBy = @UserId, iu.UpdatedAt = @Now
            FROM Institution.InstitutionUser AS iu
            INNER JOIN @Accounts AS a ON a.UserId = iu.UserId
            WHERE iu.InstitutionId = @InstitutionId AND iu.IsActive = 1;

            UPDATE pr
            SET pr.UsedAt = @Now
            FROM Institution.PasswordReset AS pr
            INNER JOIN @Accounts AS a ON a.UserId = pr.UserId
            WHERE pr.UsedAt IS NULL;

            UPDATE u
            SET u.HasInstitutionPortalAccess = 0, u.UpdatedBy = @UserId, u.UpdatedAt = @Now
            FROM dbo.UserDetails AS u
            INNER JOIN @Accounts AS a ON a.UserId = u.Id
            WHERE u.HasInstitutionPortalAccess = 1
              AND NOT EXISTS (SELECT 1 FROM Institution.InstitutionUser AS iu WHERE iu.UserId = u.Id AND iu.IsActive = 1);

            INSERT INTO Institution.StaffExit (InstitutionId, StaffId, ExitOn, ExitReasonId, EligibleToRehire, Note, CreatedBy)
            VALUES (@InstitutionId, @ExitStaffId, @ExitOn, @ExitReasonId, ISNULL(@EligibleToRehire, 0), NULLIF(LTRIM(RTRIM(@Note)), N''), @UserId);

            SET @ExitId = CAST(SCOPE_IDENTITY() AS int);

            IF @HadAdmin = 1 AND NOT EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE InstitutionId = @InstitutionId AND IsActive = 1 AND PortalRole = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -11 AS Result;
                RETURN;
            END

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH

        SELECT @ExitId AS Result;
        RETURN;
    END

    IF @ActionId = 2        -- update: the reason, the rehire flag and the note
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Institution.StaffExit WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Institution.ExitReason WHERE Id = @ExitReasonId AND (IsActive = 1
                       OR Id = (SELECT ExitReasonId FROM Institution.StaffExit WHERE Id = @Id)))
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        -- The rule of action 1 (-1): the exit of a person who had an Admin row or a login is changed by the Admin only. The rows the exit ended (the person's rows
        -- here with DateTo = ExitOn) lost their login link on the exit, so the login is read from Institution.InstitutionUser (active or not) by staff row or account.
        IF NOT EXISTS (SELECT 1 FROM Institution.InstitutionUser
                       WHERE UserId = @UserId AND InstitutionId = @InstitutionId AND IsActive = 1 AND PortalRole = 1)
           AND EXISTS (SELECT 1
                       FROM Institution.StaffExit AS x
                       INNER JOIN dbo.InstitutionStaff AS xs ON xs.Id = x.StaffId
                       INNER JOIN dbo.InstitutionStaff AS s ON s.InstitutionId = x.InstitutionId AND s.PersonKey = xs.PersonKey AND s.IsDeleted = 0 AND s.DateTo = x.ExitOn
                       WHERE x.Id = @Id
                         AND (s.IsPortalAdmin = 1 OR s.AccountUserId IS NOT NULL
                              OR EXISTS (SELECT 1 FROM Institution.InstitutionUser AS iu
                                         WHERE iu.InstitutionId = s.InstitutionId AND (iu.StaffId = s.Id OR iu.UserId = s.UserId))))
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        UPDATE Institution.StaffExit
        SET ExitReasonId = @ExitReasonId, EligibleToRehire = ISNULL(@EligibleToRehire, 0), Note = NULLIF(LTRIM(RTRIM(@Note)), N''), UpdatedBy = @UserId, UpdatedAt = @Now
        WHERE Id = @Id;

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3        -- get: the newest exit of the person, with the person's current state here
    BEGIN
        SELECT @Key = PersonKey FROM dbo.InstitutionStaff WHERE Id = @StaffId AND InstitutionId = @InstitutionId AND IsDeleted = 0;
        IF @Key IS NULL
        BEGIN
            SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
            RETURN;
        END

        SELECT e.Id, e.StaffId, e.ExitOn, e.ExitReasonId, er.Name AS ExitReasonName, e.EligibleToRehire, e.Note,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.InstitutionStaff AS s
                                      WHERE s.InstitutionId = @InstitutionId AND s.PersonKey = @Key AND s.IsDeleted = 0 AND s.DateTo IS NULL) THEN 1 ELSE 0 END AS bit) AS IsCurrent,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.InstitutionStaff AS s
                                      WHERE s.InstitutionId = @InstitutionId AND s.PersonKey = @Key AND s.IsDeleted = 0 AND s.DateTo IS NULL
                                        AND s.CongregationAssignmentId IS NOT NULL) THEN 1 ELSE 0 END AS bit) AS IsCongregationAssigned,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.InstitutionStaff AS s
                                      WHERE s.InstitutionId = @InstitutionId AND s.PersonKey = @Key AND s.IsDeleted = 0 AND s.DateTo IS NULL
                                        AND (s.AccountUserId IS NOT NULL OR s.IsPortalAdmin = 1)) THEN 1
                         WHEN NOT EXISTS (SELECT 1 FROM dbo.InstitutionStaff AS s
                                          WHERE s.InstitutionId = @InstitutionId AND s.PersonKey = @Key AND s.IsDeleted = 0 AND s.DateTo IS NULL)
                              AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff AS s
                                          WHERE s.InstitutionId = @InstitutionId AND s.PersonKey = @Key AND s.IsDeleted = 0 AND s.DateTo = e.ExitOn
                                            AND (s.IsPortalAdmin = 1 OR s.AccountUserId IS NOT NULL
                                                 OR EXISTS (SELECT 1 FROM Institution.InstitutionUser AS iu
                                                            WHERE iu.InstitutionId = s.InstitutionId AND (iu.StaffId = s.Id OR iu.UserId = s.UserId)))) THEN 1
                         ELSE 0 END AS bit) AS AdminOnly
        FROM (SELECT 1 AS One) AS person
        OUTER APPLY (SELECT TOP (1) x.Id, x.StaffId, x.ExitOn, x.ExitReasonId, x.EligibleToRehire, x.Note
                     FROM Institution.StaffExit AS x
                     INNER JOIN dbo.InstitutionStaff AS s ON s.Id = x.StaffId
                     WHERE x.InstitutionId = @InstitutionId AND x.IsDeleted = 0 AND s.PersonKey = @Key AND s.InstitutionId = @InstitutionId
                     ORDER BY x.ExitOn DESC, x.Id DESC) AS e
        LEFT JOIN Institution.ExitReason AS er ON er.Id = e.ExitReasonId;
        RETURN;
    END

    -- 4 = reasons
    SELECT Id, Name
    FROM Institution.ExitReason
    WHERE IsActive = 1
    ORDER BY SortOrder, Id;
END
GO
