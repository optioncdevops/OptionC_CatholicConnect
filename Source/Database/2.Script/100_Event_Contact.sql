-- Event phase 7 (Operations), part 3: the contact directory of a parish. Tables Event.Contact and Event.ContactUserFavourite, procedure Event.usp_Contact_Manage.
-- Replaces the legacy procedure [EMS].[ContactDirectoryDetails] (ActionIds 1 list DataSet, 2 save, 3 delete, 5 by id, 6 priority of a contact or a volunteer) and
-- the category read of [EMS].[SaveCategory], whose bodies are not available: the rules are re-specified from the callers (EMS_ContactDirectoryController,
-- ContactDirectory.cshtml, AddContactDirectory.cshtml) and recorded as decision P7-9 of .claude/phases/Event/phase-7-operations/PHASE.md.
-- A contact belongs to the parish (the legacy OrgId), not to an event. The legacy grid merged contacts and volunteers; volunteers are replaced by the active users of
-- the parish (decision EV9), shown in their own read-only list with a per-parish favourite flag (Event.ContactUserFavourite).
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; a contact of another parish is "not found" (0), never data.
-- Result codes (a Result column): > 0 the new id, 1 done, 0 not found (contact, or the user is not an active user of the parish), -1 another contact of the parish
-- has this e-mail (any letter case), -2 the category is not a Category (node 2) of the parish.
-- Event.usp_Contact_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)          Result = the new id, or -1 / -2
--   2 = update (Two)                        Result 1, or 0 / -1 / -2 (the favourite flag is kept)
--   3 = delete (Three)                      hard delete; Result 1 or 0
--   4 = by id (Four)                        two result sets: the contact (no row when @Id = 0 or not of the parish), the categories of the parish (node 2, seeded once
--                                           as script 080)
--   5 = contacts (Five)                     two result sets: one page (favourites first, then the sort: name (default) / company / email; prefix search on the first
--                                           name, last name, company or e-mail), the total count
--   6 = parish users (Six)                  two result sets: one page of the active users of the parish (UserId, Name, Email, RoleName, IsFavourite; favourites first,
--                                           then name or e-mail; prefix search on the first name, last name or e-mail), the total count
--   7 = set contact favourite (Seven)       @IsFavourite; Result 1 or 0
--   8 = set user favourite (Eight)          @ContactUserId, @IsFavourite; Result 1 or 0 (not an active user of the parish)
-- Indexes: UX_Contact_ParishId_Email (the unique e-mail), IX_Contact_ParishId_Favourite_Name (ParishId, IsFavourite DESC, FirstName, LastName, Id) INCLUDE the list
-- columns (the default page reads it in order), IX_Contact_ParishId_Favourite_Company (ParishId, IsFavourite DESC, Company, Id) (the company sort),
-- IX_Contact_CategoryId (the foreign key); PK_ContactUserFavourite
-- (ParishId, UserId). The users page uses IX_UserDetails_ParishUsers as Event.usp_Speaker_Manage 6.
-- Writes: SET XACT_ABORT ON, one transaction, UPDLOCK + HOLDLOCK on the duplicate check, 2601 / 2627 answered -1.
-- Depends on: 005_dbo_UserDetails.sql, the dbo.Parish and dbo.Role scripts, 080_Event_SupportData.sql. Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-14, scratch database, 100,000 contacts of one parish, removed afterwards; SET STATISTICS IO ON):
--   ActionId 5 page 1, default sort:     Contact 5 reads (IX_Contact_ParishId_Favourite_Name in order + Top; 1,783 and a sort before the index was made IsFavourite DESC)
--   ActionId 5 page 5,000:               Contact 1,783 reads (the index read to the offset); count 487
--   ActionId 5 company sort:             Contact 1,783 reads + Top-N sort (the optimizer prefers the covering index over 10 key lookups); about 150 ms
--   ActionId 5 search (prefix on four columns, OR): 1,783 reads for the page and the count (the prefixes are a residual within the parish; known limit, as speakers)
--   ActionId 1 duplicate e-mail check:   Contact 3 reads (UX_Contact_ParishId_Email)

IF OBJECT_ID(N'Event.Contact', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Contact
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        ParishId    int           NOT NULL,
        FirstName   nvarchar(50)  NOT NULL,
        LastName    nvarchar(50)  NULL,
        CategoryId  int           NOT NULL,
        Company     nvarchar(50)  NOT NULL,
        JobTitle    nvarchar(50)  NOT NULL,
        Email       nvarchar(255) NOT NULL,
        Phone       nvarchar(20)  NOT NULL,
        Notes       nvarchar(500) NULL,
        IsFavourite bit           NOT NULL CONSTRAINT DF_Contact_IsFavourite DEFAULT (0),
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_Contact_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_Contact PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Contact_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Contact_SupportData FOREIGN KEY (CategoryId) REFERENCES Event.SupportData (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name = N'UX_Contact_ParishId_Email')
    CREATE UNIQUE INDEX UX_Contact_ParishId_Email ON Event.Contact (ParishId, Email);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name = N'IX_Contact_ParishId_Favourite_Name')
    CREATE INDEX IX_Contact_ParishId_Favourite_Name ON Event.Contact (ParishId, IsFavourite DESC, FirstName, LastName, Id) INCLUDE (CategoryId, Company, JobTitle, Email, Phone);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name = N'IX_Contact_ParishId_Favourite_Company')
    CREATE INDEX IX_Contact_ParishId_Favourite_Company ON Event.Contact (ParishId, IsFavourite DESC, Company, Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name = N'IX_Contact_CategoryId')
    CREATE INDEX IX_Contact_CategoryId ON Event.Contact (CategoryId);
