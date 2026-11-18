-- Corrections of the shared country and state reference lists (script 002), found by the Event staff-app review of 2026-11-18. Common to all services (dbo).
-- Run against any database that holds dbo.Country and dbo.State (applied to optionccom_ed 2026-11-18). Safe to run more than once: every statement tests the old value.
--
-- Codes (ISO 3166-1 alpha-2):
--   United Arab Emirates       UE -> AE   (UE is not an ISO code)
--   East Timor                 TP -> TL   (TP was withdrawn in 2002)
--   St. Maartens               NULL -> SX (the row had no code)
-- Names (truncated or misspelled in the legacy list; the ids and codes stay):
--   418 United States Minor Outly      -> United States Minor Outlying Islands
--   392 South Georgia and Sandwich     -> South Georgia and the South Sandwich Islands
--   432 Czeck Republic                 -> Czech Republic
--   366 Pitcarin                       -> Pitcairn
-- India (id 12) had no state: the 28 states and 8 union territories are added with their ISO 3166-2 codes without the "IN-" prefix (as the other countries are stored).
--   Because India now has states, a form that asks for the state of the chosen country (the Event organization profile) now requires one for India.
-- Not changed (reported to the owner): the obsolete codes UK (England), YU (Yugoslavia), ZR (Zaire) and AN (Netherland Antilles), the countries missing from the list.
-- A new state takes the next free id (the table has no identity column); a state is found by its country and code, so a second run adds nothing.
-- Depends on: 002_dbo_Reference.sql. Never re-run 002 after this script: its MERGE would put the old texts back.
GO

UPDATE dbo.Country SET Code = N'AE' WHERE Name = N'United Arab Emirates' AND Code = N'UE';
UPDATE dbo.Country SET Code = N'TL' WHERE Name = N'East Timor' AND Code = N'TP';
UPDATE dbo.Country SET Code = N'SX' WHERE Name = N'St. Maartens' AND Code IS NULL;
UPDATE dbo.Country SET Name = N'United States Minor Outlying Islands' WHERE Name = N'United States Minor Outly'
    AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Name = N'United States Minor Outlying Islands');
UPDATE dbo.Country SET Name = N'South Georgia and the South Sandwich Islands' WHERE Name = N'South Georgia and Sandwich'
    AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Name = N'South Georgia and the South Sandwich Islands');
UPDATE dbo.Country SET Name = N'Czech Republic' WHERE Name = N'Czeck Republic'
    AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Name = N'Czech Republic');
UPDATE dbo.Country SET Name = N'Pitcairn' WHERE Name = N'Pitcarin'
    AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Name = N'Pitcairn');
GO

DECLARE @India int = (SELECT Id FROM dbo.Country WHERE Name = N'India' AND Code = N'IN');

IF @India IS NOT NULL
BEGIN
    DECLARE @NextId int = ISNULL((SELECT MAX(Id) FROM dbo.State), 0);

    INSERT INTO dbo.State (Id, CountryId, Code, Name, IsState)
    SELECT @NextId + ROW_NUMBER() OVER (ORDER BY v.IsState DESC, v.Name), @India, v.Code, v.Name, v.IsState
    FROM (VALUES
        (N'AP', N'Andhra Pradesh', 1), (N'AR', N'Arunachal Pradesh', 1), (N'AS', N'Assam', 1), (N'BR', N'Bihar', 1), (N'CG', N'Chhattisgarh', 1),
        (N'GA', N'Goa', 1), (N'GJ', N'Gujarat', 1), (N'HR', N'Haryana', 1), (N'HP', N'Himachal Pradesh', 1), (N'JH', N'Jharkhand', 1),
        (N'KA', N'Karnataka', 1), (N'KL', N'Kerala', 1), (N'MP', N'Madhya Pradesh', 1), (N'MH', N'Maharashtra', 1), (N'MN', N'Manipur', 1),
        (N'ML', N'Meghalaya', 1), (N'MZ', N'Mizoram', 1), (N'NL', N'Nagaland', 1), (N'OD', N'Odisha', 1), (N'PB', N'Punjab', 1),
        (N'RJ', N'Rajasthan', 1), (N'SK', N'Sikkim', 1), (N'TN', N'Tamil Nadu', 1), (N'TS', N'Telangana', 1), (N'TR', N'Tripura', 1),
        (N'UP', N'Uttar Pradesh', 1), (N'UK', N'Uttarakhand', 1), (N'WB', N'West Bengal', 1),
        (N'AN', N'Andaman and Nicobar Islands', 0), (N'CH', N'Chandigarh', 0), (N'DH', N'Dadra and Nagar Haveli and Daman and Diu', 0), (N'DL', N'Delhi', 0),
        (N'JK', N'Jammu and Kashmir', 0), (N'LA', N'Ladakh', 0), (N'LD', N'Lakshadweep', 0), (N'PY', N'Puducherry', 0)
    ) AS v (Code, Name, IsState)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = @India AND s.Code = v.Code);
END
GO
