-- =============================================================================================================
-- Script      : 747_Institution_ComplianceRenewal_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN5 item IN5-8 (Doc/Migration/Institution/README.md decision IN29, section 9 item 3; phase decisions T7, T8):
--               Institution.usp_ComplianceRenewal_Manage, the Compliance Renewals page (feature 6) and its dashboard card. Read only. The institution (@InstitutionId)
--               comes from the token.
--               An item is a safe-environment record with a renewal date (dbo.InstitutionSafeEnvironment.RenewalDueOn) or a credential with an expiry date
--               (Institution.StaffCredential.ExpiresOn) of a person who has a current staff row here (dbo.fn_InstitutionSafeEnvironmentStatus lists them, 740); records on
--               an earlier row of the same person count (PersonKey, T2). ItemKind 1 Safe Environment, 2 Licence, 3 Certification, 4 Catechist Certification (the credential
--               kind + 1). DaysLeft = days from today (UTC date) to the due date; Status 3 Overdue (before today), 2 Due Soon (today to today + 90 days), 1 Later.
--               Window filter (@Window): 1 = overdue only; 30, 60, 90 = due from today to today + N days; NULL = overdue and the next 90 days.
--               Dashboard counts (T7: a new procedure, not a new version of 732, so the card follows the Compliance Renewals right, not the Dashboard right).
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = list (One)         @Window, @ItemKind (NULL all), the paging parameters: one page (ItemKind, ItemId, StaffId, FirstName, LastName, ItemName, DueOn, DaysLeft, Status),
--                          then TotalCount. Search: prefix of the last or first name. Sort whitelist name, item, kind, dueOn (default: the soonest first); tie-breaker
--                          ItemKind, ItemId. The default meaning of 1 (insert) does not apply: the procedure only reads (the rule "no gap" wins, as 732 / Diocese 146).
--   2 = summary (Two)      one row: Overdue, DueIn30, DueIn60, DueIn90 (cumulative from today, the window filter's counts), SafeEnvironmentExpired,
--                          SafeEnvironmentNotCleared (persons with status 3 / 4), CurrentStaff (persons with a current row).
--   Any other @ActionId: THROW 50001.
-- Indexes     : IX_InstitutionStaff_PersonKey (740), IX_InstitutionSafeEnvironment_StaffId, IX_StaffCredential_StaffId, PK_CredentialType. One institution keeps a few
--               hundred staff at most: the items are gathered into a table variable once and paged / counted from it (one round trip, two result sets).
-- Depends on  : 622, 739, 740, 739.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_ComplianceRenewal_Manage
    @ActionId       int,
    @InstitutionId  int,
    @Window         int           = NULL,
    @ItemKind       tinyint       = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId NOT IN (1, 2)
        THROW 50001, N'Unknown ActionId.', 1;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @Until date = DATEADD(DAY, 90, @Today);
    DECLARE @CleanSearch nvarchar(100) = NULLIF(LTRIM(RTRIM(@Search)), N'');

    DECLARE @Person TABLE (PersonKey nvarchar(260) NOT NULL PRIMARY KEY, StaffId int NOT NULL, FirstName nvarchar(100) NULL, LastName nvarchar(100) NULL,
                           RecordId int NULL, RenewalDueOn date NULL, Status tinyint NOT NULL);
    INSERT INTO @Person (PersonKey, StaffId, FirstName, LastName, RecordId, RenewalDueOn, Status)
    SELECT PersonKey, StaffId, FirstName, LastName, RecordId, RenewalDueOn, Status
    FROM dbo.fn_InstitutionSafeEnvironmentStatus(@Today)
    WHERE InstitutionId = @InstitutionId;

    DECLARE @Item TABLE (ItemKind tinyint NOT NULL, ItemId int NOT NULL, StaffId int NOT NULL, FirstName nvarchar(100) NULL, LastName nvarchar(100) NULL,
                         ItemName nvarchar(100) NOT NULL, DueOn date NOT NULL, PRIMARY KEY (ItemKind, ItemId));
    INSERT INTO @Item (ItemKind, ItemId, StaffId, FirstName, LastName, ItemName, DueOn)
    SELECT 1, p.RecordId, p.StaffId, p.FirstName, p.LastName, N'Safe Environment', p.RenewalDueOn
    FROM @Person AS p
    WHERE p.RecordId IS NOT NULL AND p.RenewalDueOn IS NOT NULL
    UNION ALL
    SELECT CAST(c.CredentialKind + 1 AS tinyint), c.Id, p.StaffId, p.FirstName, p.LastName, t.Name, c.ExpiresOn
    FROM @Person AS p
    INNER JOIN dbo.InstitutionStaff AS s ON s.InstitutionId = @InstitutionId AND s.PersonKey = p.PersonKey AND s.IsDeleted = 0
    INNER JOIN Institution.StaffCredential AS c ON c.StaffId = s.Id AND c.IsDeleted = 0 AND c.ExpiresOn IS NOT NULL
    INNER JOIN Institution.CredentialType AS t ON t.Id = c.CredentialTypeId;

    IF @ActionId = 1        -- list: one page, then the total count
    BEGIN
        SELECT i.ItemKind, i.ItemId, i.StaffId, i.FirstName, i.LastName, i.ItemName, i.DueOn, DATEDIFF(DAY, @Today, i.DueOn) AS DaysLeft,
               CAST(CASE WHEN i.DueOn < @Today THEN 3 WHEN i.DueOn <= @Until THEN 2 ELSE 1 END AS tinyint) AS Status
        FROM @Item AS i
        WHERE (@ItemKind IS NULL OR i.ItemKind = @ItemKind)
          AND ((@Window IS NULL AND i.DueOn <= @Until)
               OR (@Window = 1 AND i.DueOn < @Today)
               OR (@Window IN (30, 60, 90) AND i.DueOn >= @Today AND i.DueOn <= DATEADD(DAY, @Window, @Today)))
          AND (@CleanSearch IS NULL OR i.LastName LIKE @CleanSearch + N'%' OR i.FirstName LIKE @CleanSearch + N'%')
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN i.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN i.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN i.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN i.FirstName END DESC,
                 CASE WHEN @SortBy = N'item' AND @SortDescending = 0 THEN i.ItemName END ASC,
                 CASE WHEN @SortBy = N'item' AND @SortDescending = 1 THEN i.ItemName END DESC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN i.ItemKind END ASC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN i.ItemKind END DESC,
                 CASE WHEN @SortBy = N'dueOn' AND @SortDescending = 1 THEN i.DueOn END DESC,
                 i.DueOn ASC, i.ItemKind, i.ItemId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount
        FROM @Item AS i
        WHERE (@ItemKind IS NULL OR i.ItemKind = @ItemKind)
          AND ((@Window IS NULL AND i.DueOn <= @Until)
               OR (@Window = 1 AND i.DueOn < @Today)
               OR (@Window IN (30, 60, 90) AND i.DueOn >= @Today AND i.DueOn <= DATEADD(DAY, @Window, @Today)))
          AND (@CleanSearch IS NULL OR i.LastName LIKE @CleanSearch + N'%' OR i.FirstName LIKE @CleanSearch + N'%');
        RETURN;
    END

    -- 2 = summary
    SELECT (SELECT COUNT(1) FROM @Item WHERE DueOn < @Today) AS Overdue,
           (SELECT COUNT(1) FROM @Item WHERE DueOn >= @Today AND DueOn <= DATEADD(DAY, 30, @Today)) AS DueIn30,
           (SELECT COUNT(1) FROM @Item WHERE DueOn >= @Today AND DueOn <= DATEADD(DAY, 60, @Today)) AS DueIn60,
           (SELECT COUNT(1) FROM @Item WHERE DueOn >= @Today AND DueOn <= @Until) AS DueIn90,
           (SELECT COUNT(1) FROM @Person WHERE Status = 3) AS SafeEnvironmentExpired,
           (SELECT COUNT(1) FROM @Person WHERE Status = 4) AS SafeEnvironmentNotCleared,
           (SELECT COUNT(1) FROM @Person) AS CurrentStaff;
END
GO
