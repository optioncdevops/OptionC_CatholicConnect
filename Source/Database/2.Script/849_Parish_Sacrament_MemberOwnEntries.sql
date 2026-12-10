-- The register pages show a Member (role 10) the own entries only, and the whole family's entries only to its Head of Family (phase 16 step B, owner
-- decision F4 of 2026-12-07; before this script every member saw the entries of the whole own family). The six register procedures are re-created from
-- their current text with two changes and nothing else:
--   1. after @OwnFamilyId (the family of a role 10 caller, -1 when the account has no member) each procedure declares
--      @OwnMemberId = the caller's member when that member is NOT the head of the family, NULL when it is the head (or the caller is not role 10);
--   2. every check "<alias>.FamilyId = @OwnFamilyId" becomes "<alias>.FamilyId = @OwnFamilyId AND (<alias>.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND
--      <alias>.IsArchived = 0))": the member sees the own entries, the head the entries of the live, not archived members (the rule of the Member Portal, 848)
--      (list, get by id, certificate and every other action that filtered by the own family; a marriage still shows when the groom or the bride passes).
-- Procedures: Parish.usp_Baptism_Manage, usp_Eucharist_Manage, usp_Confirmation_Manage, usp_Matrimony_Manage, usp_Funeral_Manage (base:
-- 695_Parish_Sacrament_PastorSignature.sql) and usp_AnointingOfTheSick_Manage (base: 510_Parish_Sacrament_SearchAllColumns.sql). Same parameters, ActionIds
-- and result sets. Staff roles are unchanged. The Member Portal page Sacramental Records (848, Parish.usp_SacramentalRecord_Manage) applies the same rule
-- across parishes.
-- Depends on: 695_Parish_Sacrament_PastorSignature.sql, 510_Parish_Sacrament_SearchAllColumns.sql, 064_Parish_People.sql. Safe to run more than once.
-- Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_Baptism_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int            = NULL,
    @RoleId         int            = NULL,
    @Id             int            = NULL,
    @Code           nvarchar(20)   = NULL,
    @MemberId       int            = NULL,
    @FirstName      nvarchar(100)  = NULL,
    @MiddleName     nvarchar(100)  = NULL,
    @LastName       nvarchar(100)  = NULL,
    @Gender         tinyint        = NULL,
    @DateOfBirth    date           = NULL,
    @PlaceOfBirth   nvarchar(150)  = NULL,
    @FatherName     nvarchar(150)  = NULL,
    @MotherName     nvarchar(150)  = NULL,
    @BaptismName    nvarchar(100)  = NULL,
    @BaptismDate    date           = NULL,
    @Place          nvarchar(150)  = NULL,
    @MinisterName   nvarchar(150)  = NULL,
    @GodfatherName  nvarchar(150)  = NULL,
    @GodmotherName  nvarchar(150)  = NULL,
    @BookNumber     nvarchar(20)   = NULL,
    @BookPage       nvarchar(20)   = NULL,
    @EntryNumber    nvarchar(20)   = NULL,
    @Notations      nvarchar(1000) = NULL,
    @Remarks        nvarchar(500)  = NULL,
    @CreatedBy      int            = NULL,
    @UpdatedBy      int            = NULL,
    @FromDate       date           = NULL,
    @ToDate         date           = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @BaptismKind tinyint = 4, @MemberRoleId int = 10;
    -- A caller of role 10 (a parishioner with sign-in) sees the entries of the members of the own family only; -1 finds nothing when the account has no member.
    DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;
    -- F4 (script 849): a member who is not the head of the family sees the own entries only; the head sees those of the live, not archived members.
    DECLARE @OwnMemberId int = CASE WHEN @OwnFamilyId > 0 THEN (SELECT TOP (1) om.Id FROM Parish.Member AS om INNER JOIN Parish.Family AS ofam ON ofam.Id = om.FamilyId WHERE om.UserId = @UserId AND om.IsDeleted = 0 AND ISNULL(ofam.HeadMemberId, 0) <> om.Id) END;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Baptism WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @MemberId AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.Baptism WHERE MemberId = @MemberId AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 2 OR @ActionId = 3
    BEGIN
        -- P31: the baptism of a member with a live eucharist, confirmation or matrimony entry stays: it is not deleted, nor moved to another person or to no member.
        IF EXISTS (SELECT 1
                   FROM Parish.Baptism AS b
                   WHERE b.Id = @Id AND b.ParishId = @ParishId AND b.IsDeleted = 0 AND b.MemberId IS NOT NULL
                     AND (@ActionId = 3 OR @MemberId IS NULL OR @MemberId <> b.MemberId)
                     AND (EXISTS (SELECT 1 FROM Parish.Eucharist AS e WHERE e.MemberId = b.MemberId AND e.IsDeleted = 0)
                          OR EXISTS (SELECT 1 FROM Parish.Confirmation AS c WHERE c.MemberId = b.MemberId AND c.IsDeleted = 0)
                          OR EXISTS (SELECT 1 FROM Parish.Matrimony AS mg WHERE mg.GroomMemberId = b.MemberId AND mg.IsDeleted = 0)
                          OR EXISTS (SELECT 1 FROM Parish.Matrimony AS mb WHERE mb.BrideMemberId = b.MemberId AND mb.IsDeleted = 0)))
        BEGIN
            SELECT -95 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @IsAutoCode bit = 1, @Prefix nvarchar(5), @NextNumber int, @NewId int;
        SELECT @IsAutoCode = IsAutomaticCode, @Prefix = BaptismCodePrefix FROM Parish.ParishSetting WHERE ParishId = @ParishId;

        IF @IsAutoCode = 0 AND NULLIF(LTRIM(RTRIM(@Code)), N'') IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Baptism WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @BaptismKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @BaptismKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));

                -- A code typed while the parish used manual codes can hold the number the counter gives now: the save is refused, not duplicated, and the
                -- number stays used so the next save gets the next one.
                IF EXISTS (SELECT 1 FROM Parish.Baptism WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result;
                    RETURN;
                END
            END

            INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, MiddleName, LastName, Gender, DateOfBirth, PlaceOfBirth, FatherName, MotherName, BaptismName,
                                        BaptismDate, Place, MinisterName, GodfatherName, GodmotherName, BookNumber, BookPage, EntryNumber, Notations, Remarks, CreatedBy)
            VALUES (@ParishId, @Code, @MemberId, @FirstName, @MiddleName, @LastName, @Gender, @DateOfBirth, @PlaceOfBirth, @FatherName, @MotherName, @BaptismName,
                    @BaptismDate, @Place, @MinisterName, @GodfatherName, @GodmotherName, @BookNumber, @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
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
        UPDATE Parish.Baptism
        SET MemberId = @MemberId, FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName, Gender = @Gender, DateOfBirth = @DateOfBirth,
            PlaceOfBirth = @PlaceOfBirth, FatherName = @FatherName, MotherName = @MotherName, BaptismName = @BaptismName, BaptismDate = @BaptismDate, Place = @Place,
            MinisterName = @MinisterName, GodfatherName = @GodfatherName, GodmotherName = @GodmotherName, BookNumber = @BookNumber, BookPage = @BookPage,
            EntryNumber = @EntryNumber, Notations = @Notations, Remarks = @Remarks, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.Baptism
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4 OR @ActionId = 7
    BEGIN
        SELECT b.Id, b.Code, b.MemberId, m.Code AS MemberCode, f.Name AS FamilyName, b.FirstName, b.MiddleName, b.LastName, b.Gender, b.DateOfBirth, b.PlaceOfBirth,
               b.FatherName, b.MotherName, b.BaptismName, b.BaptismDate, b.Place, b.MinisterName, b.GodfatherName, b.GodmotherName, b.BookNumber, b.BookPage,
               b.EntryNumber, b.Notations, b.Remarks
        FROM Parish.Baptism AS b
             LEFT JOIN Parish.Member AS m ON m.Id = b.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE b.Id = @Id AND b.ParishId = @ParishId AND b.IsDeleted = 0
          AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0)));

        IF @ActionId = 7
            SELECT p.Name AS ParishName, p.AddressLine1, p.AddressLine2, p.City, st.Name AS StateName, p.ZipCode, c.Name AS CountryName, d.Name AS DioceseName,
                   NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName, p.LogoFileName,
                   u.SignatureFileName AS PastorSignatureFileName
            FROM dbo.Parish AS p
                 INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
                 LEFT JOIN dbo.State AS st ON st.Id = p.StateId
                 LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
            WHERE p.Id = @ParishId;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT b.Id
        FROM Parish.Baptism AS b
        WHERE b.ParishId = @ParishId AND b.IsDeleted = 0
          AND (@FromDate IS NULL OR b.BaptismDate >= @FromDate)
          AND (@ToDate IS NULL OR b.BaptismDate <= @ToDate)
          AND (@SearchPattern IS NULL OR b.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = b.MemberId AND sf.Name LIKE @SearchPattern) OR ISNULL(b.LastName, N'') + N', ' + ISNULL(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM(b.FirstName)), N''), NULLIF(LTRIM(RTRIM(b.MiddleName)), N'')), N'') LIKE @SearchPattern OR b.BaptismName LIKE @SearchPattern OR b.GodfatherName LIKE @SearchPattern OR b.GodmotherName LIKE @SearchPattern OR b.MinisterName LIKE @SearchPattern OR CONVERT(varchar(10), b.BaptismDate, 101) LIKE @SearchPattern)
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = b.MemberId AND m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN b.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN b.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN b.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN b.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN b.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN b.FirstName END DESC,
                 CASE WHEN @SortBy = N'baptismName' AND @SortDescending = 0 THEN b.BaptismName END ASC,
                 CASE WHEN @SortBy = N'baptismName' AND @SortDescending = 1 THEN b.BaptismName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN b.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN b.MinisterName END DESC,
                 CASE WHEN @SortBy = N'baptismDate' AND @SortDescending = 0 THEN b.BaptismDate END ASC,
                 b.BaptismDate DESC,
                 b.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT b.Id, b.Code, b.MemberId, f.Name AS FamilyName, b.FirstName, b.MiddleName, b.LastName, b.BaptismName, b.BaptismDate, b.GodfatherName, b.GodmotherName,
               b.MinisterName
        FROM @Page AS pg
             INNER JOIN Parish.Baptism AS b ON b.Id = pg.Id
             LEFT JOIN Parish.Member AS m ON m.Id = b.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Baptism AS b
        WHERE b.ParishId = @ParishId AND b.IsDeleted = 0
          AND (@FromDate IS NULL OR b.BaptismDate >= @FromDate)
          AND (@ToDate IS NULL OR b.BaptismDate <= @ToDate)
          AND (@SearchPattern IS NULL OR b.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = b.MemberId AND sf.Name LIKE @SearchPattern) OR ISNULL(b.LastName, N'') + N', ' + ISNULL(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM(b.FirstName)), N''), NULLIF(LTRIM(RTRIM(b.MiddleName)), N'')), N'') LIKE @SearchPattern OR b.BaptismName LIKE @SearchPattern OR b.GodfatherName LIKE @SearchPattern OR b.GodmotherName LIKE @SearchPattern OR b.MinisterName LIKE @SearchPattern OR CONVERT(varchar(10), b.BaptismDate, 101) LIKE @SearchPattern)
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = b.MemberId AND m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT ISNULL(s.IsAutomaticCode, CAST(1 AS bit)) AS IsAutomaticCode, s.BaptismCodePrefix AS CodePrefix, p.Name AS ParishName,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS s ON s.ParishId = p.Id
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Baptism_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Eucharist_Manage
    @ActionId           int,
    @ParishId           int,
    @UserId             int            = NULL,
    @RoleId             int            = NULL,
    @Id                 int            = NULL,
    @Code               nvarchar(20)   = NULL,
    @MemberId           int            = NULL,
    @FirstName          nvarchar(100)  = NULL,
    @MiddleName         nvarchar(100)  = NULL,
    @LastName           nvarchar(100)  = NULL,
    @FatherName         nvarchar(150)  = NULL,
    @MotherName         nvarchar(150)  = NULL,
    @EucharistDate      date           = NULL,
    @ReconciliationDate date           = NULL,
    @Place              nvarchar(150)  = NULL,
    @MinisterName       nvarchar(150)  = NULL,
    @BookNumber         nvarchar(20)   = NULL,
    @BookPage           nvarchar(20)   = NULL,
    @EntryNumber        nvarchar(20)   = NULL,
    @Notations          nvarchar(1000) = NULL,
    @Remarks            nvarchar(500)  = NULL,
    @CreatedBy          int            = NULL,
    @UpdatedBy          int            = NULL,
    @FromDate           date           = NULL,
    @ToDate             date           = NULL,
    @PageNumber         int            = 1,
    @PageSize           int            = 10,
    @Search             nvarchar(100)  = NULL,
    @SortBy             nvarchar(50)   = NULL,
    @SortDescending     bit            = 0
