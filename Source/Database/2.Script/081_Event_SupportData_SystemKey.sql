-- Event phase 2 (Event Core), part 1: Event.SupportData.SystemKey and Event.usp_SupportData_Manage version 2 (decision P2-3).
-- The status of an event is a row of node 4 that the parish may rename, add or remove, so the "Completed" lock cannot key off a name or an id. SystemKey marks
-- the rows the system itself depends on: 1 = the status "Completed" (never renumbered; later keys are added by later phases). The filtered unique index
-- UX_SupportData_ParishId_NodeId_SystemKey allows one row of a key per parish and node. The script back-fills the node-4 row named "Completed" of every
-- parish and re-creates Event.usp_SupportData_Manage from the text of script 080 with two changes only:
--   * the seed (ActionId 5) sets SystemKey = 1 on the default status "Completed";
--   * ActionId 3 (delete) answers -3 for a keyed row ("system row"); renaming (ActionId 2) is allowed.
-- Result codes of the delete are now 1 done, 0 not found, -3 system row, -4 in use. Every other ActionId is unchanged (1 insert, 2 update, 4 get by id,
-- 5 list, 6 countries, 7 states, in ascending order, no gap).
-- Depends on: 080_Event_SupportData.sql. Safe to run more than once. Run with sqlcmd -I (filtered index).

IF COL_LENGTH(N'Event.SupportData', N'SystemKey') IS NULL
    ALTER TABLE Event.SupportData ADD SystemKey tinyint NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.SupportData') AND name = N'UX_SupportData_ParishId_NodeId_SystemKey')
    CREATE UNIQUE INDEX UX_SupportData_ParishId_NodeId_SystemKey ON Event.SupportData (ParishId, NodeId, SystemKey) WHERE SystemKey IS NOT NULL;
GO

UPDATE Event.SupportData SET SystemKey = 1 WHERE NodeId = 4 AND Name = N'Completed' AND SystemKey IS NULL;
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

            -- The status row the lifecycle depends on (SystemKey 1, Completed) cannot be deleted; it can be renamed.
            IF EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @Id AND ParishId = @ParishId AND NodeId = @NodeId AND SystemKey IS NOT NULL)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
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

                    INSERT INTO Event.SupportData (ParishId, NodeId, Name, SystemKey)
                    SELECT @ParishId, d.NodeId, d.Name, CASE WHEN d.NodeId = 4 AND d.Name = N'Completed' THEN CAST(1 AS tinyint) END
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
