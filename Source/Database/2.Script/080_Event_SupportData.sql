-- The support data of the Event portal (Doc/Migration/Event/MAPPING.md, phase 1): the eight editable lists of a parish (Location, Category, Event Type, Status,
-- Offer Type, Payment Type, Task Category, Ticket Type) kept in ONE table, and the two read-only global lists (Country, State) read from dbo.Country and dbo.State.
-- Replaces the legacy 10 x 3 procedures of the EMS database, which returned whole tables, let any user of any organisation edit the global lists, compared a
-- trimmed name with an untrimmed insert and answered "Success" when the delete had failed on a foreign key.
-- Tables (decision P1-4, Event.SupportData is the one structure of the eight lists; later phases refer to a row with an ordinary foreign key to
-- Event.SupportData (Id) and their save procedures check that the row has the expected NodeId and the parish):
--   Event.SupportData      one row per parish, node and name; UX_SupportData_ParishId_NodeId_Name is the index of the list, the prefix search, the duplicate
--                          check and the seed (it holds Id through the clustered key, so a page is read from the index alone, in name order, in both directions)
--   Event.SupportDataSeed  one row per parish and node whose default set was copied, so a list a parish emptied on purpose is not filled again
-- Nodes (never renumbered): 1 Location, 2 Category, 3 Event Type, 4 Status, 5 Offer Type, 6 Payment Type, 7 Task Category, 8 Ticket Type.
-- Default sets (decision P1-3, the owner confirms them): copied for a parish and node by its first list (ActionId 5), kept in the procedure as a VALUES list.
-- Event.usp_SupportData_Manage: @NodeId = the node (1 to 8; an unknown node throws); the parish is always @ParishId (the signed-in user's, from the token).
-- @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)      one row: Result = the new id, -1 the name exists in the parish list of the node
--   2 = update (Two)                    one row: Result 1 done, 0 not found in the parish and node, -1 name exists
--   3 = delete (Three)                  one row: Result 1 done, 0 not found, -4 in use (a foreign key of a later phase answers error 547)
--   4 = get by id (Four)                the row: Id, Name, NodeId (no row when it is not of the parish and node)
--   5 = get list (Five)                 seeds the node once, then one page of the node (Id, Name; prefix search; name ascending or descending, Id tie-breaker),
--                                       then the total count (two result sets, one round trip)
--   6 = countries (Six)                 one page of the active countries (Id, Name, Code, HasStates; prefix search; name order) then the total count
--   7 = states (Seven)                  one page of the active states (Id, CountryId, CountryName, Name, Code; optional @CountryId; prefix search; name order)
--                                       then the total count
-- A name is trimmed here (the legacy compared a trimmed name with an untrimmed insert). A duplicate is checked under UPDLOCK, HOLDLOCK in the same
-- transaction as the write and the unique index answers 2601 / 2627 as -1 when two requests race.
-- Depends on: 002_dbo_Reference.sql (dbo.Country, dbo.State), 013_dbo_Parish.sql, 001_dbo_Schemas.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_SupportData_ParishId_NodeId_Name (Event.SupportData), PK_SupportDataSeed, UX_Country_Name (countries), IX_State_CountryId (the states of a country,
-- HasStates). The states of all countries are one bounded global list (a few thousand rows) read by name.
-- Plan check (2026-11-13, scratch database CcEventScratch, 100,000 rows of one parish and node plus a few of another, all rolled back; SET STATISTICS IO ON):
--   ActionId 5, first page of 20 (no search):      3 logical reads for the page (index seek, no sort) + 414 for the total count of 100,000 rows; the seed marker check 2
--   ActionId 5, first page with search "N0001":    3 reads for the page, 3 for the count (100 matches): a range seek on the prefix
--   ActionId 5, deep page 2500 (rows 49,981 to 50,000), ascending and descending: 210 reads for the page (the index is read to the offset, in either
--                                                  direction, no sort operator), 414 for the count
--   ActionId 5, another parish with 3 rows:        3 reads for the page, 3 for the count
--   ActionId 4 (get by id) and the duplicate check of ActionId 1: 3 logical reads, a seek each.
--   Plan operators (actual plans): page = Top + Index Seek (no Sort), total count = Stream Aggregate + Index Seek, seed marker = Clustered Index Seek; no scan, no Sort.
--   Figures are also in .claude/phases/Event/phase-1-support-data/TEST.md.

IF OBJECT_ID(N'Event.SupportData', N'U') IS NULL
BEGIN
    CREATE TABLE Event.SupportData
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        ParishId  int           NOT NULL,
        NodeId    tinyint       NOT NULL,
        Name      nvarchar(50)  NOT NULL,
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_SupportData_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_SupportData PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SupportData_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_SupportData_NodeId CHECK (NodeId BETWEEN 1 AND 8)
    );
    CREATE UNIQUE INDEX UX_SupportData_ParishId_NodeId_Name ON Event.SupportData (ParishId, NodeId, Name);
END
GO

