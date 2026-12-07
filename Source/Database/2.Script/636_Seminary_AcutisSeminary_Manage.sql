-- Seminary Portal, Acutis side (URD 1.3 and 7.1; Fields and Pages section 0, "Acutis > Seminaries"): the Acutis Administrator sees every seminary with its owner type and owner,
-- adds a seminary for a diocese or a congregation with its first Administrator (owner decision 2026-12-01: "Add + oversight", like Acutis > Congregations), edits it, activates or
-- deactivates it and transfers its ownership (reason and effective date, history in Seminary.OwnershipTransfer). Merge Duplicates and Sign In are not in this script.
-- The procedure is in the Seminary schema (every seminary object is) and is called by the ParishAcutis API. Unlike Seminary.usp_OwnerSeminary_Manage (script 625) the caller is
-- not scoped to one owner: the owner of an added or transferred seminary comes from the form, checked here against dbo.Diocese / dbo.Congregation / dbo.CongregationProvince.
-- Depends on 612 to 625 and on dbo.Diocese, dbo.Congregation, dbo.CongregationProvince, dbo.State, dbo.Country (all read only, never changed).
-- Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.
--
-- Seminary.usp_AcutisSeminary_Manage, @ActionId in order with no gap (DefaultNumber in C#):
--   1 = list (One)         one page of every seminary that is not deleted; filters @OwnerType (1 Diocese, 2 Congregation, NULL all) and @IsActive (NULL all); search on name, city
--                           and owner name (contains). Result 1 the rows (Id, Name, Abbreviation, SeminaryType, OwnerType, OwnerName, City, LocatedInDioceseName, SeminarianCount,
--                           AdminName, IsActive), result 2 TotalCount. Sort whitelist Name, Type, Owner, OwnerType, City, Diocese, Seminarians, Status with Id as tie-breaker.
--   2 = get (Two)          result 1 one seminary with its owner, located-in diocese and Administrator (no rows when not found), result 2 its stage ids, result 3 its ownership
--                           transfers, newest first (EffectiveDate, From/To owner type and name, Reason, CreatedAt).
--   3 = add (Three)        checks the owner (-6 when the diocese, congregation or province is missing, deleted or inactive, or the province is not of that congregation), then runs
--                           Seminary.usp_OwnerSeminary_Manage @ActionId 1 with that owner, which returns Result: the new Seminary.Seminary.Id, -1 name used, -2 Administrator e-mail used,
--                           -3 the stages do not fit the type.
--   4 = update (Four)      the details and stages of any seminary (owner, Administrator and status unchanged). Result: 1 updated, -1 name used, -3 stages do not fit, -4 not found.
--   5 = set status (Five)  sets IsActive (a seminary is never deleted: URD 7.1). Result: 1, or -4 not found.
--   6 = transfer (Six)     Transfer Ownership: writes Seminary.OwnershipTransfer (from and to owner, @Reason, @EffectiveDate) and moves the seminary to the new owner, in one transaction.
--                           Result: 1 transferred, -4 not found, -5 the new owner is the current owner, -6 the new owner is not valid (as in 3).
--   7 = options (Seven)    the lists of the forms: result 1 the dioceses not deleted or closed (Id, Name), result 2 the active congregations (Id, Name), result 3 the active provinces
--                           (Id, CongregationId, Name), result 4 the active states (Id, CountryId, Name), result 5 the active countries (Id, Name); each by name.
--   Any other @ActionId: THROW 50001.
-- @UserId is the ParishAcutis user of the caller, written to CreatedBy / UpdatedBy only.
-- Indexes relied on: PK_Seminary, UX_Seminary_Name_Active, IX_Seminary_OwnerDiocese, IX_Seminary_OwnerCongregation, IX_Seminary_LocatedInDiocese, IX_Seminarian_Stage.

CREATE OR ALTER PROCEDURE Seminary.usp_AcutisSeminary_Manage
    @ActionId             int,
    @UserId               int            = NULL,
    @Id                   int            = NULL,
    @OwnerType            tinyint        = NULL,
    @OwnerDioceseId       int            = NULL,
    @OwnerCongregationId  int            = NULL,
    @OwnerProvinceId      int            = NULL,
    @Name                 nvarchar(200)  = NULL,
    @Abbreviation         nvarchar(30)   = NULL,
    @SeminaryType         tinyint        = NULL,
    @StageIds             nvarchar(50)   = NULL,
    @LocatedInDioceseId   int            = NULL,
    @EstablishedOn        date           = NULL,
    @AddressLine1         nvarchar(200)  = NULL,
    @AddressLine2         nvarchar(200)  = NULL,
    @City                 nvarchar(100)  = NULL,
    @County               nvarchar(100)  = NULL,
    @StateId              int            = NULL,
    @ZipCode              nvarchar(20)   = NULL,
    @CountryId            int            = NULL,
    @Phone                nvarchar(30)   = NULL,
    @Email                nvarchar(256)  = NULL,
    @Website              nvarchar(256)  = NULL,
    @IsActive             bit            = NULL,
    @AdminFirstName       nvarchar(100)  = NULL,
    @AdminLastName        nvarchar(100)  = NULL,
    @AdminEmail           nvarchar(255)  = NULL,
    @AdminMobile          nvarchar(30)   = NULL,
    @AdminPassword        nvarchar(40)   = NULL,
    @Reason               nvarchar(500)  = NULL,
    @EffectiveDate        date           = NULL,
    @PageNumber           int            = 1,
    @PageSize             int            = 20,
    @Search               nvarchar(100)  = NULL,
    @SortBy               nvarchar(50)   = NULL,
    @SortDescending       bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The owner given by the form (actions 3 and 6) is valid: an open diocese, or an active congregation with, optionally, one of its active provinces.
    DECLARE @OwnerValid bit = 0;
    IF @ActionId IN (3, 6)
       AND ((@OwnerType = 1 AND EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @OwnerDioceseId AND IsDeleted = 0 AND ISNULL(IsClosed, 0) = 0))
         OR (@OwnerType = 2 AND EXISTS (SELECT 1 FROM dbo.Congregation WHERE Id = @OwnerCongregationId AND IsDeleted = 0 AND IsActive = 1)
                            AND (@OwnerProvinceId IS NULL OR EXISTS (SELECT 1 FROM dbo.CongregationProvince WHERE Id = @OwnerProvinceId AND CongregationId = @OwnerCongregationId
                                                                                                         AND IsDeleted = 0 AND IsActive = 1))))
        SET @OwnerValid = 1;

    IF @ActionId = 1        -- list
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Rows TABLE (Id int PRIMARY KEY, Name nvarchar(200), Abbreviation nvarchar(30), SeminaryType tinyint, OwnerType tinyint, OwnerName nvarchar(200), City nvarchar(100),
                             LocatedInDioceseName nvarchar(200), SeminarianCount int, AdminName nvarchar(201), IsActive bit);

        INSERT INTO @Rows
        SELECT sy.Id, sy.Name, sy.Abbreviation, sy.SeminaryType, sy.OwnerType, ISNULL(CASE WHEN sy.OwnerType = 1 THEN od.Name ELSE c.Name END, N''), sy.City, ld.Name,
               (SELECT COUNT(*) FROM Seminary.Seminarian AS m WHERE m.SeminaryId = sy.Id AND m.IsDeleted = 0 AND m.Status IN (1, 2, 5)),
               LTRIM(ISNULL(ua.FirstName, N'') + N' ' + ISNULL(ua.LastName, N'')), sy.IsActive
        FROM Seminary.Seminary AS sy
        LEFT JOIN dbo.Diocese AS od ON od.Id = sy.OwnerDioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = sy.OwnerCongregationId
        LEFT JOIN dbo.Diocese AS ld ON ld.Id = sy.LocatedInDioceseId
        LEFT JOIN Seminary.UserAccount AS ua ON ua.Id = sy.AdminUserId
        WHERE sy.IsDeleted = 0
          AND (@OwnerType IS NULL OR sy.OwnerType = @OwnerType)
          AND (@IsActive IS NULL OR sy.IsActive = @IsActive)
          AND (@Like IS NULL OR sy.Name LIKE @Like OR sy.City LIKE @Like OR od.Name LIKE @Like OR c.Name LIKE @Like);

        SELECT r.Id, r.Name, r.Abbreviation, r.SeminaryType, r.OwnerType, r.OwnerName, r.City, r.LocatedInDioceseName, r.SeminarianCount, r.AdminName, r.IsActive
        FROM @Rows AS r
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Type' THEN r.SeminaryType END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Type' THEN r.SeminaryType END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'OwnerType' THEN r.OwnerType END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'OwnerType' THEN r.OwnerType END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Owner' THEN r.OwnerName END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Owner' THEN r.OwnerName END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'City' THEN r.City END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'City' THEN r.City END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Diocese' THEN r.LocatedInDioceseName END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Diocese' THEN r.LocatedInDioceseName END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Seminarians' THEN r.SeminarianCount END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Seminarians' THEN r.SeminarianCount END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Status' THEN r.IsActive END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Status' THEN r.IsActive END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'Name') NOT IN (N'Type', N'OwnerType', N'Owner', N'City', N'Diocese', N'Seminarians', N'Status') THEN r.Name END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'Name') NOT IN (N'Type', N'OwnerType', N'Owner', N'City', N'Diocese', N'Seminarians', N'Status') THEN r.Name END DESC,
            r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 2   -- get
    BEGIN
        SELECT sy.Id, sy.Name, sy.Abbreviation, sy.SeminaryType, sy.OwnerType, sy.OwnerDioceseId, sy.OwnerCongregationId, sy.OwnerProvinceId,
               ISNULL(CASE WHEN sy.OwnerType = 1 THEN od.Name ELSE c.Name END, N'') AS OwnerName, p.Name AS OwnerProvinceName,
               sy.LocatedInDioceseId, ld.Name AS LocatedInDioceseName, sy.EstablishedOn, sy.AddressLine1, sy.AddressLine2, sy.City, sy.County, sy.StateId, sy.ZipCode, sy.CountryId,
               sy.Phone, sy.Email, sy.Website, sy.IsActive,
               ua.FirstName AS AdminFirstName, ISNULL(ua.LastName, N'') AS AdminLastName, ua.Email AS AdminEmail, ua.Mobile AS AdminMobile,
               (SELECT COUNT(*) FROM Seminary.Seminarian AS m WHERE m.SeminaryId = sy.Id AND m.IsDeleted = 0 AND m.Status IN (1, 2, 5)) AS SeminarianCount
        FROM Seminary.Seminary AS sy
        LEFT JOIN dbo.Diocese AS od ON od.Id = sy.OwnerDioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = sy.OwnerCongregationId
        LEFT JOIN dbo.CongregationProvince AS p ON p.Id = sy.OwnerProvinceId
        LEFT JOIN dbo.Diocese AS ld ON ld.Id = sy.LocatedInDioceseId
        LEFT JOIN Seminary.UserAccount AS ua ON ua.Id = sy.AdminUserId
        WHERE sy.Id = @Id AND sy.IsDeleted = 0;

        SELECT ss.StageId
        FROM Seminary.SeminaryStage AS ss
        JOIN Seminary.Seminary AS sy ON sy.Id = ss.SeminaryId AND sy.IsDeleted = 0
        WHERE ss.SeminaryId = @Id
        ORDER BY ss.StageId;

        SELECT t.Id, t.EffectiveDate, t.FromOwnerType, ISNULL(CASE WHEN t.FromOwnerType = 1 THEN fd.Name ELSE fc.Name END, N'') AS FromOwnerName,
               t.ToOwnerType, ISNULL(CASE WHEN t.ToOwnerType = 1 THEN td.Name ELSE tc.Name END, N'') AS ToOwnerName, t.Reason, t.CreatedAt
        FROM Seminary.OwnershipTransfer AS t
        JOIN Seminary.Seminary AS sy ON sy.Id = t.SeminaryId AND sy.IsDeleted = 0
        LEFT JOIN dbo.Diocese AS fd ON fd.Id = t.FromDioceseId
        LEFT JOIN dbo.Congregation AS fc ON fc.Id = t.FromCongregationId
        LEFT JOIN dbo.Diocese AS td ON td.Id = t.ToDioceseId
        LEFT JOIN dbo.Congregation AS tc ON tc.Id = t.ToCongregationId
        WHERE t.SeminaryId = @Id
        ORDER BY t.EffectiveDate DESC, t.Id DESC;
    END
    ELSE IF @ActionId = 3   -- add
    BEGIN
        IF @OwnerValid = 0
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        EXEC Seminary.usp_OwnerSeminary_Manage
            @ActionId = 1, @UserId = @UserId, @OwnerType = @OwnerType,
            @OwnerDioceseId = @OwnerDioceseId, @OwnerCongregationId = @OwnerCongregationId, @OwnerProvinceId = @OwnerProvinceId,
            @Name = @Name, @Abbreviation = @Abbreviation, @SeminaryType = @SeminaryType, @StageIds = @StageIds, @LocatedInDioceseId = @LocatedInDioceseId,
            @EstablishedOn = @EstablishedOn, @AddressLine1 = @AddressLine1, @AddressLine2 = @AddressLine2, @City = @City, @County = @County, @StateId = @StateId,
            @ZipCode = @ZipCode, @CountryId = @CountryId, @Phone = @Phone, @Email = @Email, @Website = @Website,
            @AdminFirstName = @AdminFirstName, @AdminLastName = @AdminLastName, @AdminEmail = @AdminEmail, @AdminMobile = @AdminMobile, @AdminPassword = @AdminPassword;
    END
    ELSE IF @ActionId = 4   -- update
    BEGIN
        DECLARE @Stages TABLE (StageId tinyint PRIMARY KEY);
        INSERT INTO @Stages (StageId)
        SELECT DISTINCT TRY_CAST(LTRIM(RTRIM(value)) AS tinyint) FROM STRING_SPLIT(ISNULL(@StageIds, N''), N',')
        WHERE TRY_CAST(LTRIM(RTRIM(value)) AS tinyint) IS NOT NULL;

        IF NOT EXISTS (SELECT 1 FROM Seminary.Seminary WHERE Id = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Seminary.Seminary WHERE Name = @Name AND Id <> @Id AND IsActive = 1 AND IsDeleted = 0)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Stages)
           OR (@SeminaryType = 1 AND EXISTS (SELECT 1 FROM @Stages WHERE StageId <> 5))
           OR (@SeminaryType <> 1 AND EXISTS (SELECT 1 FROM @Stages WHERE StageId NOT BETWEEN 1 AND 4))
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Seminary
            SET Name = @Name, Abbreviation = @Abbreviation, SeminaryType = @SeminaryType, LocatedInDioceseId = @LocatedInDioceseId, EstablishedOn = @EstablishedOn,
                AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, County = @County, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId,
                Phone = @Phone, Email = @Email, Website = @Website, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            DELETE FROM Seminary.SeminaryStage WHERE SeminaryId = @Id AND StageId NOT IN (SELECT StageId FROM @Stages);
            INSERT INTO Seminary.SeminaryStage (SeminaryId, StageId)
            SELECT @Id, s.StageId FROM @Stages AS s WHERE NOT EXISTS (SELECT 1 FROM Seminary.SeminaryStage AS ss WHERE ss.SeminaryId = @Id AND ss.StageId = s.StageId);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 5   -- set status
    BEGIN
        UPDATE Seminary.Seminary
        SET IsActive = @IsActive, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -4 END AS Result;
    END
    ELSE IF @ActionId = 6   -- transfer ownership
    BEGIN
        DECLARE @FromType tinyint, @FromDiocese int, @FromCongregation int, @FromProvince int;
        SELECT @FromType = OwnerType, @FromDiocese = OwnerDioceseId, @FromCongregation = OwnerCongregationId, @FromProvince = OwnerProvinceId
        FROM Seminary.Seminary WHERE Id = @Id AND IsDeleted = 0;

        IF @FromType IS NULL
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF @OwnerValid = 0
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @FromType = @OwnerType
           AND ((@OwnerType = 1 AND @FromDiocese = @OwnerDioceseId)
             OR (@OwnerType = 2 AND @FromCongregation = @OwnerCongregationId AND ISNULL(@FromProvince, 0) = ISNULL(@OwnerProvinceId, 0)))
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Seminary.OwnershipTransfer (SeminaryId, FromOwnerType, FromDioceseId, FromCongregationId, FromProvinceId, ToOwnerType, ToDioceseId, ToCongregationId, ToProvinceId,
                                                    Reason, EffectiveDate, CreatedBy)
            VALUES (@Id, @FromType, @FromDiocese, @FromCongregation, @FromProvince, @OwnerType, CASE WHEN @OwnerType = 1 THEN @OwnerDioceseId END,
                    CASE WHEN @OwnerType = 2 THEN @OwnerCongregationId END, CASE WHEN @OwnerType = 2 THEN @OwnerProvinceId END, @Reason, @EffectiveDate, @UserId);

            UPDATE Seminary.Seminary
            SET OwnerType = @OwnerType, OwnerDioceseId = CASE WHEN @OwnerType = 1 THEN @OwnerDioceseId END, OwnerCongregationId = CASE WHEN @OwnerType = 2 THEN @OwnerCongregationId END,
                OwnerProvinceId = CASE WHEN @OwnerType = 2 THEN @OwnerProvinceId END, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 7   -- options
    BEGIN
        SELECT d.Id, d.Name FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND ISNULL(d.IsClosed, 0) = 0 ORDER BY d.Name, d.Id;
        SELECT c.Id, c.Name FROM dbo.Congregation AS c WHERE c.IsDeleted = 0 AND c.IsActive = 1 ORDER BY c.Name, c.Id;
        SELECT p.Id, p.CongregationId, p.Name FROM dbo.CongregationProvince AS p WHERE p.IsDeleted = 0 AND p.IsActive = 1 ORDER BY p.Name, p.Id;
        SELECT s.Id, s.CountryId, s.Name FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;
        SELECT c.Id, c.Name FROM dbo.Country AS c WHERE c.IsActive = 1 ORDER BY c.Name, c.Id;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
