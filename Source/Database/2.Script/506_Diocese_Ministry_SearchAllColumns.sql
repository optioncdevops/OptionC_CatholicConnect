-- Diocese.usp_Ministry_Manage version 3 and Diocese.usp_Ministry_ListAll version 2: the Council, Commission, Association, Community and Ministries grids are searched on every column
-- they show, not only the start of the name.
-- usp_Ministry_Manage ActionId 5 (list) and usp_Ministry_ListAll: @Search now matches, anywhere in the text and in any case, the name, establishment date as the grid shows it (MM/DD/YYYY),
-- the Director column (the names of the active directors), the Members column (the active member count as text), the status text (Active / Inactive) and, on the Ministries page
-- (ListAll), the Kind column (Association, Council, Commission, Community). usp_Ministry_Manage ActionId 6 (the member picker): @Search matches the first name, last name or full name or the group the picker shows (Clergy / Administrator / Staff)
-- anywhere in the text. The wildcards of the typed text are escaped (same approach as 168_Diocese_Parish_SearchAllColumns.sql). The page and the count use the same predicate. Nothing else
-- changes: the same parameters, result sets, sorting, paging and every other ActionId as in scripts 093 (which carries 089) and 143.
-- Cost: a contains-match cannot use an index seek (the name prefix could); the lists are limited to one diocese (and one kind), usually a few tens of rows; the director and member-count
-- conditions are correlated lookups on IX_MinistryMember_MinistryId and run only when the cheaper columns did not match. The plan must be checked on realistic volume.
-- Depends on: 093_Diocese_Ministry_DeleteGuard.sql, 143_Diocese_Ministry_ListAll.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Ministry_Manage
    @ActionId         int,
    @DioceseId        int,
    @Kind             tinyint,
    @Id               int            = NULL,
    @Name             nvarchar(100)  = NULL,
    @EstablishedOn    date           = NULL,
    @IsActive         bit            = 1,
    @Vision           nvarchar(500)  = NULL,
    @Mission          nvarchar(500)  = NULL,
    @Description      nvarchar(500)  = NULL,
    @AllowPriestNun   bit            = 1,
    @AllowStaff       bit            = 1,
    @Members          nvarchar(max)  = NULL,
    @MemberId         int            = NULL,
    @UserId           int            = NULL,
    @ManagementRoleId int            = NULL,
    @DateFrom         date           = NULL,
    @DateTo           date           = NULL,
    @Status           tinyint        = 1,
    @CreatedBy        int            = NULL,
    @UpdatedBy        int            = NULL,
    @PageNumber       int            = 1,
    @PageSize         int            = 10,
    @Search           nvarchar(100)  = NULL,
    @SortBy           nvarchar(50)   = NULL,
    @SortDescending   bit            = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 9
        THROW 50001, 'Unknown ActionId.', 1;

    IF @Kind NOT IN (1, 2, 3, 4)
        THROW 50002, 'Unknown Kind.', 1;

    IF @Members IS NOT NULL AND (ISJSON(@Members) = 0 OR LEFT(LTRIM(@Members), 1) <> N'[')
        THROW 50003, 'Members is not a JSON array.', 1;

    DECLARE @DirectorRoleId int = 1, @AdminRoleId int = 1, @BishopRoleId int = 4, @PastorRoleId int = 6, @AssociateRoleId int = 11, @AssistantRoleId int = 12;

    -- Read actions first (they need no member checks).
    IF @ActionId = 4
    BEGIN
        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive, g.Vision, g.Mission, g.Description, g.AllowPriestNun, g.AllowStaff
        FROM Diocese.Ministry AS g
        WHERE g.Id = @Id AND g.DioceseId = @DioceseId AND g.Kind = @Kind AND g.IsDeleted = 0;

        SELECT m.Id, m.UserId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS PersonName,
               CASE WHEN u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociateRoleId, @AssistantRoleId) THEN N'Clergy'
                    WHEN u.PrimaryRoleId = @AdminRoleId THEN N'Administrator' ELSE N'Staff' END AS PersonGroup,
               m.ManagementRoleId, mr.Name AS ManagementRoleName, m.DateFrom, m.DateTo, m.Status
        FROM Diocese.Ministry AS g
        INNER JOIN Diocese.MinistryMember AS m ON m.MinistryId = g.Id AND m.IsDeleted = 0
        INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
        WHERE g.Id = @Id AND g.DioceseId = @DioceseId AND g.Kind = @Kind AND g.IsDeleted = 0
        ORDER BY CASE m.Status WHEN 1 THEN 1 WHEN 2 THEN 2 ELSE 3 END, mr.SortOrder, PersonName, m.Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT g.Id
        FROM Diocese.Ministry AS g
        WHERE g.DioceseId = @DioceseId AND g.Kind = @Kind AND g.IsDeleted = 0
          AND (@Pattern IS NULL OR g.Name LIKE @Pattern OR CONVERT(varchar(10), g.EstablishedOn, 101) LIKE @Pattern OR EXISTS (SELECT 1 FROM Diocese.MinistryMember AS sm INNER JOIN dbo.UserDetails AS su ON su.Id = sm.UserId WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1 AND sm.ManagementRoleId = @DirectorRoleId AND LTRIM(RTRIM(su.FirstName + N' ' + ISNULL(su.LastName, N''))) LIKE @Pattern) OR CAST((SELECT COUNT(1) FROM Diocese.MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1) AS varchar(10)) LIKE @Pattern OR CASE WHEN g.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN g.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN g.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN g.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN g.IsActive END DESC,
                 CASE WHEN ISNULL(@SortBy, N'name') = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                 g.Name ASC,
                 g.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT g.Id, g.Name, g.EstablishedOn, g.IsActive,
               (SELECT STRING_AGG(LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), N'; ')
                FROM Diocese.MinistryMember AS m
                INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1 AND m.ManagementRoleId = @DirectorRoleId) AS DirectorNames,
               (SELECT COUNT(1) FROM Diocese.MinistryMember AS m WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount
        FROM @Page AS pg
        INNER JOIN Diocese.Ministry AS g ON g.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Ministry AS g
        WHERE g.DioceseId = @DioceseId AND g.Kind = @Kind AND g.IsDeleted = 0
          AND (@Pattern IS NULL OR g.Name LIKE @Pattern OR CONVERT(varchar(10), g.EstablishedOn, 101) LIKE @Pattern OR EXISTS (SELECT 1 FROM Diocese.MinistryMember AS sm INNER JOIN dbo.UserDetails AS su ON su.Id = sm.UserId WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1 AND sm.ManagementRoleId = @DirectorRoleId AND LTRIM(RTRIM(su.FirstName + N' ' + ISNULL(su.LastName, N''))) LIKE @Pattern) OR CAST((SELECT COUNT(1) FROM Diocese.MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1) AS varchar(10)) LIKE @Pattern OR CASE WHEN g.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT r.Id, r.Name FROM dbo.ManagementRole AS r WHERE r.IsActive = 1 ORDER BY r.SortOrder, r.Id;

        SELECT TOP (@PageSize) u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name,
               CASE WHEN u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociateRoleId, @AssistantRoleId) THEN N'Clergy'
                    WHEN u.PrimaryRoleId = @AdminRoleId THEN N'Administrator' ELSE N'Staff' END AS PersonGroup
        FROM dbo.UserDetails AS u
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociateRoleId, @AssistantRoleId, @AdminRoleId)
               OR EXISTS (SELECT 1 FROM Diocese.Staff AS s WHERE s.UserId = u.Id AND s.DioceseId = @DioceseId AND s.IsDeleted = 0))
          AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @Pattern OR CASE WHEN u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociateRoleId, @AssistantRoleId) THEN N'Clergy' WHEN u.PrimaryRoleId = @AdminRoleId THEN N'Administrator' ELSE N'Staff' END LIKE @Pattern)
        ORDER BY Name, u.Id;
        RETURN;
    END

    -- Delete.
    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Diocese.Ministry WHERE Id = @Id AND DioceseId = @DioceseId AND Kind = @Kind AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END
        IF EXISTS (SELECT 1 FROM Diocese.Activity WHERE MinistryId = @Id AND IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM Diocese.MinutesOfMeeting WHERE MinistryId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -11 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Diocese.MinistryMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE MinistryId = @Id AND IsDeleted = 0;
            UPDATE Diocese.AssociationProcess SET IsDeleted = 1, IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE MinistryId = @Id AND IsDeleted = 0;
            UPDATE Diocese.Ministry SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId AND Kind = @Kind AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS int) AS ErrorRow;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    -- Member remove.
    IF @ActionId = 9
    BEGIN
        DECLARE @RemoveMinistryActive bit;
        SELECT @RemoveMinistryActive = g.IsActive
        FROM Diocese.MinistryMember AS m
        INNER JOIN Diocese.Ministry AS g ON g.Id = m.MinistryId AND g.DioceseId = @DioceseId AND g.Kind = @Kind AND g.IsDeleted = 0
        WHERE m.Id = @MemberId AND m.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        IF @RemoveMinistryActive = 0
        BEGIN
            SELECT -7 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        UPDATE Diocese.MinistryMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @MemberId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result, CAST(NULL AS int) AS ErrorRow;
        RETURN;
    END

    -- Writes (1 insert, 2 update, 7 member add, 8 member update): context of the body.
    DECLARE @MinistryId int, @Established date, @MinistryActive bit, @AllowClergy bit, @AllowStaffGroup bit;

    IF @ActionId = 1
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @DioceseId)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        SELECT @Established = @EstablishedOn, @MinistryActive = @IsActive,
               @AllowClergy = CASE WHEN @Kind = 1 THEN @AllowPriestNun ELSE 1 END, @AllowStaffGroup = CASE WHEN @Kind = 1 THEN @AllowStaff ELSE 1 END;
    END
    ELSE IF @ActionId = 2
    BEGIN
        SET @MinistryId = @Id;
        IF NOT EXISTS (SELECT 1 FROM Diocese.Ministry WHERE Id = @Id AND DioceseId = @DioceseId AND Kind = @Kind AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        SELECT @Established = @EstablishedOn, @MinistryActive = @IsActive,
               @AllowClergy = CASE WHEN @Kind = 1 THEN @AllowPriestNun ELSE 1 END, @AllowStaffGroup = CASE WHEN @Kind = 1 THEN @AllowStaff ELSE 1 END;
    END
    ELSE IF @ActionId = 7
    BEGIN
        SET @MinistryId = @Id;
        SELECT @Established = g.EstablishedOn, @MinistryActive = g.IsActive,
               @AllowClergy = CASE WHEN g.Kind = 1 THEN g.AllowPriestNun ELSE 1 END, @AllowStaffGroup = CASE WHEN g.Kind = 1 THEN g.AllowStaff ELSE 1 END
        FROM Diocese.Ministry AS g
        WHERE g.Id = @Id AND g.DioceseId = @DioceseId AND g.Kind = @Kind AND g.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END
    END
    ELSE    -- 8
    BEGIN
        SELECT @MinistryId = g.Id, @Established = g.EstablishedOn, @MinistryActive = g.IsActive,
               @AllowClergy = CASE WHEN g.Kind = 1 THEN g.AllowPriestNun ELSE 1 END, @AllowStaffGroup = CASE WHEN g.Kind = 1 THEN g.AllowStaff ELSE 1 END
        FROM Diocese.MinistryMember AS m
        INNER JOIN Diocese.Ministry AS g ON g.Id = m.MinistryId AND g.DioceseId = @DioceseId AND g.Kind = @Kind AND g.IsDeleted = 0
        WHERE m.Id = @MemberId AND m.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END
    END

    IF (@ActionId = 7 OR @ActionId = 8) AND @MinistryActive = 0
    BEGIN
        SELECT -7 AS Result, CAST(NULL AS int) AS ErrorRow;
        RETURN;
    END

    IF (@ActionId = 1 OR @ActionId = 2)
       AND EXISTS (SELECT 1 FROM Diocese.Ministry WHERE DioceseId = @DioceseId AND Kind = @Kind AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
    BEGIN
        SELECT -99 AS Result, CAST(NULL AS int) AS ErrorRow;
        RETURN;
    END

    -- The members to check: the JSON list (1, 2) or the one row of the call (7, 8).
    DECLARE @M TABLE (RowNo int NOT NULL PRIMARY KEY, Id int NULL, UserId int NULL, ManagementRoleId int NULL, DateFrom date NULL, DateTo date NULL, Status tinyint NULL);

    IF @ActionId = 1 OR @ActionId = 2
        INSERT INTO @M (RowNo, Id, UserId, ManagementRoleId, DateFrom, DateTo, Status)
        SELECT ROW_NUMBER() OVER (ORDER BY CAST(j.[key] AS int)), r.Id, r.UserId, r.ManagementRoleId, r.DateFrom, r.DateTo, r.Status
        FROM OPENJSON(ISNULL(@Members, N'[]')) AS j
        CROSS APPLY OPENJSON(j.value) WITH (Id int '$.Id', UserId int '$.UserId', ManagementRoleId int '$.ManagementRoleId', DateFrom date '$.DateFrom',
                                            DateTo date '$.DateTo', Status tinyint '$.Status') AS r;
    ELSE
        INSERT INTO @M (RowNo, Id, UserId, ManagementRoleId, DateFrom, DateTo, Status)
        VALUES (1, CASE WHEN @ActionId = 8 THEN @MemberId END, @UserId, @ManagementRoleId, @DateFrom, @DateTo, @Status);

    DECLARE @Errors TABLE (RowNo int NOT NULL, Code int NOT NULL);

    -- -3 role, -2 person (only for a new row or a changed person: a member deactivated later does not block an edit), -4, -5, -6, -8, -10.
    INSERT INTO @Errors (RowNo, Code)
    SELECT m.RowNo, -3 FROM @M AS m WHERE m.ManagementRoleId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.ManagementRole AS r WHERE r.Id = m.ManagementRoleId AND r.IsActive = 1);

    INSERT INTO @Errors (RowNo, Code)
    SELECT m.RowNo, -2
    FROM @M AS m
    WHERE m.UserId IS NULL
       OR (NOT EXISTS (SELECT 1 FROM Diocese.MinistryMember AS x WHERE x.Id = m.Id AND x.UserId = m.UserId AND x.IsDeleted = 0 AND x.MinistryId = @MinistryId)
           AND NOT EXISTS (SELECT 1
                           FROM dbo.UserDetails AS u
                           WHERE u.Id = m.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                             AND (   (u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociateRoleId, @AssistantRoleId) AND @AllowClergy = 1)
                                  OR (u.PrimaryRoleId = @AdminRoleId)
                                  OR (u.PrimaryRoleId NOT IN (@BishopRoleId, @PastorRoleId, @AssociateRoleId, @AssistantRoleId, @AdminRoleId) AND @AllowStaffGroup = 1
                                      AND EXISTS (SELECT 1 FROM Diocese.Staff AS s WHERE s.UserId = u.Id AND s.DioceseId = @DioceseId AND s.IsDeleted = 0)))));

    INSERT INTO @Errors (RowNo, Code) SELECT m.RowNo, -4 FROM @M AS m WHERE m.DateFrom IS NULL OR m.DateFrom < @Established;
    INSERT INTO @Errors (RowNo, Code) SELECT m.RowNo, -5 FROM @M AS m WHERE m.DateTo IS NOT NULL AND m.DateFrom IS NOT NULL AND m.DateTo < m.DateFrom;
    INSERT INTO @Errors (RowNo, Code)
    SELECT m.RowNo, -6 FROM @M AS m WHERE m.Status IS NULL OR m.Status NOT IN (1, 2, 3) OR (m.Status = 3 AND m.DateTo IS NULL) OR (m.Status <> 3 AND m.DateTo IS NOT NULL);

    IF @ActionId = 1 OR @ActionId = 2
        INSERT INTO @Errors (RowNo, Code)
        SELECT m.RowNo, -8 FROM @M AS m
        WHERE EXISTS (SELECT 1 FROM @M AS o WHERE o.RowNo < m.RowNo AND o.UserId = m.UserId AND o.ManagementRoleId = m.ManagementRoleId);
    ELSE
        INSERT INTO @Errors (RowNo, Code)
        SELECT m.RowNo, -8 FROM @M AS m
        WHERE EXISTS (SELECT 1 FROM Diocese.MinistryMember AS x
                      WHERE x.MinistryId = @MinistryId AND x.UserId = m.UserId AND x.ManagementRoleId = m.ManagementRoleId AND x.IsDeleted = 0 AND (m.Id IS NULL OR x.Id <> m.Id));

    IF @ActionId = 2
        INSERT INTO @Errors (RowNo, Code)
        SELECT m.RowNo, -10 FROM @M AS m
        WHERE m.Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Diocese.MinistryMember AS x WHERE x.Id = m.Id AND x.MinistryId = @MinistryId AND x.IsDeleted = 0);

    IF EXISTS (SELECT 1 FROM @Errors)
    BEGIN
        SELECT TOP (1) Code AS Result, RowNo AS ErrorRow FROM @Errors ORDER BY RowNo, CASE Code WHEN -3 THEN 1 WHEN -2 THEN 2 WHEN -4 THEN 3 WHEN -5 THEN 4 WHEN -6 THEN 5 WHEN -8 THEN 6 ELSE 7 END;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 1
        BEGIN
            INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive, Vision, Mission, Description, AllowPriestNun, AllowStaff, CreatedBy)
            VALUES (@DioceseId, @Kind, @Name, @EstablishedOn, @IsActive, @Vision, @Mission, @Description, CASE WHEN @Kind = 1 THEN @AllowPriestNun ELSE 1 END,
                    CASE WHEN @Kind = 1 THEN @AllowStaff ELSE 1 END, @CreatedBy);
            SET @MinistryId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
            SELECT @MinistryId, m.UserId, m.ManagementRoleId, m.DateFrom, m.DateTo, m.Status, @CreatedBy FROM @M AS m ORDER BY m.RowNo;

            COMMIT TRANSACTION;
            SELECT @MinistryId AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        IF @ActionId = 2
        BEGIN
            UPDATE Diocese.Ministry
            SET Name = @Name, EstablishedOn = @EstablishedOn, IsActive = @IsActive, Vision = @Vision, Mission = @Mission, Description = @Description,
                AllowPriestNun = CASE WHEN @Kind = 1 THEN @AllowPriestNun ELSE AllowPriestNun END, AllowStaff = CASE WHEN @Kind = 1 THEN @AllowStaff ELSE AllowStaff END,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND DioceseId = @DioceseId AND Kind = @Kind AND IsDeleted = 0;

            IF @Members IS NOT NULL
            BEGIN
                UPDATE x SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                FROM Diocese.MinistryMember AS x
                WHERE x.MinistryId = @Id AND x.IsDeleted = 0 AND NOT EXISTS (SELECT 1 FROM @M AS m WHERE m.Id = x.Id);

                UPDATE x SET UserId = m.UserId, ManagementRoleId = m.ManagementRoleId, DateFrom = m.DateFrom, DateTo = m.DateTo, Status = m.Status,
                             UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                FROM Diocese.MinistryMember AS x
                INNER JOIN @M AS m ON m.Id = x.Id
                WHERE x.MinistryId = @Id AND x.IsDeleted = 0
                  AND (x.UserId <> m.UserId OR x.ManagementRoleId <> m.ManagementRoleId OR x.DateFrom <> m.DateFrom OR x.Status <> m.Status
                       OR ISNULL(x.DateTo, '19000101') <> ISNULL(m.DateTo, '19000101'));

                INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
                SELECT @Id, m.UserId, m.ManagementRoleId, m.DateFrom, m.DateTo, m.Status, @UpdatedBy FROM @M AS m WHERE m.Id IS NULL ORDER BY m.RowNo;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        IF @ActionId = 7
        BEGIN
            INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
            VALUES (@MinistryId, @UserId, @ManagementRoleId, @DateFrom, @DateTo, @Status, @CreatedBy);

            COMMIT TRANSACTION;
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END

        -- 8
        UPDATE Diocese.MinistryMember
        SET UserId = @UserId, ManagementRoleId = @ManagementRoleId, DateFrom = @DateFrom, DateTo = @DateTo, Status = @Status, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @MemberId AND IsDeleted = 0;

        COMMIT TRANSACTION;
        SELECT 1 AS Result, CAST(NULL AS int) AS ErrorRow;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        -- A unique index refused a row that appeared after the checks (a parallel writer): report it and save nothing.
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Ministry_DioceseId_Kind_Name%' THEN -99 ELSE -9 END AS Result, CAST(NULL AS int) AS ErrorRow;
            RETURN;
        END;

        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Ministry_ListAll
    @DioceseId      int,
    @Kind           tinyint       = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    IF @Kind IS NOT NULL AND @Kind NOT IN (1, 2, 3, 4)
        THROW 50002, 'Unknown Kind.', 1;

    DECLARE @DirectorRoleId int = 1;
    DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

    INSERT INTO @Page (Id)
    SELECT g.Id
    FROM Diocese.Ministry AS g
    WHERE g.DioceseId = @DioceseId AND g.IsDeleted = 0
      AND (@Kind IS NULL OR g.Kind = @Kind)
      AND (@Pattern IS NULL OR CASE g.Kind WHEN 1 THEN N'Association' WHEN 2 THEN N'Council' WHEN 3 THEN N'Commission' WHEN 4 THEN N'Community' END LIKE @Pattern OR g.Name LIKE @Pattern OR CONVERT(varchar(10), g.EstablishedOn, 101) LIKE @Pattern OR EXISTS (SELECT 1 FROM Diocese.MinistryMember AS sm INNER JOIN dbo.UserDetails AS su ON su.Id = sm.UserId WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1 AND sm.ManagementRoleId = @DirectorRoleId AND LTRIM(RTRIM(su.FirstName + N' ' + ISNULL(su.LastName, N''))) LIKE @Pattern) OR CAST((SELECT COUNT(1) FROM Diocese.MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1) AS varchar(10)) LIKE @Pattern OR CASE WHEN g.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
    ORDER BY CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN g.Kind END ASC,
             CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN g.Kind END DESC,
             CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN g.EstablishedOn END ASC,
             CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN g.EstablishedOn END DESC,
             CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN g.IsActive END ASC,
             CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN g.IsActive END DESC,
             CASE WHEN ISNULL(@SortBy, N'name') = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
             g.Name ASC,
             g.Id ASC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);

    SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive,
           (SELECT STRING_AGG(LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), N'; ')
            FROM Diocese.MinistryMember AS m
            INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
            WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1 AND m.ManagementRoleId = @DirectorRoleId) AS DirectorNames,
           (SELECT COUNT(1) FROM Diocese.MinistryMember AS m WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount
    FROM @Page AS pg
    INNER JOIN Diocese.Ministry AS g ON g.Id = pg.Id
    ORDER BY pg.RowNo;

    SELECT COUNT(1) AS TotalCount
    FROM Diocese.Ministry AS g
    WHERE g.DioceseId = @DioceseId AND g.IsDeleted = 0
      AND (@Kind IS NULL OR g.Kind = @Kind)
      AND (@Pattern IS NULL OR CASE g.Kind WHEN 1 THEN N'Association' WHEN 2 THEN N'Council' WHEN 3 THEN N'Commission' WHEN 4 THEN N'Community' END LIKE @Pattern OR g.Name LIKE @Pattern OR CONVERT(varchar(10), g.EstablishedOn, 101) LIKE @Pattern OR EXISTS (SELECT 1 FROM Diocese.MinistryMember AS sm INNER JOIN dbo.UserDetails AS su ON su.Id = sm.UserId WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1 AND sm.ManagementRoleId = @DirectorRoleId AND LTRIM(RTRIM(su.FirstName + N' ' + ISNULL(su.LastName, N''))) LIKE @Pattern) OR CAST((SELECT COUNT(1) FROM Diocese.MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.IsDeleted = 0 AND sm.Status = 1) AS varchar(10)) LIKE @Pattern OR CASE WHEN g.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
    OPTION (RECOMPILE);
END
GO
