-- Event: the person in charge of an event (owner request 2026-11-23, second design). A contact of the Contact Directory belongs to ONE event, chosen in the Add / Edit
-- Contact form (required); the same person for two events is two contact rows. The public event page (anonymous) shows each contact of the event: name, job title,
-- company, phone and e-mail. Run ONLY against optionccom_ed, after 113 and 128 (Event.Contact, Event.usp_Contact_Manage), 111 (Event.RegistrationSetting) and 107
-- (dbo.Event columns used by the Event service). No new table.
-- Changes (all re-runnable):
--   * Event.Contact.EventId int NULL (legacy rows keep NULL and show an empty event name), FK_Contact_Event to dbo.Event (Id), IX_Contact_EventId (EventId) INCLUDE (OrgId,
--     FirstName, LastName, JobTitle, Company, Email, Phone): the public list and the event filter are one seek on EventId and never read the clustered index.
--   * UX_Contact_OrgId_Email is replaced by UX_Contact_OrgId_EventId_Email on (OrgId, EventId, Email): the same e-mail may be used for different events of the organisation
--     (a NULL EventId, a legacy row, is one value in a unique index, so two legacy rows can never share an e-mail: as before).
--   * Event.usp_Contact_Manage is re-created (CREATE OR ALTER) as a full copy of its latest definition, 128_Event_ContactUsers_RoleName_LegacyED.sql (the text of 113 with the
--     role name of ActionId 6), with: the @EventId parameter (at the end, so every existing call by name is unchanged); ActionIds 1 and 2 require @EventId to be an event of
--     @ParishId (dbo.Event.OrgId, IsDeleted = 0) else Result -3, and the duplicate e-mail check (-1) is per (organisation, event); ActionId 4 returns EventId and EventName;
--     ActionId 5 returns EventId and EventName (empty for a legacy row) and takes an optional @EventId filter (the count too); the new ActionId 9, the public list.
--     The favourites-first ordering, the other ActionIds, the result codes and the plans of 113 are unchanged.
-- The organisation id is @ParishId (the tenant column is OrgId), as in 111 and 113. An event of another organisation is never data.
-- Result codes of ActionIds 1 and 2: > 0 the new id (1), 1 done (2), 0 not found (2), -1 the e-mail is used by a contact of the same event, -2 the category is not a
-- Category (node 2) of the organisation, -3 the event is not an event of the organisation (new).
-- Event.usp_Contact_Manage @ActionId, in ascending order with no gaps:
--   1  = insert (DefaultNumber.One)                  Result = the new id, or -1 / -2 / -3; @EventId required
--   2  = update (Two)                                Result 1, or 0 / -1 / -2 / -3; the favourite flag is kept; @EventId required
--   3  = delete (Three)                              Result 1, or 0 (hard delete: nothing refers to a contact)
--   4  = by id (Four)                                two result sets: the contact (now with EventId, EventName), the categories of the organisation (node 2, seeded once)
--   5  = contacts (Five)                             two result sets: one page, favourites first (now with EventId, EventName; optional @EventId filter), the total count
--   6  = parish users (Six)                          two result sets: one page, the total count (unchanged)
--   7  = set contact favourite (Seven)               Result 1 or 0 (unchanged)
--   8  = set user favourite (Eight)                  Result 1 or 0 (unchanged)
--   9  = public list, anonymous (Nine)               two result sets: the public event (one row EventId; no row = the event is not public, the API answers 404), the contacts
--                                                    of that event (FirstName, LastName, JobTitle, Company, Email, Phone; never the id, the notes or the category) ordered by
--                                                    FirstName, LastName, Id. Public means exactly the predicate of the public event page: dbo.Event e INNER JOIN
--                                                    Event.RegistrationSetting rs ON rs.EventId = e.Id AND rs.IsRegistrationEnabled = 1 WHERE e.Id = @EventId AND e.IsDeleted = 0
-- Plan note: ActionId 9 is a seek on IX_Contact_EventId (covering, a handful of rows per event) after the primary-key seeks of dbo.Event and the filtered
-- IX_RegistrationSetting_Enabled; ActionId 5 with @EventId is the same seek plus the page (OFFSET / FETCH on the filtered set, then the category and event names by
-- primary key); without @EventId it is the plan of 113. ActionIds 1 and 2: the event check is one primary-key seek, the duplicate check a seek on
-- UX_Contact_OrgId_EventId_Email. Not plan-checked on volume by the author (the script was not applied): check it on the dev database.
-- Never run this script on a database built from 001 to 103. Safe to run more than once. Not applied by the author.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

