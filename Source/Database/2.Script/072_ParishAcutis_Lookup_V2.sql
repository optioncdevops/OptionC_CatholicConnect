-- ParishAcutis.usp_Lookup_Manage version 2 (audit of 2026-11-12, MAPPING row 1.6): the country list puts the United States (dbo.Country.Id = 1) first and the other
-- countries after it by name, as the legacy [dbo].[GetCountryDetails] did, so the forms open on the country most users pick. ActionId 1 returns the same columns as before
-- (CountryId, CountryName, CountryCode, HasStates); ActionId 2 (states of a country, the three "Armed Forces" entries included) is the text of script 024 unchanged;
-- script 024 describes both actions. The first sort key is a constant comparison of the key column, so UX_Country_Name still orders the rest (a 232-row list, bounded).
-- @ActionId, in ascending order with no gaps: 1 = countries (DefaultNumber.One), 2 = states of a country (DefaultNumber.Two).
-- Depends on: 024_ParishAcutis_Lookup.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
CREATE OR ALTER PROCEDURE ParishAcutis.usp_Lookup_Manage
    @ActionId  int,
    @CountryId int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId = 1        -- countries
    BEGIN
        SELECT c.Id AS CountryId, c.Name AS CountryName, c.Code AS CountryCode,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY CASE WHEN c.Id = 1 THEN 0 ELSE 1 END, c.Name, c.Id;
    END
    ELSE IF @ActionId = 2   -- states of a country
    BEGIN
        SELECT s.Id AS StateId, s.Name AS StateName, s.Code AS StateCode
        FROM dbo.State AS s
        WHERE s.CountryId = @CountryId AND s.IsActive = 1
        ORDER BY s.Name, s.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
