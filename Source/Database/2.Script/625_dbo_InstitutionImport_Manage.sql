-- Institutions, phase IN0: dbo.usp_InstitutionImport_Manage, the Institutions import of the Diocese portal (Doc/Migration/Institution/README.md decision IN28). Same pattern as
-- 087_Diocese_StaffImport.sql: the API reads the Excel template and checks its shape (required name, dates, e-mail format, at most 1,000 rows); the rows travel as one JSON array; no
-- staging table and no file is kept. The page shows the check (step 3), then Confirm saves the valid rows (step 4) or Discard drops the upload (nothing to do on the server).
-- @Rows: JSON array of { RowNumber, Name, Code, TypeName, OwnedBy, ParishName, EstablishedOn, RecognitionOn, AdminFirstName, AdminLastName, AdminEmail } (dates as yyyy-MM-dd).
-- The diocese imports only what it owns (IN28): OwnedBy "Diocese" (kind 1) or "Independent Catholic" (kind 4).
-- Actions (@ActionId, DefaultNumber in C#):
--   1 = check (One)     Result set (RowNumber, ResultCode, Severity) of every finding; nothing is changed. Severity 1 = error (the row cannot be saved), 2 = warning (saved anyway).
--   2 = commit (Two)    Re-checks every row (another user may have added an institution since the check), then saves every row without an error in one transaction, each as action 1
--                       of dbo.usp_Institution_Manage does (the institution, its starter job roles, the Admin's staff row when an Admin e-mail is given). Result 1: the findings of the
--                       rows that were not saved (errors only); result 2: ImportedRows.
-- ResultCode: -3 OwnedBy is not Diocese or Independent Catholic, -5 the parish name is not one live parish of the diocese (none or several), -6 the type name is not an active type,
-- -8 an Independent Catholic row has no recognition date, -10 an Admin e-mail without first and last name, -99 the name is used by a live institution of the diocese or by another
-- row of the file; warning -50 a similar name exists in the diocese (IN26: the same key or the same key without the letter s).
-- Unknown ActionId: THROW 50001. @Rows not a JSON array: THROW 50003.
-- Depends on: 619 to 623. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: UX_Institution_DioceseId_Name, IX_Institution_DioceseId_NameKey, IX_Parish_List (parish by diocese and name). Plan check: not needed; at most 1,000 rows per call
-- (enforced by the API) and every check is a seek per row.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_InstitutionImport_Manage
    @ActionId  int,
    @DioceseId int,
    @Rows      nvarchar(max) = NULL,
    @CreatedBy int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT IN (1, 2)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @Rows IS NULL OR ISJSON(@Rows) = 0 OR LEFT(LTRIM(@Rows), 1) <> N'['
        THROW 50003, 'Rows must be a JSON array.', 1;

    DECLARE @Row TABLE
    (
        RowNumber      int           NOT NULL PRIMARY KEY,
        Name           nvarchar(200) NOT NULL,
        Code           nvarchar(20)  NULL,
        TypeId         int           NULL,
        Kind           tinyint       NULL,
        ParishName     nvarchar(250) NULL,
        ParishId       int           NULL,
        ParishMatches  int           NOT NULL DEFAULT (0),
        EstablishedOn  date          NULL,
        RecognitionOn  date          NULL,
        AdminFirstName nvarchar(100) NULL,
        AdminLastName  nvarchar(100) NULL,
        AdminEmail     nvarchar(255) NULL,
        NameKey        nvarchar(200) NULL
    );

    INSERT INTO @Row (RowNumber, Name, Code, TypeId, Kind, ParishName, EstablishedOn, RecognitionOn, AdminFirstName, AdminLastName, AdminEmail)
    SELECT j.RowNumber, LTRIM(RTRIM(j.Name)), NULLIF(LTRIM(RTRIM(j.Code)), N''),
           (SELECT t.Id FROM dbo.InstitutionType AS t WHERE t.Name = LTRIM(RTRIM(j.TypeName)) AND t.IsActive = 1),
           CASE LTRIM(RTRIM(j.OwnedBy)) WHEN N'Diocese' THEN 1 WHEN N'Independent Catholic' THEN 4 END,
           NULLIF(LTRIM(RTRIM(j.ParishName)), N''), j.EstablishedOn, j.RecognitionOn,
           NULLIF(LTRIM(RTRIM(j.AdminFirstName)), N''), NULLIF(LTRIM(RTRIM(j.AdminLastName)), N''), NULLIF(LTRIM(RTRIM(j.AdminEmail)), N'')
    FROM OPENJSON(@Rows) WITH (RowNumber int, Name nvarchar(200), Code nvarchar(20), TypeName nvarchar(100), OwnedBy nvarchar(50), ParishName nvarchar(250),
                               EstablishedOn date, RecognitionOn date, AdminFirstName nvarchar(100), AdminLastName nvarchar(100), AdminEmail nvarchar(255)) AS j
    WHERE j.RowNumber IS NOT NULL AND NULLIF(LTRIM(RTRIM(j.Name)), N'') IS NOT NULL;

    UPDATE r
    SET ParishId = pm.ParishId, ParishMatches = pm.Matches,
        NameKey = CAST(LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(N' ' + r.Name + N' ', N' saint ', N' st '), N'.', N''), N',', N''), N'''', N''),
                  NCHAR(8217), N''), N'-', N''), N'&', N''), N' ', N'')) AS nvarchar(200))
    FROM @Row AS r
    OUTER APPLY (SELECT MIN(pa.Id) AS ParishId, COUNT(1) AS Matches
                 FROM dbo.Parish AS pa
                 WHERE r.ParishName IS NOT NULL AND pa.DioceseId = @DioceseId AND pa.Name = r.ParishName AND pa.IsDeleted = 0) AS pm;

    DECLARE @Finding TABLE (RowNumber int NOT NULL, ResultCode int NOT NULL, Severity tinyint NOT NULL, PRIMARY KEY (RowNumber, ResultCode));

    INSERT INTO @Finding (RowNumber, ResultCode, Severity)
    SELECT RowNumber, -3, 1 FROM @Row WHERE Kind IS NULL
    UNION ALL SELECT RowNumber, -5, 1 FROM @Row WHERE ParishName IS NOT NULL AND ParishMatches <> 1
    UNION ALL SELECT RowNumber, -6, 1 FROM @Row WHERE TypeId IS NULL
    UNION ALL SELECT RowNumber, -8, 1 FROM @Row WHERE Kind = 4 AND RecognitionOn IS NULL
    UNION ALL SELECT RowNumber, -10, 1 FROM @Row WHERE AdminEmail IS NOT NULL AND (AdminFirstName IS NULL OR AdminLastName IS NULL)
    UNION ALL SELECT r.RowNumber, -99, 1 FROM @Row AS r
              WHERE EXISTS (SELECT 1 FROM dbo.Institution AS i WHERE i.DioceseId = @DioceseId AND i.Name = r.Name AND i.IsDeleted = 0)
                 OR EXISTS (SELECT 1 FROM @Row AS o WHERE o.Name = r.Name AND o.RowNumber <> r.RowNumber)
    UNION ALL SELECT r.RowNumber, -50, 2 FROM @Row AS r
              WHERE NOT EXISTS (SELECT 1 FROM dbo.Institution AS i WHERE i.DioceseId = @DioceseId AND i.Name = r.Name AND i.IsDeleted = 0)
                AND EXISTS (SELECT 1 FROM dbo.Institution AS i
                            WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0
                              AND (i.NameKey = r.NameKey OR REPLACE(i.NameKey, N's', N'') = REPLACE(r.NameKey, N's', N'')));

    IF @ActionId = 1        -- check
    BEGIN
        SELECT RowNumber, ResultCode, Severity FROM @Finding ORDER BY RowNumber, Severity, ResultCode;
        RETURN;
    END

    -- 2 = commit: every row without an error, in one transaction.
    DECLARE @Map TABLE (RowNumber int NOT NULL PRIMARY KEY, InstitutionId int NOT NULL, TypeId int NOT NULL);

    BEGIN TRY
        BEGIN TRANSACTION;

        MERGE dbo.Institution AS target
        USING (SELECT r.RowNumber, r.Name, r.Code, r.TypeId, r.Kind, r.ParishId, r.EstablishedOn, r.RecognitionOn FROM @Row AS r WHERE NOT EXISTS (SELECT 1 FROM @Finding AS f WHERE f.RowNumber = r.RowNumber AND f.Severity = 1)) AS source
        ON 1 = 0
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (InstitutionTypeId, Name, Code, SponsorKind, DioceseId, LocatedInParishId, CatholicRecognitionOn, EstablishedOn, CreatedBy)
            VALUES (source.TypeId, source.Name, source.Code, source.Kind, @DioceseId, source.ParishId, CASE WHEN source.Kind = 4 THEN source.RecognitionOn END,
                    source.EstablishedOn, @CreatedBy)
        OUTPUT source.RowNumber, inserted.Id, inserted.InstitutionTypeId INTO @Map (RowNumber, InstitutionId, TypeId);

        INSERT INTO Institution.JobRole (InstitutionId, Name, RoleCategoryId, SystemCode, DisplayOrder, CreatedBy)
        SELECT m.InstitutionId, t.Name, t.RoleCategoryId, t.SystemCode, t.DisplayOrder, @CreatedBy
        FROM @Map AS m
        INNER JOIN Institution.JobRoleTemplate AS t ON t.InstitutionTypeId = m.TypeId;

        INSERT INTO dbo.InstitutionStaff (InstitutionId, FirstName, LastName, Email, JobRoleId, DateFrom, IsPortalAdmin, CreatedBy)
        SELECT m.InstitutionId, r.AdminFirstName, r.AdminLastName, r.AdminEmail, h.Id, CAST(SYSUTCDATETIME() AS date), 1, @CreatedBy
        FROM @Map AS m
        INNER JOIN @Row AS r ON r.RowNumber = m.RowNumber
        CROSS APPLY (SELECT TOP (1) jr.Id FROM Institution.JobRole AS jr
                     WHERE jr.InstitutionId = m.InstitutionId AND jr.RoleCategoryId = 1 AND jr.IsDeleted = 0
                     ORDER BY jr.DisplayOrder, jr.Id) AS h
        WHERE r.AdminEmail IS NOT NULL;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH

    SELECT RowNumber, ResultCode, Severity FROM @Finding WHERE Severity = 1 ORDER BY RowNumber, ResultCode;

    SELECT COUNT(1) AS ImportedRows FROM @Map;
END
GO
