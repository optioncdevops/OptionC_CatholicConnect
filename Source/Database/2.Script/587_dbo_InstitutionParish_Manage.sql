-- Institutions, phase IN0: dbo.usp_InstitutionParish_Manage, the parishes that support an institution (a regional school shared by several parishes, Doc/Migration/Institution/
-- README.md decision IN12; Supporting Parishes tab of the Diocese institution details). @DioceseId comes from the server; the institution must be a live one of the diocese, and only
-- an institution the diocese owns (kinds 1 and 4) is written here (IN6, IN22; the parish owner joins in phase IN1).
-- Actions (@ActionId, DefaultNumber in C#):
--   1 = insert (One)       @InstitutionId, @ParishId, @StartedOn, @Notes, @CreatedBy. Result: the new Id, 0 institution not found, -3 not owned by the diocese, -5 the parish is not a
--                          live parish of the diocese, -6 the parish is the owner parish (it is not "supporting"), -99 an open link to the parish exists.
--   2 = end (Two)          @Id, @EndedOn, @UpdatedBy. Result: 1, 0 not found or already ended, -3, -7 EndedOn before StartedOn.
--   3 = delete (Three)     @Id, @UpdatedBy. Soft delete. Result: 1, 0, -3.
--   4 = get list (Four)    @InstitutionId. Every live link of the institution, open ones first (a regional school has a handful: bounded, not paged).
-- Unknown ActionId: THROW 50001.
-- Depends on: 583_dbo_Institution.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: UX_InstitutionParish_Open (the duplicate check), IX_InstitutionParish_InstitutionId (the list), PK seeks.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_InstitutionParish_Manage
    @ActionId      int,
    @DioceseId     int,
    @Id            int           = NULL,
    @InstitutionId int           = NULL,
    @ParishId      int           = NULL,
    @StartedOn     date          = NULL,
    @EndedOn       date          = NULL,
    @Notes         nvarchar(500) = NULL,
    @CreatedBy     int           = NULL,
    @UpdatedBy     int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 4
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Kind tinyint, @OwnerParishId int, @RowStartedOn date;

    -- An end or delete works on a link; its institution is taken from the row.
    IF @ActionId IN (2, 3)
        SELECT @InstitutionId = ip.InstitutionId, @RowStartedOn = ip.StartedOn
        FROM dbo.InstitutionParish AS ip
        WHERE ip.Id = @Id AND ip.IsDeleted = 0 AND (@ActionId = 3 OR ip.EndedOn IS NULL);

    SELECT @Kind = SponsorKind, @OwnerParishId = SponsorParishId
    FROM dbo.Institution
    WHERE Id = @InstitutionId AND DioceseId = @DioceseId AND IsDeleted = 0;

    IF @Kind IS NULL
    BEGIN
        IF @ActionId = 4
            SELECT TOP (0) CAST(0 AS int) AS Id;
        ELSE
            SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2, 3) AND @Kind NOT IN (1, 4)
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @ParishId = @OwnerParishId
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        BEGIN TRY
            INSERT INTO dbo.InstitutionParish (InstitutionId, ParishId, StartedOn, Notes, CreatedBy)
            VALUES (@InstitutionId, @ParishId, @StartedOn, @Notes, @CreatedBy);

            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- end
    BEGIN
        IF @EndedOn IS NULL OR @EndedOn < @RowStartedOn
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE dbo.InstitutionParish
        SET EndedOn = @EndedOn, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND IsDeleted = 0 AND EndedOn IS NULL;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        UPDATE dbo.InstitutionParish
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE                    -- 4 = list
    BEGIN
        SELECT ip.Id, ip.InstitutionId, ip.ParishId, pa.Name AS ParishName, ip.StartedOn, ip.EndedOn, ip.Notes,
               CAST(CASE WHEN ip.EndedOn IS NULL THEN 1 ELSE 0 END AS bit) AS IsCurrent
        FROM dbo.InstitutionParish AS ip
        INNER JOIN dbo.Parish AS pa ON pa.Id = ip.ParishId
        WHERE ip.InstitutionId = @InstitutionId AND ip.IsDeleted = 0
        ORDER BY CASE WHEN ip.EndedOn IS NULL THEN 0 ELSE 1 END, ip.StartedOn DESC, ip.Id DESC;
    END
END
GO
