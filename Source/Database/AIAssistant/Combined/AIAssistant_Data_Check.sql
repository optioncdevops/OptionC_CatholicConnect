-- ======================================================================================================================================================
-- AIAssistant DATA CHECK (read only: it changes nothing). Run it on the database to see what the AI chat has: knowledge, FAQ, keys, models, customers.
--   sqlcmd -S <server> -d <database> -U <login> -C -I -b -f 65001 -W -i AIAssistant_Data_Check.sql      (or run it in SSMS and read each result grid)
-- It holds no secret: a key is shown by its label and its last characters only, as the AI Keys page does.
-- ======================================================================================================================================================
SET NOCOUNT ON;
SELECT @@SERVERNAME AS RunningOnServer, DB_NAME() AS RunningOnDatabase, CASE WHEN OBJECT_ID(N'AIAssistant.FaqEntry', N'U') IS NULL THEN 'NO AIAssistant SCHEMA HERE: select the database the AI service uses' ELSE 'AIAssistant schema found' END AS Status_;
IF OBJECT_ID(N'AIAssistant.FaqEntry', N'U') IS NULL
BEGIN
    RAISERROR (N'This is not the AI database: select the database the AI service uses and run the check again.', 16, 1);
    SET NOEXEC ON;
END

-- 1. the knowledge catalog: one row per portal (the chat answers only from a Published version)
SELECT '1 knowledge' AS Part, p.Code AS Portal,
       ISNULL((SELECT TOP (1) CONCAT('v', v.VersionNumber, ', ', v.PageCount, ' pages, published ', CONVERT(varchar(16), v.PublishedAt, 120)) FROM AIAssistant.KnowledgeVersion AS v WHERE v.PortalCode = p.Code AND v.Status = 2), 'NOT PUBLISHED') AS Published,
       (SELECT COUNT(1) FROM AIAssistant.KnowledgeVersion AS v WHERE v.PortalCode = p.Code AND v.Status = 1) AS OpenDrafts
FROM AIAssistant.KnowledgePortal AS p WHERE p.Code IN ('diocese', 'parish') ORDER BY p.Code;

-- 2. the FAQ: entries by portal, language and status (1 Draft, 2 Active, 3 Needs Review, 4 Retired); Active is what the chat answers from; CreatedBy -1 = written by the setup script
SELECT '2 faq' AS Part, e.PortalCode AS Portal, e.Language, e.Status, COUNT(1) AS Entries, SUM(CASE WHEN e.CreatedBy = -1 THEN 1 ELSE 0 END) AS MadeBySetupScript
FROM AIAssistant.FaqEntry AS e GROUP BY e.PortalCode, e.Language, e.Status ORDER BY e.PortalCode, e.Language, e.Status;
SELECT '2 faq total' AS Part, COUNT(1) AS Entries, (SELECT COUNT(1) FROM AIAssistant.FaqPhrase) AS Phrases FROM AIAssistant.FaqEntry;

-- 3. the organizations whose NAME is also a word of the published page texts: the setup script does not write a FAQ entry that holds an organization name as a whole word (a safety rule), so such a name
--    removes every entry that uses that word. The list is the 40 names that match the most published pages; an empty list means this is not the reason.
SELECT TOP (40) '3 names that block FAQ' AS Part, n.Name, COUNT(1) AS PublishedPagesThatUseIt
FROM (SELECT DISTINCT LOWER(x.Name) AS Name FROM (SELECT d.Name FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 UNION SELECT p.Name FROM dbo.Parish AS p WHERE p.IsDeleted = 0
           UNION SELECT c.Name FROM dbo.Congregation AS c WHERE c.IsDeleted = 0 UNION SELECT cp.Name FROM dbo.CongregationProvince AS cp WHERE cp.IsDeleted = 0
           UNION SELECT s.Name FROM Seminary.Seminary AS s WHERE s.IsDeleted = 0) AS x WHERE LEN(x.Name) >= 4 AND x.Name NOT LIKE '%[%_[]%') AS n
INNER JOIN (SELECT LOWER(N' ' + pg.TitleEn + N' ' + ISNULL(pg.PurposeEn, N'') + N' ') AS Txt FROM AIAssistant.KnowledgePage AS pg INNER JOIN AIAssistant.KnowledgeVersion AS v ON v.Id = pg.VersionId AND v.Status = 2) AS t
        ON t.Txt LIKE N'%[^a-z0-9]' + n.Name + N'[^a-z0-9]%'
