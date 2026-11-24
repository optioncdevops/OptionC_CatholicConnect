-- Event: the Contact Directory is a plain address book again (owner request 2026-11-24, third design, replaces 157). A contact belongs to no event; an event gets its
-- "people in charge" by PICKING contacts of the directory (many to many). The public event page still shows name, job title, company, phone and e-mail of each picked
-- contact. Run ONLY against optionccom_ed, after 157 (and 113, 128, 111, 107). Changes (all re-runnable):
--   * New table Event.EventContact (OrgId, EventId, ContactId, CreatedBy, CreatedAt), PK (EventId, ContactId), FK to dbo.Event and Event.Contact, IX_EventContact_ContactId,
--     IX_EventContact_OrgId_EventId.
--   * Data migration: every Event.Contact with EventId not null gets a link row (NOT EXISTS). Rows of the per-event design with the same (OrgId, Email) are merged first:
--     the lowest Id is kept, link rows are repointed to it, the others are deleted. Then Event.Contact.EventId is set to NULL.
--   * Event.Contact.EventId stays as a nullable, OBSOLETE, unused column (old scripts name it); its index IX_Contact_EventId and the FK are dropped.
--     UX_Contact_OrgId_EventId_Email is replaced by UX_Contact_OrgId_Email on (OrgId, Email) as in 113.
--   * Event.usp_Contact_Manage re-created as a full copy of 157 with: ActionIds 1 and 2 no longer take @EventId (no -3; duplicate e-mail check -1 per organisation);
--     ActionIds 4 and 5 no longer return EventId / EventName and ActionId 5 has no event filter; @EventId stays in the signature (used by 9, 10, 11); new @ContactIds
--     nvarchar(max); ActionId 9 reads through Event.EventContact; new ActionIds 10 and 11.
-- Event.usp_Contact_Manage @ActionId, in ascending order with no gaps:
--   1 insert (One): new id, -1 duplicate e-mail, -2 category       2 update (Two): 1, 0, -1, -2        3 delete (Three): 1 or 0 (the link rows go with it)
--   4 by id (Four)   5 contacts page + count (Five)   6 parish users (Six)   7 contact favourite (Seven)   8 user favourite (Eight)
--   9 public list (Nine): the public event (EventId), the contacts picked for it (FirstName, LastName, JobTitle, Company, Email, Phone)
--   10 contacts picked for an event (Ten): one result set (Id, FirstName, LastName, JobTitle, Company, Email, Phone), only for an event of @ParishId
--   11 replace the contacts of an event (Eleven): @EventId + @ContactIds (comma separated, max 50): 1 done, -3 event not an event of the organisation, -4 a contact that
--      is not a contact of the organisation, -5 more than 50 contacts
-- Never run this script on a database built from 001 to 103. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

IF OBJECT_ID(N'Event.EventContact', N'U') IS NULL
BEGIN
    CREATE TABLE Event.EventContact
    (
        OrgId     int          NOT NULL,
        EventId   int          NOT NULL,
        ContactId int          NOT NULL,
        CreatedBy int          NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_EventContact_CreatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_EventContact PRIMARY KEY CLUSTERED (EventId, ContactId),
        CONSTRAINT FK_EventContact_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT FK_EventContact_Contact FOREIGN KEY (ContactId) REFERENCES Event.Contact (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.EventContact') AND name = N'IX_EventContact_ContactId')
    CREATE INDEX IX_EventContact_ContactId ON Event.EventContact (ContactId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.EventContact') AND name = N'IX_EventContact_OrgId_EventId')
    CREATE INDEX IX_EventContact_OrgId_EventId ON Event.EventContact (OrgId, EventId) INCLUDE (ContactId);
GO

-- Migration (only while the column is still in use): link rows, merge of duplicates, then EventId = NULL.
IF EXISTS (SELECT 1 FROM Event.Contact WHERE EventId IS NOT NULL)
BEGIN
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;

    INSERT INTO Event.EventContact (OrgId, EventId, ContactId)
    SELECT c.OrgId, c.EventId, c.Id
    FROM Event.Contact AS c
    WHERE c.EventId IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM Event.EventContact AS ec WHERE ec.EventId = c.EventId AND ec.ContactId = c.Id);

    -- Duplicates (OrgId, Email): keep the lowest Id.
    SELECT c.Id AS DuplicateId, k.KeepId
    INTO #Dup
    FROM Event.Contact AS c
    INNER JOIN (SELECT OrgId, Email, MIN(Id) AS KeepId FROM Event.Contact GROUP BY OrgId, Email HAVING COUNT(1) > 1) AS k
        ON k.OrgId = c.OrgId AND k.Email = c.Email AND c.Id <> k.KeepId;

    INSERT INTO Event.EventContact (OrgId, EventId, ContactId)
    SELECT DISTINCT ec.OrgId, ec.EventId, d.KeepId
    FROM Event.EventContact AS ec
    INNER JOIN #Dup AS d ON d.DuplicateId = ec.ContactId
    WHERE NOT EXISTS (SELECT 1 FROM Event.EventContact AS x WHERE x.EventId = ec.EventId AND x.ContactId = d.KeepId);

    DELETE ec FROM Event.EventContact AS ec INNER JOIN #Dup AS d ON d.DuplicateId = ec.ContactId;
    DELETE c FROM Event.Contact AS c INNER JOIN #Dup AS d ON d.DuplicateId = c.Id;
    DROP TABLE #Dup;

    UPDATE Event.Contact SET EventId = NULL WHERE EventId IS NOT NULL;

    COMMIT TRANSACTION;
END
GO

IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Contact_Event' AND parent_object_id = OBJECT_ID(N'Event.Contact'))
    ALTER TABLE Event.Contact DROP CONSTRAINT FK_Contact_Event;
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name = N'IX_Contact_EventId')
    DROP INDEX IX_Contact_EventId ON Event.Contact;
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name = N'UX_Contact_OrgId_EventId_Email')
    DROP INDEX UX_Contact_OrgId_EventId_Email ON Event.Contact;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name = N'UX_Contact_OrgId_Email')
    CREATE UNIQUE INDEX UX_Contact_OrgId_Email ON Event.Contact (OrgId, Email);
