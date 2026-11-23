-- Event phase 12 (Users): the staff of an organisation on the legacy Event/Donor database optionccom_ed (owner request 2026-11-18). An Event Manager adds, edits,
-- sets the password of and removes the staff who work on the events of the organisation. Run ONLY against optionccom_ed, after 104 and 106 (and 109).
-- There is no legacy page for it: the legacy EMS created its users in the CHMS/EcoSystem portals; this is a new feature. The rules are re-specified from
-- dbo.RegisterUser (the insert columns), dbo.UserAuthentication and Event.usp_Authentication_GetUser of script 104 (who may sign in to the Event portal),
-- and the Donor/ParishAcutis User features (password in SQL Server, never returned).
--
-- An Event staff member is a row of dbo.UserDetails with IsEMSAccess = 1 and EMSRoleId = 2 (the organiser role of 104) whose OrgId is the organisation (the "home"
-- organisation), that is not deleted. As the sign-in of 104 does, the list also shows the users who belong to the organisation through dbo.Ref_EventManagerDetails
-- (IsEMSAccess = 1, EMSRoleId = 2) with IsHomeOrganization = 0: they are READ ONLY here (update, set password and delete answer -5) because their account belongs
-- to another organisation; this script never creates, changes or deletes a Ref_EventManagerDetails row.
-- The organisation is ALWAYS @ParishId (the tenant slot of the Event API: the token's organisation id) and the caller is @UserId, never a value of the request; a
-- user who is not staff of the organisation is "not found" (0), never data.
--
-- Result codes (a Result column, ActionIds 1, 2, 3 and 6): > 0 the new user id, 1 done, 0 not found (not staff of the organisation, or the organisation does not
-- exist), -1 an active account already has this e-mail (any organisation, any letter case: the account is never taken over), -2 a deleted account has this e-mail
-- (not revived here), -3 the caller tries to delete himself, -4 the user is the last Event Manager of the organisation, -5 the user belongs to another
-- organisation (read only here), -6 a value was rejected (a name or the e-mail holds a character the varchar column cannot store, or the password is empty).
--
-- Event.usp_User_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)         Result = the new id, or 0 / -1 / -2 / -6. The row: OrgId = @ParishId, IsEMSAccess = 1, EMSRoleId = 2, IsDMSAccess = 0, DMSRoleId = 0,
--                                          IsVMSAccess = 0, VMSRoleId = 0, CreatedBy = the caller, the password encrypted with dbo.usp_Password_Encrypt into PasswordEncrypted
--                                          (the legacy Password column is not written, as the Donor inserts), IsOptionCUser = 0, JoinedDate = now.
--   2 = update (Two)                       first name, last name, phone; the e-mail never changes; Result 1, or 0 / -5 / -6; ModifiedDate is stamped (the legacy table
--                                          has no UpdatedBy column, so @UserId is not stored)
--   3 = delete (Three)                     soft delete as the legacy: IsDeleted = 1 (the sign-in of 104 then no longer finds the account); Result 1, or 0 / -3 / -4 / -5
--   4 = by id (Four)                       one row (UserId, FirstName, LastName, Email, Phone, IsHomeOrganization, IsCurrentUser, CreatedDate); none when not staff of the organisation
--   5 = list (Five)                        two result sets: one page of the same columns, the total count; prefix search on first name, last name or e-mail; sort firstName,
--                                          lastName (default), email, phone, createdDate (an unknown name falls back to the default)
--   6 = set password (Six)                 @Password encrypted into PasswordEncrypted; Result 1, or 0 / -5 / -6. No procedure returns a password, encrypted or not.
-- Objects: Event.fn_OrganizationStaff(@OrgId) (inline table function: UserId, IsHome of every staff member), IX_Ref_EventManagerDetails_OrgId (new), the menu row 41 Users
-- of Event.ModuleFeature (route /users, under the section 35 Settings, after Contact Directory; Reports 36 and Event Evaluations 27 move down by one). No per-role right rows:
-- on optionccom_ed every active page is Read/Write for the organiser (script 104), and the Event API checks it with Event.usp_ModuleRight_GetAccess (FeatureId 41).
-- Indexes relied on: IX_UserDetails_OrgId_LastName (OrgId, LastName, FirstName, UserId: the home staff of an organisation is one seek), IX_UserDetails_Email (the e-mail
-- check), the primary key of dbo.UserDetails, IX_Ref_EventManagerDetails_OrgId (created here: the organisation's other members).
-- Every predicate on a varchar column compares with a varchar local (@SearchText, @EmailText), never an nvarchar parameter, so the seek is kept (no CONVERT_IMPLICIT of the
-- column). The trigger dbo.EDV_SSOUserInsert is disabled in optionccom_ed (Donor script 007) and dbo.SSOUserInsert too: no statement here writes to another database.
-- Writes: SET XACT_ABORT ON, one transaction, UPDLOCK + HOLDLOCK on the e-mail check, 2601 / 2627 answered -1.
-- Plan check (2026-11-18, tempdb copy of dbo.UserDetails with the same indexes, 100,000 staff of one organisation plus 563 other accounts; SET STATISTICS IO ON; the list
-- text of ActionId 5 run on the copy, nothing written to optionccom_ed; Source/Tests/Database/Event/phase-12-users/db-plan-user-list.sql):
--   page 1, default sort:        UserDetails 181 reads (IX_UserDetails_OrgId_LastName in order + Top), 1 ms
--   page 5,000, default sort:    1,454 reads, 36 ms (the two branches are cut to the first 50,000 rows each)
--   e-mail sort, descending:     1,454 reads, 37 ms
--   search, prefix on e-mail:    181 reads, 1 ms
--   total count:                 1,288 reads, 7 ms
-- The real volume of one organisation is tens of staff (optionccom_ed today: 98 accounts with the organiser role in 105 organisations), where every call is a few reads.
-- Depends on: 104_Event_Authentication_LegacyED.sql (Event.ModuleFeature), 106 and 109 (the menu order), Donor script 001 / 018 (dbo.usp_Password_Encrypt, dbo.fn_PasswordMatches).
-- Safe to run more than once. After a re-run of 104, 106 or 109 (which write the menu back) run this script again. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ref_EventManagerDetails_OrgId' AND object_id = OBJECT_ID(N'dbo.Ref_EventManagerDetails'))
    CREATE INDEX IX_Ref_EventManagerDetails_OrgId ON dbo.Ref_EventManagerDetails (OrgId) INCLUDE (UserId, IsEMSAccess, EMSRoleId);
GO

-- Event.fn_OrganizationStaff: the staff of one organisation: the home staff (OrgId = @OrgId, IsEMSAccess = 1, EMSRoleId = 2) with IsHome = 1, then the other
-- accounts that belong to it through a Ref_EventManagerDetails row (IsHome = 0, once per user). A deleted account is never staff.
CREATE OR ALTER FUNCTION Event.fn_OrganizationStaff (@OrgId int)
RETURNS TABLE
AS
RETURN
(
    SELECT u.UserId, CAST(1 AS bit) AS IsHome
    FROM dbo.UserDetails AS u
    WHERE u.OrgId = @OrgId AND u.IsEMSAccess = 1 AND u.EMSRoleId = 2 AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
    UNION ALL
    SELECT r.UserId, CAST(0 AS bit) AS IsHome
    FROM dbo.Ref_EventManagerDetails AS r
    INNER JOIN dbo.UserDetails AS u ON u.UserId = r.UserId
    WHERE r.OrgId = @OrgId AND r.IsEMSAccess = 1 AND r.EMSRoleId = 2 AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
      AND NOT (u.OrgId = @OrgId AND u.IsEMSAccess = 1 AND u.EMSRoleId = 2)
    GROUP BY r.UserId
);
GO

CREATE OR ALTER PROCEDURE Event.usp_User_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @FirstName      nvarchar(50)  = NULL,
    @LastName       nvarchar(50)  = NULL,
    @Email          nvarchar(50)  = NULL,
    @Phone          nvarchar(20)  = NULL,
    @Password       nvarchar(40)  = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The password is copied into a local variable before any query uses it; the varchar locals keep the seeks on the varchar columns.
    DECLARE @GivenPassword nvarchar(40) = @Password, @PasswordEncrypted varbinary(512);
    DECLARE @FirstText varchar(50), @LastText varchar(50), @EmailText varchar(50), @PhoneText varchar(128), @SearchText varchar(100);
    DECLARE @NewId int, @IsHome bit, @StaffCount int, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @FirstText = LTRIM(RTRIM(@FirstName));
    SET @LastText = NULLIF(LTRIM(RTRIM(@LastName)), N'');
    SET @EmailText = LTRIM(RTRIM(@Email));
    SET @PhoneText = NULLIF(LTRIM(RTRIM(@Phone)), N'');
    SET @SearchText = NULLIF(LTRIM(RTRIM(@Search)), N'');

    IF @ActionId IN (2, 3, 6)
    BEGIN
        -- Update, delete and set password: the target must be staff of the organisation, and must belong to it (home). 0 not found, -5 read only.
        SELECT @IsHome = s.IsHome FROM Event.fn_OrganizationStaff(@ParishId) AS s WHERE s.UserId = @Id;

        IF @IsHome IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @IsHome = 0
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationId = @ParishId)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        -- A varchar column keeps only the characters of its code page: a value that does not survive the round trip is refused, never stored as '?'.
        IF @GivenPassword IS NULL OR LEN(@GivenPassword) = 0
           OR CONVERT(nvarchar(50), @FirstText) <> LTRIM(RTRIM(@FirstName)) COLLATE SQL_Latin1_General_CP1_CS_AS
           OR (@LastText IS NOT NULL AND CONVERT(nvarchar(50), @LastText) <> LTRIM(RTRIM(@LastName)) COLLATE SQL_Latin1_General_CP1_CS_AS)
           OR CONVERT(nvarchar(50), @EmailText) <> LTRIM(RTRIM(@Email)) COLLATE SQL_Latin1_General_CP1_CS_AS
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @EmailText AND (IsDeleted = 0 OR IsDeleted IS NULL))
            BEGIN
                COMMIT TRANSACTION;   -- nothing was written: ending the transaction (not rolling back) lets a caller wrap the call in its own transaction
                SELECT -1 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @EmailText AND IsDeleted = 1)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

            INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, PhoneNumber, CreatedDate, CreatedBy, SharedBy,
                                         DMSRoleId, VMSRoleId, EMSRoleId, IsDMSAccess, IsEMSAccess, IsVMSAccess, IsOptionCUser, OptionCUserId, JoinedDate,
                                         IsDeleted, IsLastInsertedRow)
            VALUES (@ParishId, 0, @FirstText, @LastText, @EmailText, @PasswordEncrypted, @PhoneText, GETDATE(), @UserId, 0,
                    0, 0, 2, 0, 1, 0, 0, 0, GETDATE(),
                    0, 0);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update: first name, last name, phone
    BEGIN
        IF CONVERT(nvarchar(50), @FirstText) <> LTRIM(RTRIM(@FirstName)) COLLATE SQL_Latin1_General_CP1_CS_AS
           OR (@LastText IS NOT NULL AND CONVERT(nvarchar(50), @LastText) <> LTRIM(RTRIM(@LastName)) COLLATE SQL_Latin1_General_CP1_CS_AS)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        UPDATE dbo.UserDetails
        SET FirstName = @FirstText, LastName = @LastText, PhoneNumber = @PhoneText, ModifiedDate = GETDATE()
        WHERE UserId = @Id AND OrgId = @ParishId;

        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 3   -- delete (soft): not himself, not the last Event Manager of the organisation
    BEGIN
        IF @Id = @UserId
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        SELECT @StaffCount = COUNT(1) FROM Event.fn_OrganizationStaff(@ParishId);

        IF @StaffCount <= 1
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE dbo.UserDetails
        SET IsDeleted = 1, ModifiedDate = GETDATE()
        WHERE UserId = @Id AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL);

        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 4   -- by id
    BEGIN
        SELECT u.UserId, u.FirstName, ISNULL(u.LastName, '') AS LastName, u.Email, ISNULL(u.PhoneNumber, '') AS Phone, s.IsHome AS IsHomeOrganization,
               CAST(CASE WHEN u.UserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsCurrentUser, u.CreatedDate
        FROM Event.fn_OrganizationStaff(@ParishId) AS s
        INNER JOIN dbo.UserDetails AS u ON u.UserId = s.UserId
        WHERE s.UserId = @Id;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        -- The home staff and the other members are each cut to the first @Offset + @PageSize rows in the requested order (the default, last name then first name,
        -- is read in order from IX_UserDetails_OrgId_LastName and stops early), then the two short lists are merged and the page is taken: no sort of the whole organisation.
        -- The sort is a CASE whitelist folded by OPTION (RECOMPILE); an unknown name falls back to the default; UserId is the tie-breaker.
        DECLARE @Top bigint = @Offset + @PageSize;

        WITH h AS
        (
            SELECT TOP (@Top) u.UserId, u.FirstName, u.LastName, u.Email, u.PhoneNumber, u.CreatedDate, CAST(1 AS bit) AS IsHome
            FROM dbo.UserDetails AS u
            WHERE u.OrgId = @ParishId AND u.IsEMSAccess = 1 AND u.EMSRoleId = 2 AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND (@SearchText IS NULL OR u.FirstName LIKE @SearchText + '%' OR u.LastName LIKE @SearchText + '%' OR u.Email LIKE @SearchText + '%')
            ORDER BY
                CASE WHEN @SortBy = N'firstName' AND @SortDescending = 0 THEN u.FirstName END ASC,
                CASE WHEN @SortBy = N'firstName' AND @SortDescending = 1 THEN u.FirstName END DESC,
                CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN u.Email END ASC,
                CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN u.Email END DESC,
                CASE WHEN @SortBy = N'phone' AND @SortDescending = 0 THEN u.PhoneNumber END ASC,
                CASE WHEN @SortBy = N'phone' AND @SortDescending = 1 THEN u.PhoneNumber END DESC,
                CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 0 THEN u.CreatedDate END ASC,
                CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 1 THEN u.CreatedDate END DESC,
                CASE WHEN @SortDescending = 0 THEN u.LastName END ASC,
                CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
                CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC,
                CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
                u.UserId
        ),
        m AS
        (
            SELECT TOP (@Top) u.UserId, u.FirstName, u.LastName, u.Email, u.PhoneNumber, u.CreatedDate, CAST(0 AS bit) AS IsHome
            FROM (SELECT r.UserId FROM dbo.Ref_EventManagerDetails AS r WHERE r.OrgId = @ParishId AND r.IsEMSAccess = 1 AND r.EMSRoleId = 2 GROUP BY r.UserId) AS k
            INNER JOIN dbo.UserDetails AS u ON u.UserId = k.UserId
            WHERE (u.IsDeleted = 0 OR u.IsDeleted IS NULL) AND NOT (u.OrgId = @ParishId AND u.IsEMSAccess = 1 AND u.EMSRoleId = 2)
              AND (@SearchText IS NULL OR u.FirstName LIKE @SearchText + '%' OR u.LastName LIKE @SearchText + '%' OR u.Email LIKE @SearchText + '%')
            ORDER BY
                CASE WHEN @SortBy = N'firstName' AND @SortDescending = 0 THEN u.FirstName END ASC,
                CASE WHEN @SortBy = N'firstName' AND @SortDescending = 1 THEN u.FirstName END DESC,
                CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN u.Email END ASC,
                CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN u.Email END DESC,
                CASE WHEN @SortBy = N'phone' AND @SortDescending = 0 THEN u.PhoneNumber END ASC,
                CASE WHEN @SortBy = N'phone' AND @SortDescending = 1 THEN u.PhoneNumber END DESC,
                CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 0 THEN u.CreatedDate END ASC,
                CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 1 THEN u.CreatedDate END DESC,
                CASE WHEN @SortDescending = 0 THEN u.LastName END ASC,
                CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
                CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC,
                CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
                u.UserId
        )
        SELECT p.UserId, p.FirstName, ISNULL(p.LastName, '') AS LastName, p.Email, ISNULL(p.PhoneNumber, '') AS Phone, p.IsHome AS IsHomeOrganization,
               CAST(CASE WHEN p.UserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsCurrentUser, p.CreatedDate
        FROM (SELECT h.UserId, h.FirstName, h.LastName, h.Email, h.PhoneNumber, h.CreatedDate, h.IsHome FROM h
              UNION ALL
              SELECT m.UserId, m.FirstName, m.LastName, m.Email, m.PhoneNumber, m.CreatedDate, m.IsHome FROM m) AS p
        ORDER BY
            CASE WHEN @SortBy = N'firstName' AND @SortDescending = 0 THEN p.FirstName END ASC,
            CASE WHEN @SortBy = N'firstName' AND @SortDescending = 1 THEN p.FirstName END DESC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN p.Email END ASC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN p.Email END DESC,
            CASE WHEN @SortBy = N'phone' AND @SortDescending = 0 THEN p.PhoneNumber END ASC,
            CASE WHEN @SortBy = N'phone' AND @SortDescending = 1 THEN p.PhoneNumber END DESC,
            CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 0 THEN p.CreatedDate END ASC,
            CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 1 THEN p.CreatedDate END DESC,
            CASE WHEN @SortDescending = 0 THEN p.LastName END ASC,
            CASE WHEN @SortDescending = 1 THEN p.LastName END DESC,
            CASE WHEN @SortDescending = 0 THEN p.FirstName END ASC,
            CASE WHEN @SortDescending = 1 THEN p.FirstName END DESC,
            p.UserId
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.fn_OrganizationStaff(@ParishId) AS s
        INNER JOIN dbo.UserDetails AS u ON u.UserId = s.UserId
        WHERE (@SearchText IS NULL OR u.FirstName LIKE @SearchText + '%' OR u.LastName LIKE @SearchText + '%' OR u.Email LIKE @SearchText + '%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- set password
    BEGIN
        IF @GivenPassword IS NULL OR LEN(@GivenPassword) = 0
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

        UPDATE dbo.UserDetails
        SET PasswordEncrypted = @PasswordEncrypted, ModifiedDate = GETDATE()
        WHERE UserId = @Id AND OrgId = @ParishId;

        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- The menu: the page 41 Users (/users) under the section 35 Settings, after Contact Directory (SortOrder 40); Reports and Event Evaluations move down by one. Absolute values.
UPDATE Event.ModuleFeature SET SortOrder = 41 WHERE Id = 36;
UPDATE Event.ModuleFeature SET SortOrder = 42 WHERE Id = 27;
GO

MERGE Event.ModuleFeature AS target
USING (SELECT 41 AS Id, N'Users' AS Title, CAST(1 AS tinyint) AS Kind, N'/users' AS RoutePath, N'UsersRound' AS Icon, 40 AS SortOrder) AS source
ON target.Id = source.Id
WHEN MATCHED THEN
    UPDATE SET Title = source.Title, Kind = source.Kind, ParentId = NULL, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, NULL, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, 1);
GO
