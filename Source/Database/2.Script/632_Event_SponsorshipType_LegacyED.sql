-- Sponsors: the type of sponsorship comes from a master list. ONLY FOR optionccom_ed; run with sqlcmd -C -I -b -d optionccom_ed. Depends on 105 (Event.SupportData), 107
-- and the sponsor script (Event.Sponsor, Event.usp_Sponsor_Manage). Safe to run more than once.
--   * Event.SupportData node 10 "Sponsorship Type" (menu feature 45 "Sponsorship Types", /sponsorship-types), managed like the other lists; seeded for an organisation the first time it is
--     read with Title Sponsor and Associate Sponsor. CK_SupportData_NodeId allows 1 to 10.
--   * Event.Sponsor.SponsorshipType is no longer 1 or 2: it holds the Id of the node 10 row (int, was tinyint; CK_Sponsor_SponsorshipType dropped, IX_Sponsor_EventId_SponsorshipType
--     and IX_Sponsor_EventId_Name re-created). Each existing sponsor keeps its label: the two seed rows are added for its organisation and the sponsor points to the one of its old value (1 Title Sponsor, 2 Associate
--     Sponsor), only the first time.
--   * Event.usp_SupportData_Manage accepts nodes 1 to 10 (it had 1 to 8: a later script, 530, re-created it without node 9; the check constraint and the 23 rows of node 9 are
--     unchanged) and seeds node 10. Event.usp_Sponsor_Manage: @SponsorshipType int, a type that is not a node 10 row of the organisation answers -2 (add and edit), the
--     list and the form return SponsorshipTypeName beside SponsorshipType, the search and the sort by type use the name.
--   * Event.usp_Sponsor_Manage ActionId 8 (new, in order after 7) returns the Sponsorship Type list of the organisation for the sponsor form (Id, Name; seeded with the two defaults on the first read).
--   * Event.usp_Dashboard_Get (the sponsors of the cards) and Event.usp_PublicEvent_Manage (the public page) rank a sponsor by its type name: SponsorshipType stays 1 for the Title Sponsor and is 2 for
--     every other type, as the frontend reads it.
--   * Event.usp_Dashboard_Get (the sponsors of the cards) and Event.usp_PublicEvent_Manage (the public page) rank a sponsor by its type name: SponsorshipType stays 1 for the Title
--     Sponsor and is 2 for every other type, as the frontend reads it.
--   * Menu: Event.ModuleFeature 45 "Sponsorship Types" in the Setup group after Ticket Types; later items move down by one (only the first time). The default right of role 2 is Read/Write.
-- Plan: the sponsors of one event (a few dozen rows) with one seek on PK_SupportData for the type name.

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_SupportData_NodeId' AND parent_object_id = OBJECT_ID(N'Event.SupportData') AND definition NOT LIKE N'%(10)%')
    ALTER TABLE Event.SupportData DROP CONSTRAINT CK_SupportData_NodeId;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_SupportData_NodeId' AND parent_object_id = OBJECT_ID(N'Event.SupportData'))
    ALTER TABLE Event.SupportData WITH CHECK ADD CONSTRAINT CK_SupportData_NodeId CHECK (NodeId BETWEEN 1 AND 10);
GO

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Event.Sponsor') AND name = N'SponsorshipType' AND system_type_id = TYPE_ID(N'tinyint'))
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Sponsor_EventId_SponsorshipType' AND object_id = OBJECT_ID(N'Event.Sponsor'))
        DROP INDEX IX_Sponsor_EventId_SponsorshipType ON Event.Sponsor;
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Sponsor_EventId_Name' AND object_id = OBJECT_ID(N'Event.Sponsor'))
        DROP INDEX IX_Sponsor_EventId_Name ON Event.Sponsor;
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Sponsor_SponsorshipType' AND parent_object_id = OBJECT_ID(N'Event.Sponsor'))
        ALTER TABLE Event.Sponsor DROP CONSTRAINT CK_Sponsor_SponsorshipType;
    ALTER TABLE Event.Sponsor ALTER COLUMN SponsorshipType int NOT NULL;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Sponsor_EventId_SponsorshipType' AND object_id = OBJECT_ID(N'Event.Sponsor'))
    CREATE INDEX IX_Sponsor_EventId_SponsorshipType ON Event.Sponsor (EventId, SponsorshipType, Name, Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Sponsor_EventId_Name' AND object_id = OBJECT_ID(N'Event.Sponsor'))
    CREATE INDEX IX_Sponsor_EventId_Name ON Event.Sponsor (EventId, Name, Id) INCLUDE (SponsorshipType, DonationType, Amount, ItemName, ItemCount, LogoFileName) WHERE IsDeleted = 0;
GO

-- The existing sponsors: the two seed rows for their organisations, then the sponsors point at them (only values 1 and 2 that are not a node 10 row yet).
INSERT INTO Event.SupportData (OrgId, NodeId, Name)
SELECT DISTINCT e.OrgId, 10, d.Name
FROM Event.Sponsor AS s
INNER JOIN dbo.Event AS e ON e.Id = s.EventId
CROSS JOIN (VALUES (N'Title Sponsor'), (N'Associate Sponsor')) AS d (Name)
WHERE s.SponsorshipType IN (1, 2)
  AND NOT EXISTS (SELECT 1 FROM Event.SupportData AS x WHERE x.Id = s.SponsorshipType AND x.NodeId = 10)
  AND NOT EXISTS (SELECT 1 FROM Event.SupportData AS x WHERE x.OrgId = e.OrgId AND x.NodeId = 10 AND x.Name = d.Name);

INSERT INTO Event.SupportDataSeed (OrgId, NodeId)
SELECT DISTINCT x.OrgId, 10 FROM Event.SupportData AS x WHERE x.NodeId = 10
  AND NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed AS z WHERE z.OrgId = x.OrgId AND z.NodeId = 10);

