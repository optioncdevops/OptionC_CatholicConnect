-- Plan check of the list of Event.usp_User_Manage ActionId 5 (script 130) at 100,000 staff of one organisation. Nothing is written to optionccom_ed: the table is a
-- tempdb copy (#UD) of the columns the list reads with the same indexes as dbo.UserDetails, and the statement text is the one of the procedure with the inline function
-- the home and member branches written out. Run: sqlcmd -C -I -b -d optionccom_ed -i db-plan-user-list.sql
SET NOCOUNT ON;

CREATE TABLE #UD (UserId int IDENTITY (1, 1) NOT NULL PRIMARY KEY, OrgId int NOT NULL, FirstName varchar(50) NOT NULL, LastName varchar(50) NULL, Email varchar(50) NOT NULL,
                  PhoneNumber varchar(128) NULL, CreatedDate datetime NOT NULL, IsEMSAccess bit NULL, EMSRoleId int NULL, IsDeleted bit NULL);
CREATE INDEX IX_UD_Email ON #UD (Email);
CREATE INDEX IX_UD_OrgId_LastName ON #UD (OrgId, LastName, FirstName, UserId);
CREATE TABLE #Ref (Ref_EventManagerId int IDENTITY (1, 1) PRIMARY KEY, UserId int NOT NULL, OrgId int NOT NULL, IsEMSAccess bit NULL, EMSRoleId int NULL);
CREATE INDEX IX_Ref_OrgId ON #Ref (OrgId) INCLUDE (UserId, IsEMSAccess, EMSRoleId);

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO #UD (OrgId, FirstName, LastName, Email, PhoneNumber, CreatedDate, IsEMSAccess, EMSRoleId, IsDeleted)
SELECT 1, 'First' + CAST(i % 997 AS varchar(10)), 'Last' + CAST(i AS varchar(10)), 'user' + CAST(i AS varchar(10)) + '@e2e.catholicconnect.local', '98765' + CAST(i % 100000 AS varchar(10)),
       DATEADD(minute, i, '2026-01-01'), 1, 2, 0
FROM n;
INSERT INTO #UD (OrgId, FirstName, LastName, Email, IsEMSAccess, EMSRoleId, IsDeleted, CreatedDate)
SELECT 2 + (i % 100), 'Other', 'Org' + CAST(i AS varchar(10)), 'org' + CAST(i AS varchar(10)) + '@e2e.catholicconnect.local', 1, 2, 0, GETDATE()
FROM (SELECT TOP (563) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects) AS m;
INSERT INTO #Ref (UserId, OrgId, IsEMSAccess, EMSRoleId) SELECT TOP (44) UserId, 1, 1, 2 FROM #UD WHERE OrgId > 1;
UPDATE STATISTICS #UD; UPDATE STATISTICS #Ref;

DECLARE @ParishId int = 1, @UserId int = 5, @Offset bigint = 0, @PageSize int = 10, @SearchText varchar(100) = NULL, @SortBy nvarchar(50) = NULL, @SortDescending bit = 0, @Top bigint;
SET STATISTICS IO ON; SET STATISTICS TIME ON;