IF COL_LENGTH(N'Event.Contact', N'EventId') IS NULL
    ALTER TABLE Event.Contact ADD EventId int NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Contact_Event' AND parent_object_id = OBJECT_ID(N'Event.Contact'))
    ALTER TABLE Event.Contact ADD CONSTRAINT FK_Contact_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name = N'IX_Contact_EventId')
    CREATE INDEX IX_Contact_EventId ON Event.Contact (EventId) INCLUDE (OrgId, FirstName, LastName, JobTitle, Company, Email, Phone);
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name = N'UX_Contact_OrgId_Email')
    DROP INDEX UX_Contact_OrgId_Email ON Event.Contact;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name = N'UX_Contact_OrgId_EventId_Email')
    CREATE UNIQUE INDEX UX_Contact_OrgId_EventId_Email ON Event.Contact (OrgId, EventId, Email);
GO

CREATE OR ALTER PROCEDURE Event.usp_Contact_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @ContactUserId  int           = NULL,
    @FirstName      nvarchar(50)  = NULL,
    @LastName       nvarchar(50)  = NULL,
    @CategoryId     int           = NULL,
    @Company        nvarchar(50)  = NULL,
    @JobTitle       nvarchar(50)  = NULL,
    @Email          nvarchar(255) = NULL,
    @Phone          nvarchar(20)  = NULL,
    @Notes          nvarchar(500) = NULL,
    @IsFavourite    bit           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0,
    @EventId        int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NewId int, @Count int, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @FirstName = LTRIM(RTRIM(@FirstName));
    SET @LastName = NULLIF(LTRIM(RTRIM(@LastName)), N'');
    SET @Company = LTRIM(RTRIM(@Company));
    SET @JobTitle = LTRIM(RTRIM(@JobTitle));
    SET @Email = LTRIM(RTRIM(@Email));
    SET @Phone = LTRIM(RTRIM(@Phone));
    SET @Notes = NULLIF(LTRIM(RTRIM(@Notes)), N'');

    IF @ActionId IN (1, 2)  -- insert or update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Event.Contact WITH (UPDLOCK) WHERE Id = @Id AND OrgId = @ParishId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 2)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Contact WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND EventId = @EventId AND Email = @Email AND (@ActionId = 1 OR Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO Event.Contact (OrgId, EventId, FirstName, LastName, CategoryId, Company, JobTitle, Email, Phone, Notes, CreatedBy)
                VALUES (@ParishId, @EventId, @FirstName, @LastName, @CategoryId, @Company, @JobTitle, @Email, @Phone, @Notes, @UserId);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Event.Contact
                SET EventId = @EventId, FirstName = @FirstName, LastName = @LastName, CategoryId = @CategoryId, Company = @Company, JobTitle = @JobTitle, Email = @Email, Phone = @Phone,
                    Notes = @Notes, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND OrgId = @ParishId;
                SET @NewId = 1;
            END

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
    ELSE IF @ActionId = 3   -- delete (hard: nothing refers to a contact)
    BEGIN
        DELETE FROM Event.Contact WHERE Id = @Id AND OrgId = @ParishId;
        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 4   -- by id (or the form options for @Id = 0): the contact, the categories
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = 2)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 2)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, 2);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name)
                    SELECT @ParishId, 2, d.Name
                    FROM (VALUES (N'Fundraiser'), (N'Retreat'), (N'Festival'), (N'Conference')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 2 AND s.Name = d.Name);
                END

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                -- The unique indexes make a second copy harmless: only another error is real.
                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH
        END

        SELECT c.Id, c.FirstName, c.LastName, c.CategoryId, s.Name AS CategoryName, c.Company, c.JobTitle, c.Email, c.Phone, c.IsFavourite, c.Notes, c.EventId, ISNULL(e.Name, N'') AS EventName
        FROM Event.Contact AS c
        INNER JOIN Event.SupportData AS s ON s.Id = c.CategoryId
        LEFT JOIN dbo.Event AS e ON e.Id = c.EventId
        WHERE c.Id = @Id AND c.OrgId = @ParishId;

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.OrgId = @ParishId AND s.NodeId = 2
        ORDER BY s.Name, s.Id;
    END
    ELSE IF @ActionId = 5   -- contacts: one page (favourites first), then the total count
    BEGIN
        -- One statement; the sort is a CASE whitelist folded by OPTION (RECOMPILE), so the default (favourites first, then the name) reads
        -- IX_Contact_OrgId_Favourite_Name backwards on IsFavourite and forwards on the name. An unknown sort falls back to the name.
        -- The page is chosen first (the derived table), then the category name of its rows is read by primary key: a join before the offset read SupportData once per
        -- skipped row (100,000 reads on page 5,000 in the plan check).
        SELECT p.Id, p.FirstName, p.LastName, p.CategoryId, s.Name AS CategoryName, p.Company, p.JobTitle, p.Email, p.Phone, p.IsFavourite, p.EventId, ISNULL(e.Name, N'') AS EventName
        FROM (SELECT c.Id, c.FirstName, c.LastName, c.CategoryId, c.Company, c.JobTitle, c.Email, c.Phone, c.IsFavourite, c.EventId
              FROM Event.Contact AS c
              WHERE c.OrgId = @ParishId
                AND (@EventId IS NULL OR c.EventId = @EventId)
                AND (@Search IS NULL OR c.FirstName LIKE @Search + N'%' OR c.LastName LIKE @Search + N'%' OR c.Company LIKE @Search + N'%' OR c.Email LIKE @Search + N'%')
              ORDER BY
                  c.IsFavourite DESC,
                  CASE WHEN @SortBy = N'company' AND @SortDescending = 0 THEN c.Company END ASC,
                  CASE WHEN @SortBy = N'company' AND @SortDescending = 1 THEN c.Company END DESC,
                  CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN c.Email END ASC,
                  CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN c.Email END DESC,
                  CASE WHEN @SortDescending = 0 THEN c.FirstName END ASC,
                  CASE WHEN @SortDescending = 1 THEN c.FirstName END DESC,
                  CASE WHEN @SortDescending = 0 THEN c.LastName END ASC,
                  CASE WHEN @SortDescending = 1 THEN c.LastName END DESC,
                  c.Id
              OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
        INNER JOIN Event.SupportData AS s ON s.Id = p.CategoryId
        LEFT JOIN dbo.Event AS e ON e.Id = p.EventId
        ORDER BY
            p.IsFavourite DESC,
            CASE WHEN @SortBy = N'company' AND @SortDescending = 0 THEN p.Company END ASC,
            CASE WHEN @SortBy = N'company' AND @SortDescending = 1 THEN p.Company END DESC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN p.Email END ASC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN p.Email END DESC,
            CASE WHEN @SortDescending = 0 THEN p.FirstName END ASC,
            CASE WHEN @SortDescending = 1 THEN p.FirstName END DESC,
            CASE WHEN @SortDescending = 0 THEN p.LastName END ASC,
            CASE WHEN @SortDescending = 1 THEN p.LastName END DESC,
            p.Id
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Contact AS c
        WHERE c.OrgId = @ParishId
          AND (@EventId IS NULL OR c.EventId = @EventId)
          AND (@Search IS NULL OR c.FirstName LIKE @Search + N'%' OR c.LastName LIKE @Search + N'%' OR c.Company LIKE @Search + N'%' OR c.Email LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- parish users: one page (favourites first), then the total count
    BEGIN
        SELECT u.UserId, LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))) AS Name, ISNULL(u.Email, N'') AS Email, CAST(CASE WHEN u.EMSRoleId = 2 THEN N'Event Manager' ELSE r.RoleName END AS nvarchar(50)) AS RoleName,
               CAST(CASE WHEN f.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsFavourite
        FROM dbo.UserDetails AS u
        LEFT JOIN dbo.Roles AS r ON r.RoleId = u.EMSRoleId
        LEFT JOIN Event.ContactUserFavourite AS f ON f.OrgId = @ParishId AND f.UserId = u.UserId
        WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
        ORDER BY
            CASE WHEN f.UserId IS NULL THEN 1 ELSE 0 END,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN u.Email END ASC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN u.Email END DESC,
            CASE WHEN @SortDescending = 0 THEN u.LastName END ASC,
            CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
            CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC,
            CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
            u.UserId
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- set the favourite flag of a contact
    BEGIN
        UPDATE Event.Contact SET IsFavourite = @IsFavourite, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND OrgId = @ParishId;
        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 8   -- set the favourite flag of a user of the parish
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @ContactUserId AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL))
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END

            IF @IsFavourite = 1
                INSERT INTO Event.ContactUserFavourite (OrgId, UserId, CreatedBy)
                SELECT @ParishId, @ContactUserId, @UserId
                WHERE NOT EXISTS (SELECT 1 FROM Event.ContactUserFavourite WHERE OrgId = @ParishId AND UserId = @ContactUserId);
            ELSE
                DELETE FROM Event.ContactUserFavourite WHERE OrgId = @ParishId AND UserId = @ContactUserId;

            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            -- Two requests marking the same user at once: the primary key keeps one row, the second is already done.
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT 1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 9   -- public list (anonymous): is the event public, then its contacts
    BEGIN
        SELECT e.Id AS EventId
        FROM dbo.Event AS e
        INNER JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id AND rs.IsRegistrationEnabled = 1
        WHERE e.Id = @EventId AND e.IsDeleted = 0;

        SELECT c.FirstName, c.LastName, c.JobTitle, c.Company, c.Email, c.Phone
        FROM dbo.Event AS e
        INNER JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id AND rs.IsRegistrationEnabled = 1
        INNER JOIN Event.Contact AS c ON c.EventId = e.Id AND c.OrgId = e.OrgId
        WHERE e.Id = @EventId AND e.IsDeleted = 0
        ORDER BY c.FirstName, c.LastName, c.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
