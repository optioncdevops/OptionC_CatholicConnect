-- =============================================================================================================
-- Script      : 746_Institution_ComplianceReminder_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN5 item IN5-9 (Doc/Migration/Institution/README.md decision IN29, section 9 item 3; phase decision T9):
--               Institution.usp_ComplianceReminder_Manage, the reminder e-mails of the daily job of the Institution API (ComplianceReminderJob). Runs without a token, across
--               every live, active, open institution; called only by the job (no endpoint).
--               An item is a safe-environment record (LogKind 1) or a credential (LogKind 2) of a person with a current staff row here, due from today to today + 90 days
--               (UTC date). Threshold = the smallest of 90, 60, 30, 0 days the item has reached (0 = due today). An item is answered only when its (LogKind, ItemId,
--               DueOn, Threshold) is not in Institution.ComplianceReminderLog, so each threshold is mailed once, a missed day never sends two, and a new due date starts
--               again. Overdue items (before today) are not reminded (the list and the card show them).
--               Recipients of an institution: its active logins (Institution.InstitutionUser.IsActive) of live, active, unlocked accounts with an e-mail and the portal
--               flag, that have an effective right (Read/Write or Read Only) on 6 Compliance Renewals, 11 Safe Environment or 12 Licences And Certifications, worked out
--               exactly as Institution.usp_ModuleRight_Manage action 1 (718) does for the API: the role's right (the institution's Institution.ModuleRight row, else the
--               default row) or, for Staff on a grantable feature, the Institution.UserModuleAccess grant (CanManage or CanView), the better of the two. A right on 6
--               sees every item; on 11 only safe-environment items, on 12 only credentials.
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = due items (One)     every item to remind now: InstitutionId, InstitutionName, LogKind, ItemKind (1 Safe Environment, 2 Licence, 3 Certification, 4 Catechist), ItemId,
--                           FirstName, LastName, ItemName, DueOn, DaysLeft, Threshold; ordered by InstitutionId, DueOn, LastName.
--   2 = recipients (Two)    @InstitutionIds (JSON array of ids): InstitutionId, UserId, Email, FirstName, SeesSafeEnvironment, SeesCredentials.
--   3 = record sent (Three) @Items (JSON array of { InstitutionId, LogKind, ItemId, DueOn, Threshold }): inserts the rows not yet recorded; one row RowsAdded.
--   Any other @ActionId: THROW 50001.
-- Indexes     : IX_InstitutionSafeEnvironment_RenewalDueOn and IX_StaffCredential_ExpiresOn (range seeks on the 90-day window), IX_InstitutionStaff_PersonKey,
--               UX_ComplianceReminderLog_Item, UX_InstitutionUser_UserId_InstitutionId, UX_UserModuleAccess_InstitutionUserId_ModuleFeatureId,
--               UX_ModuleRight_InstitutionId_PortalRole_FeatureId, PK_ModuleFeature.
-- Depends on  : 620, 622, 716, 717, 718 (the rule mirrored), 737, 738, 739, 740.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_ComplianceReminder_Manage
    @ActionId       int,
    @InstitutionIds nvarchar(max) = NULL,
    @Items          nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @Until date = DATEADD(DAY, 90, @Today);

    IF @ActionId = 1        -- due items
    BEGIN
        WITH Due AS
        (
            SELECT CAST(1 AS tinyint) AS LogKind, CAST(1 AS tinyint) AS ItemKind, e.Id AS ItemId, e.StaffId, CAST(N'Safe Environment' AS nvarchar(100)) AS ItemName,
                   e.RenewalDueOn AS DueOn
            FROM dbo.InstitutionSafeEnvironment AS e
            WHERE e.IsDeleted = 0 AND e.RenewalDueOn >= @Today AND e.RenewalDueOn <= @Until
            UNION ALL
            SELECT CAST(2 AS tinyint), CAST(c.CredentialKind + 1 AS tinyint), c.Id, c.StaffId, t.Name, c.ExpiresOn
            FROM Institution.StaffCredential AS c
            INNER JOIN Institution.CredentialType AS t ON t.Id = c.CredentialTypeId
            WHERE c.IsDeleted = 0 AND c.ExpiresOn >= @Today AND c.ExpiresOn <= @Until
        ),
        Item AS
        (
            SELECT d.LogKind, d.ItemKind, d.ItemId, d.ItemName, d.DueOn, s.InstitutionId, s.PersonKey, DATEDIFF(DAY, @Today, d.DueOn) AS DaysLeft,
                   CAST(CASE WHEN d.DueOn <= @Today THEN 0 WHEN d.DueOn <= DATEADD(DAY, 30, @Today) THEN 30 WHEN d.DueOn <= DATEADD(DAY, 60, @Today) THEN 60 ELSE 90 END AS smallint) AS Threshold
            FROM Due AS d
            INNER JOIN dbo.InstitutionStaff AS s ON s.Id = d.StaffId AND s.IsDeleted = 0
        )
        SELECT i.InstitutionId, ins.Name AS InstitutionName, i.LogKind, i.ItemKind, i.ItemId,
               COALESCE(cur.FirstName, rp.FirstName, ud.FirstName, m.FirstName) AS FirstName,
               COALESCE(cur.LastName, rp.LastName, ud.LastName, m.LastName) AS LastName,
               i.ItemName, i.DueOn, i.DaysLeft, i.Threshold
        FROM Item AS i
        INNER JOIN dbo.Institution AS ins ON ins.Id = i.InstitutionId AND ins.IsDeleted = 0 AND ins.IsActive = 1 AND ins.ClosedOn IS NULL
        CROSS APPLY (SELECT TOP (1) c.FirstName, c.LastName, c.ReligiousPersonId, c.UserId, c.MemberId
                     FROM dbo.InstitutionStaff AS c
                     WHERE c.InstitutionId = i.InstitutionId AND c.PersonKey = i.PersonKey AND c.IsDeleted = 0 AND c.DateTo IS NULL
                     ORDER BY c.Id DESC) AS cur
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = cur.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS ud ON ud.Id = cur.UserId
        LEFT JOIN Parish.Member AS m ON m.Id = cur.MemberId
        WHERE NOT EXISTS (SELECT 1 FROM Institution.ComplianceReminderLog AS l
                          WHERE l.ItemKind = i.LogKind AND l.ItemId = i.ItemId AND l.DueOn = i.DueOn AND l.Threshold = i.Threshold)
        ORDER BY i.InstitutionId, i.DueOn, LastName, i.ItemId;
    END
    ELSE IF @ActionId = 2   -- recipients of the institutions
    BEGIN
        SELECT iu.InstitutionId, u.Id AS UserId, u.Email, u.FirstName,
               CAST(MAX(CASE WHEN f.Id IN (6, 11) AND x.AccessRight IN (1, 2) THEN 1 ELSE 0 END) AS bit) AS SeesSafeEnvironment,
               CAST(MAX(CASE WHEN f.Id IN (6, 12) AND x.AccessRight IN (1, 2) THEN 1 ELSE 0 END) AS bit) AS SeesCredentials
        FROM OPENJSON(@InstitutionIds) WITH (InstitutionId int '$') AS j
        INNER JOIN Institution.InstitutionUser AS iu ON iu.InstitutionId = j.InstitutionId AND iu.IsActive = 1
        INNER JOIN dbo.UserDetails AS u ON u.Id = iu.UserId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasInstitutionPortalAccess = 1
                                       AND NULLIF(u.Email, N'') IS NOT NULL
        INNER JOIN Institution.ModuleFeature AS f ON f.Id IN (6, 11, 12)
        -- the effective right of usp_ModuleRight_Manage (718) action 1: the role's right (the institution's row, else the default row) or, for Staff on a grantable
        -- feature, the personal grant (CanManage = Read/Write, CanView = Read Only); the better of the two
        OUTER APPLY (SELECT TOP (1) m.AccessRight
                     FROM Institution.ModuleRight AS m
                     WHERE m.PortalRole = iu.PortalRole AND m.FeatureId = f.Id AND (m.InstitutionId = iu.InstitutionId OR m.InstitutionId IS NULL)
                     ORDER BY CASE WHEN m.InstitutionId IS NULL THEN 1 ELSE 0 END) AS r
        OUTER APPLY (SELECT CAST(CASE WHEN a.CanManage = 1 THEN 1 WHEN a.CanView = 1 THEN 2 ELSE 0 END AS tinyint) AS Personal
                     FROM Institution.UserModuleAccess AS a
                     WHERE iu.PortalRole = 2 AND f.IsGrantable = 1 AND a.InstitutionUserId = iu.Id AND a.ModuleFeatureId = f.Id) AS p
        CROSS APPLY (SELECT CASE WHEN ISNULL(r.AccessRight, 0) = 1 OR ISNULL(p.Personal, 0) = 1 THEN 1
                                 WHEN ISNULL(r.AccessRight, 0) = 2 OR ISNULL(p.Personal, 0) = 2 THEN 2
                                 ELSE 0 END AS AccessRight) AS x
        GROUP BY iu.InstitutionId, u.Id, u.Email, u.FirstName
        HAVING MAX(CASE WHEN x.AccessRight IN (1, 2) THEN 1 ELSE 0 END) = 1
        ORDER BY iu.InstitutionId, u.Id;
    END
    ELSE IF @ActionId = 3   -- record the reminders sent
    BEGIN
        INSERT INTO Institution.ComplianceReminderLog (InstitutionId, ItemKind, ItemId, DueOn, Threshold)
        SELECT DISTINCT j.InstitutionId, j.LogKind, j.ItemId, j.DueOn, j.Threshold
        FROM OPENJSON(@Items) WITH (InstitutionId int '$.InstitutionId', LogKind tinyint '$.LogKind', ItemId int '$.ItemId', DueOn date '$.DueOn', Threshold smallint '$.Threshold') AS j
        WHERE NOT EXISTS (SELECT 1 FROM Institution.ComplianceReminderLog AS l
                          WHERE l.ItemKind = j.LogKind AND l.ItemId = j.ItemId AND l.DueOn = j.DueOn AND l.Threshold = j.Threshold);

        SELECT @@ROWCOUNT AS RowsAdded;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