GO

IF OBJECT_ID(N'Event.ContactUserFavourite', N'U') IS NULL
BEGIN
    CREATE TABLE Event.ContactUserFavourite
    (
        ParishId  int          NOT NULL,
        UserId    int          NOT NULL,
        CreatedBy int          NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_ContactUserFavourite_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ContactUserFavourite PRIMARY KEY CLUSTERED (ParishId, UserId),
        CONSTRAINT FK_ContactUserFavourite_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_ContactUserFavourite_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.ContactUserFavourite') AND name = N'IX_ContactUserFavourite_UserId')
    CREATE INDEX IX_ContactUserFavourite_UserId ON Event.ContactUserFavourite (UserId);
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
    @SortDescending bit           = 0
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

            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Event.Contact WITH (UPDLOCK) WHERE Id = @Id AND ParishId = @ParishId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND ParishId = @ParishId AND NodeId = 2)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Contact WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Email = @Email AND (@ActionId = 1 OR Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO Event.Contact (ParishId, FirstName, LastName, CategoryId, Company, JobTitle, Email, Phone, Notes, CreatedBy)
                VALUES (@ParishId, @FirstName, @LastName, @CategoryId, @Company, @JobTitle, @Email, @Phone, @Notes, @UserId);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Event.Contact
                SET FirstName = @FirstName, LastName = @LastName, CategoryId = @CategoryId, Company = @Company, JobTitle = @JobTitle, Email = @Email, Phone = @Phone,
                    Notes = @Notes, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND ParishId = @ParishId;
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
        DELETE FROM Event.Contact WHERE Id = @Id AND ParishId = @ParishId;
        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 4   -- by id (or the form options for @Id = 0): the contact, the categories
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE ParishId = @ParishId AND NodeId = 2)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND NodeId = 2)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (ParishId, NodeId) VALUES (@ParishId, 2);

                    INSERT INTO Event.SupportData (ParishId, NodeId, Name)
                    SELECT @ParishId, 2, d.Name
                    FROM (VALUES (N'Fundraiser'), (N'Retreat'), (N'Festival'), (N'Conference')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.ParishId = @ParishId AND s.NodeId = 2 AND s.Name = d.Name);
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
        WHERE c.Id = @Id AND c.ParishId = @ParishId;

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.ParishId = @ParishId AND s.NodeId = 2
        ORDER BY s.Name, s.Id;
    END
    ELSE IF @ActionId = 5   -- contacts: one page (favourites first), then the total count
    BEGIN
        -- One statement; the sort is a CASE whitelist folded by OPTION (RECOMPILE), so the default (favourites first, then the name) reads
        -- IX_Contact_ParishId_Favourite_Name backwards on IsFavourite and forwards on the name. An unknown sort falls back to the name.
        SELECT c.Id, c.FirstName, c.LastName, c.CategoryId, s.Name AS CategoryName, c.Company, c.JobTitle, c.Email, c.Phone, c.IsFavourite
        FROM Event.Contact AS c
        INNER JOIN Event.SupportData AS s ON s.Id = c.CategoryId
        WHERE c.ParishId = @ParishId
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
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Contact AS c
        WHERE c.ParishId = @ParishId
          AND (@Search IS NULL OR c.FirstName LIKE @Search + N'%' OR c.LastName LIKE @Search + N'%' OR c.Company LIKE @Search + N'%' OR c.Email LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- parish users: one page (favourites first), then the total count
    BEGIN
        SELECT u.Id AS UserId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, u.Email, r.Name AS RoleName,
               CAST(CASE WHEN f.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsFavourite
        FROM dbo.UserDetails AS u
        LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN Event.ContactUserFavourite AS f ON f.ParishId = @ParishId AND f.UserId = u.Id
        WHERE u.ParishId = @ParishId AND u.IsActive = 1 AND u.IsDeleted = 0
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
        ORDER BY
            CASE WHEN f.UserId IS NULL THEN 1 ELSE 0 END,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN u.Email END ASC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN u.Email END DESC,
            CASE WHEN @SortDescending = 0 THEN u.LastName END ASC,
            CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
            CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC,
            CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
            u.Id
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        WHERE u.ParishId = @ParishId AND u.IsActive = 1 AND u.IsDeleted = 0
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- set the favourite flag of a contact
    BEGIN
        UPDATE Event.Contact SET IsFavourite = @IsFavourite, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 8   -- set the favourite flag of a user of the parish
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @ContactUserId AND ParishId = @ParishId AND IsActive = 1 AND IsDeleted = 0)
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END

            IF @IsFavourite = 1
                INSERT INTO Event.ContactUserFavourite (ParishId, UserId, CreatedBy)
                SELECT @ParishId, @ContactUserId, @UserId
                WHERE NOT EXISTS (SELECT 1 FROM Event.ContactUserFavourite WHERE ParishId = @ParishId AND UserId = @ContactUserId);
            ELSE
                DELETE FROM Event.ContactUserFavourite WHERE ParishId = @ParishId AND UserId = @ContactUserId;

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
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
