-- The sacramental reports of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md row 13.17, phase 13 step D, decisions P74 and P78). Replaces the legacy
-- report reads: the Baptism report called the Diocese portal's [Report/GetBaptismReport] -> [Diocese].[FetchBaptismDetails] with the diocese and a parish
-- select sent by the browser (every parish of the diocese was readable), [Parish].[GetEucharistDetailsReport] and [Parish].[GetConfirmationDetailsReport]
-- (both filtered on the member's current parish, not the parish of the entry, and the confirmation joined the baptism rows, which could duplicate an entry),
-- and the Matrimony and Burial reports, which only reused the register list calls (one page of the register, no range). All were called by anonymous
-- controllers. The register lists of phase 5 (usp_{Baptism,Eucharist,Confirmation,Matrimony,Funeral}_Manage 5) answer the grid columns only; a report also needs
-- the parents, the place, the register book reference and, for the matrimony, the witnesses, so the reports read the five tables here.
--
-- Parish.usp_Report_Sacrament: @ActionId, in ascending order with no gaps; @ParishId is the token's; the live entries (IsDeleted = 0) of the parish whose date
--   lies in @FromDate .. @ToDate (each optional, the service sends both); search: the prefix of the last name, the first name or the code (matrimony: of the
--   groom's or the bride's names); default sort: the date of the entry, oldest first (the order of the register book), then the code; one page, then the
--   total count. Every action answers the code, the place, the minister and the book number, page and entry number, plus:
--   1 = baptism report (DefaultNumber.One)        the family, "Last, First Middle", the Christian name, the parents, the godparents, the date of birth and the
--                                                 baptism date; sort code, name, baptismDate, ministerName
--   2 = eucharist report (Two)                    the family, the person, the parents, the first holy communion date and the first reconciliation date;
--                                                 sort code, name, eucharistDate, ministerName
--   3 = confirmation report (Three)               the family, the person, the confirmation name, the parents, the sponsor and the date; sort code, name,
--                                                 confirmationDate, ministerName
--   4 = matrimony report (Four)                   the groom and the bride ("Last, First Middle"), their parents, the marriage date and the two witnesses; sort code,
--                                                 groomName, brideName, marriageDate, ministerName
--   5 = funeral report (Five)                     the family, the deceased, the date, place and cause of death, the spouse, the burial date and place; the range is
--                                                 on the date of death; sort code, name, dateOfDeath, burialDate, ministerName
--   The family is the member's family when the entry names a member (a non-member entry has none, decision P30).
--
-- Depends on: 064_Parish_People.sql, 065_Parish_Family.sql, 076_Parish_Baptism.sql, 077_Parish_EucharistConfirmation.sql, 078_Parish_Matrimony.sql,
--   079_Parish_AnointingFuneral.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes relied on (no new index): IX_Baptism_List, IX_Eucharist_List, IX_Confirmation_List, IX_Matrimony_List, IX_Funeral_List (ParishId, the date DESC,
--   Id DESC, filtered on the live rows: the range is one seek, the page ids are read from the index and only the page is looked up), IX_*_Name for the search.
-- Row checks (2026-11-16, check_108 on the development database, rolled back): the baptisms of a year (a member with the family and the book reference, a
--   non-member without a family; a deleted entry, one outside the range and one of another parish left out), newest first, the search; one entry of each
--   other register with its own columns; the bride search of the matrimony; a funeral outside the range; another parish sees its own entry only; an unknown
--   action raises 50001.
-- Plan check (2026-11-16, development database, 100,000 baptisms and 100,000 marriages of one parish over fifty years, inserted and rolled back): one year
--   page 1 30 + 30 reads (295 ms, of which 283 ms the compile of OPTION (RECOMPILE)); fifty years page 1 1,739 + 1,739 reads (158 ms); fifty years by name,
--   the last page 293 ms; one year at the export size (2,192 rows) 65 ms; a prefix search over fifty years 851 + 851 reads (612 ms); the marriages of a year
--   281 ms and a bride search over fifty years 909 ms. A parish records a few dozen entries a year, so this is far above real volume.

CREATE OR ALTER PROCEDURE Parish.usp_Report_Sacrament
    @ActionId       int,
    @ParishId       int,
    @FromDate       date          = NULL,
    @ToDate         date          = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

    IF @ActionId = 1
    BEGIN
        INSERT INTO @Page (Id)
        SELECT b.Id
        FROM Parish.Baptism AS b
        WHERE b.ParishId = @ParishId AND b.IsDeleted = 0
          AND (@FromDate IS NULL OR b.BaptismDate >= @FromDate)
          AND (@ToDate IS NULL OR b.BaptismDate <= @ToDate)
          AND (@Search IS NULL OR b.LastName LIKE @Search + N'%' OR b.FirstName LIKE @Search + N'%' OR b.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN b.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN b.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN b.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN b.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN b.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN b.FirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN b.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN b.MinisterName END DESC,
                 CASE WHEN @SortBy = N'baptismDate' AND @SortDescending = 1 THEN b.BaptismDate END DESC,
                 b.BaptismDate ASC,
                 b.Code ASC,
                 b.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT b.Id, b.Code, f.Name AS FamilyName, b.LastName + N', ' + b.FirstName + ISNULL(N' ' + b.MiddleName, N'') AS PersonName, b.BaptismName,
               b.FatherName, b.MotherName, b.GodfatherName, b.GodmotherName, b.DateOfBirth, b.BaptismDate, b.Place, b.MinisterName, b.BookNumber, b.BookPage,
               b.EntryNumber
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
          AND (@Search IS NULL OR b.LastName LIKE @Search + N'%' OR b.FirstName LIKE @Search + N'%' OR b.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        INSERT INTO @Page (Id)
        SELECT e.Id
        FROM Parish.Eucharist AS e
        WHERE e.ParishId = @ParishId AND e.IsDeleted = 0
          AND (@FromDate IS NULL OR e.EucharistDate >= @FromDate)
          AND (@ToDate IS NULL OR e.EucharistDate <= @ToDate)
          AND (@Search IS NULL OR e.LastName LIKE @Search + N'%' OR e.FirstName LIKE @Search + N'%' OR e.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN e.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN e.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN e.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN e.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN e.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN e.FirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN e.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN e.MinisterName END DESC,
                 CASE WHEN @SortBy = N'eucharistDate' AND @SortDescending = 1 THEN e.EucharistDate END DESC,
                 e.EucharistDate ASC,
                 e.Code ASC,
                 e.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT e.Id, e.Code, f.Name AS FamilyName, e.LastName + N', ' + e.FirstName + ISNULL(N' ' + e.MiddleName, N'') AS PersonName, e.FatherName, e.MotherName,
               e.EucharistDate, e.ReconciliationDate, e.Place, e.MinisterName, e.BookNumber, e.BookPage, e.EntryNumber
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
          AND (@Search IS NULL OR e.LastName LIKE @Search + N'%' OR e.FirstName LIKE @Search + N'%' OR e.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        INSERT INTO @Page (Id)
        SELECT c.Id
        FROM Parish.Confirmation AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0
          AND (@FromDate IS NULL OR c.ConfirmationDate >= @FromDate)
          AND (@ToDate IS NULL OR c.ConfirmationDate <= @ToDate)
          AND (@Search IS NULL OR c.LastName LIKE @Search + N'%' OR c.FirstName LIKE @Search + N'%' OR c.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN c.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN c.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN c.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN c.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN c.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN c.FirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN c.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN c.MinisterName END DESC,
                 CASE WHEN @SortBy = N'confirmationDate' AND @SortDescending = 1 THEN c.ConfirmationDate END DESC,
                 c.ConfirmationDate ASC,
                 c.Code ASC,
                 c.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT c.Id, c.Code, f.Name AS FamilyName, c.LastName + N', ' + c.FirstName + ISNULL(N' ' + c.MiddleName, N'') AS PersonName, c.ConfirmationName,
               c.FatherName, c.MotherName, c.SponsorName, c.ConfirmationDate, c.Place, c.MinisterName, c.BookNumber, c.BookPage, c.EntryNumber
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
          AND (@Search IS NULL OR c.LastName LIKE @Search + N'%' OR c.FirstName LIKE @Search + N'%' OR c.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        INSERT INTO @Page (Id)
        SELECT x.Id
        FROM Parish.Matrimony AS x
        WHERE x.ParishId = @ParishId AND x.IsDeleted = 0
          AND (@FromDate IS NULL OR x.MarriageDate >= @FromDate)
          AND (@ToDate IS NULL OR x.MarriageDate <= @ToDate)
          AND (@Search IS NULL OR x.GroomLastName LIKE @Search + N'%' OR x.GroomFirstName LIKE @Search + N'%' OR x.BrideLastName LIKE @Search + N'%'
               OR x.BrideFirstName LIKE @Search + N'%' OR x.Code LIKE @Search + N'%')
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
                 CASE WHEN @SortBy = N'marriageDate' AND @SortDescending = 1 THEN x.MarriageDate END DESC,
                 x.MarriageDate ASC,
                 x.Code ASC,
                 x.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT x.Id, x.Code, x.GroomLastName + N', ' + x.GroomFirstName + ISNULL(N' ' + x.GroomMiddleName, N'') AS GroomName, x.GroomFatherName, x.GroomMotherName,
               x.BrideLastName + N', ' + x.BrideFirstName + ISNULL(N' ' + x.BrideMiddleName, N'') AS BrideName, x.BrideFatherName, x.BrideMotherName,
               x.MarriageDate, x.FirstWitnessName, x.SecondWitnessName, x.Place, x.MinisterName, x.BookNumber, x.BookPage, x.EntryNumber
        FROM @Page AS pg
             INNER JOIN Parish.Matrimony AS x ON x.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Matrimony AS x
        WHERE x.ParishId = @ParishId AND x.IsDeleted = 0
          AND (@FromDate IS NULL OR x.MarriageDate >= @FromDate)
          AND (@ToDate IS NULL OR x.MarriageDate <= @ToDate)
          AND (@Search IS NULL OR x.GroomLastName LIKE @Search + N'%' OR x.GroomFirstName LIKE @Search + N'%' OR x.BrideLastName LIKE @Search + N'%'
               OR x.BrideFirstName LIKE @Search + N'%' OR x.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        INSERT INTO @Page (Id)
        SELECT d.Id
        FROM Parish.Funeral AS d
        WHERE d.ParishId = @ParishId AND d.IsDeleted = 0
          AND (@FromDate IS NULL OR d.DateOfDeath >= @FromDate)
          AND (@ToDate IS NULL OR d.DateOfDeath <= @ToDate)
          AND (@Search IS NULL OR d.LastName LIKE @Search + N'%' OR d.FirstName LIKE @Search + N'%' OR d.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN d.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN d.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN d.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN d.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN d.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN d.FirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN d.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN d.MinisterName END DESC,
                 CASE WHEN @SortBy = N'burialDate' AND @SortDescending = 0 THEN d.BurialDate END ASC,
                 CASE WHEN @SortBy = N'burialDate' AND @SortDescending = 1 THEN d.BurialDate END DESC,
                 CASE WHEN @SortBy = N'dateOfDeath' AND @SortDescending = 1 THEN d.DateOfDeath END DESC,
                 d.DateOfDeath ASC,
                 d.Code ASC,
                 d.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT d.Id, d.Code, f.Name AS FamilyName, d.LastName + N', ' + d.FirstName + ISNULL(N' ' + d.MiddleName, N'') AS PersonName, d.DateOfDeath, d.PlaceOfDeath,
               d.CauseOfDeath, d.SpouseName, d.BurialDate, d.BurialPlace, d.Place, d.MinisterName, d.BookNumber, d.BookPage, d.EntryNumber
        FROM @Page AS pg
             INNER JOIN Parish.Funeral AS d ON d.Id = pg.Id
             LEFT JOIN Parish.Member AS m ON m.Id = d.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Funeral AS d
        WHERE d.ParishId = @ParishId AND d.IsDeleted = 0
          AND (@FromDate IS NULL OR d.DateOfDeath >= @FromDate)
          AND (@ToDate IS NULL OR d.DateOfDeath <= @ToDate)
          AND (@Search IS NULL OR d.LastName LIKE @Search + N'%' OR d.FirstName LIKE @Search + N'%' OR d.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Report_Sacrament: unknown @ActionId.', 1;
END
GO