GO

IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE major_id = OBJECT_ID(N'Event.Contact') AND name = N'MS_Description' AND minor_id = COLUMNPROPERTY(OBJECT_ID(N'Event.Contact'), N'EventId', 'ColumnId'))
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'OBSOLETE, unused since script 158 (always NULL): an event picks its contacts in Event.EventContact.',
        @level0type = N'SCHEMA', @level0name = N'Event', @level1type = N'TABLE', @level1name = N'Contact', @level2type = N'COLUMN', @level2name = N'EventId';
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
    @EventId        int           = NULL,
    @ContactIds     nvarchar(max) = NULL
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


            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 2)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Contact WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND Email = @Email AND (@ActionId = 1 OR Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO Event.Contact (OrgId, FirstName, LastName, CategoryId, Company, JobTitle, Email, Phone, Notes, CreatedBy)
                VALUES (@ParishId, @FirstName, @LastName, @CategoryId, @Company, @JobTitle, @Email, @Phone, @Notes, @UserId);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Event.Contact
                SET FirstName = @FirstName, LastName = @LastName, CategoryId = @CategoryId, Company = @Company, JobTitle = @JobTitle, Email = @Email, Phone = @Phone,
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
    ELSE IF @ActionId = 3   -- delete (hard; the link rows of the events go with it)
    BEGIN
        BEGIN TRANSACTION;

        DELETE FROM Event.EventContact WHERE ContactId = @Id AND OrgId = @ParishId;
        DELETE FROM Event.Contact WHERE Id = @Id AND OrgId = @ParishId;
        SET @Count = @@ROWCOUNT;

        COMMIT TRANSACTION;
        SELECT CASE WHEN @Count = 0 THEN 0 ELSE 1 END AS Result;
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

        SELECT c.Id, c.FirstName, c.LastName, c.CategoryId, s.Name AS CategoryName, c.Company, c.JobTitle, c.Email, c.Phone, c.IsFavourite, c.Notes
        FROM Event.Contact AS c
        INNER JOIN Event.SupportData AS s ON s.Id = c.CategoryId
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
        SELECT p.Id, p.FirstName, p.LastName, p.CategoryId, s.Name AS CategoryName, p.Company, p.JobTitle, p.Email, p.Phone, p.IsFavourite
        FROM (SELECT c.Id, c.FirstName, c.LastName, c.CategoryId, c.Company, c.JobTitle, c.Email, c.Phone, c.IsFavourite
              FROM Event.Contact AS c
              WHERE c.OrgId = @ParishId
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
        INNER JOIN Event.EventContact AS ec ON ec.EventId = e.Id AND ec.OrgId = e.OrgId
        INNER JOIN Event.Contact AS c ON c.Id = ec.ContactId AND c.OrgId = ec.OrgId
        WHERE e.Id = @EventId AND e.IsDeleted = 0
        ORDER BY c.FirstName, c.LastName, c.Id;
    END
    ELSE IF @ActionId = 10  -- the contacts picked for an event (staff)
    BEGIN
        SELECT c.Id, c.FirstName, c.LastName, c.JobTitle, c.Company, c.Email, c.Phone
        FROM dbo.Event AS e
        INNER JOIN Event.EventContact AS ec ON ec.EventId = e.Id AND ec.OrgId = e.OrgId
        INNER JOIN Event.Contact AS c ON c.Id = ec.ContactId AND c.OrgId = ec.OrgId
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0
        ORDER BY c.FirstName, c.LastName, c.Id;
    END
    ELSE IF @ActionId = 11  -- replace the contacts picked for an event
    BEGIN
        BEGIN TRY
            DECLARE @Ids TABLE (ContactId int NOT NULL PRIMARY KEY);

            IF @ContactIds IS NOT NULL AND LTRIM(RTRIM(@ContactIds)) <> N''
                INSERT INTO @Ids (ContactId)
                SELECT DISTINCT CAST(LTRIM(RTRIM(value)) AS int) FROM STRING_SPLIT(@ContactIds, N',') WHERE LTRIM(RTRIM(value)) <> N'';

            IF (SELECT COUNT(1) FROM @Ids) > 50
            BEGIN
                SELECT -5 AS Result;
                RETURN;
            END

            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM @Ids AS i WHERE NOT EXISTS (SELECT 1 FROM Event.Contact AS c WHERE c.Id = i.ContactId AND c.OrgId = @ParishId))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -4 AS Result;
                RETURN;
            END

            DELETE ec FROM Event.EventContact AS ec
            WHERE ec.EventId = @EventId AND ec.OrgId = @ParishId AND NOT EXISTS (SELECT 1 FROM @Ids AS i WHERE i.ContactId = ec.ContactId);

            INSERT INTO Event.EventContact (OrgId, EventId, ContactId, CreatedBy)
            SELECT @ParishId, @EventId, i.ContactId, @UserId
            FROM @Ids AS i
            WHERE NOT EXISTS (SELECT 1 FROM Event.EventContact AS ec WHERE ec.EventId = @EventId AND ec.ContactId = i.ContactId);

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