PRINT '--- page 1, default sort (last name, first name)';
SET @Top = @Offset + @PageSize;
        -- The home staff and the other members are each cut to the first @Offset + @PageSize rows in the requested order (the default, last name then first name,
        -- is read in order from IX_UserDetails_OrgId_LastName and stops early), then the two short lists are merged and the page is taken: no sort of the whole organisation.
        -- The sort is a CASE whitelist folded by OPTION (RECOMPILE); an unknown name falls back to the default; UserId is the tie-breaker.

        ;WITH h AS
        (
            SELECT TOP (@Top) u.UserId, u.FirstName, u.LastName, u.Email, u.PhoneNumber, u.CreatedDate, CAST(1 AS bit) AS IsHome
            FROM #UD AS u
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
            FROM (SELECT r.UserId FROM #Ref AS r WHERE r.OrgId = @ParishId AND r.IsEMSAccess = 1 AND r.EMSRoleId = 2 GROUP BY r.UserId) AS k
            INNER JOIN #UD AS u ON u.UserId = k.UserId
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
        FROM (SELECT h.UserId, h.FirstName, h.LastName, h.Email, h.PhoneNumber, h.CreatedDate, h.IsHome FROM h UNION ALL SELECT m.UserId, m.FirstName, m.LastName, m.Email, m.PhoneNumber, m.CreatedDate, m.IsHome FROM m) AS p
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

PRINT '--- page 5,000, default sort';
SET @Offset = 49990; SET @Top = @Offset + @PageSize;
        -- The home staff and the other members are each cut to the first @Offset + @PageSize rows in the requested order (the default, last name then first name,
        -- is read in order from IX_UserDetails_OrgId_LastName and stops early), then the two short lists are merged and the page is taken: no sort of the whole organisation.
        -- The sort is a CASE whitelist folded by OPTION (RECOMPILE); an unknown name falls back to the default; UserId is the tie-breaker.

        ;WITH h AS
        (
            SELECT TOP (@Top) u.UserId, u.FirstName, u.LastName, u.Email, u.PhoneNumber, u.CreatedDate, CAST(1 AS bit) AS IsHome
            FROM #UD AS u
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
            FROM (SELECT r.UserId FROM #Ref AS r WHERE r.OrgId = @ParishId AND r.IsEMSAccess = 1 AND r.EMSRoleId = 2 GROUP BY r.UserId) AS k
            INNER JOIN #UD AS u ON u.UserId = k.UserId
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
        FROM (SELECT h.UserId, h.FirstName, h.LastName, h.Email, h.PhoneNumber, h.CreatedDate, h.IsHome FROM h UNION ALL SELECT m.UserId, m.FirstName, m.LastName, m.Email, m.PhoneNumber, m.CreatedDate, m.IsHome FROM m) AS p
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

PRINT '--- page 1, e-mail sort descending';
SET @Offset = 0; SET @Top = @Offset + @PageSize; SET @SortBy = N'email'; SET @SortDescending = 1;
        -- The home staff and the other members are each cut to the first @Offset + @PageSize rows in the requested order (the default, last name then first name,
        -- is read in order from IX_UserDetails_OrgId_LastName and stops early), then the two short lists are merged and the page is taken: no sort of the whole organisation.
        -- The sort is a CASE whitelist folded by OPTION (RECOMPILE); an unknown name falls back to the default; UserId is the tie-breaker.

        ;WITH h AS
        (
            SELECT TOP (@Top) u.UserId, u.FirstName, u.LastName, u.Email, u.PhoneNumber, u.CreatedDate, CAST(1 AS bit) AS IsHome
            FROM #UD AS u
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
            FROM (SELECT r.UserId FROM #Ref AS r WHERE r.OrgId = @ParishId AND r.IsEMSAccess = 1 AND r.EMSRoleId = 2 GROUP BY r.UserId) AS k
            INNER JOIN #UD AS u ON u.UserId = k.UserId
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
        FROM (SELECT h.UserId, h.FirstName, h.LastName, h.Email, h.PhoneNumber, h.CreatedDate, h.IsHome FROM h UNION ALL SELECT m.UserId, m.FirstName, m.LastName, m.Email, m.PhoneNumber, m.CreatedDate, m.IsHome FROM m) AS p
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

PRINT '--- page 1, search prefix on the e-mail (user1)';
SET @Offset = 0; SET @Top = @Offset + @PageSize; SET @SortBy = NULL; SET @SortDescending = 0; SET @SearchText = 'user1';
        -- The home staff and the other members are each cut to the first @Offset + @PageSize rows in the requested order (the default, last name then first name,
        -- is read in order from IX_UserDetails_OrgId_LastName and stops early), then the two short lists are merged and the page is taken: no sort of the whole organisation.
        -- The sort is a CASE whitelist folded by OPTION (RECOMPILE); an unknown name falls back to the default; UserId is the tie-breaker.

        ;WITH h AS
        (
            SELECT TOP (@Top) u.UserId, u.FirstName, u.LastName, u.Email, u.PhoneNumber, u.CreatedDate, CAST(1 AS bit) AS IsHome
            FROM #UD AS u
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
            FROM (SELECT r.UserId FROM #Ref AS r WHERE r.OrgId = @ParishId AND r.IsEMSAccess = 1 AND r.EMSRoleId = 2 GROUP BY r.UserId) AS k
            INNER JOIN #UD AS u ON u.UserId = k.UserId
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
        FROM (SELECT h.UserId, h.FirstName, h.LastName, h.Email, h.PhoneNumber, h.CreatedDate, h.IsHome FROM h UNION ALL SELECT m.UserId, m.FirstName, m.LastName, m.Email, m.PhoneNumber, m.CreatedDate, m.IsHome FROM m) AS p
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

PRINT '--- total count (the same predicates as the home staff)';
SELECT COUNT(1) FROM #UD AS u WHERE u.OrgId = @ParishId AND u.IsEMSAccess = 1 AND u.EMSRoleId = 2 AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
  AND (@SearchText IS NULL OR u.FirstName LIKE @SearchText + '%' OR u.LastName LIKE @SearchText + '%' OR u.Email LIKE @SearchText + '%') OPTION (RECOMPILE);

SET STATISTICS IO OFF; SET STATISTICS TIME OFF;
DROP TABLE #Ref; DROP TABLE #UD;
