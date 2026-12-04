-- D41 (the Coordinator list showed accounts that are not on the Users page): proves script 675 on optionccom_ed. Run with sqlcmd -C -I.
-- Part 1 (read only): the coordinator list holds exactly the staff of the organisation: TotalCount (result set 2) must equal Staff.
-- Part 2: one home staff account is turned into a non-staff account inside a transaction (IsEMSAccess = 0), an insert with that coordinator must answer Result -3 and nothing is saved:
-- the procedure rolls the transaction back itself, which also undoes the temporary change (an error about the transaction count after it is expected and harmless).
SET NOCOUNT ON;
DECLARE @org int = (SELECT TOP 1 ud.OrgId FROM dbo.UserDetails ud WHERE ud.IsEMSAccess = 1 AND (ud.IsDeleted = 0 OR ud.IsDeleted IS NULL)
                    AND EXISTS (SELECT 1 FROM Event.SupportData a WHERE a.OrgId = ud.OrgId AND a.NodeId = 1) AND EXISTS (SELECT 1 FROM Event.SupportData b WHERE b.OrgId = ud.OrgId AND b.NodeId = 2) AND EXISTS (SELECT 1 FROM Event.SupportData c WHERE c.OrgId = ud.OrgId AND c.NodeId = 4)
                    GROUP BY ud.OrgId ORDER BY COUNT(1) DESC);
SELECT @org AS OrgId, (SELECT COUNT(1) FROM Event.fn_OrganizationStaff(@org)) AS Staff;
EXEC Event.usp_Event_Manage @ActionId = 8, @ParishId = @org, @UserId = 1, @PageNumber = 1, @PageSize = 1;
GO
SET NOCOUNT ON;
DECLARE @org int = (SELECT TOP 1 ud.OrgId FROM dbo.UserDetails ud WHERE ud.IsEMSAccess = 1 AND (ud.IsDeleted = 0 OR ud.IsDeleted IS NULL)
                    AND EXISTS (SELECT 1 FROM Event.SupportData a WHERE a.OrgId = ud.OrgId AND a.NodeId = 1) AND EXISTS (SELECT 1 FROM Event.SupportData b WHERE b.OrgId = ud.OrgId AND b.NodeId = 2) AND EXISTS (SELECT 1 FROM Event.SupportData c WHERE c.OrgId = ud.OrgId AND c.NodeId = 4)
                    GROUP BY ud.OrgId ORDER BY COUNT(1) DESC);
DECLARE @user int = (SELECT TOP 1 s.UserId FROM Event.fn_OrganizationStaff(@org) s WHERE s.IsHome = 1 ORDER BY s.UserId);
DECLARE @loc int = (SELECT TOP 1 Id FROM Event.SupportData WHERE OrgId = @org AND NodeId = 1), @cat int = (SELECT TOP 1 Id FROM Event.SupportData WHERE OrgId = @org AND NodeId = 2), @st int = (SELECT TOP 1 Id FROM Event.SupportData WHERE OrgId = @org AND NodeId = 4);
BEGIN TRANSACTION;
UPDATE dbo.UserDetails SET IsEMSAccess = 0 WHERE UserId = @user;
SELECT @user AS NowNonStaffUser, (SELECT COUNT(1) FROM Event.fn_OrganizationStaff(@org) s WHERE s.UserId = @user) AS StillStaff;
EXEC Event.usp_Event_Manage @ActionId = 1, @ParishId = @org, @UserId = 1, @Name = N'D41 test (refused, never saved)', @ModeOfEvent = 0, @StartsAtLocal = '2030-01-01 09:00:00', @EndsAtLocal = '2030-01-01 10:00:00', @TimeZoneId = N'UTC', @LocationId = @loc, @CategoryId = @cat, @StatusId = @st, @CoordinatorUserId = @user, @IsFundRaising = 0;
IF @@TRANCOUNT > 0 ROLLBACK;
SELECT IsEMSAccess AS IsEMSAccessAfter FROM dbo.UserDetails WHERE UserId = @user;
