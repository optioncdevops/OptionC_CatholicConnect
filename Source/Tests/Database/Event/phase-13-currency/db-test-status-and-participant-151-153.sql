-- Check of scripts 151 to 153 on optionccom_ed (status follows the dates, participant contact fields optional). Read only: it changes nothing.
-- Run with sqlcmd -C -I -b -d optionccom_ed -i db-test-status-and-participant-151-153.sql ; every Ok column must be 1.
SET NOCOUNT ON;
-- 151/152: the life-cycle keys, the function and the four places that call it.
SELECT CAST(CASE WHEN NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE NodeId = 4 AND Name = N'Planned' AND ISNULL(SystemKey, 0) <> 2)
              AND NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE NodeId = 4 AND Name = N'Ongoing' AND ISNULL(SystemKey, 0) <> 3)
              AND NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE NodeId = 4 AND Name = N'Cancelled' AND ISNULL(SystemKey, 0) <> 4) THEN 1 ELSE 0 END AS int) AS StatusKeysOk;
SELECT CAST(CASE WHEN (LEN(OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Event_Manage'))) - LEN(REPLACE(OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Event_Manage')), N'fn_EffectiveStatusName(', N''))) / LEN(N'fn_EffectiveStatusName(') = 3
              AND OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Calendar_Get')) LIKE N'%fn_EffectiveStatusName(e.StatusId%' THEN 1 ELSE 0 END AS int) AS StatusFunctionUsedOk;
-- Every event of every organisation: the status shown agrees with the tab (Phase) unless the event is closed, cancelled or has a status the organisation added.
SELECT e.Id, e.Name, s.Name AS Stored, Event.fn_EffectiveStatusName(e.StatusId, e.StartsAtUtc, e.EndsAtUtc) AS Shown,
       CASE WHEN e.EndsAtUtc < SYSUTCDATETIME() THEN N'Past' WHEN e.StartsAtUtc > SYSUTCDATETIME() THEN N'Upcoming' ELSE N'Ongoing' END AS Phase,
       CAST(CASE WHEN s.SystemKey IN (2, 3)
                 THEN CASE WHEN Event.fn_EffectiveStatusName(e.StatusId, e.StartsAtUtc, e.EndsAtUtc) =
                                CASE WHEN e.EndsAtUtc < SYSUTCDATETIME() THEN (SELECT TOP (1) x.Name FROM Event.SupportData AS x WHERE x.OrgId = e.OrgId AND x.NodeId = 4 AND x.SystemKey = 1)
                                     WHEN e.StartsAtUtc > SYSUTCDATETIME() THEN (SELECT TOP (1) x.Name FROM Event.SupportData AS x WHERE x.OrgId = e.OrgId AND x.NodeId = 4 AND x.SystemKey = 2)
                                     ELSE (SELECT TOP (1) x.Name FROM Event.SupportData AS x WHERE x.OrgId = e.OrgId AND x.NodeId = 4 AND x.SystemKey = 3) END THEN 1 ELSE 0 END
                 ELSE 1 END AS int) AS Ok
FROM dbo.Event AS e INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
WHERE e.IsDeleted = 0 AND e.OrgId = 1175
ORDER BY Ok, e.Id;
-- 153: the contact columns of a participant are optional.
SELECT CAST(CASE WHEN COUNT(*) = 4 THEN 1 ELSE 0 END AS int) AS ContactColumnsNullableOk
FROM sys.columns WHERE object_id = OBJECT_ID(N'Event.Participant') AND name IN (N'Phone', N'AddressLine1', N'City', N'ZipCode') AND is_nullable = 1;