UPDATE s
SET SponsorshipType = n.Id
FROM Event.Sponsor AS s
INNER JOIN dbo.Event AS e ON e.Id = s.EventId
INNER JOIN Event.SupportData AS n ON n.OrgId = e.OrgId AND n.NodeId = 10 AND n.Name = CASE s.SponsorshipType WHEN 1 THEN N'Title Sponsor' ELSE N'Associate Sponsor' END
WHERE s.SponsorshipType IN (1, 2)
  AND NOT EXISTS (SELECT 1 FROM Event.SupportData AS x WHERE x.Id = s.SponsorshipType AND x.NodeId = 10);
GO

-- The menu entry (after Ticket Types, SortOrder 35; everything from 36 on moves down by one, once).
IF NOT EXISTS (SELECT 1 FROM Event.ModuleFeature WHERE Id = 45)
BEGIN
    UPDATE Event.ModuleFeature SET SortOrder = SortOrder + 1 WHERE SortOrder >= 36;
    INSERT INTO Event.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
    VALUES (45, NULL, N'Sponsorship Types', 1, N'/sponsorship-types', N'Award', 36, 1);
END;
GO

CREATE OR ALTER PROCEDURE Event.usp_SupportData_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @NodeId         tinyint       = NULL,
    @Id             int           = NULL,
    @Name           nvarchar(50)  = NULL,
    @CountryId      int           = NULL,
    @CreatedBy      int           = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @NewId int;
    SET @Name = LTRIM(RTRIM(@Name));

    IF @ActionId IN (1, 2, 3, 4, 5) AND (@NodeId IS NULL OR @NodeId NOT IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10))
        THROW 50002, 'Unknown NodeId.', 1;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = @NodeId AND Name = @Name)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            INSERT INTO Event.SupportData (OrgId, NodeId, Name, CreatedBy) VALUES (@ParishId, @NodeId, @Name, @CreatedBy);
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
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK) WHERE Id = @Id AND OrgId = @ParishId AND NodeId = @NodeId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = @NodeId AND Name = @Name AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            UPDATE Event.SupportData SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND OrgId = @ParishId AND NodeId = @NodeId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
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
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK) WHERE Id = @Id AND OrgId = @ParishId AND NodeId = @NodeId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            -- The status row the lifecycle depends on (SystemKey 1, Completed) cannot be deleted; it can be renamed.
            IF EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @Id AND OrgId = @ParishId AND NodeId = @NodeId AND SystemKey IS NOT NULL)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            DELETE FROM Event.SupportData WHERE Id = @Id AND OrgId = @ParishId AND NodeId = @NodeId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            -- A foreign key added by a later phase (an event, a budget line, a ticket) answers 547: the row is in use (decision P1-6).
            IF ERROR_NUMBER() = 547
            BEGIN
                SELECT -4 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT s.Id, s.Name, s.NodeId
        FROM Event.SupportData AS s
        WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.NodeId = @NodeId;
    END
    ELSE IF @ActionId = 5   -- get list: seed the node once, then one page and the total count (two result sets, one round trip)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = @NodeId)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                -- Two first lists of the same organisation and node wait here; the second one finds the marker and copies nothing.
                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = @NodeId)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, @NodeId);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name, SystemKey)
                    SELECT @ParishId, d.NodeId, d.Name, CASE WHEN d.NodeId = 4 THEN CASE d.Name WHEN N'Completed' THEN CAST(1 AS tinyint) WHEN N'Planned' THEN CAST(2 AS tinyint) WHEN N'Ongoing' THEN CAST(3 AS tinyint) WHEN N'Cancelled' THEN CAST(4 AS tinyint) END END
                    FROM (VALUES
                        (1, N'Church'), (1, N'Parish Hall'), (1, N'Online'),
                        (2, N'Fundraiser'), (2, N'Retreat'), (2, N'Festival'), (2, N'Conference'),
                        (3, N'Mass'), (3, N'Retreat'), (3, N'Fundraiser'), (3, N'Conference'), (3, N'Social Gathering'),
                        (4, N'Planned'), (4, N'Ongoing'), (4, N'Completed'), (4, N'Cancelled'),
                        (5, N'Cash'), (5, N'In Kind'),
                        (6, N'Cash'), (6, N'Cheque'), (6, N'Credit Card'), (6, N'Online'),
                        (7, N'Planning'), (7, N'Logistics'), (7, N'Publicity'), (7, N'Finance'),
                        (8, N'General Admission'), (8, N'VIP'), (8, N'Early Bird'), (8, N'Student'),
                        (10, N'Title Sponsor'), (10, N'Associate Sponsor')
                    ) AS d (NodeId, Name)
                    WHERE d.NodeId = @NodeId
                      AND NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = d.NodeId AND s.Name = d.Name);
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

        -- The list is read through UX_SupportData_OrgId_NodeId_Name: a search that matches anywhere in the name scans the node's rows (a few dozen), the order is the index order, and a descending
        -- order reads the same index backward (two statements, because a CASE in ORDER BY would force a sort of every matching row).
        IF @SortDescending = 0
            SELECT s.Id, s.Name
            FROM Event.SupportData AS s
            WHERE s.OrgId = @ParishId AND s.NodeId = @NodeId AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern)
            ORDER BY s.Name ASC, s.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT s.Id, s.Name
            FROM Event.SupportData AS s
            WHERE s.OrgId = @ParishId AND s.NodeId = @NodeId AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern)
            ORDER BY s.Name DESC, s.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.SupportData AS s
        WHERE s.OrgId = @ParishId AND s.NodeId = @NodeId AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- countries: one page of the active global list, then the total count
    BEGIN
        IF @SortDescending = 0
            SELECT c.Id, c.Name, c.Code,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.CountryId = c.Id AND st.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
            FROM dbo.Country AS c
            WHERE c.IsActive = 1 AND (@SearchPattern IS NULL OR c.Name LIKE @SearchPattern OR c.Code LIKE @SearchPattern OR (N'Yes' LIKE @SearchPattern AND EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.CountryId = c.Id AND st.IsActive = 1)))
            ORDER BY c.Name ASC, c.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT c.Id, c.Name, c.Code,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.CountryId = c.Id AND st.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
            FROM dbo.Country AS c
            WHERE c.IsActive = 1 AND (@SearchPattern IS NULL OR c.Name LIKE @SearchPattern OR c.Code LIKE @SearchPattern OR (N'Yes' LIKE @SearchPattern AND EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.CountryId = c.Id AND st.IsActive = 1)))
            ORDER BY c.Name DESC, c.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Country AS c
        WHERE c.IsActive = 1 AND (@SearchPattern IS NULL OR c.Name LIKE @SearchPattern OR c.Code LIKE @SearchPattern OR (N'Yes' LIKE @SearchPattern AND EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.CountryId = c.Id AND st.IsActive = 1)))
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- states: one page of the active global list, optionally of one country, then the total count
    BEGIN
        IF @SortDescending = 0
            SELECT s.Id, s.CountryId, c.Name AS CountryName, s.Name, s.Code
            FROM dbo.State AS s
            INNER JOIN dbo.Country AS c ON c.Id = s.CountryId
            WHERE s.IsActive = 1 AND (@CountryId IS NULL OR s.CountryId = @CountryId) AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR s.Code LIKE @SearchPattern OR c.Name LIKE @SearchPattern)
            ORDER BY s.Name ASC, s.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT s.Id, s.CountryId, c.Name AS CountryName, s.Name, s.Code
            FROM dbo.State AS s
            INNER JOIN dbo.Country AS c ON c.Id = s.CountryId
            WHERE s.IsActive = 1 AND (@CountryId IS NULL OR s.CountryId = @CountryId) AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR s.Code LIKE @SearchPattern OR c.Name LIKE @SearchPattern)
            ORDER BY s.Name DESC, s.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.State AS s
        INNER JOIN dbo.Country AS c ON c.Id = s.CountryId
        WHERE s.IsActive = 1 AND (@CountryId IS NULL OR s.CountryId = @CountryId) AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR s.Code LIKE @SearchPattern OR c.Name LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Sponsor_Manage
    @ActionId        int,
    @ParishId        int            = NULL,
    @UserId          int            = NULL,
    @EventId         int            = NULL,
    @Id              int            = NULL,
    @Name            nvarchar(100)  = NULL,
    @SponsorshipType int            = NULL,
    @DonationType    tinyint        = NULL,
    @Amount          decimal(18, 2) = NULL,
    @ItemName        nvarchar(150)  = NULL,
    @ItemCount       int            = NULL,
    @FileName        nvarchar(255)  = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Previous nvarchar(255), @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @Name = LTRIM(RTRIM(@Name));
    -- Only the fields of the chosen donation type are kept (the check constraint CK_Sponsor_Donation holds the same rule).
    SET @Amount = CASE WHEN @DonationType = 1 THEN @Amount END;
    SET @ItemName = CASE WHEN @DonationType = 2 THEN NULLIF(LTRIM(RTRIM(@ItemName)), N'') END;
    SET @ItemCount = CASE WHEN @DonationType = 2 THEN @ItemCount END;

    -- The write guard of ActionIds 1, 2, 3 and 6: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3, 6)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND SponsorsEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            -- The type of sponsorship must be a row of the Sponsorship Type list (node 10) of the organisation: -2 otherwise.
            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @SponsorshipType AND OrgId = @ParishId AND NodeId = 10)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            INSERT INTO Event.Sponsor (EventId, Name, SponsorshipType, DonationType, Amount, ItemName, ItemCount, CreatedBy)
            VALUES (@EventId, @Name, @SponsorshipType, @DonationType, @Amount, @ItemName, @ItemCount, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            -- The type of sponsorship must be a row of the Sponsorship Type list (node 10) of the organisation: -2 otherwise.
            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @SponsorshipType AND OrgId = @ParishId AND NodeId = 10)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            UPDATE Event.Sponsor
            SET Name = @Name, SponsorshipType = @SponsorshipType, DonationType = @DonationType, Amount = @Amount, ItemName = @ItemName, ItemCount = @ItemCount,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            UPDATE Event.Sponsor SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT s.Id, s.Name, s.SponsorshipType AS SponsorshipType, ISNULL(st.Name, N'') AS SponsorshipTypeName, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
        FROM Event.Sponsor AS s
            LEFT JOIN Event.SupportData AS st ON st.Id = s.SponsorshipType
        WHERE s.Id = @Id AND s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1;
    END
    ELSE IF @ActionId = 5   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.SponsorsEnabled, 1) AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        -- One statement per sort and direction, so each reads one index in its order (no sort operator); an unknown sort falls back to the name.
        IF @SortBy = N'sponsorshipType' AND @SortDescending = 1
            SELECT s.Id, s.Name, s.SponsorshipType AS SponsorshipType, ISNULL(st.Name, N'') AS SponsorshipTypeName, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            LEFT JOIN Event.SupportData AS st ON st.Id = s.SponsorshipType
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR st.Name LIKE @SearchPattern OR CASE s.DonationType WHEN 1 THEN N'Amount' ELSE N'In Kind Gifts' END LIKE @SearchPattern
        OR (s.DonationType = 1 AND CONCAT(CONVERT(varchar(32), CAST(s.Amount AS money), 1), N' ', CAST(CAST(s.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern) OR (s.DonationType = 2 AND CONCAT(CAST(s.ItemCount AS varchar(11)), N' x ', s.ItemName) LIKE @SearchPattern))
            ORDER BY st.Name DESC, s.Name DESC, s.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'sponsorshipType'
            SELECT s.Id, s.Name, s.SponsorshipType AS SponsorshipType, ISNULL(st.Name, N'') AS SponsorshipTypeName, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            LEFT JOIN Event.SupportData AS st ON st.Id = s.SponsorshipType
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR st.Name LIKE @SearchPattern OR CASE s.DonationType WHEN 1 THEN N'Amount' ELSE N'In Kind Gifts' END LIKE @SearchPattern
        OR (s.DonationType = 1 AND CONCAT(CONVERT(varchar(32), CAST(s.Amount AS money), 1), N' ', CAST(CAST(s.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern) OR (s.DonationType = 2 AND CONCAT(CAST(s.ItemCount AS varchar(11)), N' x ', s.ItemName) LIKE @SearchPattern))
            ORDER BY st.Name ASC, s.Name ASC, s.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortDescending = 1
            SELECT s.Id, s.Name, s.SponsorshipType AS SponsorshipType, ISNULL(st.Name, N'') AS SponsorshipTypeName, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            LEFT JOIN Event.SupportData AS st ON st.Id = s.SponsorshipType
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR st.Name LIKE @SearchPattern OR CASE s.DonationType WHEN 1 THEN N'Amount' ELSE N'In Kind Gifts' END LIKE @SearchPattern
        OR (s.DonationType = 1 AND CONCAT(CONVERT(varchar(32), CAST(s.Amount AS money), 1), N' ', CAST(CAST(s.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern) OR (s.DonationType = 2 AND CONCAT(CAST(s.ItemCount AS varchar(11)), N' x ', s.ItemName) LIKE @SearchPattern))
            ORDER BY s.Name DESC, s.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT s.Id, s.Name, s.SponsorshipType AS SponsorshipType, ISNULL(st.Name, N'') AS SponsorshipTypeName, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            LEFT JOIN Event.SupportData AS st ON st.Id = s.SponsorshipType
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR st.Name LIKE @SearchPattern OR CASE s.DonationType WHEN 1 THEN N'Amount' ELSE N'In Kind Gifts' END LIKE @SearchPattern
        OR (s.DonationType = 1 AND CONCAT(CONVERT(varchar(32), CAST(s.Amount AS money), 1), N' ', CAST(CAST(s.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern) OR (s.DonationType = 2 AND CONCAT(CAST(s.ItemCount AS varchar(11)), N' x ', s.ItemName) LIKE @SearchPattern))
            ORDER BY s.Name ASC, s.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Sponsor AS s
            LEFT JOIN Event.SupportData AS st ON st.Id = s.SponsorshipType
        WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR st.Name LIKE @SearchPattern OR CASE s.DonationType WHEN 1 THEN N'Amount' ELSE N'In Kind Gifts' END LIKE @SearchPattern
        OR (s.DonationType = 1 AND CONCAT(CONVERT(varchar(32), CAST(s.Amount AS money), 1), N' ', CAST(CAST(s.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern) OR (s.DonationType = 2 AND CONCAT(CAST(s.ItemCount AS varchar(11)), N' x ', s.ItemName) LIKE @SearchPattern))
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- set the logo (NULL removes it): returns the previous FileName so the service removes that file
    BEGIN
        BEGIN TRY
            SELECT @Previous = LogoFileName, @NewId = Id FROM Event.Sponsor WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            UPDATE Event.Sponsor SET LogoFileName = @FileName, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- get the logo FileName (for serving): one result set, one row
    BEGIN
        SET @Previous = (SELECT s.LogoFileName FROM Event.Sponsor AS s WHERE s.Id = @Id AND s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1);
        SELECT CAST(CASE WHEN @Previous IS NULL THEN 0 ELSE 1 END AS int) AS Result, @Previous AS FileName;
    END
    ELSE IF @ActionId = 8   -- the Sponsorship Type list of the organisation (node 10) for the form: seeded with Title Sponsor and Associate Sponsor on the first read
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0)
           AND NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = 10)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 10)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, 10);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name)
                    SELECT @ParishId, 10, d.Name
                    FROM (VALUES (N'Title Sponsor'), (N'Associate Sponsor')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS x WHERE x.OrgId = @ParishId AND x.NodeId = 10 AND x.Name = d.Name);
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

        SELECT TOP (500) x.Id, x.Name
        FROM Event.SupportData AS x
        WHERE x.OrgId = @ParishId AND x.NodeId = 10 AND EXISTS (SELECT 1 FROM dbo.Event AS e WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0)
        ORDER BY x.Name, x.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Dashboard_Get
    @ParishId int,
    @Year     int = NULL,
    @Month    int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @Today date = CAST(@Now AS date);
    -- The optional month filter: both @Year and @Month given = the events that START in that month (UTC); otherwise every event (the window is then open on both sides, so every predicate stays SARGable).
    DECLARE @From datetime2(0) = CASE WHEN @Year IS NOT NULL AND @Month IS NOT NULL THEN CAST(DATEFROMPARTS(@Year, @Month, 1) AS datetime2(0)) ELSE CAST(N'0001-01-01' AS datetime2(0)) END;
    DECLARE @To datetime2(0) = CASE WHEN @Year IS NOT NULL AND @Month IS NOT NULL THEN DATEADD(MONTH, 1, @From) ELSE CAST(N'9999-12-31' AS datetime2(0)) END;

    -- 1. the summary row
    SELECT
        TotalEvents     = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To),
        OngoingEvents   = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.StartsAtUtc <= @Now AND e.EndsAtUtc > @Now),
        UpcomingEvents  = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.StartsAtUtc > @Now),
        PastEvents      = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.EndsAtUtc <= @Now),
        TotalAttendees  = (SELECT COUNT(1) FROM Event.Attendee AS a INNER JOIN dbo.Event AS e ON e.Id = a.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To),
        ConfirmedBookings = (SELECT COUNT(1) FROM Event.Booking AS b INNER JOIN dbo.Event AS e ON e.Id = b.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND b.Status = 2),
        PendingBookings = (SELECT COUNT(1) FROM Event.Booking AS b INNER JOIN dbo.Event AS e ON e.Id = b.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND b.Status = 1),
        PendingTasks    = (SELECT COUNT(1) FROM Event.ChecklistTask AS t INNER JOIN dbo.Event AS e ON e.Id = t.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND t.IsCompleted = 0),
        OverdueTasks    = (SELECT COUNT(1) FROM Event.ChecklistTask AS t INNER JOIN dbo.Event AS e ON e.Id = t.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND t.IsCompleted = 0 AND t.DueDate < @Today),
        TotalSpeakers   = (SELECT COUNT(1) FROM Event.Speaker AS s INNER JOIN dbo.Event AS e ON e.Id = s.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND s.IsDeleted = 0),
        TotalSponsors   = (SELECT COUNT(1) FROM Event.Sponsor AS s INNER JOIN dbo.Event AS e ON e.Id = s.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND s.IsDeleted = 0);

    -- 2. the revenue per currency (Confirmed bookings only)
    SELECT e.CurrencyCode AS CurrencyCode, SUM(b.TotalAmount) AS Amount
    FROM Event.Booking AS b
    INNER JOIN dbo.Event AS e ON e.Id = b.EventId
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND b.Status = 2
    GROUP BY e.CurrencyCode
    ORDER BY e.CurrencyCode;

    -- 3. the next events (not ended), by start date
    SELECT TOP (5)
        e.Id AS Id,
        e.Name AS Name,
        CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS StartsAt,
        CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EndsAt,
        l.Name AS LocationName,
        (SELECT COUNT(1) FROM Event.Attendee AS a WHERE a.EventId = e.Id) AS AttendeeCount
    FROM dbo.Event AS e
    INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.EndsAtUtc > @Now
    ORDER BY e.StartsAtUtc, e.Id;

    -- 4. the income per currency: donations of the events and the cash sponsorships
    SELECT x.CurrencyCode AS CurrencyCode, SUM(x.DonationAmount) AS DonationAmount, SUM(x.SponsorAmount) AS SponsorAmount
    FROM (
        SELECT e.CurrencyCode AS CurrencyCode, d.Amount AS DonationAmount, CAST(0 AS decimal(18, 2)) AS SponsorAmount
        FROM Event.Donation AS d
        INNER JOIN dbo.Event AS e ON e.Id = d.EventId
        WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To
        UNION ALL
        SELECT e.CurrencyCode, CAST(0 AS decimal(18, 2)), s.Amount
        FROM Event.Sponsor AS s
        INNER JOIN dbo.Event AS e ON e.Id = s.EventId
        WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND s.IsDeleted = 0 AND s.DonationType = 1
    ) AS x
    GROUP BY x.CurrencyCode
    ORDER BY x.CurrencyCode;

    -- 5. the task widget: the ten most urgent pending tasks
    SELECT TOP (10)
        t.Id AS Id,
        t.EventId AS EventId,
        e.Name AS EventName,
        t.Title AS Title,
        t.DueDate AS DueDate,
        t.IsImportant AS IsImportant,
        CAST(CASE WHEN t.DueDate < @Today THEN 1 ELSE 0 END AS bit) AS IsOverdue
    FROM Event.ChecklistTask AS t
    INNER JOIN dbo.Event AS e ON e.Id = t.EventId
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND t.IsCompleted = 0
    ORDER BY CASE WHEN t.DueDate < @Today THEN 0 ELSE 1 END,
             CASE WHEN t.DueDate IS NULL THEN 1 ELSE 0 END,
             t.DueDate,
             t.IsImportant DESC,
             t.Id;

    -- the events the cards show: at most 5 ongoing and 5 upcoming
    DECLARE @Shown TABLE (EventId int NOT NULL PRIMARY KEY, Phase tinyint NOT NULL);

    INSERT INTO @Shown (EventId, Phase)
    SELECT TOP (5) e.Id, 1
    FROM dbo.Event AS e
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.StartsAtUtc <= @Now AND e.EndsAtUtc > @Now
    ORDER BY e.StartsAtUtc, e.Id;

    INSERT INTO @Shown (EventId, Phase)
    SELECT TOP (5) e.Id, 2
    FROM dbo.Event AS e
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.StartsAtUtc > @Now
    ORDER BY e.StartsAtUtc, e.Id;

    -- 6. the cards
    SELECT
        e.Id AS Id,
        e.Name AS Name,
        CASE h.Phase WHEN 1 THEN N'Ongoing' ELSE N'Upcoming' END AS Phase,
        CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS StartsAt,
        CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EndsAt,
        l.Name AS LocationName,
        ISNULL(ty.Name, N'') AS EventTypeName,
        e.IsFundRaising AS IsFundRaising,
        e.TargetAmount AS TargetAmount,
        CAST(ISNULL(dn.Total, 0) + ISNULL(sp.Total, 0) AS decimal(18, 2)) AS CollectedAmount,
        e.CurrencyCode AS CurrencyCode,
        ci.Id AS CoverImageId,
        CAST(ISNULL(ck.Total, 0) AS int) AS ChecklistTotal,
        CAST(ISNULL(ck.Done, 0) AS int) AS ChecklistDone
    FROM @Shown AS h
    INNER JOIN dbo.Event AS e ON e.Id = h.EventId
    INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
    LEFT JOIN Event.SupportData AS ty ON ty.Id = e.EventTypeId
    OUTER APPLY (SELECT TOP (1) i.Id FROM Event.EventImage AS i WHERE i.EventId = e.Id ORDER BY i.SortOrder) AS ci
    OUTER APPLY (SELECT COUNT_BIG(*) AS Total, SUM(CASE WHEN k.IsCompleted = 1 THEN 1 ELSE 0 END) AS Done FROM Event.ChecklistTask AS k WHERE k.EventId = e.Id) AS ck
    OUTER APPLY (SELECT SUM(d.Amount) AS Total FROM Event.Donation AS d WHERE d.EventId = e.Id) AS dn
    OUTER APPLY (SELECT SUM(s.Amount) AS Total FROM Event.Sponsor AS s WHERE s.EventId = e.Id AND s.IsDeleted = 0 AND s.DonationType = 1) AS sp
    ORDER BY h.Phase, e.StartsAtUtc, e.Id;

    -- 7. the sponsors of the shown events (title sponsors first)
    SELECT r.EventId AS EventId, r.Id AS Id, r.Name AS Name, r.SponsorshipType AS SponsorshipType, r.LogoFileName AS LogoFileName
    FROM (
        SELECT s.EventId, s.Id, s.Name, CASE WHEN st.Name = N'Title Sponsor' THEN 1 ELSE 2 END AS SponsorshipType, s.LogoFileName,
               ROW_NUMBER() OVER (PARTITION BY s.EventId ORDER BY CASE WHEN st.Name = N'Title Sponsor' THEN 1 ELSE 2 END, s.Name, s.Id) AS Position
        FROM Event.Sponsor AS s
        LEFT JOIN Event.SupportData AS st ON st.Id = s.SponsorshipType
        INNER JOIN @Shown AS h ON h.EventId = s.EventId
        WHERE s.IsDeleted = 0
    ) AS r
    WHERE r.Position <= 10
    ORDER BY r.EventId, r.SponsorshipType, r.Name, r.Id;

    -- 8. the speakers of the shown events
    SELECT r.EventId AS EventId, r.Id AS Id, r.Name AS Name, r.Email AS Email, r.LogoFileName AS LogoFileName
    FROM (
        SELECT s.EventId, s.Id, LTRIM(RTRIM(s.FirstName + N' ' + s.LastName)) AS Name, s.Email, s.LogoFileName,
               ROW_NUMBER() OVER (PARTITION BY s.EventId ORDER BY s.LastName, s.FirstName, s.Id) AS Position
        FROM Event.Speaker AS s
        INNER JOIN @Shown AS h ON h.EventId = s.EventId
        WHERE s.IsDeleted = 0
    ) AS r
    WHERE r.Position <= 10
    ORDER BY r.EventId, r.Name, r.Id;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_PublicEvent_Manage
    @ActionId   int,
    @EventId    int           = NULL,
    @TicketId   int           = NULL,
    @Quantity   int           = NULL,
    @Kind       tinyint       = NULL,
    @FileId     int           = NULL,
    @PageNumber int           = 1,
    @PageSize   int           = 10,
    @Search     nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Now datetime2(0) = SYSUTCDATETIME(), @Public bit = 0, @TimeZoneId nvarchar(50),
            @Today date, @DiscountsOn bit, @SpeakersOn bit, @SponsorsOn bit, @PhotosOn bit, @DonationOn bit, @TicketName nvarchar(50), @TicketPrice decimal(18, 2),
            @MinPerOrder smallint, @MaxPerOrder smallint, @FirstNumber int;

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    IF @ActionId <> 1
        SELECT @Public = 1, @TimeZoneId = e.TimeZoneId, @DiscountsOn = CAST(ISNULL(st.DiscountsEnabled, 1) AS bit), @SpeakersOn = CAST(ISNULL(st.SpeakersEnabled, 1) AS bit),
               @SponsorsOn = CAST(ISNULL(st.SponsorsEnabled, 1) AS bit), @PhotosOn = CAST(ISNULL(st.PhotoGalleryEnabled, 1) AS bit), @DonationOn = CAST(ISNULL(st.DonationEnabled, 1) AS bit)
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS ps ON ps.Id = e.StatusId
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.IsDeleted = 0 AND e.EndsAtUtc > @Now AND ISNULL(ps.SystemKey, 0) <> 1;

    IF @TimeZoneId IS NOT NULL
        SET @Today = CAST(@Now AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);

    IF @ActionId = 1   -- find events
    BEGIN
        SELECT e.Id, e.Name, e.ModeOfEvent,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS StartDate,
               CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EndDate, e.TimeZoneId,
               l.Name AS LocationName, p.OrganizationName AS ParishName,
               (SELECT TOP (1) i.Id FROM Event.EventImage AS i WHERE i.EventId = e.Id ORDER BY i.SortOrder, i.Id) AS CoverImageId
        FROM Event.RegistrationSetting AS rs
        INNER JOIN dbo.Event AS e ON e.Id = rs.EventId
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN dbo.Organizations AS p ON p.OrganizationId = e.OrgId
        WHERE rs.IsRegistrationEnabled = 1 AND e.IsDeleted = 0 AND e.EndsAtUtc > @Now AND ISNULL(s.SystemKey, 0) <> 1
          AND (@Search IS NULL OR e.Name LIKE @Search + N'%')
        ORDER BY e.StartsAtUtc, e.Id
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT_BIG(*) AS TotalCount
        FROM Event.RegistrationSetting AS rs
        INNER JOIN dbo.Event AS e ON e.Id = rs.EventId
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN dbo.Organizations AS p ON p.OrganizationId = e.OrgId
        WHERE rs.IsRegistrationEnabled = 1 AND e.IsDeleted = 0 AND e.EndsAtUtc > @Now AND ISNULL(s.SystemKey, 0) <> 1
          AND (@Search IS NULL OR e.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- the event page
    BEGIN
        SELECT e.Id, e.Name, e.Description, e.ModeOfEvent,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS StartDate,
               CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EndDate,
               CONVERT(char(5), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EndTime, e.TimeZoneId,
               l.Name AS LocationName, p.OrganizationName AS ParishName, d.Greeting1, d.Greeting2, e.CurrencyCode,
               CAST(CASE WHEN d.OrganizerLogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasOrganizerLogo,
               CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CAST(CASE WHEN ISNULL(s.SystemKey, 0) <> 1 AND ISNULL(rs.IsRegistrationEnabled, 0) = 1 AND @Today BETWEEN rs.StartDate AND rs.EndDate THEN 1 ELSE 0 END AS bit) AS RegistrationOpen,
               rs.StartDate AS RegistrationStartDate, rs.EndDate AS RegistrationEndDate, e.IsFundRaising AS IsFundRaising, @DonationOn AS DonationEnabled
        FROM dbo.Event AS e
        INNER JOIN Event.EventDetail AS d ON d.EventId = e.Id
        LEFT JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN dbo.Organizations AS p ON p.OrganizationId = e.OrgId
        WHERE e.Id = @EventId AND @Public = 1;

        SELECT i.Id, i.SortOrder FROM Event.EventImage AS i WHERE i.EventId = @EventId AND @Public = 1 ORDER BY i.SortOrder, i.Id;

        SELECT sp.Id, sp.FirstName, sp.LastName, sp.JobTitle, sp.Organization, sp.Profile, CAST(CASE WHEN sp.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM Event.Speaker AS sp
        WHERE sp.EventId = @EventId AND sp.IsDeleted = 0 AND @Public = 1 AND @SpeakersOn = 1
        ORDER BY sp.LastName, sp.FirstName, sp.Id;

        SELECT so.Id, so.Name, CASE WHEN sst.Name = N'Title Sponsor' THEN 1 ELSE 2 END AS SponsorshipType, CAST(CASE WHEN so.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM Event.Sponsor AS so
        LEFT JOIN Event.SupportData AS sst ON sst.Id = so.SponsorshipType
        WHERE so.EventId = @EventId AND so.IsDeleted = 0 AND @Public = 1 AND @SponsorsOn = 1
        ORDER BY CASE WHEN sst.Name = N'Title Sponsor' THEN 1 ELSE 2 END, so.Name, so.Id;

        SELECT TOP (50) ph.Id FROM Event.EventPhoto AS ph WHERE ph.EventId = @EventId AND @Public = 1 AND @PhotosOn = 1 ORDER BY ph.Id DESC;
    END
    ELSE IF @ActionId = 3   -- tickets on sale and their offers of today
    BEGIN
        SELECT e.Name AS EventName, e.CurrencyCode,
               CAST(CASE WHEN ISNULL(s.SystemKey, 0) <> 1 AND ISNULL(rs.IsRegistrationEnabled, 0) = 1 AND @Today BETWEEN rs.StartDate AND rs.EndDate THEN 1 ELSE 0 END AS bit) AS RegistrationOpen
        FROM dbo.Event AS e
        LEFT JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        WHERE e.Id = @EventId AND @Public = 1;

        SELECT t.Id, sd.Name, t.Description, t.IsPaid, t.Price, t.Quantity,
               CASE WHEN t.Quantity = 0 THEN NULL
                    ELSE t.Quantity - (SELECT COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
                                       WHERE a.TicketId = t.Id AND b.Status <> 3) END AS Remaining,
               t.MinPerOrder, t.MaxPerOrder,
               CONVERT(char(10), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesStartDate,
               CONVERT(char(5), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesStartTime,
               CONVERT(char(10), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesEndDate,
               CONVERT(char(5), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesEndTime,
               CAST(CASE WHEN t.SalesStartUtc <= @Now AND t.SalesEndUtc > @Now THEN 1 ELSE 0 END AS bit) AS IsOnSale
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Public = 1
        ORDER BY sd.Name, t.Id;

        SELECT d.TicketId, d.Code, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value, d.AppliesTo, d.TicketNumbers, d.ValidTo
        FROM Event.Discount AS d
        INNER JOIN Event.Ticket AS t ON t.Id = d.TicketId AND t.IsDeleted = 0 AND t.IsPaid = 1
        WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Public = 1 AND @DiscountsOn = 1
          AND (d.ValidFrom IS NULL OR d.ValidFrom <= @Today) AND (d.ValidTo IS NULL OR d.ValidTo >= @Today)
        ORDER BY d.TicketId, d.Code;
    END
    ELSE IF @ActionId = 4   -- public price preview of one order of a ticket
    BEGIN
        SELECT @TicketName = sd.Name, @TicketPrice = t.Price, @MinPerOrder = t.MinPerOrder, @MaxPerOrder = t.MaxPerOrder
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.Id = @TicketId AND t.EventId = @EventId AND t.IsDeleted = 0 AND @Public = 1;

        IF @TicketName IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @Quantity < @MinPerOrder OR @Quantity > @MaxPerOrder
        BEGIN
            SELECT -14 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity;
            RETURN;
        END

        SET @FirstNumber = ISNULL((SELECT MAX(a.TicketNumber) FROM Event.Attendee AS a WHERE a.TicketId = @TicketId), 0) + 1;

        SELECT 1 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity, @TicketPrice * @Quantity AS TicketAmount,
               CAST(ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS DiscountAmount, CAST(@TicketPrice * @Quantity - ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS TotalAmount,
               STRING_AGG(f.Code, N', ') WITHIN GROUP (ORDER BY f.Code) AS DiscountCodes
        FROM Event.fn_TicketOrderDiscount(@TicketId, @TicketPrice, @FirstNumber, @Quantity, @Today, @DiscountsOn) AS f;
    END
    ELSE IF @ActionId = 5   -- registration form
    BEGIN
        SELECT e.Name AS EventName, f.Title, f.Description
        FROM dbo.Event AS e
        LEFT JOIN Event.RegistrationForm AS f ON f.EventId = e.Id
        WHERE e.Id = @EventId AND @Public = 1;

        SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder
        FROM Event.RegistrationQuestion AS q
        WHERE q.EventId = @EventId AND @Public = 1
        ORDER BY q.SortOrder, q.Id;
    END
    ELSE IF @ActionId = 6   -- the file name of a public image
    BEGIN
        IF @Kind = 1
            SELECT i.FileName FROM Event.EventImage AS i WHERE i.Id = @FileId AND i.EventId = @EventId AND @Public = 1;
        ELSE IF @Kind = 2
            SELECT d.OrganizerLogoFileName AS FileName FROM Event.EventDetail AS d WHERE d.EventId = @EventId AND d.OrganizerLogoFileName IS NOT NULL AND @Public = 1;
        ELSE IF @Kind = 3
            SELECT sp.LogoFileName AS FileName FROM Event.Speaker AS sp
            WHERE sp.Id = @FileId AND sp.EventId = @EventId AND sp.IsDeleted = 0 AND sp.LogoFileName IS NOT NULL AND @Public = 1 AND @SpeakersOn = 1;
        ELSE IF @Kind = 4
            SELECT so.LogoFileName AS FileName FROM Event.Sponsor AS so
            WHERE so.Id = @FileId AND so.EventId = @EventId AND so.IsDeleted = 0 AND so.LogoFileName IS NOT NULL AND @Public = 1 AND @SponsorsOn = 1;
        ELSE IF @Kind = 5
            SELECT ph.FileName FROM Event.EventPhoto AS ph WHERE ph.Id = @FileId AND ph.EventId = @EventId AND @Public = 1 AND @PhotosOn = 1;
        ELSE
            SELECT CAST(NULL AS nvarchar(255)) AS FileName WHERE 1 = 0;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
