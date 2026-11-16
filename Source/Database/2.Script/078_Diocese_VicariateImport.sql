-- The Import Vicariate page of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md row 2.7, phase 2): checks and saves the vicariates of an Excel file that
-- the API has already read and validated for shape, managed by Diocese.usp_VicariateImport_Manage. Replaces the legacy staging table Diocese.DataImport_Vicariate,
-- the procedures [Diocese].[DataImport_Vicariate*] and the ACE OLEDB + SqlBulkCopy path: no staging table, no file kept, the rows travel as one JSON array.
-- Diocese.usp_VicariateImport_Manage: @ActionId, in ascending order with no gaps:
--   1 = check (DefaultNumber.One)    result set (RowNumber, ErrorCode) of every row that cannot be saved; nothing is changed
--   2 = commit (Two)                 re-checks every row (another user may have added a vicariate since the check); with any error the first result set lists them and nothing
--                                    is saved, otherwise all rows are inserted in one transaction (automatic ids reserve one block of numbers from Diocese.CodeCounter, in row order);
--                                    the second result set is the number of rows saved (ImportedRows)
-- ErrorCode: -2 the vicar is not an active pastor of the diocese, -97 e-mail used by a vicariate, -98 name used by a vicariate, -99 id used by a vicariate (typed ids only; also
-- RowNumber 0 when two writers raced for the same generated id and the transaction was rolled back). Name, e-mail and id are compared with the live vicariates of the diocese only.
-- @Rows is a JSON array of { RowNumber, Code, Name, VicarId, StartedOn, EstablishedOn, Mobile, Email, Notes }. The diocese is always @DioceseId (the signed-in user's, from the token);
-- the id format (Diocese.DioceseSetting.IsAutoCode and VicariatePrefix) is read here, so a Code sent for an automatic diocese is ignored.
-- Depends on: 006_dbo_Vicariate.sql, 007_Diocese_Setting.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: UX_Vicariate_DioceseId_Code, UX_Vicariate_DioceseId_Name, UX_Vicariate_DioceseId_Email (the three duplicate checks), PK_CodeCounter.
-- Plan check: not needed; at most 1,000 rows per call (enforced by the API) and every check is an index seek on DioceseId.

CREATE OR ALTER PROCEDURE Diocese.usp_VicariateImport_Manage
    @ActionId  int,
    @DioceseId int,
    @Rows      nvarchar(max) = NULL,
    @CreatedBy int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12, @VicariateCodeKind tinyint = 1;

    IF @ActionId NOT IN (1, 2)
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @IsAutoCode bit = 0, @Prefix nvarchar(15);
    SELECT @IsAutoCode = IsAutoCode, @Prefix = VicariatePrefix FROM Diocese.DioceseSetting WHERE DioceseId = @DioceseId;

    DECLARE @Import TABLE
    (
        RowNumber     int           NOT NULL PRIMARY KEY,
        Code          nvarchar(20)  NULL,
        Name          nvarchar(100) NOT NULL,
        VicarId       int           NOT NULL,
        StartedOn     date          NOT NULL,
        EstablishedOn date          NOT NULL,
        Mobile        nvarchar(20)  NOT NULL,
        Email         nvarchar(50)  NOT NULL,
        Notes         nvarchar(max) NULL
    );

    INSERT INTO @Import (RowNumber, Code, Name, VicarId, StartedOn, EstablishedOn, Mobile, Email, Notes)
    SELECT r.RowNumber,
           CASE WHEN @IsAutoCode = 1 THEN NULL ELSE NULLIF(LTRIM(RTRIM(r.Code)), N'') END,
           r.Name, r.VicarId, r.StartedOn, r.EstablishedOn, r.Mobile, r.Email, r.Notes
    FROM OPENJSON(@Rows)
         WITH (RowNumber int '$.RowNumber', Code nvarchar(20) '$.Code', Name nvarchar(100) '$.Name', VicarId int '$.VicarId', StartedOn date '$.StartedOn',
               EstablishedOn date '$.EstablishedOn', Mobile nvarchar(20) '$.Mobile', Email nvarchar(50) '$.Email', Notes nvarchar(max) '$.Notes') AS r;

    DECLARE @Errors TABLE (RowNumber int NOT NULL, ErrorCode int NOT NULL);

    -- The vicar must be an active pastor of this diocese (the same rule as Diocese.usp_Vicariate_Manage).
    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -2
    FROM @Import AS i
    WHERE NOT EXISTS (SELECT 1
                      FROM dbo.UserDetails AS u
                      WHERE u.Id = i.VicarId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                        AND (u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
                             OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId))));

    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -98
    FROM @Import AS i
    WHERE EXISTS (SELECT 1 FROM dbo.Vicariate AS v WHERE v.DioceseId = @DioceseId AND v.Name = i.Name AND v.IsDeleted = 0);

    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -97
    FROM @Import AS i
    WHERE EXISTS (SELECT 1 FROM dbo.Vicariate AS v WHERE v.DioceseId = @DioceseId AND v.Email = i.Email AND v.IsDeleted = 0);

    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -99
    FROM @Import AS i
    WHERE i.Code IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.Vicariate AS v WHERE v.DioceseId = @DioceseId AND v.Code = i.Code AND v.IsDeleted = 0);

    IF @ActionId = 1 OR EXISTS (SELECT 1 FROM @Errors)
    BEGIN
        SELECT RowNumber, ErrorCode FROM @Errors ORDER BY RowNumber, ErrorCode;
        IF @ActionId = 2
            SELECT 0 AS ImportedRows;
        RETURN;
    END

    -- Commit: every row or none.
    DECLARE @Count int = (SELECT COUNT(*) FROM @Import), @FirstNumber int;

    IF @Count = 0
    BEGIN
        SELECT RowNumber, ErrorCode FROM @Errors;
        SELECT 0 AS ImportedRows;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @IsAutoCode = 1
        BEGIN
            UPDATE Diocese.CodeCounter WITH (UPDLOCK, HOLDLOCK)
            SET @FirstNumber = LastNumber + 1, LastNumber = LastNumber + @Count
            WHERE DioceseId = @DioceseId AND CodeKind = @VicariateCodeKind;

            IF @@ROWCOUNT = 0
            BEGIN
                SET @FirstNumber = 1;
                INSERT INTO Diocese.CodeCounter (DioceseId, CodeKind, LastNumber) VALUES (@DioceseId, @VicariateCodeKind, @Count);
            END
        END

        INSERT INTO dbo.Vicariate (DioceseId, Code, Name, VicarId, StartedOn, EstablishedOn, Mobile, Email, Notes, CreatedBy)
        SELECT @DioceseId,
               CASE WHEN @IsAutoCode = 1 THEN ISNULL(@Prefix, N'') + CAST(@FirstNumber + ROW_NUMBER() OVER (ORDER BY i.RowNumber) - 1 AS nvarchar(10)) ELSE i.Code END,
               i.Name, i.VicarId, i.StartedOn, i.EstablishedOn, i.Mobile, i.Email, i.Notes, @CreatedBy
        FROM @Import AS i
        ORDER BY i.RowNumber;

        COMMIT TRANSACTION;
        SELECT CAST(NULL AS int) AS RowNumber, CAST(NULL AS int) AS ErrorCode WHERE 1 = 0;
        SELECT @Count AS ImportedRows;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        -- A unique index refused a row that appeared after the check (a parallel writer): report it and save nothing.
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SELECT 0 AS RowNumber, -99 AS ErrorCode;
            SELECT 0 AS ImportedRows;
            RETURN;
        END;

        THROW;
    END CATCH
END
GO