AS
BEGIN
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EucharistKind tinyint = 5, @MemberRoleId int = 10;
    -- A caller of role 10 (a parishioner with sign-in) sees the entries of the members of the own family only; -1 finds nothing when the account has no member.
    DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;
    -- F4 (script 849): a member who is not the head of the family sees the own entries only; the head sees those of the live, not archived members.
    DECLARE @OwnMemberId int = CASE WHEN @OwnFamilyId > 0 THEN (SELECT TOP (1) om.Id FROM Parish.Member AS om INNER JOIN Parish.Family AS ofam ON ofam.Id = om.FamilyId WHERE om.UserId = @UserId AND om.IsDeleted = 0 AND ISNULL(ofam.HeadMemberId, 0) <> om.Id) END;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Eucharist WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @MemberId AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.Eucharist WHERE MemberId = @MemberId AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        -- P31: a linked member needs a baptism (a live entry, or a baptism date on the sacrament summary); an update checks it only when the member changes.
        IF @MemberId IS NOT NULL
           AND (@ActionId = 1 OR NOT EXISTS (SELECT 1 FROM Parish.Eucharist WHERE Id = @Id AND MemberId = @MemberId))
           AND NOT EXISTS (SELECT 1 FROM Parish.Baptism WHERE MemberId = @MemberId AND IsDeleted = 0)
           AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament WHERE MemberId = @MemberId AND BaptismDate IS NOT NULL)
        BEGIN
            SELECT -96 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @IsAutoCode bit = 1, @Prefix nvarchar(5), @NextNumber int, @NewId int;
        SELECT @IsAutoCode = IsAutomaticCode, @Prefix = EucharistCodePrefix FROM Parish.ParishSetting WHERE ParishId = @ParishId;

        IF @IsAutoCode = 0 AND NULLIF(LTRIM(RTRIM(@Code)), N'') IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Eucharist WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @EucharistKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @EucharistKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));

                -- A code typed while the parish used manual codes can hold the number the counter gives now: the save is refused and the number stays used.
                IF EXISTS (SELECT 1 FROM Parish.Eucharist WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result;
                    RETURN;
                END
            END

            INSERT INTO Parish.Eucharist (ParishId, Code, MemberId, FirstName, MiddleName, LastName, FatherName, MotherName, EucharistDate, ReconciliationDate, Place,
                                          MinisterName, BookNumber, BookPage, EntryNumber, Notations, Remarks, CreatedBy)
            VALUES (@ParishId, @Code, @MemberId, @FirstName, @MiddleName, @LastName, @FatherName, @MotherName, @EucharistDate, @ReconciliationDate, @Place,
                    @MinisterName, @BookNumber, @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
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
        UPDATE Parish.Eucharist
        SET MemberId = @MemberId, FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName, FatherName = @FatherName, MotherName = @MotherName,
            EucharistDate = @EucharistDate, ReconciliationDate = @ReconciliationDate, Place = @Place, MinisterName = @MinisterName, BookNumber = @BookNumber,
            BookPage = @BookPage, EntryNumber = @EntryNumber, Notations = @Notations, Remarks = @Remarks, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.Eucharist
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4 OR @ActionId = 7
    BEGIN
        SELECT e.Id, e.Code, e.MemberId, m.Code AS MemberCode, f.Name AS FamilyName, e.FirstName, e.MiddleName, e.LastName, e.FatherName, e.MotherName,
               e.EucharistDate, e.ReconciliationDate, e.Place, e.MinisterName, e.BookNumber, e.BookPage, e.EntryNumber, e.Notations, e.Remarks
        FROM Parish.Eucharist AS e
             LEFT JOIN Parish.Member AS m ON m.Id = e.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE e.Id = @Id AND e.ParishId = @ParishId AND e.IsDeleted = 0
          AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0)));

        IF @ActionId = 7
            SELECT p.Name AS ParishName, p.AddressLine1, p.AddressLine2, p.City, st.Name AS StateName, p.ZipCode, c.Name AS CountryName, d.Name AS DioceseName,
                   NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName, p.LogoFileName,
                   u.SignatureFileName AS PastorSignatureFileName
            FROM dbo.Parish AS p
                 INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
                 LEFT JOIN dbo.State AS st ON st.Id = p.StateId
                 LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
            WHERE p.Id = @ParishId;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT e.Id
        FROM Parish.Eucharist AS e
        WHERE e.ParishId = @ParishId AND e.IsDeleted = 0
          AND (@FromDate IS NULL OR e.EucharistDate >= @FromDate)
          AND (@ToDate IS NULL OR e.EucharistDate <= @ToDate)
          AND (@SearchPattern IS NULL OR e.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = e.MemberId AND sf.Name LIKE @SearchPattern) OR ISNULL(e.LastName, N'') + N', ' + ISNULL(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM(e.FirstName)), N''), NULLIF(LTRIM(RTRIM(e.MiddleName)), N'')), N'') LIKE @SearchPattern OR e.MinisterName LIKE @SearchPattern OR CONVERT(varchar(10), e.EucharistDate, 101) LIKE @SearchPattern OR CONVERT(varchar(10), e.ReconciliationDate, 101) LIKE @SearchPattern)
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = e.MemberId AND m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN e.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN e.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN e.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN e.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN e.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN e.FirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN e.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN e.MinisterName END DESC,
                 CASE WHEN @SortBy = N'eucharistDate' AND @SortDescending = 0 THEN e.EucharistDate END ASC,
                 e.EucharistDate DESC,
                 e.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT e.Id, e.Code, e.MemberId, f.Name AS FamilyName, e.FirstName, e.MiddleName, e.LastName, e.EucharistDate, e.ReconciliationDate, e.MinisterName
        FROM @Page AS pg
             INNER JOIN Parish.Eucharist AS e ON e.Id = pg.Id
             LEFT JOIN Parish.Member AS m ON m.Id = e.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Eucharist AS e
        WHERE e.ParishId = @ParishId AND e.IsDeleted = 0
          AND (@FromDate IS NULL OR e.EucharistDate >= @FromDate)
          AND (@ToDate IS NULL OR e.EucharistDate <= @ToDate)
          AND (@SearchPattern IS NULL OR e.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = e.MemberId AND sf.Name LIKE @SearchPattern) OR ISNULL(e.LastName, N'') + N', ' + ISNULL(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM(e.FirstName)), N''), NULLIF(LTRIM(RTRIM(e.MiddleName)), N'')), N'') LIKE @SearchPattern OR e.MinisterName LIKE @SearchPattern OR CONVERT(varchar(10), e.EucharistDate, 101) LIKE @SearchPattern OR CONVERT(varchar(10), e.ReconciliationDate, 101) LIKE @SearchPattern)
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = e.MemberId AND m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT ISNULL(s.IsAutomaticCode, CAST(1 AS bit)) AS IsAutomaticCode, s.EucharistCodePrefix AS CodePrefix, p.Name AS ParishName,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS s ON s.ParishId = p.Id
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Eucharist_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Confirmation_Manage
    @ActionId         int,
    @ParishId         int,
    @UserId           int            = NULL,
    @RoleId           int            = NULL,
    @Id               int            = NULL,
    @Code             nvarchar(20)   = NULL,
    @MemberId         int            = NULL,
    @FirstName        nvarchar(100)  = NULL,
    @MiddleName       nvarchar(100)  = NULL,
    @LastName         nvarchar(100)  = NULL,
    @FatherName       nvarchar(150)  = NULL,
    @MotherName       nvarchar(150)  = NULL,
    @ConfirmationName nvarchar(100)  = NULL,
    @ConfirmationDate date           = NULL,
    @SponsorName      nvarchar(150)  = NULL,
    @Place            nvarchar(150)  = NULL,
    @MinisterName     nvarchar(150)  = NULL,
    @BookNumber       nvarchar(20)   = NULL,
    @BookPage         nvarchar(20)   = NULL,
    @EntryNumber      nvarchar(20)   = NULL,
    @Notations        nvarchar(1000) = NULL,
    @Remarks          nvarchar(500)  = NULL,
    @CreatedBy        int            = NULL,
    @UpdatedBy        int            = NULL,
    @FromDate         date           = NULL,
    @ToDate           date           = NULL,
    @PageNumber       int            = 1,
    @PageSize         int            = 10,
    @Search           nvarchar(100)  = NULL,
    @SortBy           nvarchar(50)   = NULL,
    @SortDescending   bit            = 0
