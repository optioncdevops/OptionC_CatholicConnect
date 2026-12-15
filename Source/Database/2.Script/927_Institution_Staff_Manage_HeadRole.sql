-- =============================================================================================================
-- Script      : 927_Institution_Staff_Manage_HeadRole.sql (re-creates Institution.usp_Staff_Manage of 827; every action as 827 except the Head role rule below)
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN3 item IN3-4 (Doc/Migration/Institution/README.md decisions IN10, IN15, IN25, IN29, IN32, section 5.2): Institution.usp_Staff_Manage,
--               the Staff page of the Institution portal (feature 3). The institution (@InstitutionId) and the caller (@UserId) come from the token (UserContextData),
--               never from the request; every row read or written belongs to @InstitutionId, so an id of another institution answers 0 (not found).
--               A staff person is a person entered by the institution (names, e-mail, phone, address) or an existing person picked from the institution's diocese:
--               a parish member (Parish.Member), a pastor (dbo.UserDetails with role 6) or a religious (dbo.ReligiousPerson). Only the names of a picked person are
--               copied onto the staff row when it is added; the e-mail and the mobile are copied only when Can Sign In is switched on (action 7: the invitation of 822
--               needs the e-mail on the row), so a person nobody invites leaves no contact copy here.
--               Source shown on the list (computed, never stored): 1 Entered By The Institution, 2 Assigned By Congregation (CongregationAssignmentId, IN25),
--               3 Parish Member, 4 Pastor, 5 Religious.
--               Rules:
--                 - A role change ends the current row the day before the new Date From and adds a new row with the new role (history, IN29); the login, the Admin flag
--                   and the access given (Institution.UserModuleAccess hangs off the account) move to the new row. The new Date From may not be in the future (-19).
--                 - The role history joins the rows of one person by dbo.InstitutionStaff.PersonKey (622, computed from the e-mail, else the names, of an entered
--                   person). Editing the e-mail or the names of an entered person writes the same names and e-mail on every live row of the old key in the same
--                   transaction, so the history (and the login-move lookup of actions 3 and 6) stays joined; a new key another person here already has is refused (-21).
--                 - The e-mail of a row whose person has or had a login here (AccountUserId, or an Institution.InstitutionUser row of an account with that e-mail) is
--                   read only for everyone (-20): the login and the invitation are tied to it.
--                 - A row added by a congregation assignment (IN25) is read only here: edit, end and delete answer -2; Can Sign In (7, 8) and Admin (9) are allowed.
--                 - A second current row for a person who has a current congregation row here is refused (-6, "This Person Is Already Assigned Here By The Congregation.").
--                 - Only the Admin (an active Institution.InstitutionUser row of @UserId with PortalRole 1) switches Can Sign In (7, 8) and the Admin flag (9), updates,
--                   ends or deletes a row marked Admin, and ends or deletes a row with a login (only the Admin removes someone's login) (-1).
--                 - Ending or deleting a row with a login: when the person keeps another current row here, the login moves to it; otherwise the login is switched off
--                   (Institution.InstitutionUser.IsActive 0, unused tokens used) and dbo.UserDetails.HasInstitutionPortalAccess is cleared when the account has no active
--                   login left in any institution (the rule of 822 action 2 and 823).
--                 - At least one active Admin login must remain: the institution's active Admin logins are read WITH (UPDLOCK, HOLDLOCK) inside the transaction before
--                   the change, and a change that leaves none is rolled back (-11).
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = insert (One)       @PersonSource 1 (entered: @FirstName, @LastName, @Email, @Phone, address) or 3 / 4 / 5 with @PersonId; @JobRoleId, @DateFrom, @Notes.
--                          Result: the new staff id; -4 not an active job role here; -5 the person is not in the diocese; -6 assigned here by the congregation (checked
--                          inside the transaction under UPDLOCK, HOLDLOCK); -7 the person already holds that job role here (UX_InstitutionStaff_Current); -22 the job role
--                          is a Head role (category 1) another person currently holds here (926): the result row also carries HolderName.
--   2 = update (Two)       @Id (a current row), @JobRoleId, @DateFrom, @Notes and, for an entered person, the names, e-mail, phone and address. A different @JobRoleId is a
--                          role change (see the rules; @DateFrom must be after the current Date From, else -8, and not in the future, else -19). Result: the id of the current
--                          row (the new one after a role change); 0 not found; -1; -2; -4; -7; -8; -9 the row has ended; -11; -19; -20 the e-mail is read only; -21 another
--                          person here already has the new e-mail or names; -22 the new job role of a role change is a Head role another person currently holds (with
--                          HolderName).
--   3 = delete (Three)     @Id: soft delete (a row entered by mistake). Result 1; 0; -1; -2; -11.
--   4 = get by id (Four)   @Id: result 1 the row (empty when not found); result 2 the role history of the same person here (every live row, newest first).
--   5 = get list (Five)    @Status (1 current, 2 past, NULL all), @JobRoleId, @Source (1 to 5) and the paging parameters. Result 1 one page; result 2 TotalCount.
--                          Sort whitelist: Name (default), JobRole, Category, Source, DateFrom, DateTo; tie-breaker Id. @Search matches anywhere in the name, the e-mail
--                          and the job role (contains): kept on purpose, the list reads the staff of one institution only (a few hundred rows at most, one school or
--                          hospital), whose names are resolved from the picked person first, so no index could serve a prefix either and the cost is the same.
--   6 = end (Six)          @Id (a current row), @DateTo (not before its Date From, else -14). Result 1; 0; -1; -2; -9; -11.
--   7 = sign in on (Seven) Admin only. @Id (a current row). Fills an empty e-mail, phone and the names from the picked person; when the e-mail's account already has an
--                          active login here, only links the row to it (-16). Result: the staff id, which the API then invites (822 action 1 with @StaffId; an existing
--                          account gets the access mail, IN19); 0; -1; -9; -10 no e-mail; -16 already signed in (nothing to invite).
--   8 = sign in off (Eight) Admin only. @Id: switches the login of the row's account in this institution off (every row of that account loses AccountUserId).
--                          Result 1 (also when the row had no login); 0; -1; -11.
--   9 = admin flag (Nine)  Admin only. @Id (a current row), @IsPortalAdmin. Keeps Institution.InstitutionUser.PortalRole of the row's account in step (1 when one of its
--                          current rows here is marked Admin, else 2). Result 1; 0; -1; -9; -11.
--   10 = person search (Ten) @PersonSource 3 / 4 / 5, @Search (required by the API, 3 to 100 characters; fewer finds nobody here too), paging: the adult, living,
--                          not archived members, the active pastors or the adult, living religious of the institution's diocese whose last name, first name or e-mail
--                          starts with @Search (wildcards of the typed text escaped). Result 1 the page (Id, Name, ParishName, Kind: no contact data); result 2 TotalCount.
--                          Living: a member without a live Parish.Funeral row and still active (079 makes the member inactive); a religious without a live
--                          dbo.CongregationMember row in status 7 Deceased. Adult: DateOfBirth at least 18 years before today (Parish.Member and dbo.ReligiousPerson
--                          carry a required DateOfBirth; a pastor has no birth date and is an adult by the role).
--   Any other @ActionId: THROW 50001.
-- Indexes     : IX_InstitutionStaff_List (InstitutionId ...), UX_InstitutionStaff_Current, PK_InstitutionStaff, IX_InstitutionStaff_AccountUserId, PK_JobRole, IX_JobRole_List,
--               UX_InstitutionUser_UserId_InstitutionId, IX_InstitutionUser_InstitutionId, IX_PasswordReset_UserId_CreatedAt, UX_UserDetails_Email, IX_Member_List,
--               IX_ReligiousPerson_Diocese, IX_UserDetails_DioceseId_PrimaryRoleId, IX_Parish_List, UX_Funeral_MemberId.
--               The list reads the staff rows of one institution (a few hundred at most: one school or hospital) through IX_InstitutionStaff_List and sorts them after the
--               names are resolved from the picked person, so the sort runs on that small set (OPTION (RECOMPILE)). The person search reads a whole diocese: the prefix
--               predicates on LastName / FirstName are SARGable on IX_Member_List (per parish) and IX_ReligiousPerson_Diocese. Plan check on 100,000 rows: Not Run (no
--               database) - REQUIRED before release for action 10 (members of a large diocese) and action 5.
-- Depends on  : 621 (Institution.JobRole), 622 (dbo.InstitutionStaff), 064 (Parish.Member), 072 (dbo.ReligiousPerson), 079 (Parish.Funeral), 471 (dbo.CongregationMember),
--               816 (Institution.InstitutionUser, PasswordReset), 813.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : 827 written 2026-12-02 and applied; this script written 2026-12-15.
-- Changes in 927 (owner decision 2026-12-15, one current holder per Head role, script 926):
--   - Actions 1 and 2 (role change): inside the transaction, a current row of ANOTHER person (PersonKey differs) in the same job role of category 1 Head, read
--     WITH (UPDLOCK, HOLDLOCK), refuses the save with -22 and the holder's name (HolderName: the names on the row, else those of the picked religious, pastor or
--     member, as a congregation row carries none). The same person in the same role stays -7. A unique violation of UX_StaffHeadRole (926) that still occurs
--     (a writer that does not take these locks) answers -22 without a name.
-- Changes to this unapplied script (review, IN3):
--   - The ActionId branches run in order 1 to 10 (a shared row prelude for 2, 3, 4, 6 to 9 and one shared transaction for the writes of 3, 6, 8 and 9 at the end).
--   - S1: a caller who is not the Admin may not update a row marked Admin at all (-1, also without a role change); new -20: the e-mail of a row whose person has or
--     had a login here is read only.
--   - S2: person search (10) needs Manage on Staff (API), matches the start of the last name, first name or e-mail only, needs 3 characters, leaves out archived,
--     deceased and minor members and deceased or minor religious, and answers Id, Name, ParishName, Kind (no e-mail, mobile or member code). Action 1 no longer copies
--     the picked person's e-mail and mobile onto the row; action 7 copies them.
--   - S3: delete (3) and end (6) of a row with a login (AccountUserId, or an active login whose staff row it is) are the Admin's only (-1).
--   - Finding 1: editing an entered person's e-mail or names updates every live row of the old PersonKey in the same transaction (history kept); new -21 when
--     another person here already has the new key (checked under UPDLOCK, HOLDLOCK).
--   - Finding 2: new -19: the Date From of a role change may not be in the future.
--   - Finding 3: the active Admin logins are read WITH (UPDLOCK, HOLDLOCK) inside the transaction of 3, 6, 8, 9 and of a role change of a row with a login.
--   - Finding 4: the -6 congregation check of action 1 runs inside the insert's transaction WITH (UPDLOCK, HOLDLOCK).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_Staff_Manage
    @ActionId       int,
    @InstitutionId  int,
    @UserId         int,
    @Id             int           = NULL,
    @PersonSource   tinyint       = NULL,
    @PersonId       int           = NULL,
    @FirstName      nvarchar(100) = NULL,
    @LastName       nvarchar(100) = NULL,
    @Email          nvarchar(255) = NULL,
    @Phone          nvarchar(20)  = NULL,
    @AddressLine1   nvarchar(255) = NULL,
    @AddressLine2   nvarchar(255) = NULL,
    @City           nvarchar(100) = NULL,
    @StateId        int           = NULL,
    @ZipCode        nvarchar(10)  = NULL,
    @CountryId      int           = NULL,
    @JobRoleId      int           = NULL,
    @DateFrom       date          = NULL,
    @DateTo         date          = NULL,
    @Notes          nvarchar(1000) = NULL,
    @IsPortalAdmin  bit           = NULL,
    @Status         tinyint       = NULL,
    @Source         tinyint       = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 20,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 10
        THROW 50001, N'Unknown ActionId.', 1;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Today date = CAST(@Now AS date);
    DECLARE @SearchText nvarchar(100) = NULLIF(LTRIM(RTRIM(@Search)), N'');
    DECLARE @EscapedSearch nvarchar(400) = REPLACE(REPLACE(REPLACE(@SearchText, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]');
    DECLARE @DioceseId int = (SELECT DioceseId FROM dbo.Institution WHERE Id = @InstitutionId AND IsDeleted = 0);
    DECLARE @CallerIsAdmin bit = CASE WHEN EXISTS (SELECT 1 FROM Institution.InstitutionUser
                                                   WHERE UserId = @UserId AND InstitutionId = @InstitutionId AND IsActive = 1 AND PortalRole = 1) THEN 1 ELSE 0 END;
    DECLARE @Result int, @HadAdmin bit, @HolderName nvarchar(201);

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Institution.JobRole WHERE Id = @JobRoleId AND InstitutionId = @InstitutionId AND IsDeleted = 0 AND IsActive = 1)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        DECLARE @MemberId int, @PersonUserId int, @ReligiousPersonId int;
        DECLARE @NewFirst nvarchar(100), @NewLast nvarchar(100), @NewEmail nvarchar(255), @NewPhone nvarchar(20);

        -- A picked person gives only the names here; the e-mail and the mobile are copied when Can Sign In is switched on (action 7).
        IF @PersonSource = 1
            SELECT @NewFirst = LTRIM(RTRIM(@FirstName)), @NewLast = LTRIM(RTRIM(@LastName)), @NewEmail = NULLIF(LTRIM(RTRIM(@Email)), N''),
                   @NewPhone = NULLIF(LTRIM(RTRIM(@Phone)), N'');
        ELSE IF @PersonSource = 3
            SELECT @MemberId = m.Id, @NewFirst = m.FirstName, @NewLast = m.LastName
            FROM Parish.Member AS m
            INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0
            WHERE m.Id = @PersonId AND m.IsDeleted = 0 AND m.IsArchived = 0;
        ELSE IF @PersonSource = 4
            SELECT @PersonUserId = u.Id, @NewFirst = u.FirstName, @NewLast = u.LastName
            FROM dbo.UserDetails AS u
            WHERE u.Id = @PersonId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
              AND (u.PrimaryRoleId = 6 OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = 6));
        ELSE IF @PersonSource = 5
            SELECT @ReligiousPersonId = r.Id, @NewFirst = r.FirstName, @NewLast = r.LastName
            FROM dbo.ReligiousPerson AS r
            WHERE r.Id = @PersonId AND r.DioceseId = @DioceseId AND r.IsDeleted = 0;

        IF @PersonSource IN (3, 4, 5) AND COALESCE(@MemberId, @PersonUserId, @ReligiousPersonId) IS NULL OR @PersonSource NOT IN (1, 3, 4, 5) OR @DioceseId IS NULL
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        -- The person key of dbo.InstitutionStaff.PersonKey (622) for the new row: a current congregation row of the same person here refuses it (IN25).
        DECLARE @InsertKey nvarchar(260) = CASE WHEN @MemberId IS NOT NULL THEN N'M' + CAST(@MemberId AS nvarchar(12))
                                                WHEN @PersonUserId IS NOT NULL THEN N'U' + CAST(@PersonUserId AS nvarchar(12))
                                                WHEN @ReligiousPersonId IS NOT NULL THEN N'R' + CAST(@ReligiousPersonId AS nvarchar(12))
                                                WHEN @NewEmail IS NOT NULL THEN N'E' + LOWER(@NewEmail)
                                                ELSE N'N' + LOWER(CONCAT(@NewFirst, N' ', @NewLast)) END;

        BEGIN TRY
            BEGIN TRANSACTION;

            -- Under UPDLOCK, HOLDLOCK: a congregation row of the same person added by another session meanwhile waits for this transaction or is seen here.
            IF EXISTS (SELECT 1 FROM dbo.InstitutionStaff WITH (UPDLOCK, HOLDLOCK)
                       WHERE InstitutionId = @InstitutionId AND IsDeleted = 0 AND DateTo IS NULL AND CongregationAssignmentId IS NOT NULL AND PersonKey = @InsertKey)
            BEGIN
                COMMIT TRANSACTION;     -- nothing written yet: ending the (inner) transaction this way keeps a caller's transaction alive
                SELECT -6 AS Result;
                RETURN;
            END

            -- One current holder per Head role (926): another person's current row in this role refuses the save, with the holder's name (-22).
            SELECT TOP (1) @HolderName = LTRIM(RTRIM(CONCAT(COALESCE(h.FirstName, rp.FirstName, pu.FirstName, pm.FirstName), N' ',
                                                            COALESCE(h.LastName, rp.LastName, pu.LastName, pm.LastName))))
            FROM dbo.InstitutionStaff AS h WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN Institution.JobRole AS hr ON hr.Id = h.JobRoleId AND hr.RoleCategoryId = 1
            LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = h.ReligiousPersonId
            LEFT JOIN dbo.UserDetails AS pu ON pu.Id = h.UserId
            LEFT JOIN Parish.Member AS pm ON pm.Id = h.MemberId
            WHERE h.InstitutionId = @InstitutionId AND h.JobRoleId = @JobRoleId AND h.DateTo IS NULL AND h.IsDeleted = 0 AND h.PersonKey <> @InsertKey
            ORDER BY h.Id;

            IF @@ROWCOUNT > 0
            BEGIN
                COMMIT TRANSACTION;     -- nothing written yet (as -6)
                SELECT -22 AS Result, @HolderName AS HolderName;
                RETURN;
            END

            INSERT INTO dbo.InstitutionStaff (InstitutionId, MemberId, UserId, ReligiousPersonId, FirstName, LastName, Email, Phone, AddressLine1, AddressLine2, City, StateId,
                                              ZipCode, CountryId, JobRoleId, DateFrom, IsActive, Notes, CreatedBy)
            VALUES (@InstitutionId, @MemberId, @PersonUserId, @ReligiousPersonId, @NewFirst, @NewLast, @NewEmail, @NewPhone,
                    CASE WHEN @PersonSource = 1 THEN NULLIF(LTRIM(RTRIM(@AddressLine1)), N'') END, CASE WHEN @PersonSource = 1 THEN NULLIF(LTRIM(RTRIM(@AddressLine2)), N'') END,
                    CASE WHEN @PersonSource = 1 THEN NULLIF(LTRIM(RTRIM(@City)), N'') END, CASE WHEN @PersonSource = 1 THEN @StateId END,
                    CASE WHEN @PersonSource = 1 THEN NULLIF(LTRIM(RTRIM(@ZipCode)), N'') END, CASE WHEN @PersonSource = 1 THEN @CountryId END,
                    @JobRoleId, @DateFrom, 1, NULLIF(LTRIM(RTRIM(@Notes)), N''), @UserId);

            SET @Result = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StaffHeadRole%'
            BEGIN
                SELECT -22 AS Result, CAST(NULL AS nvarchar(201)) AS HolderName;
                RETURN;
            END;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -7 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH

        SELECT @Result AS Result;
        RETURN;
    END

    -- Shared prelude of the actions on one row of the institution (2, 3, 4, 6, 7, 8, 9).
    DECLARE @RowDateFrom date, @RowDateTo date, @RowJobRoleId int, @RowAccount int, @RowKey nvarchar(260), @RowAdmin bit, @RowCongregation int, @RowEntered bit,
            @RowEmail nvarchar(255), @RowHasLogin bit;

    IF @ActionId NOT IN (5, 10)
    BEGIN
        SELECT @RowDateFrom = s.DateFrom, @RowDateTo = s.DateTo, @RowJobRoleId = s.JobRoleId, @RowAccount = s.AccountUserId, @RowKey = s.PersonKey,
               @RowAdmin = s.IsPortalAdmin, @RowCongregation = s.CongregationAssignmentId, @RowEmail = s.Email,
               @RowEntered = CASE WHEN s.MemberId IS NULL AND s.UserId IS NULL AND s.ReligiousPersonId IS NULL THEN 1 ELSE 0 END,
               @RowHasLogin = CASE WHEN s.AccountUserId IS NOT NULL
                                     OR EXISTS (SELECT 1 FROM Institution.InstitutionUser AS iu
                                                WHERE iu.InstitutionId = s.InstitutionId AND iu.StaffId = s.Id AND iu.IsActive = 1) THEN 1 ELSE 0 END
        FROM dbo.InstitutionStaff AS s
        WHERE s.Id = @Id AND s.InstitutionId = @InstitutionId AND s.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId = 4
            BEGIN
                SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
                SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
            END
            ELSE
                SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId IN (2, 3, 6) AND @RowCongregation IS NOT NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @ActionId IN (2, 6, 7, 9) AND @RowDateTo IS NOT NULL
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 2        -- update (a role change ends the row and adds a new one)
    BEGIN
        -- A row marked Admin is the Admin's only, also without a role change (S1).
        IF @RowAdmin = 1 AND @CallerIsAdmin = 0
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Institution.JobRole WHERE Id = @JobRoleId AND InstitutionId = @InstitutionId AND IsDeleted = 0 AND (IsActive = 1 OR Id = @RowJobRoleId))
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF @JobRoleId <> @RowJobRoleId AND @DateFrom <= @RowDateFrom
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        IF @JobRoleId <> @RowJobRoleId AND @DateFrom > @Today
        BEGIN
            SELECT -19 AS Result;
            RETURN;
        END

        DECLARE @EditEmail nvarchar(255) = NULLIF(LTRIM(RTRIM(@Email)), N'');

        -- The e-mail of a person who has or had a login here is read only (S1): the login and its invitation are tied to it.
        IF @RowEntered = 1 AND ISNULL(@EditEmail, N'') <> ISNULL(@RowEmail, N'')
           AND (   @RowAccount IS NOT NULL
                OR EXISTS (SELECT 1 FROM dbo.InstitutionStaff AS o
                           WHERE o.InstitutionId = @InstitutionId AND o.IsDeleted = 0 AND o.PersonKey = @RowKey AND o.AccountUserId IS NOT NULL)
                OR EXISTS (SELECT 1 FROM Institution.InstitutionUser AS iu
                           INNER JOIN dbo.UserDetails AS u ON u.Id = iu.UserId AND u.IsDeleted = 0
                           WHERE iu.InstitutionId = @InstitutionId AND u.Email = @RowEmail))
        BEGIN
            SELECT -20 AS Result;
            RETURN;
        END

        -- The person key after the edit (the PersonKey expression of 622 over the new values; a picked person keeps its key).
        DECLARE @EditKey nvarchar(260) = CASE WHEN @RowEntered = 0 THEN @RowKey
                                              WHEN @EditEmail IS NOT NULL THEN N'E' + LOWER(@EditEmail)
                                              ELSE N'N' + LOWER(CONCAT(LTRIM(RTRIM(@FirstName)), N' ', LTRIM(RTRIM(@LastName)))) END;

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @JobRoleId <> @RowJobRoleId
            BEGIN
                -- One current holder per Head role (926): another person's current row in this role refuses the save, with the holder's name (-22).
                SELECT TOP (1) @HolderName = LTRIM(RTRIM(CONCAT(COALESCE(h.FirstName, rp.FirstName, pu.FirstName, pm.FirstName), N' ',
                                                                COALESCE(h.LastName, rp.LastName, pu.LastName, pm.LastName))))
                FROM dbo.InstitutionStaff AS h WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN Institution.JobRole AS hr ON hr.Id = h.JobRoleId AND hr.RoleCategoryId = 1
                LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = h.ReligiousPersonId
                LEFT JOIN dbo.UserDetails AS pu ON pu.Id = h.UserId
                LEFT JOIN Parish.Member AS pm ON pm.Id = h.MemberId
                WHERE h.InstitutionId = @InstitutionId AND h.JobRoleId = @JobRoleId AND h.DateTo IS NULL AND h.IsDeleted = 0 AND h.PersonKey <> @RowKey
                ORDER BY h.Id;

                IF @@ROWCOUNT > 0
                BEGIN
                    COMMIT TRANSACTION;     -- nothing written yet (as -6)
                    SELECT -22 AS Result, @HolderName AS HolderName;
                    RETURN;
                END
            END

            -- A role change of a row with a login moves the login: the Admin logins are read under lock first (finding 3).
            IF @JobRoleId <> @RowJobRoleId AND @RowAccount IS NOT NULL
                SET @HadAdmin = CASE WHEN EXISTS (SELECT 1 FROM Institution.InstitutionUser WITH (UPDLOCK, HOLDLOCK)
                                                  WHERE InstitutionId = @InstitutionId AND IsActive = 1 AND PortalRole = 1) THEN 1 ELSE 0 END;

            -- A new key of an entered person: refused when another person here already has it; otherwise every live row of the old key follows (history kept).
            IF @EditKey <> @RowKey
            BEGIN
                IF EXISTS (SELECT 1 FROM dbo.InstitutionStaff WITH (UPDLOCK, HOLDLOCK)
                           WHERE InstitutionId = @InstitutionId AND IsDeleted = 0 AND PersonKey = @EditKey)
                BEGIN
                    COMMIT TRANSACTION; -- nothing written yet (as -6 of action 1)
                    SELECT -21 AS Result;
                    RETURN;
                END

                UPDATE dbo.InstitutionStaff
                SET FirstName = LTRIM(RTRIM(@FirstName)), LastName = LTRIM(RTRIM(@LastName)), Email = @EditEmail, UpdatedBy = @UserId, UpdatedAt = @Now
                WHERE InstitutionId = @InstitutionId AND IsDeleted = 0 AND PersonKey = @RowKey AND Id <> @Id
                  AND MemberId IS NULL AND UserId IS NULL AND ReligiousPersonId IS NULL;
            END

            -- The person's own fields: only for a person entered by the institution (a picked person keeps the copy taken when it was added).
            UPDATE dbo.InstitutionStaff
            SET FirstName = CASE WHEN @RowEntered = 1 THEN LTRIM(RTRIM(@FirstName)) ELSE FirstName END,
                LastName = CASE WHEN @RowEntered = 1 THEN LTRIM(RTRIM(@LastName)) ELSE LastName END,
                Email = CASE WHEN @RowEntered = 1 THEN @EditEmail ELSE Email END,
                Phone = CASE WHEN @RowEntered = 1 THEN NULLIF(LTRIM(RTRIM(@Phone)), N'') ELSE Phone END,
                AddressLine1 = CASE WHEN @RowEntered = 1 THEN NULLIF(LTRIM(RTRIM(@AddressLine1)), N'') ELSE AddressLine1 END,
                AddressLine2 = CASE WHEN @RowEntered = 1 THEN NULLIF(LTRIM(RTRIM(@AddressLine2)), N'') ELSE AddressLine2 END,
                City = CASE WHEN @RowEntered = 1 THEN NULLIF(LTRIM(RTRIM(@City)), N'') ELSE City END,
                StateId = CASE WHEN @RowEntered = 1 THEN @StateId ELSE StateId END,
                ZipCode = CASE WHEN @RowEntered = 1 THEN NULLIF(LTRIM(RTRIM(@ZipCode)), N'') ELSE ZipCode END,
                CountryId = CASE WHEN @RowEntered = 1 THEN @CountryId ELSE CountryId END,
                Notes = NULLIF(LTRIM(RTRIM(@Notes)), N''),
                DateFrom = CASE WHEN @JobRoleId = @RowJobRoleId THEN @DateFrom ELSE DateFrom END,
                UpdatedBy = @UserId, UpdatedAt = @Now
            WHERE Id = @Id;

            SET @Result = @Id;

            IF @JobRoleId <> @RowJobRoleId
            BEGIN
                UPDATE dbo.InstitutionStaff
                SET DateTo = DATEADD(DAY, -1, @DateFrom), IsActive = 0, AccountUserId = NULL, UpdatedBy = @UserId, UpdatedAt = @Now
                WHERE Id = @Id;

                INSERT INTO dbo.InstitutionStaff (InstitutionId, MemberId, UserId, ReligiousPersonId, FirstName, LastName, Email, Phone, AddressLine1, AddressLine2, City,
                                                  StateId, ZipCode, CountryId, JobRoleId, RoleNote, DateFrom, IsActive, IsPortalAdmin, AccountUserId, Notes, CreatedBy)
                SELECT InstitutionId, MemberId, UserId, ReligiousPersonId, FirstName, LastName, Email, Phone, AddressLine1, AddressLine2, City,
                       StateId, ZipCode, CountryId, @JobRoleId, RoleNote, @DateFrom, 1, IsPortalAdmin, @RowAccount, Notes, @UserId
                FROM dbo.InstitutionStaff
                WHERE Id = @Id;

                SET @Result = CAST(SCOPE_IDENTITY() AS int);

                IF @RowAccount IS NOT NULL
                    UPDATE Institution.InstitutionUser
                    SET StaffId = @Result, UpdatedBy = @UserId, UpdatedAt = @Now
                    WHERE UserId = @RowAccount AND InstitutionId = @InstitutionId AND StaffId = @Id;
            END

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

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StaffHeadRole%'
            BEGIN
                SELECT -22 AS Result, CAST(NULL AS nvarchar(201)) AS HolderName;
                RETURN;
            END;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -7 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH

        SELECT @Result AS Result;
        RETURN;
    END

    IF @ActionId = 3        -- delete: the Admin's only for a row marked Admin or a row with a login (S3); the write is in the shared transaction below
    BEGIN
        IF (@RowAdmin = 1 OR @RowHasLogin = 1) AND @CallerIsAdmin = 0
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 4        -- get by id, then the role history of the person here
    BEGIN
        SELECT s.Id,
               CAST(CASE WHEN s.MemberId IS NOT NULL THEN 3 WHEN s.UserId IS NOT NULL THEN 4 WHEN s.ReligiousPersonId IS NOT NULL THEN 5 ELSE 1 END AS tinyint) AS PersonSource,
               COALESCE(s.MemberId, s.UserId, s.ReligiousPersonId) AS PersonId,
               COALESCE(s.FirstName, rp.FirstName, ud.FirstName, m.FirstName) AS FirstName,
               COALESCE(s.LastName, rp.LastName, ud.LastName, m.LastName) AS LastName,
               COALESCE(NULLIF(s.Email, N''), rp.Email, ud.Email, m.Email) AS Email,
               s.Phone, s.AddressLine1, s.AddressLine2, s.City, s.StateId, s.ZipCode, s.CountryId,
               s.JobRoleId, jr.Name AS JobRoleName, s.DateFrom, s.DateTo, s.Notes, s.IsPortalAdmin,
               CAST(CASE WHEN s.AccountUserId IS NOT NULL AND iu.IsActive = 1 THEN 1 ELSE 0 END AS bit) AS CanSignIn,
               CAST(CASE WHEN s.CongregationAssignmentId IS NOT NULL THEN 1 ELSE 0 END AS bit) AS IsReadOnly,
               CAST(CASE WHEN s.CongregationAssignmentId IS NOT NULL THEN 2 WHEN s.MemberId IS NOT NULL THEN 3 WHEN s.UserId IS NOT NULL THEN 4
                         WHEN s.ReligiousPersonId IS NOT NULL THEN 5 ELSE 1 END AS tinyint) AS Source
        FROM dbo.InstitutionStaff AS s
        INNER JOIN Institution.JobRole AS jr ON jr.Id = s.JobRoleId
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = s.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS ud ON ud.Id = s.UserId
        LEFT JOIN Parish.Member AS m ON m.Id = s.MemberId
        LEFT JOIN Institution.InstitutionUser AS iu ON iu.UserId = s.AccountUserId AND iu.InstitutionId = s.InstitutionId
        WHERE s.Id = @Id;

        SELECT h.Id, h.JobRoleId, jr.Name AS JobRoleName, h.DateFrom, h.DateTo
        FROM dbo.InstitutionStaff AS h
        INNER JOIN Institution.JobRole AS jr ON jr.Id = h.JobRoleId
        WHERE h.InstitutionId = @InstitutionId AND h.IsDeleted = 0 AND h.PersonKey = @RowKey
        ORDER BY h.DateFrom DESC, h.Id DESC;
        RETURN;
    END

    IF @ActionId = 5        -- get list
    BEGIN
        DECLARE @ContainsPattern nvarchar(402) = N'%' + @EscapedSearch + N'%';

        WITH Staff AS
        (
            SELECT s.Id,
                   COALESCE(s.FirstName, rp.FirstName, ud.FirstName, m.FirstName) AS FirstName,
                   COALESCE(s.LastName, rp.LastName, ud.LastName, m.LastName) AS LastName,
                   COALESCE(NULLIF(s.Email, N''), rp.Email, ud.Email, m.Email) AS Email,
                   s.JobRoleId, jr.Name AS JobRoleName, rc.Name AS CategoryName,
                   CAST(CASE WHEN s.CongregationAssignmentId IS NOT NULL THEN 2 WHEN s.MemberId IS NOT NULL THEN 3 WHEN s.UserId IS NOT NULL THEN 4
                             WHEN s.ReligiousPersonId IS NOT NULL THEN 5 ELSE 1 END AS tinyint) AS Source,
                   s.DateFrom, s.DateTo, s.IsPortalAdmin,
                   CAST(CASE WHEN s.AccountUserId IS NOT NULL AND iu.IsActive = 1 THEN 1 ELSE 0 END AS bit) AS CanSignIn,
                   CAST(CASE WHEN s.CongregationAssignmentId IS NOT NULL THEN 1 ELSE 0 END AS bit) AS IsReadOnly
            FROM dbo.InstitutionStaff AS s
            INNER JOIN Institution.JobRole AS jr ON jr.Id = s.JobRoleId
            INNER JOIN dbo.InstitutionRoleCategory AS rc ON rc.Id = jr.RoleCategoryId
            LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = s.ReligiousPersonId
            LEFT JOIN dbo.UserDetails AS ud ON ud.Id = s.UserId
            LEFT JOIN Parish.Member AS m ON m.Id = s.MemberId
            LEFT JOIN Institution.InstitutionUser AS iu ON iu.UserId = s.AccountUserId AND iu.InstitutionId = s.InstitutionId
            WHERE s.InstitutionId = @InstitutionId AND s.IsDeleted = 0
              AND (@Status IS NULL OR (@Status = 1 AND s.DateTo IS NULL) OR (@Status = 2 AND s.DateTo IS NOT NULL))
              AND (@JobRoleId IS NULL OR s.JobRoleId = @JobRoleId)
        ),
        Filtered AS
        (
            SELECT Id, FirstName, LastName, Email, JobRoleId, JobRoleName, CategoryName, Source, DateFrom, DateTo, IsPortalAdmin, CanSignIn, IsReadOnly
            FROM Staff
            WHERE (@Source IS NULL OR Source = @Source)
              AND (@ContainsPattern IS NULL OR LastName + N', ' + FirstName LIKE @ContainsPattern OR FirstName + N' ' + LastName LIKE @ContainsPattern
                   OR Email LIKE @ContainsPattern OR JobRoleName LIKE @ContainsPattern)
        )
        SELECT Id, LastName + N', ' + FirstName AS Name, FirstName, LastName, Email, JobRoleId, JobRoleName, CategoryName, Source,
               CASE Source WHEN 1 THEN N'Entered By The Institution' WHEN 2 THEN N'Assigned By Congregation' WHEN 3 THEN N'Parish Member' WHEN 4 THEN N'Pastor'
                           ELSE N'Religious' END AS SourceName,
               DateFrom, DateTo, IsPortalAdmin, CanSignIn, IsReadOnly,
               CAST(CASE WHEN Email IS NOT NULL THEN 1 ELSE 0 END AS bit) AS HasEmail
        FROM Filtered
        ORDER BY CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'Name') NOT IN (N'JobRole', N'Category', N'Source', N'DateFrom', N'DateTo') THEN LastName END ASC,
                 CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'Name') NOT IN (N'JobRole', N'Category', N'Source', N'DateFrom', N'DateTo') THEN FirstName END ASC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'Name') NOT IN (N'JobRole', N'Category', N'Source', N'DateFrom', N'DateTo') THEN LastName END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'Name') NOT IN (N'JobRole', N'Category', N'Source', N'DateFrom', N'DateTo') THEN FirstName END DESC,
                 CASE WHEN @SortBy = N'JobRole' AND @SortDescending = 0 THEN JobRoleName END ASC,
                 CASE WHEN @SortBy = N'JobRole' AND @SortDescending = 1 THEN JobRoleName END DESC,
                 CASE WHEN @SortBy = N'Category' AND @SortDescending = 0 THEN CategoryName END ASC,
                 CASE WHEN @SortBy = N'Category' AND @SortDescending = 1 THEN CategoryName END DESC,
                 CASE WHEN @SortBy = N'Source' AND @SortDescending = 0 THEN Source END ASC,
                 CASE WHEN @SortBy = N'Source' AND @SortDescending = 1 THEN Source END DESC,
                 CASE WHEN @SortBy = N'DateFrom' AND @SortDescending = 0 THEN DateFrom END ASC,
                 CASE WHEN @SortBy = N'DateFrom' AND @SortDescending = 1 THEN DateFrom END DESC,
                 CASE WHEN @SortBy = N'DateTo' AND @SortDescending = 0 THEN DateTo END ASC,
                 CASE WHEN @SortBy = N'DateTo' AND @SortDescending = 1 THEN DateTo END DESC,
                 Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        WITH Staff AS
        (
            SELECT COALESCE(s.FirstName, rp.FirstName, ud.FirstName, m.FirstName) AS FirstName,
                   COALESCE(s.LastName, rp.LastName, ud.LastName, m.LastName) AS LastName,
                   COALESCE(NULLIF(s.Email, N''), rp.Email, ud.Email, m.Email) AS Email,
                   jr.Name AS JobRoleName,
                   CAST(CASE WHEN s.CongregationAssignmentId IS NOT NULL THEN 2 WHEN s.MemberId IS NOT NULL THEN 3 WHEN s.UserId IS NOT NULL THEN 4
                             WHEN s.ReligiousPersonId IS NOT NULL THEN 5 ELSE 1 END AS tinyint) AS Source
            FROM dbo.InstitutionStaff AS s
            INNER JOIN Institution.JobRole AS jr ON jr.Id = s.JobRoleId
            LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = s.ReligiousPersonId
            LEFT JOIN dbo.UserDetails AS ud ON ud.Id = s.UserId
            LEFT JOIN Parish.Member AS m ON m.Id = s.MemberId
            WHERE s.InstitutionId = @InstitutionId AND s.IsDeleted = 0
              AND (@Status IS NULL OR (@Status = 1 AND s.DateTo IS NULL) OR (@Status = 2 AND s.DateTo IS NOT NULL))
              AND (@JobRoleId IS NULL OR s.JobRoleId = @JobRoleId)
        )
        SELECT COUNT(1) AS TotalCount
        FROM Staff
        WHERE (@Source IS NULL OR Source = @Source)
          AND (@ContainsPattern IS NULL OR LastName + N', ' + FirstName LIKE @ContainsPattern OR FirstName + N' ' + LastName LIKE @ContainsPattern
               OR Email LIKE @ContainsPattern OR JobRoleName LIKE @ContainsPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6        -- end: the Admin's only for a row marked Admin or a row with a login (S3); the write is in the shared transaction below
    BEGIN
        IF (@RowAdmin = 1 OR @RowHasLogin = 1) AND @CallerIsAdmin = 0
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF @DateTo IS NULL OR @DateTo < @RowDateFrom
        BEGIN
            SELECT -14 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 7        -- sign in on: make the row ready for 822 action 1
    BEGIN
        IF @CallerIsAdmin = 0
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        DECLARE @SignInEmail nvarchar(255), @SignInPhone nvarchar(20), @SignInFirst nvarchar(100), @SignInLast nvarchar(100), @ExistingAccount int;

        -- The e-mail and the mobile of a picked person are copied onto the row only now (S2).
        SELECT @SignInEmail = COALESCE(NULLIF(LTRIM(RTRIM(s.Email)), N''), rp.Email, ud.Email, NULLIF(m.Email, N'')),
               @SignInPhone = COALESCE(s.Phone, NULLIF(rp.Mobile, N''), NULLIF(m.Mobile, N'')),
               @SignInFirst = COALESCE(s.FirstName, rp.FirstName, ud.FirstName, m.FirstName),
               @SignInLast = COALESCE(s.LastName, rp.LastName, ud.LastName, m.LastName)
        FROM dbo.InstitutionStaff AS s
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = s.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS ud ON ud.Id = s.UserId
        LEFT JOIN Parish.Member AS m ON m.Id = s.MemberId
        WHERE s.Id = @Id;

        IF @SignInEmail IS NULL
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        SELECT @ExistingAccount = iu.UserId
        FROM dbo.UserDetails AS u
        INNER JOIN Institution.InstitutionUser AS iu ON iu.UserId = u.Id AND iu.InstitutionId = @InstitutionId AND iu.IsActive = 1
        WHERE u.Email = @SignInEmail AND u.IsDeleted = 0;

        UPDATE dbo.InstitutionStaff
        SET Email = @SignInEmail, Phone = @SignInPhone, FirstName = @SignInFirst, LastName = @SignInLast, AccountUserId = ISNULL(AccountUserId, @ExistingAccount),
            UpdatedBy = @UserId, UpdatedAt = @Now
        WHERE Id = @Id;

        SELECT CASE WHEN @ExistingAccount IS NOT NULL OR @RowAccount IS NOT NULL THEN -16 ELSE @Id END AS Result;
        RETURN;
    END

    IF @ActionId IN (8, 9)  -- sign in off, admin flag: the Admin's only; the write is in the shared transaction below
    BEGIN
        IF @CallerIsAdmin = 0
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 10       -- person search (the picker of the staff form): prefix only, at least 3 characters, no contact data
    BEGIN
        DECLARE @PrefixPattern nvarchar(401) = CASE WHEN LEN(@SearchText) >= 3 THEN @EscapedSearch + N'%' END;
        DECLARE @AdultBorn date = DATEADD(YEAR, -18, @Today);

        IF @PersonSource = 3 AND @PrefixPattern IS NOT NULL
        BEGIN
            SELECT m.Id, m.LastName + N', ' + m.FirstName AS Name, p.Name AS ParishName, N'Parish Member' AS Kind
            FROM Parish.Member AS m
            INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0
            WHERE m.IsDeleted = 0 AND m.IsArchived = 0 AND m.IsActive = 1 AND m.DateOfBirth <= @AdultBorn
              AND NOT EXISTS (SELECT 1 FROM Parish.Funeral AS f WHERE f.MemberId = m.Id AND f.IsDeleted = 0)
              AND (m.LastName LIKE @PrefixPattern OR m.FirstName LIKE @PrefixPattern OR m.Email LIKE @PrefixPattern)
            ORDER BY m.LastName, m.FirstName, m.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount
            FROM Parish.Member AS m
            INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0
            WHERE m.IsDeleted = 0 AND m.IsArchived = 0 AND m.IsActive = 1 AND m.DateOfBirth <= @AdultBorn
              AND NOT EXISTS (SELECT 1 FROM Parish.Funeral AS f WHERE f.MemberId = m.Id AND f.IsDeleted = 0)
              AND (m.LastName LIKE @PrefixPattern OR m.FirstName LIKE @PrefixPattern OR m.Email LIKE @PrefixPattern)
            OPTION (RECOMPILE);
            RETURN;
        END

        IF @PersonSource = 4 AND @PrefixPattern IS NOT NULL
        BEGIN
            SELECT u.Id, u.LastName + N', ' + u.FirstName AS Name, p.Name AS ParishName, N'Pastor' AS Kind
            FROM dbo.UserDetails AS u
            LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
              AND (u.PrimaryRoleId = 6 OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = 6))
              AND (u.LastName LIKE @PrefixPattern OR u.FirstName LIKE @PrefixPattern OR u.Email LIKE @PrefixPattern)
            ORDER BY u.LastName, u.FirstName, u.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount
            FROM dbo.UserDetails AS u
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
              AND (u.PrimaryRoleId = 6 OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = 6))
              AND (u.LastName LIKE @PrefixPattern OR u.FirstName LIKE @PrefixPattern OR u.Email LIKE @PrefixPattern)
            OPTION (RECOMPILE);
            RETURN;
        END

        IF @PersonSource = 5 AND @PrefixPattern IS NOT NULL
        BEGIN
            SELECT r.Id, r.LastName + N', ' + r.FirstName AS Name, p.Name AS ParishName, N'Religious' AS Kind
            FROM dbo.ReligiousPerson AS r
            LEFT JOIN dbo.Parish AS p ON p.Id = r.ParishId AND p.IsDeleted = 0
            WHERE r.DioceseId = @DioceseId AND r.IsDeleted = 0 AND r.DateOfBirth <= @AdultBorn
              AND NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS cm WHERE cm.ReligiousPersonId = r.Id AND cm.MemberStatus = 7 AND cm.IsDeleted = 0)
              AND (r.LastName LIKE @PrefixPattern OR r.FirstName LIKE @PrefixPattern OR r.Email LIKE @PrefixPattern)
            ORDER BY r.LastName, r.FirstName, r.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount
            FROM dbo.ReligiousPerson AS r
            WHERE r.DioceseId = @DioceseId AND r.IsDeleted = 0 AND r.DateOfBirth <= @AdultBorn
              AND NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS cm WHERE cm.ReligiousPersonId = r.Id AND cm.MemberStatus = 7 AND cm.IsDeleted = 0)
              AND (r.LastName LIKE @PrefixPattern OR r.FirstName LIKE @PrefixPattern OR r.Email LIKE @PrefixPattern)
            OPTION (RECOMPILE);
            RETURN;
        END

        -- An unknown source or a search shorter than 3 characters finds nobody: an empty page and a zero count.
        SELECT CAST(NULL AS int) AS Id, CAST(NULL AS nvarchar(202)) AS Name, CAST(NULL AS nvarchar(200)) AS ParishName, CAST(NULL AS nvarchar(20)) AS Kind WHERE 1 = 0;
        SELECT 0 AS TotalCount;
        RETURN;
    END

    -- Shared write of 3 delete, 6 end, 8 sign in off, 9 admin flag (their checks ran above): one transaction, the Admin logins read under lock first, then the
    -- "one active Admin" check.
    DECLARE @NextStaffId int;

    BEGIN TRY
        BEGIN TRANSACTION;

        SET @HadAdmin = CASE WHEN EXISTS (SELECT 1 FROM Institution.InstitutionUser WITH (UPDLOCK, HOLDLOCK)
                                          WHERE InstitutionId = @InstitutionId AND IsActive = 1 AND PortalRole = 1) THEN 1 ELSE 0 END;

        IF @ActionId = 3
            UPDATE dbo.InstitutionStaff
            SET IsDeleted = 1, IsActive = 0, AccountUserId = NULL, UpdatedBy = @UserId, UpdatedAt = @Now
            WHERE Id = @Id;
        ELSE IF @ActionId = 6
            UPDATE dbo.InstitutionStaff
            SET DateTo = @DateTo, IsActive = 0, AccountUserId = NULL, UpdatedBy = @UserId, UpdatedAt = @Now
            WHERE Id = @Id;
        ELSE IF @ActionId = 8 AND @RowAccount IS NOT NULL
            UPDATE dbo.InstitutionStaff
            SET AccountUserId = NULL, UpdatedBy = @UserId, UpdatedAt = @Now
            WHERE InstitutionId = @InstitutionId AND AccountUserId = @RowAccount;
        ELSE IF @ActionId = 9
            UPDATE dbo.InstitutionStaff
            SET IsPortalAdmin = @IsPortalAdmin, UpdatedBy = @UserId, UpdatedAt = @Now
            WHERE Id = @Id;

        IF @RowAccount IS NOT NULL
        BEGIN
            -- Delete or end: the login moves to another current row of the same person here, when there is one.
            IF @ActionId IN (3, 6)
                SELECT TOP (1) @NextStaffId = s.Id
                FROM dbo.InstitutionStaff AS s
                WHERE s.InstitutionId = @InstitutionId AND s.IsDeleted = 0 AND s.DateTo IS NULL AND s.Id <> @Id
                  AND (s.AccountUserId = @RowAccount OR s.PersonKey = @RowKey)
                ORDER BY s.IsPortalAdmin DESC, s.DateFrom, s.Id;

            IF @NextStaffId IS NOT NULL
                UPDATE dbo.InstitutionStaff
                SET AccountUserId = @RowAccount, UpdatedBy = @UserId, UpdatedAt = @Now
                WHERE Id = @NextStaffId AND AccountUserId IS NULL;

            IF @ActionId = 9 OR @NextStaffId IS NOT NULL
                UPDATE iu
                SET iu.StaffId = ISNULL(@NextStaffId, iu.StaffId),
                    iu.PortalRole = CASE WHEN EXISTS (SELECT 1 FROM dbo.InstitutionStaff AS s
                                                      WHERE s.InstitutionId = @InstitutionId AND s.IsDeleted = 0 AND s.DateTo IS NULL AND s.AccountUserId = @RowAccount
                                                        AND s.IsPortalAdmin = 1) THEN 1 ELSE 2 END,
                    iu.UpdatedBy = @UserId, iu.UpdatedAt = @Now
                FROM Institution.InstitutionUser AS iu
                WHERE iu.UserId = @RowAccount AND iu.InstitutionId = @InstitutionId;
            ELSE
            BEGIN
                -- The login goes: the rule of 822 action 2.
                UPDATE Institution.InstitutionUser
                SET IsActive = 0, UpdatedBy = @UserId, UpdatedAt = @Now
                WHERE UserId = @RowAccount AND InstitutionId = @InstitutionId AND IsActive = 1;

                UPDATE Institution.PasswordReset
                SET UsedAt = @Now
                WHERE UserId = @RowAccount AND UsedAt IS NULL;

                UPDATE dbo.UserDetails
                SET HasInstitutionPortalAccess = 0, UpdatedBy = @UserId, UpdatedAt = @Now
                WHERE Id = @RowAccount AND HasInstitutionPortalAccess = 1
                  AND NOT EXISTS (SELECT 1 FROM Institution.InstitutionUser AS iu WHERE iu.UserId = @RowAccount AND iu.IsActive = 1);
            END
        END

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

    SELECT 1 AS Result;
END
GO