GROUP BY n.Name ORDER BY COUNT(1) DESC;

-- 4. the keys (no secret): Source 1 = platform key (can be linked to every customer), Source 2 = a key of ONE customer (AccountId); Status 1 Active, 2 Invalid, 3 Disabled; Models = the models the key was bought for (0 = every model of the provider)
SELECT '4 keys' AS Part, k.Id, CASE k.Source WHEN 1 THEN 'platform' ELSE 'customer' END AS KeyKind, k.Label, pr.Name AS Provider, k.Status, k.Last4,
       ISNULL(ISNULL(ap.Name, ad.Name), '(shared)') AS Customer, (SELECT COUNT(1) FROM AIAssistant.ApiCredentialModel AS cm WHERE cm.CredentialId = k.Id) AS Models,
       (SELECT COUNT(1) FROM AIAssistant.TenantAiAccountKey AS l WHERE l.CredentialId = k.Id AND l.IsActive = 1) AS LinkedCustomers
FROM AIAssistant.ApiCredential AS k
INNER JOIN AIAssistant.Provider AS pr ON pr.Id = k.ProviderId
LEFT JOIN AIAssistant.TenantAiAccount AS a ON a.Id = k.AccountId
LEFT JOIN dbo.Diocese AS ad ON ad.Id = a.DioceseId
LEFT JOIN dbo.Parish AS ap ON ap.Id = a.ParishId
ORDER BY k.Source, k.Id;

-- 5. the customers: how many can really answer (enabled, a usable key, at least one allowed model) and why the others cannot
SELECT '5 customers' AS Part,
       CASE a.TenantType WHEN 1 THEN 'diocese' ELSE 'parish' END AS Portal,
       COUNT(1) AS Accounts,
       SUM(CASE WHEN a.IsEnabled = 1 THEN 1 ELSE 0 END) AS Enabled,
       SUM(CASE WHEN a.IsEnabled = 1 AND k.UsableKeys > 0 THEN 1 ELSE 0 END) AS EnabledWithUsableKey,
       SUM(CASE WHEN a.IsEnabled = 1 AND k.UsableKeys > 0 AND m.AllowedModels > 0 THEN 1 ELSE 0 END) AS ReadyToAnswer,
       SUM(CASE WHEN a.IsEnabled = 1 AND k.UsableKeys = 0 THEN 1 ELSE 0 END) AS EnabledButNoKey,
       SUM(CASE WHEN a.IsEnabled = 1 AND k.UsableKeys > 0 AND m.AllowedModels = 0 THEN 1 ELSE 0 END) AS KeyButNoModel
FROM AIAssistant.TenantAiAccount AS a
CROSS APPLY (SELECT COUNT(1) AS UsableKeys FROM AIAssistant.fn_AccountKey_Usable(a.Id)) AS k
CROSS APPLY (SELECT COUNT(1) AS AllowedModels FROM AIAssistant.fn_AccountModel_AllowedAll(a.Id)) AS m
GROUP BY a.TenantType ORDER BY a.TenantType;

-- 6. the customers whose name contains the text below (change it): key, models and the default model each one would use
DECLARE @Name nvarchar(100) = N'Cincinnati';
SELECT '6 named customers' AS Part, a.Id AS AccountId, CASE a.TenantType WHEN 1 THEN 'diocese' ELSE 'parish' END AS Portal, ISNULL(p.Name, d.Name) AS Customer, a.IsEnabled, a.AllowAllUsers,
       (SELECT COUNT(1) FROM AIAssistant.fn_AccountKey_Usable(a.Id)) AS UsableKeys,
       (SELECT COUNT(1) FROM AIAssistant.fn_AccountModel_AllowedAll(a.Id)) AS AllowedModels,
       (SELECT TOP (1) dm.ModelCode FROM AIAssistant.fn_AccountModel_AllowedAll(a.Id) AS dm WHERE dm.IsDefault = 1) AS DefaultModel
FROM AIAssistant.TenantAiAccount AS a
INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
LEFT JOIN dbo.Parish AS p ON p.Id = a.ParishId
WHERE ISNULL(p.Name, d.Name) LIKE N'%' + @Name + N'%' OR d.Name LIKE N'%' + @Name + N'%'
ORDER BY a.TenantType, ISNULL(p.Name, d.Name);
SET NOEXEC OFF;