AS
BEGIN
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @ConfirmationKind tinyint = 6, @MemberRoleId int = 10;
    -- A caller of role 10 (a parishioner with sign-in) sees the entries of the members of the own family only; -1 finds nothing when the account has no member.
    DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;
    -- F4 (script 849): a member who is not the head of the family sees the own entries only; the head sees those of the live, not archived members.
    DECLARE @OwnMemberId int = CASE WHEN @OwnFamilyId > 0 THEN (SELECT TOP (1) om.Id FROM Parish.Member AS om INNER JOIN Parish.Family AS ofam ON ofam.Id = om.FamilyId WHERE om.UserId = @UserId AND om.IsDeleted = 0 AND ISNULL(ofam.HeadMemberId, 0) <> om.Id) END;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Confirmation WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @MemberId AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.Confirmation WHERE MemberId = @MemberId AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        -- P31: a linked member needs a baptism (a live entry, or a baptism date on the sacrament summary); an update checks it only when the member changes.
        IF @MemberId IS NOT NULL
           AND (@ActionId = 1 OR NOT EXISTS (SELECT 1 FROM Parish.Confirmation WHERE Id = @Id AND MemberId = @MemberId))
           AND NOT EXISTS (SELECT 1 FROM Parish.Baptism WHERE MemberId = @MemberId AND IsDeleted = 0)
           AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament WHERE MemberId = @MemberId AND BaptismDate IS NOT NULL)
        BEGIN
            SELECT -96 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @IsAutoCode bit = 1, @Prefix nvarchar(5), @NextNumber int, @NewId int;
        SELECT @IsAutoCode = IsAutomaticCode, @Prefix = ConfirmationCodePrefix FROM Parish.ParishSetting WHERE ParishId = @ParishId;

        IF @IsAutoCode = 0 AND NULLIF(LTRIM(RTRIM(@Code)), N'') IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Confirmation WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @ConfirmationKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @ConfirmationKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));

                -- A code typed while the parish used manual codes can hold the number the counter gives now: the save is refused and the number stays used.
                IF EXISTS (SELECT 1 FROM Parish.Confirmation WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result;
                    RETURN;
                END
            END

            INSERT INTO Parish.Confirmation (ParishId, Code, MemberId, FirstName, MiddleName, LastName, FatherName, MotherName, ConfirmationName, ConfirmationDate,
                                             SponsorName, Place, MinisterName, BookNumber, BookPage, EntryNumber, Notations, Remarks, CreatedBy)
            VALUES (@ParishId, @Code, @MemberId, @FirstName, @MiddleName, @LastName, @FatherName, @MotherName, @ConfirmationName, @ConfirmationDate,
                    @SponsorName, @Place, @MinisterName, @BookNumber, @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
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
        UPDATE Parish.Confirmation
        SET MemberId = @MemberId, FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName, FatherName = @FatherName, MotherName = @MotherName,
            ConfirmationName = @ConfirmationName, ConfirmationDate = @ConfirmationDate, SponsorName = @SponsorName, Place = @Place, MinisterName = @MinisterName,
            BookNumber = @BookNumber, BookPage = @BookPage, EntryNumber = @EntryNumber, Notations = @Notations, Remarks = @Remarks, UpdatedBy = @UpdatedBy,
            UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.Confirmation
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4 OR @ActionId = 7
    BEGIN
        -- The member's baptism (the live entry, else the sacrament summary) is printed on the certificate (the legacy contract) and shown on the form.
        SELECT c.Id, c.Code, c.MemberId, m.Code AS MemberCode, f.Name AS FamilyName, c.FirstName, c.MiddleName, c.LastName, c.FatherName, c.MotherName,
               c.ConfirmationName, c.ConfirmationDate, c.SponsorName, c.Place, c.MinisterName, c.BookNumber, c.BookPage, c.EntryNumber, c.Notations, c.Remarks,
               b.BaptismName, ISNULL(b.BaptismDate, s.BaptismDate) AS BaptismDate, ISNULL(b.Place, s.BaptismPlace) AS BaptismPlace,
               ISNULL(bp.Name, s.BaptismParish) AS BaptismParishName
        FROM Parish.Confirmation AS c
             LEFT JOIN Parish.Member AS m ON m.Id = c.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
             LEFT JOIN Parish.Baptism AS b ON b.MemberId = c.MemberId AND b.IsDeleted = 0
             LEFT JOIN dbo.Parish AS bp ON bp.Id = b.ParishId
             LEFT JOIN Parish.MemberSacrament AS s ON s.MemberId = c.MemberId
        WHERE c.Id = @Id AND c.ParishId = @ParishId AND c.IsDeleted = 0
          AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0)));

        IF @ActionId = 7
            SELECT p.Name AS ParishName, p.AddressLine1, p.AddressLine2, p.City, st.Name AS StateName, p.ZipCode, cn.Name AS CountryName, d.Name AS DioceseName,
                   NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName, p.LogoFileName,
                   u.SignatureFileName AS PastorSignatureFileName
            FROM dbo.Parish AS p
                 INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
                 LEFT JOIN dbo.State AS st ON st.Id = p.StateId
                 LEFT JOIN dbo.Country AS cn ON cn.Id = p.CountryId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
            WHERE p.Id = @ParishId;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT c.Id
        FROM Parish.Confirmation AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0
          AND (@FromDate IS NULL OR c.ConfirmationDate >= @FromDate)
          AND (@ToDate IS NULL OR c.ConfirmationDate <= @ToDate)
          AND (@SearchPattern IS NULL OR c.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = c.MemberId AND sf.Name LIKE @SearchPattern) OR ISNULL(c.LastName, N'') + N', ' + ISNULL(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM(c.FirstName)), N''), NULLIF(LTRIM(RTRIM(c.MiddleName)), N'')), N'') LIKE @SearchPattern OR c.ConfirmationName LIKE @SearchPattern OR c.SponsorName LIKE @SearchPattern OR c.MinisterName LIKE @SearchPattern OR CONVERT(varchar(10), c.ConfirmationDate, 101) LIKE @SearchPattern)
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = c.MemberId AND m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN c.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN c.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN c.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN c.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN c.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN c.FirstName END DESC,
                 CASE WHEN @SortBy = N'confirmationName' AND @SortDescending = 0 THEN c.ConfirmationName END ASC,
                 CASE WHEN @SortBy = N'confirmationName' AND @SortDescending = 1 THEN c.ConfirmationName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN c.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN c.MinisterName END DESC,
                 CASE WHEN @SortBy = N'confirmationDate' AND @SortDescending = 0 THEN c.ConfirmationDate END ASC,
                 c.ConfirmationDate DESC,
                 c.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT c.Id, c.Code, c.MemberId, f.Name AS FamilyName, c.FirstName, c.MiddleName, c.LastName, c.ConfirmationName, c.ConfirmationDate, c.SponsorName,
               c.MinisterName
        FROM @Page AS pg
             INNER JOIN Parish.Confirmation AS c ON c.Id = pg.Id
             LEFT JOIN Parish.Member AS m ON m.Id = c.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Confirmation AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0
          AND (@FromDate IS NULL OR c.ConfirmationDate >= @FromDate)
          AND (@ToDate IS NULL OR c.ConfirmationDate <= @ToDate)
          AND (@SearchPattern IS NULL OR c.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = c.MemberId AND sf.Name LIKE @SearchPattern) OR ISNULL(c.LastName, N'') + N', ' + ISNULL(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM(c.FirstName)), N''), NULLIF(LTRIM(RTRIM(c.MiddleName)), N'')), N'') LIKE @SearchPattern OR c.ConfirmationName LIKE @SearchPattern OR c.SponsorName LIKE @SearchPattern OR c.MinisterName LIKE @SearchPattern OR CONVERT(varchar(10), c.ConfirmationDate, 101) LIKE @SearchPattern)
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = c.MemberId AND m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT ISNULL(s.IsAutomaticCode, CAST(1 AS bit)) AS IsAutomaticCode, s.ConfirmationCodePrefix AS CodePrefix, p.Name AS ParishName,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS s ON s.ParishId = p.Id
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Confirmation_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Matrimony_Manage
    @ActionId          int,
    @ParishId          int,
    @UserId            int            = NULL,
    @RoleId            int            = NULL,
    @Id                int            = NULL,
    @Code              nvarchar(20)   = NULL,
    @GroomMemberId     int            = NULL,
    @GroomFirstName    nvarchar(100)  = NULL,
    @GroomMiddleName   nvarchar(100)  = NULL,
    @GroomLastName     nvarchar(100)  = NULL,
    @GroomDateOfBirth  date           = NULL,
    @GroomFatherName   nvarchar(150)  = NULL,
    @GroomMotherName   nvarchar(150)  = NULL,
    @BrideMemberId     int            = NULL,
    @BrideFirstName    nvarchar(100)  = NULL,
    @BrideMiddleName   nvarchar(100)  = NULL,
    @BrideLastName     nvarchar(100)  = NULL,
    @BrideDateOfBirth  date           = NULL,
    @BrideFatherName   nvarchar(150)  = NULL,
    @BrideMotherName   nvarchar(150)  = NULL,
    @MarriageDate      date           = NULL,
    @FirstWitnessName  nvarchar(150)  = NULL,
    @SecondWitnessName nvarchar(150)  = NULL,
    @Place             nvarchar(150)  = NULL,
    @MinisterName      nvarchar(150)  = NULL,
    @BookNumber        nvarchar(20)   = NULL,
    @BookPage          nvarchar(20)   = NULL,
    @EntryNumber       nvarchar(20)   = NULL,
    @Notations         nvarchar(1000) = NULL,
    @Remarks           nvarchar(500)  = NULL,
    @CreatedBy         int            = NULL,
    @UpdatedBy         int            = NULL,
    @FromDate          date           = NULL,
    @ToDate            date           = NULL,
    @PageNumber        int            = 1,
    @PageSize          int            = 10,
    @Search            nvarchar(100)  = NULL,
    @SortBy            nvarchar(50)   = NULL,
    @SortDescending    bit            = 0
