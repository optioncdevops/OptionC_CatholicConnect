-- The audit report of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md row 12.3, phase 12 step C, decision P72). Replaces the legacy
-- [Parish].[GetParishAuditRepotYearly] (anonymous controller, the parish id from the browser, a recursive CTE of years that fails beyond 100 years, YEAR() on
-- the column in every predicate, the sacraments counted by the date the record was typed).
--
-- Index
--   IX_Family_RegisteredOn         Parish.Family (ParishId, RegisteredOn) of the live families: the family count per year (the sacrament registers already have
--                                  IX_Baptism_List, IX_Confirmation_List and IX_Matrimony_List on (ParishId, the sacrament date DESC, Id DESC) of the live rows).
--
-- Parish.usp_AuditReport_Yearly (@ParishId the token's, @FromYear, @ToYear, @Category): one row per year from @FromYear to @ToYear (at most 50 years,
--   from 1800 to 2200; a wrong range answers no row) with the number of live families registered (RegisteredOn), baptisms (BaptismDate), confirmations
--   (ConfirmationDate) and matrimonies (MarriageDate) of the parish in that year. @Category 0 counts all four, 1 families, 2 baptisms, 3 confirmations,
--   4 matrimonies; a category not asked is NULL. The years come from a small numbers table, the counts from one date-range seek per register.
-- Depends on: 064_Parish_People.sql, 076_Parish_Baptism.sql, 077_Parish_EucharistConfirmation.sql, 078_Parish_Matrimony.sql. Safe to run more than once.
-- Run with sqlcmd -I.
-- Plan check (2026-11-14, 100,000 families, baptisms, confirmations and matrimonies of one parish over 50 years inserted and rolled back, check_104):
--   all categories over 50 years: index range seeks of 214 (Family), 873 (Baptism), 797 (Confirmation) and 899 (Matrimony) reads, about 80 ms per count
--   (2.4 s with the first compile of the four statements); baptisms over 5 years 83 reads (10 ms).
-- Row checks (check_104): the four counts of each year, live rows of the parish only, by the sacrament date, the year bounds; one category with the others
--   NULL and a year without rows 0; a reversed range, 51 years and an unknown category answer no row; 50 years answer 50 rows.

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.Family') AND name = N'IX_Family_RegisteredOn')
    CREATE INDEX IX_Family_RegisteredOn ON Parish.Family (ParishId, RegisteredOn) WHERE IsDeleted = 0;
GO

CREATE OR ALTER PROCEDURE Parish.usp_AuditReport_Yearly
    @ParishId int,
    @FromYear int,
    @ToYear   int,
    @Category int = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @MaxYears int = 50, @AllCategories int = 0, @Families int = 1, @Baptisms int = 2, @Confirmations int = 3, @Matrimonies int = 4;

    -- Every result set is answered: a wrong range or category gives an empty one.
    DECLARE @Valid bit = CASE WHEN @FromYear BETWEEN 1800 AND 2200 AND @ToYear BETWEEN @FromYear AND 2200 AND @ToYear - @FromYear < @MaxYears
                                   AND @Category BETWEEN @AllCategories AND @Matrimonies THEN 1 ELSE 0 END;
    DECLARE @From date = CASE WHEN @Valid = 1 THEN DATEFROMPARTS(@FromYear, 1, 1) END;
    DECLARE @To date = CASE WHEN @Valid = 1 THEN DATEFROMPARTS(@ToYear + 1, 1, 1) END;

    DECLARE @Years TABLE ([Year] int PRIMARY KEY);
    INSERT INTO @Years ([Year])
    SELECT TOP (CASE WHEN @Valid = 1 THEN @ToYear - @FromYear + 1 ELSE 0 END) @FromYear + ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1
    FROM (VALUES (0), (0), (0), (0), (0), (0), (0), (0)) AS a (n)
         CROSS JOIN (VALUES (0), (0), (0), (0), (0), (0), (0), (0)) AS b (n);

    DECLARE @FamilyCounts TABLE ([Year] int PRIMARY KEY, Total int NOT NULL);
    DECLARE @BaptismCounts TABLE ([Year] int PRIMARY KEY, Total int NOT NULL);
    DECLARE @ConfirmationCounts TABLE ([Year] int PRIMARY KEY, Total int NOT NULL);
    DECLARE @MatrimonyCounts TABLE ([Year] int PRIMARY KEY, Total int NOT NULL);

    IF @Valid = 1 AND @Category IN (@AllCategories, @Families)
        INSERT INTO @FamilyCounts ([Year], Total)
        SELECT YEAR(f.RegisteredOn), COUNT(1)
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND f.RegisteredOn >= @From AND f.RegisteredOn < @To
        GROUP BY YEAR(f.RegisteredOn);

    IF @Valid = 1 AND @Category IN (@AllCategories, @Baptisms)
        INSERT INTO @BaptismCounts ([Year], Total)
        SELECT YEAR(b.BaptismDate), COUNT(1)
        FROM Parish.Baptism AS b
        WHERE b.ParishId = @ParishId AND b.IsDeleted = 0 AND b.BaptismDate >= @From AND b.BaptismDate < @To
        GROUP BY YEAR(b.BaptismDate);

    IF @Valid = 1 AND @Category IN (@AllCategories, @Confirmations)
        INSERT INTO @ConfirmationCounts ([Year], Total)
        SELECT YEAR(c.ConfirmationDate), COUNT(1)
        FROM Parish.Confirmation AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 AND c.ConfirmationDate >= @From AND c.ConfirmationDate < @To
        GROUP BY YEAR(c.ConfirmationDate);

    IF @Valid = 1 AND @Category IN (@AllCategories, @Matrimonies)
        INSERT INTO @MatrimonyCounts ([Year], Total)
        SELECT YEAR(m.MarriageDate), COUNT(1)
        FROM Parish.Matrimony AS m
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.MarriageDate >= @From AND m.MarriageDate < @To
        GROUP BY YEAR(m.MarriageDate);

    SELECT y.[Year],
           CASE WHEN @Category IN (@AllCategories, @Families) THEN COALESCE(f.Total, 0) END AS Families,
           CASE WHEN @Category IN (@AllCategories, @Baptisms) THEN COALESCE(b.Total, 0) END AS Baptisms,
           CASE WHEN @Category IN (@AllCategories, @Confirmations) THEN COALESCE(c.Total, 0) END AS Confirmations,
           CASE WHEN @Category IN (@AllCategories, @Matrimonies) THEN COALESCE(m.Total, 0) END AS Matrimonies
    FROM @Years AS y
         LEFT JOIN @FamilyCounts AS f ON f.[Year] = y.[Year]
         LEFT JOIN @BaptismCounts AS b ON b.[Year] = y.[Year]
         LEFT JOIN @ConfirmationCounts AS c ON c.[Year] = y.[Year]
         LEFT JOIN @MatrimonyCounts AS m ON m.[Year] = y.[Year]
    ORDER BY y.[Year];
END
GO