IF OBJECT_ID(N'Event.SupportDataSeed', N'U') IS NULL
BEGIN
    CREATE TABLE Event.SupportDataSeed
    (
        ParishId int          NOT NULL,
        NodeId   tinyint      NOT NULL,
        SeededAt datetime2(3) NOT NULL CONSTRAINT DF_SupportDataSeed_SeededAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_SupportDataSeed PRIMARY KEY CLUSTERED (ParishId, NodeId),
        CONSTRAINT FK_SupportDataSeed_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
END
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
    SET XACT_ABORT ON;

    DECLARE @NewId int;
    SET @Name = LTRIM(RTRIM(@Name));

    IF @ActionId IN (1, 2, 3, 4, 5) AND (@NodeId IS NULL OR @NodeId NOT IN (1, 2, 3, 4, 5, 6, 7, 8))
        THROW 50002, 'Unknown NodeId.', 1;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND NodeId = @NodeId AND Name = @Name)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            INSERT INTO Event.SupportData (ParishId, NodeId, Name, CreatedBy) VALUES (@ParishId, @NodeId, @Name, @CreatedBy);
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

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK) WHERE Id = @Id AND ParishId = @ParishId AND NodeId = @NodeId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND NodeId = @NodeId AND Name = @Name AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            UPDATE Event.SupportData SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND NodeId = @NodeId;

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

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK) WHERE Id = @Id AND ParishId = @ParishId AND NodeId = @NodeId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            DELETE FROM Event.SupportData WHERE Id = @Id AND ParishId = @ParishId AND NodeId = @NodeId;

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
        WHERE s.Id = @Id AND s.ParishId = @ParishId AND s.NodeId = @NodeId;
    END
    ELSE IF @ActionId = 5   -- get list: seed the node once, then one page and the total count (two result sets, one round trip)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE ParishId = @ParishId AND NodeId = @NodeId)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                -- Two first lists of the same parish and node wait here; the second one finds the marker and copies nothing.
                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND NodeId = @NodeId)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (ParishId, NodeId) VALUES (@ParishId, @NodeId);

                    INSERT INTO Event.SupportData (ParishId, NodeId, Name)
                    SELECT @ParishId, d.NodeId, d.Name
                    FROM (VALUES
                        (1, N'Church'), (1, N'Parish Hall'), (1, N'Online'),
                        (2, N'Fundraiser'), (2, N'Retreat'), (2, N'Festival'), (2, N'Conference'),
                        (3, N'Mass'), (3, N'Retreat'), (3, N'Fundraiser'), (3, N'Conference'), (3, N'Social Gathering'),
                        (4, N'Planned'), (4, N'Ongoing'), (4, N'Completed'), (4, N'Cancelled'),
                        (5, N'Cash'), (5, N'In Kind'),
                        (6, N'Cash'), (6, N'Cheque'), (6, N'Credit Card'), (6, N'Online'),
                        (7, N'Planning'), (7, N'Logistics'), (7, N'Publicity'), (7, N'Finance'),
                        (8, N'General Admission'), (8, N'VIP'), (8, N'Early Bird'), (8, N'Student')
                    ) AS d (NodeId, Name)
                    WHERE d.NodeId = @NodeId
                      AND NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.ParishId = @ParishId AND s.NodeId = d.NodeId AND s.Name = d.Name);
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

        -- The list is read through UX_SupportData_ParishId_NodeId_Name: a prefix search is a range seek, the order is the index order, and a descending
        -- order reads the same index backward (two statements, because a CASE in ORDER BY would force a sort of every matching row).
        IF @SortDescending = 0
            SELECT s.Id, s.Name
            FROM Event.SupportData AS s
            WHERE s.ParishId = @ParishId AND s.NodeId = @NodeId AND (@Search IS NULL OR s.Name LIKE @Search + N'%')
            ORDER BY s.Name ASC, s.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT s.Id, s.Name
            FROM Event.SupportData AS s
            WHERE s.ParishId = @ParishId AND s.NodeId = @NodeId AND (@Search IS NULL OR s.Name LIKE @Search + N'%')
            ORDER BY s.Name DESC, s.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.SupportData AS s
        WHERE s.ParishId = @ParishId AND s.NodeId = @NodeId AND (@Search IS NULL OR s.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- countries: one page of the active global list, then the total count
    BEGIN
        IF @SortDescending = 0
            SELECT c.Id, c.Name, c.Code,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.CountryId = c.Id AND st.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
            FROM dbo.Country AS c
            WHERE c.IsActive = 1 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')
            ORDER BY c.Name ASC, c.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT c.Id, c.Name, c.Code,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.CountryId = c.Id AND st.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
            FROM dbo.Country AS c
            WHERE c.IsActive = 1 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')
            ORDER BY c.Name DESC, c.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Country AS c
        WHERE c.IsActive = 1 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- states: one page of the active global list, optionally of one country, then the total count
    BEGIN
        IF @SortDescending = 0
            SELECT s.Id, s.CountryId, c.Name AS CountryName, s.Name, s.Code
            FROM dbo.State AS s
            INNER JOIN dbo.Country AS c ON c.Id = s.CountryId
            WHERE s.IsActive = 1 AND (@CountryId IS NULL OR s.CountryId = @CountryId) AND (@Search IS NULL OR s.Name LIKE @Search + N'%')
            ORDER BY s.Name ASC, s.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT s.Id, s.CountryId, c.Name AS CountryName, s.Name, s.Code
            FROM dbo.State AS s
            INNER JOIN dbo.Country AS c ON c.Id = s.CountryId
            WHERE s.IsActive = 1 AND (@CountryId IS NULL OR s.CountryId = @CountryId) AND (@Search IS NULL OR s.Name LIKE @Search + N'%')
            ORDER BY s.Name DESC, s.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.State AS s
        WHERE s.IsActive = 1 AND (@CountryId IS NULL OR s.CountryId = @CountryId) AND (@Search IS NULL OR s.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