AS
BEGIN
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MatrimonyKind tinyint = 7, @MemberRoleId int = 10;
    -- A caller of role 10 (a parishioner with sign-in) sees the entries where the groom or the bride is of the own family only; -1 finds nothing when the account
    -- has no member.
    DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;
    -- F4 (script 849): a member who is not the head of the family sees the own entries only; the head sees those of the live, not archived members.
    DECLARE @OwnMemberId int = CASE WHEN @OwnFamilyId > 0 THEN (SELECT TOP (1) om.Id FROM Parish.Member AS om INNER JOIN Parish.Family AS ofam ON ofam.Id = om.FamilyId WHERE om.UserId = @UserId AND om.IsDeleted = 0 AND ISNULL(ofam.HeadMemberId, 0) <> om.Id) END;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Matrimony WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF (@GroomMemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @GroomMemberId AND ParishId = @ParishId AND IsDeleted = 0))
           OR (@BrideMemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @BrideMemberId AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @GroomMemberId = @BrideMemberId
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        -- One live entry per member and marriage date (a member may marry again, but the same marriage is not entered twice).
        IF EXISTS (SELECT 1 FROM Parish.Matrimony
                   WHERE IsDeleted = 0 AND MarriageDate = @MarriageDate AND (@ActionId = 1 OR Id <> @Id)
                     AND (GroomMemberId IN (@GroomMemberId, @BrideMemberId) OR BrideMemberId IN (@GroomMemberId, @BrideMemberId)))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        -- P31: a linked spouse needs a baptism (a live entry, or a baptism date on the sacrament summary); an update checks only a spouse who changes.
        IF (@GroomMemberId IS NOT NULL
            AND (@ActionId = 1 OR NOT EXISTS (SELECT 1 FROM Parish.Matrimony WHERE Id = @Id AND GroomMemberId = @GroomMemberId))
            AND NOT EXISTS (SELECT 1 FROM Parish.Baptism WHERE MemberId = @GroomMemberId AND IsDeleted = 0)
            AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament WHERE MemberId = @GroomMemberId AND BaptismDate IS NOT NULL))
           OR (@BrideMemberId IS NOT NULL
               AND (@ActionId = 1 OR NOT EXISTS (SELECT 1 FROM Parish.Matrimony WHERE Id = @Id AND BrideMemberId = @BrideMemberId))
               AND NOT EXISTS (SELECT 1 FROM Parish.Baptism WHERE MemberId = @BrideMemberId AND IsDeleted = 0)
               AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament WHERE MemberId = @BrideMemberId AND BaptismDate IS NOT NULL))
        BEGIN
            SELECT -96 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @IsAutoCode bit = 1, @Prefix nvarchar(5), @NextNumber int, @NewId int;
        SELECT @IsAutoCode = IsAutomaticCode, @Prefix = MatrimonyCodePrefix FROM Parish.ParishSetting WHERE ParishId = @ParishId;

        IF @IsAutoCode = 0 AND NULLIF(LTRIM(RTRIM(@Code)), N'') IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Matrimony WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @MatrimonyKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @MatrimonyKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));

                -- A code typed while the parish used manual codes can hold the number the counter gives now: the save is refused and the number stays used.
                IF EXISTS (SELECT 1 FROM Parish.Matrimony WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result;
                    RETURN;
                END
            END

            INSERT INTO Parish.Matrimony (ParishId, Code, GroomMemberId, GroomFirstName, GroomMiddleName, GroomLastName, GroomDateOfBirth, GroomFatherName,
                                          GroomMotherName, BrideMemberId, BrideFirstName, BrideMiddleName, BrideLastName, BrideDateOfBirth, BrideFatherName,
                                          BrideMotherName, MarriageDate, FirstWitnessName, SecondWitnessName, Place, MinisterName, BookNumber, BookPage, EntryNumber,
                                          Notations, Remarks, CreatedBy)
            VALUES (@ParishId, @Code, @GroomMemberId, @GroomFirstName, @GroomMiddleName, @GroomLastName, @GroomDateOfBirth, @GroomFatherName, @GroomMotherName,
                    @BrideMemberId, @BrideFirstName, @BrideMiddleName, @BrideLastName, @BrideDateOfBirth, @BrideFatherName, @BrideMotherName, @MarriageDate,
                    @FirstWitnessName, @SecondWitnessName, @Place, @MinisterName, @BookNumber, @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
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
        UPDATE Parish.Matrimony
        SET GroomMemberId = @GroomMemberId, GroomFirstName = @GroomFirstName, GroomMiddleName = @GroomMiddleName, GroomLastName = @GroomLastName,
            GroomDateOfBirth = @GroomDateOfBirth, GroomFatherName = @GroomFatherName, GroomMotherName = @GroomMotherName, BrideMemberId = @BrideMemberId,
            BrideFirstName = @BrideFirstName, BrideMiddleName = @BrideMiddleName, BrideLastName = @BrideLastName, BrideDateOfBirth = @BrideDateOfBirth,
            BrideFatherName = @BrideFatherName, BrideMotherName = @BrideMotherName, MarriageDate = @MarriageDate, FirstWitnessName = @FirstWitnessName,
            SecondWitnessName = @SecondWitnessName, Place = @Place, MinisterName = @MinisterName, BookNumber = @BookNumber, BookPage = @BookPage,
            EntryNumber = @EntryNumber, Notations = @Notations, Remarks = @Remarks, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.Matrimony
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4 OR @ActionId = 7
    BEGIN
        SELECT x.Id, x.Code, x.GroomMemberId, gm.Code AS GroomMemberCode, gf.Name AS GroomFamilyName, x.GroomFirstName, x.GroomMiddleName, x.GroomLastName,
               x.GroomDateOfBirth, x.GroomFatherName, x.GroomMotherName, x.BrideMemberId, bm.Code AS BrideMemberCode, bf.Name AS BrideFamilyName, x.BrideFirstName,
               x.BrideMiddleName, x.BrideLastName, x.BrideDateOfBirth, x.BrideFatherName, x.BrideMotherName, x.MarriageDate, x.FirstWitnessName, x.SecondWitnessName,
               x.Place, x.MinisterName, x.BookNumber, x.BookPage, x.EntryNumber, x.Notations, x.Remarks
        FROM Parish.Matrimony AS x
             LEFT JOIN Parish.Member AS gm ON gm.Id = x.GroomMemberId
             LEFT JOIN Parish.Family AS gf ON gf.Id = gm.FamilyId
             LEFT JOIN Parish.Member AS bm ON bm.Id = x.BrideMemberId
             LEFT JOIN Parish.Family AS bf ON bf.Id = bm.FamilyId
        WHERE x.Id = @Id AND x.ParishId = @ParishId AND x.IsDeleted = 0
          AND (@OwnFamilyId IS NULL OR gm.FamilyId = @OwnFamilyId AND (gm.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND gm.IsArchived = 0)) OR bm.FamilyId = @OwnFamilyId AND (bm.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND bm.IsArchived = 0)));

        IF @ActionId = 7
            SELECT p.Name AS ParishName, p.AddressLine1, p.AddressLine2, p.City, st.Name AS StateName, p.ZipCode, c.Name AS CountryName, d.Name AS DioceseName,
                   NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName, p.LogoFileName,
                   u.SignatureFileName AS PastorSignatureFileName
            FROM dbo.Parish AS p
                 INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
                 LEFT JOIN dbo.State AS st ON st.Id = p.StateId
                 LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
            WHERE p.Id = @ParishId;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT x.Id
        FROM Parish.Matrimony AS x
        WHERE x.ParishId = @ParishId AND x.IsDeleted = 0
          AND (@FromDate IS NULL OR x.MarriageDate >= @FromDate)
          AND (@ToDate IS NULL OR x.MarriageDate <= @ToDate)
          AND (@SearchPattern IS NULL OR x.Code LIKE @SearchPattern OR ISNULL(x.GroomLastName, N'') + N', ' + ISNULL(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM(x.GroomFirstName)), N''), NULLIF(LTRIM(RTRIM(x.GroomMiddleName)), N'')), N'') LIKE @SearchPattern OR ISNULL(x.BrideLastName, N'') + N', ' + ISNULL(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM(x.BrideFirstName)), N''), NULLIF(LTRIM(RTRIM(x.BrideMiddleName)), N'')), N'') LIKE @SearchPattern OR x.MinisterName LIKE @SearchPattern OR x.FirstWitnessName LIKE @SearchPattern OR x.SecondWitnessName LIKE @SearchPattern OR CONVERT(varchar(10), x.MarriageDate, 101) LIKE @SearchPattern)
          AND (@OwnFamilyId IS NULL
               OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = x.GroomMemberId AND m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0)))
               OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = x.BrideMemberId AND m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN x.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN x.Code END DESC,
                 CASE WHEN @SortBy = N'groomName' AND @SortDescending = 0 THEN x.GroomLastName END ASC,
                 CASE WHEN @SortBy = N'groomName' AND @SortDescending = 0 THEN x.GroomFirstName END ASC,
                 CASE WHEN @SortBy = N'groomName' AND @SortDescending = 1 THEN x.GroomLastName END DESC,
                 CASE WHEN @SortBy = N'groomName' AND @SortDescending = 1 THEN x.GroomFirstName END DESC,
                 CASE WHEN @SortBy = N'brideName' AND @SortDescending = 0 THEN x.BrideLastName END ASC,
                 CASE WHEN @SortBy = N'brideName' AND @SortDescending = 0 THEN x.BrideFirstName END ASC,
                 CASE WHEN @SortBy = N'brideName' AND @SortDescending = 1 THEN x.BrideLastName END DESC,
                 CASE WHEN @SortBy = N'brideName' AND @SortDescending = 1 THEN x.BrideFirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN x.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN x.MinisterName END DESC,
                 CASE WHEN @SortBy = N'marriageDate' AND @SortDescending = 0 THEN x.MarriageDate END ASC,
                 x.MarriageDate DESC,
                 x.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT x.Id, x.Code, x.GroomMemberId, x.GroomFirstName, x.GroomMiddleName, x.GroomLastName, x.BrideMemberId, x.BrideFirstName, x.BrideMiddleName,
               x.BrideLastName, x.MarriageDate, x.FirstWitnessName, x.SecondWitnessName, x.MinisterName
        FROM @Page AS pg
             INNER JOIN Parish.Matrimony AS x ON x.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Matrimony AS x
        WHERE x.ParishId = @ParishId AND x.IsDeleted = 0
          AND (@FromDate IS NULL OR x.MarriageDate >= @FromDate)
          AND (@ToDate IS NULL OR x.MarriageDate <= @ToDate)
          AND (@SearchPattern IS NULL OR x.Code LIKE @SearchPattern OR ISNULL(x.GroomLastName, N'') + N', ' + ISNULL(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM(x.GroomFirstName)), N''), NULLIF(LTRIM(RTRIM(x.GroomMiddleName)), N'')), N'') LIKE @SearchPattern OR ISNULL(x.BrideLastName, N'') + N', ' + ISNULL(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM(x.BrideFirstName)), N''), NULLIF(LTRIM(RTRIM(x.BrideMiddleName)), N'')), N'') LIKE @SearchPattern OR x.MinisterName LIKE @SearchPattern OR x.FirstWitnessName LIKE @SearchPattern OR x.SecondWitnessName LIKE @SearchPattern OR CONVERT(varchar(10), x.MarriageDate, 101) LIKE @SearchPattern)
          AND (@OwnFamilyId IS NULL
               OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = x.GroomMemberId AND m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0)))
               OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = x.BrideMemberId AND m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT ISNULL(s.IsAutomaticCode, CAST(1 AS bit)) AS IsAutomaticCode, s.MatrimonyCodePrefix AS CodePrefix, p.Name AS ParishName,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS s ON s.ParishId = p.Id
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Matrimony_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Funeral_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int            = NULL,
    @RoleId         int            = NULL,
    @Id             int            = NULL,
    @Code           nvarchar(20)   = NULL,
    @MemberId       int            = NULL,
    @FirstName      nvarchar(100)  = NULL,
    @MiddleName     nvarchar(100)  = NULL,
    @LastName       nvarchar(100)  = NULL,
    @DateOfDeath    date           = NULL,
    @PlaceOfDeath   nvarchar(150)  = NULL,
    @CauseOfDeath   nvarchar(150)  = NULL,
    @SpouseName     nvarchar(150)  = NULL,
    @Place          nvarchar(150)  = NULL,
    @BurialDate     date           = NULL,
    @BurialPlace    nvarchar(150)  = NULL,
    @MinisterName   nvarchar(150)  = NULL,
    @BookNumber     nvarchar(20)   = NULL,
    @BookPage       nvarchar(20)   = NULL,
    @EntryNumber    nvarchar(20)   = NULL,
    @Notations      nvarchar(1000) = NULL,
    @Remarks        nvarchar(500)  = NULL,
    @CreatedBy      int            = NULL,
    @UpdatedBy      int            = NULL,
    @FromDate       date           = NULL,
    @ToDate         date           = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @FuneralKind tinyint = 9, @MemberRoleId int = 10;
    -- A caller of role 10 (a parishioner with sign-in) sees the entries of the members of the own family only; -1 finds nothing when the account has no member.
    DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;
    -- F4 (script 849): a member who is not the head of the family sees the own entries only; the head sees those of the live, not archived members.
    DECLARE @OwnMemberId int = CASE WHEN @OwnFamilyId > 0 THEN (SELECT TOP (1) om.Id FROM Parish.Member AS om INNER JOIN Parish.Family AS ofam ON ofam.Id = om.FamilyId WHERE om.UserId = @UserId AND om.IsDeleted = 0 AND ISNULL(ofam.HeadMemberId, 0) <> om.Id) END;
    DECLARE @OldMemberId int, @OldMemberWasActive bit, @OldAccountWasActive bit, @NewMemberWasActive bit, @NewAccountWasActive bit, @NewId int;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Funeral WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @MemberId AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.Funeral WHERE MemberId = @MemberId AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @IsAutoCode bit = 1, @Prefix nvarchar(5), @NextNumber int;
        SELECT @IsAutoCode = IsAutomaticCode, @Prefix = BereavementCodePrefix FROM Parish.ParishSetting WHERE ParishId = @ParishId;

        IF @IsAutoCode = 0 AND NULLIF(LTRIM(RTRIM(@Code)), N'') IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Funeral WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @FuneralKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @FuneralKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));

                -- A code typed while the parish used manual codes can hold the number the counter gives now: the save is refused and the number stays used.
                IF EXISTS (SELECT 1 FROM Parish.Funeral WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result;
                    RETURN;
                END
            END

            -- P31: the deceased member and the member's sign-in account become inactive; their states are kept for the restore.
            IF @MemberId IS NOT NULL
            BEGIN
                SELECT @NewMemberWasActive = m.IsActive, @NewAccountWasActive = u.IsActive
                FROM Parish.Member AS m WITH (UPDLOCK)
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                WHERE m.Id = @MemberId;

                UPDATE Parish.Member SET IsActive = 0, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @MemberId;
                UPDATE u SET u.IsActive = 0, u.UpdatedBy = @CreatedBy, u.UpdatedAt = SYSUTCDATETIME()
                FROM dbo.UserDetails AS u INNER JOIN Parish.Member AS m ON m.UserId = u.Id
                WHERE m.Id = @MemberId;
            END

            INSERT INTO Parish.Funeral (ParishId, Code, MemberId, FirstName, MiddleName, LastName, DateOfDeath, PlaceOfDeath, CauseOfDeath, SpouseName, Place, BurialDate,
                                        BurialPlace, MinisterName, BookNumber, BookPage, EntryNumber, Notations, Remarks, MemberWasActive, AccountWasActive, CreatedBy)
            VALUES (@ParishId, @Code, @MemberId, @FirstName, @MiddleName, @LastName, @DateOfDeath, @PlaceOfDeath, @CauseOfDeath, @SpouseName, @Place, @BurialDate,
                    @BurialPlace, @MinisterName, @BookNumber, @BookPage, @EntryNumber, @Notations, @Remarks, @NewMemberWasActive, @NewAccountWasActive, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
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

    IF @ActionId = 2 OR @ActionId = 3
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @OldMemberId = MemberId, @OldMemberWasActive = MemberWasActive, @OldAccountWasActive = AccountWasActive
            FROM Parish.Funeral WITH (UPDLOCK)
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            -- A delete, or a move to another person (or to no member), gives the previous person back the states the funeral took.
            IF @OldMemberId IS NOT NULL AND (@ActionId = 3 OR @MemberId IS NULL OR @MemberId <> @OldMemberId)
            BEGIN
                UPDATE Parish.Member SET IsActive = ISNULL(@OldMemberWasActive, 1), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @OldMemberId;
                UPDATE u SET u.IsActive = ISNULL(@OldAccountWasActive, u.IsActive), u.UpdatedBy = @UpdatedBy, u.UpdatedAt = SYSUTCDATETIME()
                FROM dbo.UserDetails AS u INNER JOIN Parish.Member AS m ON m.UserId = u.Id
                WHERE m.Id = @OldMemberId;
            END

            IF @ActionId = 3
            BEGIN
                UPDATE Parish.Funeral
                SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                COMMIT TRANSACTION;
                SELECT 1 AS Result;
                RETURN;
            END

            -- The new person of a moved funeral becomes inactive, the states kept as on an insert; an unchanged person keeps the stored states.
            IF @MemberId IS NOT NULL AND (@OldMemberId IS NULL OR @MemberId <> @OldMemberId)
            BEGIN
                SELECT @NewMemberWasActive = m.IsActive, @NewAccountWasActive = u.IsActive
                FROM Parish.Member AS m WITH (UPDLOCK)
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                WHERE m.Id = @MemberId;

                UPDATE Parish.Member SET IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @MemberId;
                UPDATE u SET u.IsActive = 0, u.UpdatedBy = @UpdatedBy, u.UpdatedAt = SYSUTCDATETIME()
                FROM dbo.UserDetails AS u INNER JOIN Parish.Member AS m ON m.UserId = u.Id
                WHERE m.Id = @MemberId;
            END
            ELSE IF @MemberId IS NOT NULL
                SELECT @NewMemberWasActive = @OldMemberWasActive, @NewAccountWasActive = @OldAccountWasActive;

            UPDATE Parish.Funeral
            SET MemberId = @MemberId, FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName, DateOfDeath = @DateOfDeath, PlaceOfDeath = @PlaceOfDeath,
                CauseOfDeath = @CauseOfDeath, SpouseName = @SpouseName, Place = @Place, BurialDate = @BurialDate, BurialPlace = @BurialPlace,
                MinisterName = @MinisterName, BookNumber = @BookNumber, BookPage = @BookPage, EntryNumber = @EntryNumber, Notations = @Notations, Remarks = @Remarks,
                MemberWasActive = @NewMemberWasActive, AccountWasActive = @NewAccountWasActive, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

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

    IF @ActionId = 4 OR @ActionId = 7
    BEGIN
        SELECT x.Id, x.Code, x.MemberId, m.Code AS MemberCode, f.Name AS FamilyName, x.FirstName, x.MiddleName, x.LastName, x.DateOfDeath, x.PlaceOfDeath,
               x.CauseOfDeath, x.SpouseName, x.Place, x.BurialDate, x.BurialPlace, x.MinisterName, x.BookNumber, x.BookPage, x.EntryNumber, x.Notations, x.Remarks
        FROM Parish.Funeral AS x
             LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE x.Id = @Id AND x.ParishId = @ParishId AND x.IsDeleted = 0
          AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0)));

        IF @ActionId = 7
            SELECT p.Name AS ParishName, p.AddressLine1, p.AddressLine2, p.City, st.Name AS StateName, p.ZipCode, c.Name AS CountryName, d.Name AS DioceseName,
                   NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName, p.LogoFileName,
                   u.SignatureFileName AS PastorSignatureFileName
            FROM dbo.Parish AS p
                 INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
                 LEFT JOIN dbo.State AS st ON st.Id = p.StateId
                 LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
            WHERE p.Id = @ParishId;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT x.Id
        FROM Parish.Funeral AS x
        WHERE x.ParishId = @ParishId AND x.IsDeleted = 0
          AND (@FromDate IS NULL OR x.DateOfDeath >= @FromDate)
          AND (@ToDate IS NULL OR x.DateOfDeath <= @ToDate)
          AND (@SearchPattern IS NULL OR x.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = x.MemberId AND sf.Name LIKE @SearchPattern) OR ISNULL(x.LastName, N'') + N', ' + ISNULL(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM(x.FirstName)), N''), NULLIF(LTRIM(RTRIM(x.MiddleName)), N'')), N'') LIKE @SearchPattern OR x.PlaceOfDeath LIKE @SearchPattern OR x.MinisterName LIKE @SearchPattern OR CONVERT(varchar(10), x.DateOfDeath, 101) LIKE @SearchPattern OR CONVERT(varchar(10), x.BurialDate, 101) LIKE @SearchPattern)
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = x.MemberId AND m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN x.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN x.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN x.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN x.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN x.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN x.FirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN x.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN x.MinisterName END DESC,
                 CASE WHEN @SortBy = N'burialDate' AND @SortDescending = 0 THEN x.BurialDate END ASC,
                 CASE WHEN @SortBy = N'burialDate' AND @SortDescending = 1 THEN x.BurialDate END DESC,
                 CASE WHEN @SortBy = N'deathDate' AND @SortDescending = 0 THEN x.DateOfDeath END ASC,
                 x.DateOfDeath DESC,
                 x.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT x.Id, x.Code, x.MemberId, f.Name AS FamilyName, x.FirstName, x.MiddleName, x.LastName, x.DateOfDeath, x.PlaceOfDeath, x.BurialDate, x.MinisterName
        FROM @Page AS pg
             INNER JOIN Parish.Funeral AS x ON x.Id = pg.Id
             LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Funeral AS x
        WHERE x.ParishId = @ParishId AND x.IsDeleted = 0
          AND (@FromDate IS NULL OR x.DateOfDeath >= @FromDate)
          AND (@ToDate IS NULL OR x.DateOfDeath <= @ToDate)
          AND (@SearchPattern IS NULL OR x.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = x.MemberId AND sf.Name LIKE @SearchPattern) OR ISNULL(x.LastName, N'') + N', ' + ISNULL(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM(x.FirstName)), N''), NULLIF(LTRIM(RTRIM(x.MiddleName)), N'')), N'') LIKE @SearchPattern OR x.PlaceOfDeath LIKE @SearchPattern OR x.MinisterName LIKE @SearchPattern OR CONVERT(varchar(10), x.DateOfDeath, 101) LIKE @SearchPattern OR CONVERT(varchar(10), x.BurialDate, 101) LIKE @SearchPattern)
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = x.MemberId AND m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT ISNULL(s.IsAutomaticCode, CAST(1 AS bit)) AS IsAutomaticCode, s.BereavementCodePrefix AS CodePrefix, p.Name AS ParishName,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS s ON s.ParishId = p.Id
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Funeral_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_AnointingOfTheSick_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int            = NULL,
    @RoleId         int            = NULL,
    @Id             int            = NULL,
    @Code           nvarchar(20)   = NULL,
    @MemberId       int            = NULL,
    @FirstName      nvarchar(100)  = NULL,
    @MiddleName     nvarchar(100)  = NULL,
    @LastName       nvarchar(100)  = NULL,
    @AnointingDate  date           = NULL,
    @Location       nvarchar(150)  = NULL,
    @Place          nvarchar(150)  = NULL,
    @MinisterName   nvarchar(150)  = NULL,
    @MassDate       date           = NULL,
    @BookNumber     nvarchar(20)   = NULL,
    @BookPage       nvarchar(20)   = NULL,
    @EntryNumber    nvarchar(20)   = NULL,
    @Notations      nvarchar(1000) = NULL,
    @Remarks        nvarchar(500)  = NULL,
    @CreatedBy      int            = NULL,
    @UpdatedBy      int            = NULL,
    @FromDate       date           = NULL,
    @ToDate         date           = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AnointingKind tinyint = 8, @MemberRoleId int = 10;
    -- A caller of role 10 (a parishioner with sign-in) sees the entries of the members of the own family only; -1 finds nothing when the account has no member.
    DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;
    -- F4 (script 849): a member who is not the head of the family sees the own entries only; the head sees those of the live, not archived members.
    DECLARE @OwnMemberId int = CASE WHEN @OwnFamilyId > 0 THEN (SELECT TOP (1) om.Id FROM Parish.Member AS om INNER JOIN Parish.Family AS ofam ON ofam.Id = om.FamilyId WHERE om.UserId = @UserId AND om.IsDeleted = 0 AND ISNULL(ofam.HeadMemberId, 0) <> om.Id) END;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.AnointingOfTheSick WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @MemberId AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        -- A member is anointed once per date (the legacy rule); several anointings of one member are normal.
        IF @MemberId IS NOT NULL
           AND EXISTS (SELECT 1 FROM Parish.AnointingOfTheSick WHERE MemberId = @MemberId AND AnointingDate = @AnointingDate AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @IsAutoCode bit = 1, @Prefix nvarchar(5), @NextNumber int, @NewId int;
        SELECT @IsAutoCode = IsAutomaticCode, @Prefix = AnointingCodePrefix FROM Parish.ParishSetting WHERE ParishId = @ParishId;

        IF @IsAutoCode = 0 AND NULLIF(LTRIM(RTRIM(@Code)), N'') IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.AnointingOfTheSick WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @AnointingKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @AnointingKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));

                -- A code typed while the parish used manual codes can hold the number the counter gives now: the save is refused and the number stays used.
                IF EXISTS (SELECT 1 FROM Parish.AnointingOfTheSick WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result;
                    RETURN;
                END
            END

            INSERT INTO Parish.AnointingOfTheSick (ParishId, Code, MemberId, FirstName, MiddleName, LastName, AnointingDate, Location, Place, MinisterName, MassDate,
                                                   BookNumber, BookPage, EntryNumber, Notations, Remarks, CreatedBy)
            VALUES (@ParishId, @Code, @MemberId, @FirstName, @MiddleName, @LastName, @AnointingDate, @Location, @Place, @MinisterName, @MassDate, @BookNumber,
                    @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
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
        UPDATE Parish.AnointingOfTheSick
        SET MemberId = @MemberId, FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName, AnointingDate = @AnointingDate, Location = @Location,
            Place = @Place, MinisterName = @MinisterName, MassDate = @MassDate, BookNumber = @BookNumber, BookPage = @BookPage, EntryNumber = @EntryNumber,
            Notations = @Notations, Remarks = @Remarks, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.AnointingOfTheSick
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT a.Id, a.Code, a.MemberId, m.Code AS MemberCode, f.Name AS FamilyName, a.FirstName, a.MiddleName, a.LastName, a.AnointingDate, a.Location, a.Place,
               a.MinisterName, a.MassDate, a.BookNumber, a.BookPage, a.EntryNumber, a.Notations, a.Remarks
        FROM Parish.AnointingOfTheSick AS a
             LEFT JOIN Parish.Member AS m ON m.Id = a.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE a.Id = @Id AND a.ParishId = @ParishId AND a.IsDeleted = 0
          AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0)));
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT a.Id
        FROM Parish.AnointingOfTheSick AS a
        WHERE a.ParishId = @ParishId AND a.IsDeleted = 0
          AND (@FromDate IS NULL OR a.AnointingDate >= @FromDate)
          AND (@ToDate IS NULL OR a.AnointingDate <= @ToDate)
          AND (@SearchPattern IS NULL OR a.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = a.MemberId AND sf.Name LIKE @SearchPattern) OR ISNULL(a.LastName, N'') + N', ' + ISNULL(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM(a.FirstName)), N''), NULLIF(LTRIM(RTRIM(a.MiddleName)), N'')), N'') LIKE @SearchPattern OR a.Location LIKE @SearchPattern OR a.Place LIKE @SearchPattern OR a.MinisterName LIKE @SearchPattern OR CONVERT(varchar(10), a.AnointingDate, 101) LIKE @SearchPattern OR CONVERT(varchar(10), a.MassDate, 101) LIKE @SearchPattern)
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = a.MemberId AND m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN a.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN a.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN a.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN a.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN a.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN a.FirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN a.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN a.MinisterName END DESC,
                 CASE WHEN @SortBy = N'anointingDate' AND @SortDescending = 0 THEN a.AnointingDate END ASC,
                 a.AnointingDate DESC,
                 a.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT a.Id, a.Code, a.MemberId, f.Name AS FamilyName, a.FirstName, a.MiddleName, a.LastName, a.AnointingDate, a.Location, a.Place, a.MassDate, a.MinisterName
        FROM @Page AS pg
             INNER JOIN Parish.AnointingOfTheSick AS a ON a.Id = pg.Id
             LEFT JOIN Parish.Member AS m ON m.Id = a.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.AnointingOfTheSick AS a
        WHERE a.ParishId = @ParishId AND a.IsDeleted = 0
          AND (@FromDate IS NULL OR a.AnointingDate >= @FromDate)
          AND (@ToDate IS NULL OR a.AnointingDate <= @ToDate)
          AND (@SearchPattern IS NULL OR a.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = a.MemberId AND sf.Name LIKE @SearchPattern) OR ISNULL(a.LastName, N'') + N', ' + ISNULL(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM(a.FirstName)), N''), NULLIF(LTRIM(RTRIM(a.MiddleName)), N'')), N'') LIKE @SearchPattern OR a.Location LIKE @SearchPattern OR a.Place LIKE @SearchPattern OR a.MinisterName LIKE @SearchPattern OR CONVERT(varchar(10), a.AnointingDate, 101) LIKE @SearchPattern OR CONVERT(varchar(10), a.MassDate, 101) LIKE @SearchPattern)
          AND (@OwnFamilyId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.Id = a.MemberId AND m.FamilyId = @OwnFamilyId AND (m.Id = @OwnMemberId OR (@OwnMemberId IS NULL AND m.IsArchived = 0))))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT ISNULL(s.IsAutomaticCode, CAST(1 AS bit)) AS IsAutomaticCode, s.AnointingCodePrefix AS CodePrefix, p.Name AS ParishName,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS s ON s.ParishId = p.Id
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_AnointingOfTheSick_Manage: unknown @ActionId.', 1;
END
GO
