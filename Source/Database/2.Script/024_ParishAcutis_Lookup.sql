-- ParishAcutis.usp_Lookup_Manage: the country and state lists of the Acutis forms (Doc/Migration/ParishAcutis/MAPPING.md row 1.6). Replaces the
-- legacy [dbo].[GetCountryDetails] and [dbo].[GetStateDetailsById]; they read the shared reference tables dbo.Country and dbo.State (script 002),
-- which cover every country the legacy list had and all the states of the United States and Canada (the legacy states table covered two countries too).
-- Both are small, bounded lists (about 230 countries, at most 60 states of one country) and are returned whole, not paged.
-- @ActionId, in ascending order with no gaps:
--   1 = countries (DefaultNumber.One)        the active countries ordered by name: CountryId, CountryName, CountryCode, HasStates (the country has
--                                            active states, so the form must ask for one)
--   2 = states of a country (DefaultNumber.Two)  the active states of @CountryId ordered by name: StateId, StateName, StateCode (empty for a country
--                                            without states or an unknown country). The three "Armed Forces" entries (IsState = 0) are included: they
--                                            are valid address states in the United States, which the legacy list hid.
-- Depends on: 002_dbo_Reference.sql. Safe to run more than once. Run against the CatholicConnect database.
-- Indexes: UX_Country_Name (order by name), IX_State_CountryId (states of one country, INCLUDE Name, Code).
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
        ORDER BY c.Name, c.Id;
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
