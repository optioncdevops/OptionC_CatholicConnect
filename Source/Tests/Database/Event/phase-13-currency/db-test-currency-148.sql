-- Check of script 148 (currency of an event and default currency of an organisation) on optionccom_ed. Read only: it changes nothing.
-- Run with sqlcmd -C -I -b -d optionccom_ed -i db-test-currency-148.sql ; every Ok column must be 1.
SET NOCOUNT ON;
SELECT CAST(CASE WHEN COUNT(*) >= 30 AND SUM(CASE WHEN Code = 'USD' AND IsActive = 1 THEN 1 ELSE 0 END) = 1 THEN 1 ELSE 0 END AS int) AS CurrenciesSeededOk FROM Event.Currency;
SELECT CAST(CASE WHEN COL_LENGTH(N'Event.OrganizationProfile', N'CurrencyCode') IS NOT NULL THEN 1 ELSE 0 END AS int) AS ProfileColumnOk;
-- An organisation with no profile and no country match starts with USD.
SELECT CAST(CASE WHEN Event.fn_OrganizationCurrency(-1) = 'USD' THEN 1 ELSE 0 END AS int) AS UnknownOrganisationUsdOk;
-- An organisation of India (dbo.Organizations.OrgCountry) starts with INR when it has no saved choice.
SELECT TOP (1) o.OrganizationId, Event.fn_OrganizationCurrency(o.OrganizationId) AS Default_, CAST(CASE WHEN Event.fn_OrganizationCurrency(o.OrganizationId) = 'INR' THEN 1 ELSE 0 END AS int) AS IndiaInrOk
FROM dbo.Organizations AS o
WHERE o.OrgCountry = 'India' AND NOT EXISTS (SELECT 1 FROM Event.OrganizationProfile AS p WHERE p.OrgId = o.OrganizationId);
-- The options of the event form end with the currencies and the default (two more result sets after the time zones).
-- Event.usp_Event_Manage @ActionId = 9 returns seven result sets; the sixth holds the active currencies, the seventh one row DefaultCurrencyCode.
-- Event update (ActionId 2): an unknown currency gives Result -10; a currency change on an event with donations, pledges or bookings gives -11; an unchanged or omitted currency saves.
-- The update cases were run once by hand inside a transaction that was rolled back (event 203481: omitted and same currency 1, XXX -10, EUR -11); they need a real event, so they are not repeated here.
