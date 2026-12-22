-- Parish ministries: a delete takes the ministry's associated records with it (owner request 2026-12-22, "check the associated records and resolve the issue
-- preventing their deletion for ministries").
-- The defect: deleting a council, association or community (Parish.usp_Ministry_Manage ActionId 3) soft-deleted only the ministry and its members, and deleting
-- a program (Parish.usp_ParishProgram_Manage ActionId 3) only the program. Their meetings and activities stayed live, but Parish.usp_Meeting_Manage and
-- Parish.usp_Activity_Manage reach a meeting or an activity only through a live parent, so those records could no longer be opened or deleted (the API answered
-- Not Found) and stayed in the tables for good; the Parish Calendar already hides them.
--   Parish.usp_Ministry_Manage       ActionId 3 (delete) also soft-deletes the ministry's meetings (Parish.Meeting; the action items and attachments are rows of
--                                    the meeting and are left as they are, as a meeting delete does) and its activities (Parish.Activity, ParentKind = the
--                                    ministry kind), in the one transaction. Every other ActionId is the text of script 513 unchanged.
--   Parish.usp_ParishProgram_Manage  ActionId 3 (delete) also soft-deletes the program's activities (ParentKind 6), in one transaction; the Result row is the
--                                    same (1 deleted, 0 not found). Every other ActionId is the text of script 512 unchanged.
-- ActionIds of both procedures are unchanged (1 add, 2 update, 3 delete, 4 get, 5 list; usp_Ministry_Manage also 6 options); an unknown value ends in THROW.
-- One-time clean-up (idempotent): the meetings and activities that are still live although their council, association, community or program is deleted
-- are soft-deleted (UpdatedBy is left as it was). Activities of the church (ParentKind 0) and of the removed base communities (5, script 851) are not touched.
-- Indexes relied on: UX_Meeting_Name (MinistryId, Name; IsDeleted = 0) and UX_Activity_Title (ParishId, ParentKind, ParentId, ...; IsDeleted = 0).
-- Depends on: 100_Parish_MinistryTables.sql, 512 and 513 (the replaced procedure texts; equal to the development database on 2026-12-22).
-- Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_Ministry_Manage
    @ActionId       int,
    @ParishId       int,
    @Kind           tinyint,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @EstablishedOn  date          = NULL,
    @IsActive       bit           = 1,
    @Vision         nvarchar(500) = NULL,
    @Mission        nvarchar(500) = NULL,
    @Description    nvarchar(500) = NULL,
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
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @DirectorRoleId int = 1;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.vw_Ministry WHERE Id = @Id AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.vw_Ministry WHERE ParishId = @ParishId AND Kind = @Kind AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @NewId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The id comes from the key table of the three kinds, so a ministry id names one council, association or community.
            INSERT INTO Parish.MinistryKey (Kind) VALUES (@Kind);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            IF @Kind = 1
                INSERT INTO Parish.Association (Id, ParishId, Name, EstablishedOn, IsActive, Vision, Mission, Description, CreatedBy)
                VALUES (@NewId, @ParishId, @Name, @EstablishedOn, @IsActive, @Vision, @Mission, @Description, @CreatedBy);
            ELSE IF @Kind = 2
                INSERT INTO Parish.Council (Id, ParishId, Name, EstablishedOn, IsActive, Vision, Mission, Description, CreatedBy)
                VALUES (@NewId, @ParishId, @Name, @EstablishedOn, @IsActive, @Vision, @Mission, @Description, @CreatedBy);
            ELSE
                INSERT INTO Parish.Community (Id, ParishId, Name, EstablishedOn, IsActive, Vision, Mission, Description, CreatedBy)
                VALUES (@NewId, @ParishId, @Name, @EstablishedOn, @IsActive, @Vision, @Mission, @Description, @CreatedBy);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @Updated int = 0;
        IF @Kind = 1
        BEGIN
            UPDATE Parish.Association
            SET Name = @Name, EstablishedOn = @EstablishedOn, IsActive = @IsActive, Vision = @Vision, Mission = @Mission, Description = @Description,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            SET @Updated = @@ROWCOUNT;
        END
        ELSE IF @Kind = 2
        BEGIN
            UPDATE Parish.Council
            SET Name = @Name, EstablishedOn = @EstablishedOn, IsActive = @IsActive, Vision = @Vision, Mission = @Mission, Description = @Description,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            SET @Updated = @@ROWCOUNT;
        END
        ELSE IF @Kind = 4
        BEGIN
            UPDATE Parish.Community
            SET Name = @Name, EstablishedOn = @EstablishedOn, IsActive = @IsActive, Vision = @Vision, Mission = @Mission, Description = @Description,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            SET @Updated = @@ROWCOUNT;
        END

        SELECT @Updated AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.vw_Ministry WHERE Id = @Id AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            -- The records of the ministry go with it (script 951): its meetings (their action items and attachments are rows of the meeting) and its
            -- activities; once the ministry is deleted they cannot be opened or deleted any more (usp_Meeting_Manage and usp_Activity_Manage need a live parent).
            UPDATE Parish.Meeting SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE MinistryId = @Id AND IsDeleted = 0;
            UPDATE Parish.Activity SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE ParishId = @ParishId AND ParentKind = @Kind AND ParentId = @Id AND IsDeleted = 0;

            IF @Kind = 1
            BEGIN
                UPDATE Parish.AssociationMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE AssociationId = @Id AND IsDeleted = 0;
                UPDATE Parish.Association SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            END
            ELSE IF @Kind = 2
            BEGIN
                UPDATE Parish.CouncilMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE CouncilId = @Id AND IsDeleted = 0;
                UPDATE Parish.Council SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            END
            ELSE
            BEGIN
                UPDATE Parish.CommunityMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE CommunityId = @Id AND IsDeleted = 0;
                UPDATE Parish.Community SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive, g.Vision, g.Mission, g.Description,
               (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS m WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount
        FROM Parish.vw_Ministry AS g
        WHERE g.Id = @Id AND g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT g.Id
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0
          AND (@SearchPattern IS NULL OR g.Name LIKE @SearchPattern OR CONVERT(varchar(10), g.EstablishedOn, 101) LIKE @SearchPattern OR CASE WHEN g.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.vw_MinistryMember AS sm LEFT JOIN Parish.Member AS pm ON pm.Id = sm.MemberId LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = sm.ReligiousPersonId LEFT JOIN dbo.UserDetails AS u ON u.Id = sm.UserId WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1 AND sm.ManagementRoleId = @DirectorRoleId AND COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.vw_MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1) AS nvarchar(20)) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN g.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN g.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN g.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN g.IsActive END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                 g.Name ASC,
                 g.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive,
               (SELECT STRING_AGG(COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName), N'; ')
                FROM Parish.vw_MinistryMember AS m
                     LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1 AND m.ManagementRoleId = @DirectorRoleId) AS DirectorNames,
               (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS m WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount
        FROM @Page AS pg
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0
          AND (@SearchPattern IS NULL OR g.Name LIKE @SearchPattern OR CONVERT(varchar(10), g.EstablishedOn, 101) LIKE @SearchPattern OR CASE WHEN g.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.vw_MinistryMember AS sm LEFT JOIN Parish.Member AS pm ON pm.Id = sm.MemberId LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = sm.ReligiousPersonId LEFT JOIN dbo.UserDetails AS u ON u.Id = sm.UserId WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1 AND sm.ManagementRoleId = @DirectorRoleId AND COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.vw_MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1) AS nvarchar(20)) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT Id, Name FROM dbo.ManagementRole WHERE IsActive = 1 ORDER BY SortOrder, Id;
        SELECT r.Id, r.Name FROM dbo.Role AS r WHERE r.Id IN (6, 8, 9, 10) ORDER BY CASE r.Id WHEN 10 THEN 1 WHEN 6 THEN 2 WHEN 8 THEN 3 ELSE 4 END;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Ministry_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_ParishProgram_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @EstablishedOn  date          = NULL,
    @Status         tinyint       = 1,
    @Vision         nvarchar(500) = NULL,
    @Mission        nvarchar(500) = NULL,
    @Description    nvarchar(500) = NULL,
    @CreatedBy      int           = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.ParishProgram WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.ParishProgram WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        INSERT INTO Parish.ParishProgram (ParishId, Name, EstablishedOn, Status, Vision, Mission, Description, CreatedBy)
        VALUES (@ParishId, @Name, @EstablishedOn, @Status, @Vision, @Mission, @Description, @CreatedBy);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        UPDATE Parish.ParishProgram
        SET Name = @Name, EstablishedOn = @EstablishedOn, Status = @Status, Vision = @Vision, Mission = @Mission, Description = @Description,
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DECLARE @Deleted int, @ProgramKind tinyint = 6;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Parish.ParishProgram
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            SET @Deleted = @@ROWCOUNT;

            -- The activities of the program go with it (script 951): once the program is deleted they cannot be opened or deleted any more.
            IF @Deleted = 1
                UPDATE Parish.Activity SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE ParishId = @ParishId AND ParentKind = @ProgramKind AND ParentId = @Id AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT @Deleted AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT p.Id, p.Name, p.EstablishedOn, p.Status, p.Vision, p.Mission, p.Description
        FROM Parish.ParishProgram AS p
        WHERE p.Id = @Id AND p.ParishId = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT p.Id
        FROM Parish.ParishProgram AS p
        WHERE p.ParishId = @ParishId AND p.IsDeleted = 0
          AND (@SearchPattern IS NULL OR p.Name LIKE @SearchPattern OR p.Vision LIKE @SearchPattern OR p.Mission LIKE @SearchPattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @SearchPattern
               OR CASE p.Status WHEN 1 THEN N'Pending' WHEN 2 THEN N'In Progress' WHEN 3 THEN N'Completed' END LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN p.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN p.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN p.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN p.Status END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN p.Name END DESC,
                 p.Name ASC,
                 p.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT p.Id, p.Name, p.EstablishedOn, p.Status, p.Vision, p.Mission
        FROM @Page AS pg
             INNER JOIN Parish.ParishProgram AS p ON p.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.ParishProgram AS p
        WHERE p.ParishId = @ParishId AND p.IsDeleted = 0
          AND (@SearchPattern IS NULL OR p.Name LIKE @SearchPattern OR p.Vision LIKE @SearchPattern OR p.Mission LIKE @SearchPattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @SearchPattern
               OR CASE p.Status WHEN 1 THEN N'Pending' WHEN 2 THEN N'In Progress' WHEN 3 THEN N'Completed' END LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_ParishProgram_Manage: unknown @ActionId.', 1;
END
GO

-- The one-time clean-up of the records left by earlier deletes.
UPDATE a
SET a.IsDeleted = 1, a.UpdatedAt = SYSUTCDATETIME()
FROM Parish.Activity AS a
WHERE a.IsDeleted = 0
  AND (   (a.ParentKind IN (1, 2, 4) AND NOT EXISTS (SELECT 1 FROM Parish.vw_Ministry AS g WHERE g.Id = a.ParentId AND g.Kind = a.ParentKind AND g.IsDeleted = 0))
       OR (a.ParentKind = 6 AND NOT EXISTS (SELECT 1 FROM Parish.ParishProgram AS g WHERE g.Id = a.ParentId AND g.IsDeleted = 0)));

UPDATE m
SET m.IsDeleted = 1, m.UpdatedAt = SYSUTCDATETIME()
FROM Parish.Meeting AS m
WHERE m.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM Parish.vw_Ministry AS g WHERE g.Id = m.MinistryId AND g.IsDeleted = 0);
GO
