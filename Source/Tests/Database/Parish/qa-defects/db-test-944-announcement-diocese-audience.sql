-- Test of script 944 (a diocese announcement reaches only the parish users it is addressed to). Everything runs in one transaction that is rolled back: the script is applied inside it.
-- Run from Source/Database/2.Script (the :r path is relative to it): sqlcmd -C -I -b -W -d optionccom_parish -i ..\..\Tests\Database\Parish\qa-defects\db-test-944-announcement-diocese-audience.sql
-- It needs a Pastor, and a parish that has both a member with a user and an active Director or President of a ministry. Compare each list with the PRINT line above it.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO
:r 944_Parish_Announcement_Manage_DioceseAudience.sql
GO
SET NOCOUNT ON;
DECLARE @Today date = CAST(SYSDATETIME() AS date), @HeadUser int, @HeadParish int, @HeadMember int, @RowId int, @PastorUser int, @PastorParish int;
-- A member with a user takes the place of an active Director or President of a ministry of the same parish.
SELECT TOP (1) @HeadUser = m.UserId, @HeadParish = m.ParishId, @HeadMember = m.Id, @RowId = mm.Id
FROM Parish.vw_MinistryMember AS mm
     INNER JOIN Parish.vw_Ministry AS mi ON mi.Id = mm.MinistryId AND mi.IsDeleted = 0
     INNER JOIN Parish.Member AS m ON m.ParishId = mi.ParishId AND m.IsDeleted = 0
     INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.PrimaryRoleId = 10 AND u.IsDeleted = 0
WHERE mm.PersonType = 10 AND mm.Status = 1 AND mm.IsDeleted = 0 AND mm.ManagementRoleId IN (1, 2)
  AND NOT EXISTS (SELECT 1 FROM Parish.vw_MinistryMember AS o WHERE o.MinistryId = mm.MinistryId AND o.MemberId = m.Id)
ORDER BY m.Id, mm.Id;
UPDATE Parish.AssociationMember SET MemberId = @HeadMember WHERE Id = @RowId;
UPDATE Parish.CouncilMember SET MemberId = @HeadMember WHERE Id = @RowId;
UPDATE Parish.CommunityMember SET MemberId = @HeadMember WHERE Id = @RowId;
SELECT TOP (1) @PastorUser = u.Id, @PastorParish = u.ParishId
FROM dbo.UserDetails AS u INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.DioceseId = u.DioceseId AND p.IsDeleted = 0
WHERE u.PrimaryRoleId = 6 AND u.IsDeleted = 0 AND NOT EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId <> 6)
ORDER BY u.Id;
IF @HeadUser IS NULL OR @PastorUser IS NULL THROW 50002, N'No ministry head or no Pastor to test with.', 1;

DECLARE @Aud TABLE (Label nvarchar(40), AudienceId int);
INSERT INTO @Aud VALUES (N'All', -1), (N'Parish', -3), (N'Diocese Ministries Head', -5), (N'Ministries Head', -6);
INSERT INTO @Aud SELECT r.Name, r.Id FROM dbo.Role AS r WHERE r.IsDeleted = 0 AND r.ParishId IS NULL AND r.DioceseId IS NULL AND r.RoleType IN (0, 1) AND r.Id <> 1;
INSERT INTO dbo.Announcement (DioceseId, ParishId, Title, Content, DateFrom, CreatedBy)
SELECT d.DioceseId, NULL, N'qa944 ' + a.Label, N'x', @Today, 0
FROM (SELECT DISTINCT DioceseId FROM dbo.Parish WHERE Id IN (@HeadParish, @PastorParish)) AS d CROSS JOIN @Aud AS a;
INSERT INTO dbo.AnnouncementAudience (AnnouncementId, AudienceId)
SELECT n.Id, a.AudienceId FROM dbo.Announcement AS n INNER JOIN @Aud AS a ON n.Title = N'qa944 ' + a.Label;
-- A parish announcement for another role: the Pastor still sees it.
INSERT INTO dbo.Announcement (DioceseId, ParishId, Title, Content, DateFrom, CreatedBy) SELECT DioceseId, Id, N'qa944 own parish', N'x', @Today, 0 FROM dbo.Parish WHERE Id = @PastorParish;
INSERT INTO dbo.AnnouncementAudience (AnnouncementId, AudienceId) VALUES (SCOPE_IDENTITY(), 10);
SELECT @HeadUser AS HeadUser, @HeadParish AS HeadParish, @HeadMember AS HeadMember, @PastorUser AS PastorUser, @PastorParish AS PastorParish INTO #State;
GO
DECLARE @HeadUser int, @HeadParish int, @HeadMember int, @PastorUser int, @PastorParish int, @Vicar int;
SELECT @HeadUser = HeadUser, @HeadParish = HeadParish, @HeadMember = HeadMember, @PastorUser = PastorUser, @PastorParish = PastorParish FROM #State;
PRINT 'Pastor: expected own parish, Pastor, Parish, All';
EXEC Parish.usp_Announcement_Manage @ActionId = 5, @ParishId = @PastorParish, @UserId = @PastorUser, @RoleId = 6, @Search = N'qa944', @PageSize = 50;
SET @Vicar = (SELECT TOP (1) Id FROM dbo.Announcement WHERE Title = N'qa944 Vicar General' AND DioceseId = (SELECT DioceseId FROM dbo.Parish WHERE Id = @PastorParish));
PRINT 'Pastor opens the Vicar General item by id: expected no row';
EXEC Parish.usp_Announcement_Manage @ActionId = 4, @ParishId = @PastorParish, @UserId = @PastorUser, @RoleId = 6, @Id = @Vicar;
PRINT 'Ministry head (role Member): expected Ministries Head, Parish, All and the roles the user holds';
EXEC Parish.usp_Announcement_Manage @ActionId = 5, @ParishId = @HeadParish, @UserId = @HeadUser, @RoleId = 10, @Search = N'qa944', @PageSize = 50;
UPDATE Parish.AssociationMember SET ManagementRoleId = 5 WHERE MemberId = @HeadMember;
UPDATE Parish.CouncilMember SET ManagementRoleId = 5 WHERE MemberId = @HeadMember;
UPDATE Parish.CommunityMember SET ManagementRoleId = 5 WHERE MemberId = @HeadMember;
PRINT 'The same member as Secretary only: expected the same list without Ministries Head';
EXEC Parish.usp_Announcement_Manage @ActionId = 5, @ParishId = @HeadParish, @UserId = @HeadUser, @RoleId = 10, @Search = N'qa944', @PageSize = 50;
GO
ROLLBACK TRANSACTION;
GO
