-- Demo organisation "Demo Org" with data on every Donor page (owner request 2026-12-01: "create a demo organization with data in all the places end to end").
-- Database: optionccom_ed (development only; never run it on Pilot or Live). Fictional people, e-mails on demo.catholicconnect.local.
-- How the rows are made: through the procedures the API calls, with the same parameters a screen sends, so the data is what the app itself would write:
--   ParishAcutis.usp_Organization_Manage 1 (the organisation and its first Admin, as CHMS > Organizations does), Donor.usp_Donor_Manage 1 / 14 (Add Donor,
--   Deactivate), Donor.usp_Category_Manage 1 / 7 (Deactivate, 076), Donor.usp_Event_Manage 1, Donor.usp_EventDonor_Manage 6 (Event Settings), Donor.usp_Group_Manage 1 / 7 / 9,
--   Donor.usp_EventShare_Manage 1 / 3 / 5 (share links, referral tree, share to a group), Donor.usp_Wishlist_Manage 1, Donor.usp_Commitment_Manage 1,
--   Donor.usp_Giving_Manage 1 (online gifts, a monthly schedule, a money pledge), Donor.usp_Payment_Manage 1 (the payment result MattMoney would send),
--   Donor.usp_InHand_Manage 1 (cash, gift, check), Donor.usp_SurveySetting_Manage 2, Donor.usp_Survey_Manage 1, Donor.usp_SurveyAnswer_Manage 2,
--   Donor.usp_Feedback_Manage 1 / 8, Donor.usp_Subscription_Manage 4.
-- Direct statements only where no procedure exists: the Admin's display name (the organisation procedure names him "Admin Admin"), the card / eCheck text
-- of a demo payment (set by a saved MattMoney method, which the demo has none of) and the dates of the demo donations (spread over the last months so the
-- dashboard and the reports have a history; a procedure stamps "now").
-- Payment is NOT configured (no dbo.OrganizationPayment row): online giving in the app answers "payments are not set up" for this organisation, and
-- My Payment Methods stays empty. Configure it in CHMS > Organizations > Payment Settings with an own MattMoney organisation if needed.
-- Re-runnable: when an organisation named "Demo Org" exists the script changes nothing. Everything runs in one transaction (all or nothing).
-- Run (the password of every demo account comes from the environment, never from a file):
--   sqlcmd -C -I -b -S <server> -U <login> -d optionccom_ed -v DEMO_PASSWORD="%DEMO_PASSWORD%" -i seed-demo-organization.sql
--   (SQLCMDPASSWORD holds the SQL login's password; DEMO_PASSWORD must not contain a single quote.)

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'optionccom_ed'
    THROW 50000, 'Run this script on optionccom_ed only.', 1;

IF EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationName = 'Demo Org')
BEGIN
    SELECT 'Demo Org already exists: nothing changed.' AS Result, OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'Demo Org';
    RETURN;
END

DECLARE @Pw nvarchar(50) = N'$(DEMO_PASSWORD)';
IF LEN(@Pw) < 8 OR @Pw LIKE NCHAR(36) + N'(%'
    THROW 50000, 'Pass DEMO_PASSWORD (8 characters or more) with sqlcmd -v.', 1;

DECLARE @Today date = CAST(GETDATE() AS date);
DECLARE @Msg nvarchar(200), @Org int, @Admin int;
DECLARE @Maria int, @John int, @Grace int, @Peter int, @Anna int, @Luke int;
DECLARE @CatBuilding int, @CatYouth int, @CatPantry int, @CatMissions int;
DECLARE @EvGala int, @EvCoat int, @EvFood int, @EvBreakfast int, @EvPicnic int, @EvRetreat int;
DECLARE @GrpFamily int, @GrpChoir int, @SurveyEvent int, @SurveyDefault int;
DECLARE @Hash1 char(64) = CONVERT(char(64), HASHBYTES('SHA2_256', CONCAT(N'demo-org-share-1-', NEWID())), 2);
DECLARE @Hash2 char(64) = CONVERT(char(64), HASHBYTES('SHA2_256', CONCAT(N'demo-org-share-2-', NEWID())), 2);
DECLARE @Q1 int, @Q2 int, @Opt1 int, @Opt2 int, @DQ1 int, @DOpt1 int, @Fb int, @Don int, @Sched int;

CREATE TABLE #r1 (c1 sql_variant NULL);
CREATE TABLE #r2 (c1 sql_variant NULL, c2 sql_variant NULL);
CREATE TABLE #r3 (c1 sql_variant NULL, c2 sql_variant NULL, c3 sql_variant NULL);
CREATE TABLE #r4 (c1 sql_variant NULL, c2 sql_variant NULL, c3 sql_variant NULL, c4 sql_variant NULL);
CREATE TABLE #r5 (c1 sql_variant NULL, c2 sql_variant NULL, c3 sql_variant NULL, c4 sql_variant NULL, c5 sql_variant NULL);
-- the online gifts: who, for what, how much, how many days ago, the method text, the outcome (3 funded, 2 rejected)
CREATE TABLE #Gift (RowNo int IDENTITY(1, 1) PRIMARY KEY, DonorId int, EventId int, CategoryId int, GroupId int, Amount decimal(18, 2), DaysAgo int,
                    Method varchar(20), StatusId int, DonationId int NULL);

BEGIN TRANSACTION;

------------------------------------------------------------------------------------------------------------------------
-- 1. The organisation and its first Admin (CHMS > Organizations > Add)
------------------------------------------------------------------------------------------------------------------------
DECLARE @NoAccess ParishAcutis.OrganizationAccessRightList;
INSERT INTO #r2 EXEC ParishAcutis.usp_Organization_Manage @ActionId = 1, @OrganizationName = 'Demo Org', @Address = '100 Demo Street', @City = 'Springfield',
    @State = 'IL', @ZipCode = '62701', @Country = 'United States', @PhoneNumber = '2175550100', @Fax = '2175550101',
    @Email = 'admin@demo.catholicconnect.local', @IsDMSAccess = 1, @IsEMSAccess = 1, @DMSStartDate = '2026-01-01', @DMSEndDate = '2028-12-31',
    @Password = @Pw, @AccessList = @NoAccess;
SELECT @Org = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1;
IF @Org IS NULL THROW 50000, 'Organisation not created.', 1;
DELETE FROM #r2;

SELECT @Admin = UserId FROM dbo.UserDetails WHERE Email = 'admin@demo.catholicconnect.local' AND OrgId = @Org;
UPDATE dbo.UserDetails SET FirstName = 'Demo', LastName = 'Admin', PhoneNumber = '2175550100' WHERE UserId = @Admin;

------------------------------------------------------------------------------------------------------------------------
-- 2. Donors (Donor Details > Add Donor), one of them deactivated
------------------------------------------------------------------------------------------------------------------------
DECLARE @People TABLE (RowNo int PRIMARY KEY, FirstName varchar(50), LastName varchar(50), Email varchar(50), Gender int, Phone varchar(10), Dob date,
                       Address1 varchar(100), City varchar(50), Zip varchar(10), Occupation varchar(250), UserId int NULL);
INSERT INTO @People (RowNo, FirstName, LastName, Email, Gender, Phone, Dob, Address1, City, Zip, Occupation) VALUES
    (1, 'Maria', 'Lopez',   'maria.lopez@demo.catholicconnect.local',   2, '2175550111', '1980-04-12', '12 Oak Lane',      'Springfield', '62702', 'Teacher'),
    (2, 'John',  'Carter',  'john.carter@demo.catholicconnect.local',   1, '2175550112', '1975-09-30', '48 Maple Avenue',  'Springfield', '62703', 'Engineer'),
    (3, 'Grace', 'Kim',     'grace.kim@demo.catholicconnect.local',     2, '2175550113', '1990-01-22', '7 Cedar Court',    'Chatham',     '62629', 'Nurse'),
    (4, 'Peter', 'Okafor',  'peter.okafor@demo.catholicconnect.local',  1, '2175550114', '1968-06-05', '230 Elm Street',   'Springfield', '62704', 'Business Owner'),
    (5, 'Anna',  'Novak',   'anna.novak@demo.catholicconnect.local',    2, '2175550115', '1995-11-17', '19 Birch Road',    'Rochester',   '62563', 'Accountant'),
    (6, 'Luke',  'Brennan', 'luke.brennan@demo.catholicconnect.local',  1, '2175550116', '1987-03-08', '5 Willow Way',     'Springfield', '62701', 'Student');

DECLARE @i int = 1, @Fn varchar(50), @Ln varchar(50), @Em varchar(50), @Gen int, @Ph varchar(10), @Dob date, @A1 varchar(100), @City varchar(50), @Zip varchar(10), @Occ varchar(250);
WHILE @i <= 6
BEGIN
    SELECT @Fn = FirstName, @Ln = LastName, @Em = Email, @Gen = Gender, @Ph = Phone, @Dob = Dob, @A1 = Address1, @City = City, @Zip = Zip, @Occ = Occupation
    FROM @People WHERE RowNo = @i;
    INSERT INTO #r2 EXEC Donor.usp_Donor_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @RoleId = 3, @FirstName = @Fn, @LastName = @Ln, @Email = @Em,
        @Gender = @Gen, @PhoneNumber = @Ph, @DateOfBirth = @Dob, @PhysicalAddress1 = @A1, @PhysicalAddress2 = 'Apt 1', @PhysicalCity = @City, @PhysicalState = 14,
        @PhysicalZipCode = @Zip, @PhysicalCountry = 1, @SameAsPhysicalAddress = 1, @Occupation = @Occ, @Interests = 'Parish Life', @Password = @Pw;
    UPDATE @People SET UserId = (SELECT CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1) WHERE RowNo = @i;
    IF (SELECT UserId FROM @People WHERE RowNo = @i) IS NULL BEGIN SET @Msg = CONCAT(N'Donor not created: ', @Em); THROW 50000, @Msg, 1; END
    DELETE FROM #r2;
    SET @i += 1;
END
SELECT @Maria = UserId FROM @People WHERE RowNo = 1;
SELECT @John  = UserId FROM @People WHERE RowNo = 2;
SELECT @Grace = UserId FROM @People WHERE RowNo = 3;
SELECT @Peter = UserId FROM @People WHERE RowNo = 4;
SELECT @Anna  = UserId FROM @People WHERE RowNo = 5;
SELECT @Luke  = UserId FROM @People WHERE RowNo = 6;

INSERT INTO #r2 EXEC Donor.usp_Donor_Manage @ActionId = 14, @OrgId = @Org, @UserId = @Admin, @DonorId = @Luke, @IsActive = 0;
IF NOT EXISTS (SELECT 1 FROM #r2 WHERE CAST(c1 AS int) = 1) THROW 50000, 'Deactivate failed.', 1;
DELETE FROM #r2;

------------------------------------------------------------------------------------------------------------------------
-- 3. Charitable Organization Donation categories (one Inactive)
------------------------------------------------------------------------------------------------------------------------
INSERT INTO #r2 EXEC Donor.usp_Category_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @CategoryName = N'Building Fund';
SELECT @CatBuilding = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1; DELETE FROM #r2;
INSERT INTO #r2 EXEC Donor.usp_Category_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @CategoryName = N'Youth Ministry';
SELECT @CatYouth = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1; DELETE FROM #r2;
INSERT INTO #r2 EXEC Donor.usp_Category_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @CategoryName = N'Food Pantry';
SELECT @CatPantry = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1; DELETE FROM #r2;
INSERT INTO #r2 EXEC Donor.usp_Category_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @CategoryName = N'Missions Abroad';
SELECT @CatMissions = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1; DELETE FROM #r2;
IF @CatBuilding IS NULL OR @CatYouth IS NULL OR @CatPantry IS NULL OR @CatMissions IS NULL THROW 50000, 'Category not created.', 1;
INSERT INTO #r2 EXEC Donor.usp_Category_Manage @ActionId = 7, @OrgId = @Org, @UserId = @Admin, @CategoryId = @CatMissions, @IsActive = 0;
IF NOT EXISTS (SELECT 1 FROM #r2 WHERE CAST(c1 AS int) = 1) THROW 50000, 'Category deactivate failed.', 1;
DELETE FROM #r2;

------------------------------------------------------------------------------------------------------------------------
-- 4. Events: past, running and upcoming; fund-raising and not (status 1 Planning, 2 Active, 3 Completed)
------------------------------------------------------------------------------------------------------------------------
DECLARE @NoItems Donor.EventItemList, @CoatItems Donor.EventItemList, @FoodItems Donor.EventItemList, @D1 date, @D2 date;

SELECT @D1 = DATEADD(DAY, -90, @Today), @D2 = DATEADD(DAY, -89, @Today);
INSERT INTO #r2 EXEC Donor.usp_Event_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @EventName = N'Spring Charity Gala',
    @Description = N'An evening dinner and auction for the parish outreach programmes.', @StartDate = @D1, @StartTime = '18:00', @EndDate = @D2, @EndTime = '22:00',
    @Location = N'Parish Hall', @IsFundRaising = 1, @TargetAmount = 10000, @StatusId = 3, @IsGlobalShare = 1, @Items = @NoItems;
SELECT @EvGala = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1; DELETE FROM #r2;

SELECT @D1 = DATEADD(DAY, -10, @Today), @D2 = DATEADD(DAY, 20, @Today);
INSERT INTO @CoatItems (ItemId, ItemName, RequiredQuantity, Purpose, DateFrom, DateTo, IsActive) VALUES
    (NULL, N'Winter Coats', 100, N'For families of the food pantry', @D1, @D2, 1),
    (NULL, N'Blankets', 50, N'For the homeless shelter', @D1, @D2, 1);
INSERT INTO #r2 EXEC Donor.usp_Event_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @EventName = N'Winter Coat Drive',
    @Description = N'Collecting coats, blankets and funds for families in need this winter.', @StartDate = @D1, @StartTime = '09:00', @EndDate = @D2, @EndTime = '17:00',
    @Location = N'Church Lobby', @IsFundRaising = 1, @TargetAmount = 5000, @StatusId = 2, @IsGlobalShare = 1, @Items = @CoatItems;
SELECT @EvCoat = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1; DELETE FROM #r2;

SELECT @D1 = DATEADD(DAY, 10, @Today), @D2 = DATEADD(DAY, 24, @Today);
INSERT INTO @FoodItems (ItemId, ItemName, RequiredQuantity, Purpose, DateFrom, DateTo, IsActive) VALUES
    (NULL, N'Canned Food', 500, N'Christmas hampers', @Today, @D2, 1),
    (NULL, N'Turkeys', 40, N'Christmas dinners', @Today, @D2, 1);
INSERT INTO #r2 EXEC Donor.usp_Event_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @EventName = N'Christmas Food Drive',
    @Description = N'Christmas hampers and dinners for 120 local families.', @StartDate = @D1, @StartTime = '10:00', @EndDate = @D2, @EndTime = '16:00',
    @Location = N'Parish Hall', @IsFundRaising = 1, @TargetAmount = 8000, @StatusId = 2, @IsGlobalShare = 1, @Items = @FoodItems;
SELECT @EvFood = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1; DELETE FROM #r2;

SELECT @D1 = DATEADD(DAY, 31, @Today);
INSERT INTO #r2 EXEC Donor.usp_Event_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @EventName = N'New Year Prayer Breakfast',
    @Description = N'Morning prayer and breakfast to begin the new year together.', @StartDate = @D1, @StartTime = '08:00', @EndDate = @D1, @EndTime = '10:00',
    @Location = N'Parish Hall', @IsFundRaising = 0, @TargetAmount = 0, @StatusId = 1, @IsGlobalShare = 0, @Items = @NoItems;
SELECT @EvBreakfast = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1; DELETE FROM #r2;

SELECT @D1 = DATEADD(DAY, -200, @Today);
INSERT INTO #r2 EXEC Donor.usp_Event_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @EventName = N'Parish Summer Picnic',
    @Description = N'Games, food and music for the whole parish family.', @StartDate = @D1, @StartTime = '11:00', @EndDate = @D1, @EndTime = '16:00',
    @Location = N'Lincoln Park', @IsFundRaising = 0, @TargetAmount = 0, @StatusId = 3, @IsGlobalShare = 0, @Items = @NoItems;
SELECT @EvPicnic = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1; DELETE FROM #r2;

SELECT @D1 = DATEADD(DAY, 60, @Today), @D2 = DATEADD(DAY, 62, @Today);
INSERT INTO #r2 EXEC Donor.usp_Event_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @EventName = N'Lenten Retreat',
    @Description = N'A weekend retreat of prayer and reflection; gifts fund places for those who cannot pay.', @StartDate = @D1, @StartTime = '09:00', @EndDate = @D2,
    @EndTime = '15:00', @Location = N'St. Joseph Retreat Center', @IsFundRaising = 1, @TargetAmount = 3000, @StatusId = 1, @IsGlobalShare = 1, @Items = @NoItems;
SELECT @EvRetreat = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1; DELETE FROM #r2;

IF @EvGala IS NULL OR @EvCoat IS NULL OR @EvFood IS NULL OR @EvBreakfast IS NULL OR @EvPicnic IS NULL OR @EvRetreat IS NULL THROW 50000, 'Event not created.', 1;

-- Event Settings: show the raised amount; the coat drive offers its own event survey
DECLARE @Settings Donor.EventSettingList;
INSERT INTO @Settings (EventId, IsShowRaised, IsEventSurvey) VALUES (@EvGala, 1, 0), (@EvCoat, 1, 1), (@EvFood, 1, 0), (@EvRetreat, 0, 0);
INSERT INTO #r2 EXEC Donor.usp_EventDonor_Manage @ActionId = 6, @UserId = @Admin, @OrgId = @Org, @RoleId = 2, @Settings = @Settings;
IF NOT EXISTS (SELECT 1 FROM #r2 WHERE CAST(c1 AS int) = 1) THROW 50000, 'Event settings failed.', 1;
DELETE FROM #r2;

------------------------------------------------------------------------------------------------------------------------
-- 5. Groups: a family group and a ministry group, with accepted members
------------------------------------------------------------------------------------------------------------------------
INSERT INTO #r2 EXEC Donor.usp_Group_Manage @ActionId = 1, @UserId = @Maria, @OrgId = @Org, @GroupName = 'Lopez Family', @Purpose = 'Our family giving together',
    @IsFamilyGroup = 1;
SELECT @GrpFamily = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1; DELETE FROM #r2;
INSERT INTO #r2 EXEC Donor.usp_Group_Manage @ActionId = 1, @UserId = @Peter, @OrgId = @Org, @GroupName = 'Choir Friends', @Purpose = 'Choir members supporting parish events',
    @IsFamilyGroup = 0;
SELECT @GrpChoir = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1; DELETE FROM #r2;
IF @GrpFamily IS NULL OR @GrpChoir IS NULL THROW 50000, 'Group not created.', 1;

DECLARE @FamilyMembers Donor.GroupMemberList, @ChoirMembers Donor.GroupMemberList;
INSERT INTO @FamilyMembers (Email, IsGroupAdmin, RelationType) VALUES ('john.carter@demo.catholicconnect.local', 0, NULL), ('grace.kim@demo.catholicconnect.local', 0, NULL);
INSERT INTO @ChoirMembers (Email, IsGroupAdmin, RelationType) VALUES ('anna.novak@demo.catholicconnect.local', 0, NULL), ('maria.lopez@demo.catholicconnect.local', 0, NULL);
EXEC Donor.usp_Group_Manage @ActionId = 7, @UserId = @Maria, @OrgId = @Org, @GroupId = @GrpFamily, @Members = @FamilyMembers;
EXEC Donor.usp_Group_Manage @ActionId = 7, @UserId = @Peter, @OrgId = @Org, @GroupId = @GrpChoir, @Members = @ChoirMembers;

INSERT INTO #r2 EXEC Donor.usp_Group_Manage @ActionId = 9, @UserId = @John, @OrgId = @Org, @GroupId = @GrpFamily, @Accept = 1;
INSERT INTO #r2 EXEC Donor.usp_Group_Manage @ActionId = 9, @UserId = @Grace, @OrgId = @Org, @GroupId = @GrpFamily, @Accept = 1;
INSERT INTO #r2 EXEC Donor.usp_Group_Manage @ActionId = 9, @UserId = @Anna, @OrgId = @Org, @GroupId = @GrpChoir, @Accept = 1;
IF (SELECT COUNT(*) FROM #r2 WHERE CAST(c1 AS int) = 1) <> 3 THROW 50000, 'Group invitation not accepted.', 1;
DELETE FROM #r2;
-- Maria's invitation to the choir stays pending (the Pending Invitations list)

------------------------------------------------------------------------------------------------------------------------
-- 6. Sharing: a referral chain Maria -> Anna -> Peter on the coat drive (Invited Tree View, Giving Tree), and the food drive shared to the family group
------------------------------------------------------------------------------------------------------------------------
DECLARE @Link1 Donor.ShareLinkList, @Link2 Donor.ShareLinkList, @ShareGroups Donor.IdList;
INSERT INTO @Link1 (TokenHash, RecipientEmail) VALUES (@Hash1, 'anna.novak@demo.catholicconnect.local');
INSERT INTO @Link2 (TokenHash, RecipientEmail) VALUES (@Hash2, 'peter.okafor@demo.catholicconnect.local');

INSERT INTO #r3 EXEC Donor.usp_EventShare_Manage @ActionId = 1, @UserId = @Maria, @OrgId = @Org, @RoleId = 3, @EventId = @EvCoat, @Channel = 3, @Links = @Link1;
EXEC Donor.usp_EventShare_Manage @ActionId = 3, @UserId = @Anna, @TokenHash = @Hash1;
INSERT INTO #r3 EXEC Donor.usp_EventShare_Manage @ActionId = 1, @UserId = @Anna, @OrgId = @Org, @RoleId = 3, @EventId = @EvCoat, @Channel = 3, @Links = @Link2;
EXEC Donor.usp_EventShare_Manage @ActionId = 3, @UserId = @Peter, @TokenHash = @Hash2;
IF (SELECT COUNT(*) FROM #r3 WHERE CAST(c1 AS int) = 1) <> 2 OR (SELECT COUNT(*) FROM Donor.EventShareTreeView WHERE EventId = @EvCoat) <> 2
    THROW 50000, 'Event share or referral failed.', 1;
DELETE FROM #r3; DELETE FROM #r4;

INSERT INTO @ShareGroups (Id) VALUES (@GrpFamily);
EXEC Donor.usp_EventShare_Manage @ActionId = 5, @UserId = @Maria, @OrgId = @Org, @RoleId = 3, @EventId = @EvFood, @Groups = @ShareGroups,
    @Description = 'Let us fill a hamper together this Christmas.';
IF NOT EXISTS (SELECT 1 FROM Donor.EventsSharedViaGroup WHERE EventId = @EvFood AND GroupId = @GrpFamily) THROW 50000, 'Share to group failed.', 1;

------------------------------------------------------------------------------------------------------------------------
-- 7. Wishlists
------------------------------------------------------------------------------------------------------------------------
INSERT INTO #r3 EXEC Donor.usp_Wishlist_Manage @ActionId = 1, @UserId = @Maria, @EventId = @EvFood;
INSERT INTO #r3 EXEC Donor.usp_Wishlist_Manage @ActionId = 1, @UserId = @Maria, @EventId = @EvRetreat;
INSERT INTO #r3 EXEC Donor.usp_Wishlist_Manage @ActionId = 1, @UserId = @John, @EventId = @EvCoat;
INSERT INTO #r3 EXEC Donor.usp_Wishlist_Manage @ActionId = 1, @UserId = @Grace, @EventId = @EvFood;
IF (SELECT COUNT(*) FROM #r3 WHERE CAST(c1 AS int) = 1) <> 4 THROW 50000, 'Wishlist failed.', 1;
DELETE FROM #r3;

------------------------------------------------------------------------------------------------------------------------
-- 8. Item pledges (Pledges, My Commitments)
------------------------------------------------------------------------------------------------------------------------
DECLARE @PledgeJohn Donor.PledgeLineList, @PledgeGrace Donor.PledgeLineList, @PledgePeter Donor.PledgeLineList;
INSERT INTO @PledgeJohn (ItemId, Quantity, CommittedOn)
SELECT ItemId, CASE ItemName WHEN N'Winter Coats' THEN 10 ELSE 4 END, DATEADD(DAY, 5, @Today) FROM Donor.EventItem WHERE EventId = @EvCoat AND IsDeleted = 0;
INSERT INTO @PledgeGrace (ItemId, Quantity, CommittedOn)
SELECT ItemId, CASE ItemName WHEN N'Canned Food' THEN 50 ELSE 2 END, DATEADD(DAY, 12, @Today) FROM Donor.EventItem WHERE EventId = @EvFood AND IsDeleted = 0;
INSERT INTO @PledgePeter (ItemId, Quantity, CommittedOn)
SELECT ItemId, 5, DATEADD(DAY, 3, @Today) FROM Donor.EventItem WHERE EventId = @EvCoat AND IsDeleted = 0 AND ItemName = N'Blankets';
INSERT INTO #r4 EXEC Donor.usp_Commitment_Manage @ActionId = 1, @UserId = @John, @EventId = @EvCoat, @DonorTypeId = 1, @PledgeLines = @PledgeJohn;
INSERT INTO #r4 EXEC Donor.usp_Commitment_Manage @ActionId = 1, @UserId = @Grace, @EventId = @EvFood, @DonorTypeId = 1, @PledgeLines = @PledgeGrace;
INSERT INTO #r4 EXEC Donor.usp_Commitment_Manage @ActionId = 1, @UserId = @Peter, @EventId = @EvCoat, @DonorTypeId = 2, @GroupId = @GrpChoir, @PledgeLines = @PledgePeter;
IF (SELECT COUNT(*) FROM #r4 WHERE CAST(c1 AS int) = 1) <> 3 THROW 50000, 'Pledge failed.', 1;
DELETE FROM #r4;

------------------------------------------------------------------------------------------------------------------------
-- 9. Online gifts (My Giving, Donation Details, dashboards, reports) with their payment results; one rejected (Failed Donation)
------------------------------------------------------------------------------------------------------------------------
INSERT INTO #Gift (DonorId, EventId, CategoryId, GroupId, Amount, DaysAgo, Method, StatusId) VALUES
    (@Peter, @EvGala, NULL, NULL, 1500.00, 95, 'Credit Card', 3),
    (@Maria, @EvGala, NULL, NULL,  500.00, 92, 'eCheck',      3),
    (@John,  @EvGala, NULL, NULL,  250.00, 91, 'Credit Card', 3),
    (@Maria, NULL, @CatBuilding, NULL, 1000.00, 60, 'eCheck', 3),
    (@Grace, NULL, @CatPantry, NULL,     75.00, 45, 'Credit Card', 3),
    (@John,  NULL, @CatYouth, NULL,     120.00, 30, 'Credit Card', 3),
    (@Anna,  NULL, @CatBuilding, NULL,   60.00, 20, 'Credit Card', 3),
    (@Peter, @EvCoat, NULL, NULL,  400.00, 8, 'Credit Card', 3),
    (@Grace, @EvCoat, NULL, NULL,  750.00, 7, 'Credit Card', 3),
    (@Anna,  @EvCoat, NULL, NULL,  150.00, 6, 'Credit Card', 3),
    (@Maria, @EvCoat, NULL, @GrpFamily, 300.00, 5, 'eCheck', 3),
    (@Peter, @EvCoat, NULL, @GrpChoir,  200.00, 4, 'Credit Card', 3),
    (@John,  @EvFood, NULL, NULL,  150.00, 2, 'Credit Card', 3),
    (@Maria, @EvRetreat, NULL, NULL, 100.00, 1, 'Credit Card', 3),
    (@Anna,  @EvCoat, NULL, NULL,  500.00, 3, 'Credit Card', 2);

DECLARE @g int = 1, @gDonor int, @gEvent int, @gCat int, @gGroup int, @gAmount decimal(18, 2), @gStatus int, @gRef varchar(100), @gReason nvarchar(250),
        @gType int, @gPrayer varchar(200);
WHILE @g <= (SELECT MAX(RowNo) FROM #Gift)
BEGIN
    SELECT @gDonor = DonorId, @gEvent = EventId, @gCat = CategoryId, @gGroup = GroupId, @gAmount = Amount, @gStatus = StatusId,
           @gType = CASE WHEN GroupId IS NULL THEN 1 ELSE 2 END, @gPrayer = CASE WHEN RowNo % 4 = 0 THEN 'For the families we serve this season.' END
    FROM #Gift WHERE RowNo = @g;
    INSERT INTO #r5 EXEC Donor.usp_Giving_Manage @ActionId = 1, @UserId = @gDonor, @EventId = @gEvent, @OrganizationId = @Org, @CategoryId = @gCat,
        @DonorTypeId = @gType, @GroupId = @gGroup, @Amount = @gAmount, @DonationFrequency = 1, @PrayerIntention = @gPrayer;
    SELECT @Don = CAST(c2 AS int) FROM #r5 WHERE CAST(c1 AS int) = 1;
    IF @Don IS NULL BEGIN SET @Msg = CONCAT(N'Online gift ', @g, N' not created.'); THROW 50000, @Msg, 1; END
    DELETE FROM #r5;

    SELECT @gRef = CONCAT('DEMOORG-', @Don), @gReason = CASE WHEN @gStatus = 2 THEN N'Card Declined (Demo Data)' END;
    INSERT INTO #r4 EXEC Donor.usp_Payment_Manage @ActionId = 1, @DonationId = @Don, @PaymentStatusId = @gStatus, @ProviderReference = @gRef, @FailedReason = @gReason;
    IF NOT EXISTS (SELECT 1 FROM #r4 WHERE CAST(c1 AS int) = 1) BEGIN SET @Msg = CONCAT(N'Payment result of gift ', @g, N' not applied.'); THROW 50000, @Msg, 1; END
    DELETE FROM #r4;

    UPDATE #Gift SET DonationId = @Don WHERE RowNo = @g;
    SET @Don = NULL;
    SET @g += 1;
END

-- demo history: the method text and the date of each gift
UPDATE d
SET d.PaymentMethod = g.Method,
    d.TransactionOn = DATEADD(HOUR, 10, CAST(DATEADD(DAY, -g.DaysAgo, @Today) AS datetime)),
    d.TransactionCompletedOn = DATEADD(MINUTE, 2, DATEADD(HOUR, 10, CAST(DATEADD(DAY, -g.DaysAgo, @Today) AS datetime))),
    d.FailedOn = CASE WHEN g.StatusId = 2 THEN DATEADD(MINUTE, 2, DATEADD(HOUR, 10, CAST(DATEADD(DAY, -g.DaysAgo, @Today) AS datetime))) ELSE d.FailedOn END
FROM Donor.Donations AS d
INNER JOIN #Gift AS g ON g.DonationId = d.DonationId;

-- a monthly schedule (My Giving > Recurring) and a money pledge (My Commitments), both still open
DECLARE @From date = DATEADD(DAY, 1, @Today), @Until date = DATEADD(MONTH, 6, @Today), @PledgeOn date = DATEADD(DAY, 7, @Today);
DECLARE @Day tinyint = CAST(DAY(DATEADD(DAY, 1, @Today)) AS tinyint);
INSERT INTO #r5 EXEC Donor.usp_Giving_Manage @ActionId = 1, @UserId = @Maria, @EventId = @EvRetreat, @OrganizationId = @Org, @DonorTypeId = 1, @Amount = 25.00,
    @DonationFrequency = 4, @EffectiveFrom = @From, @AuthorizedUntil = @Until, @RecurringDate = @Day;
INSERT INTO #r5 EXEC Donor.usp_Giving_Manage @ActionId = 1, @UserId = @John, @EventId = @EvFood, @OrganizationId = @Org, @DonorTypeId = 1, @Amount = 300.00,
    @DonationFrequency = 2, @TransactionOn = @PledgeOn;
IF (SELECT COUNT(*) FROM #r5 WHERE CAST(c1 AS int) = 1) <> 2 THROW 50000, 'Schedule or money pledge failed.', 1;
DELETE FROM #r5;

------------------------------------------------------------------------------------------------------------------------
-- 10. In Hand Cash / Gift / Check (recorded by the Admin)
------------------------------------------------------------------------------------------------------------------------
DECLARE @NoLines Donor.InKindLineList, @GiftLines Donor.InKindLineList, @CheckOn date = DATEADD(DAY, -3, @Today);
INSERT INTO @GiftLines (ItemId, Quantity, EstimatedAmount)
SELECT ItemId, CASE ItemName WHEN N'Winter Coats' THEN 6 ELSE 10 END, CASE ItemName WHEN N'Winter Coats' THEN 240.00 ELSE 150.00 END
FROM Donor.EventItem WHERE EventId = @EvCoat AND IsDeleted = 0;

INSERT INTO #r3 EXEC Donor.usp_InHand_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @DonorId = @Maria, @DonorTypeId = 1, @IsOrgDonation = 0, @EventId = @EvCoat,
    @DonationType = 1, @Amount = 120.00, @Lines = @NoLines, @Description = N'Cash given at the Sunday collection table.';
INSERT INTO #r3 EXEC Donor.usp_InHand_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @DonorId = @Grace, @DonorTypeId = 1, @IsOrgDonation = 0, @EventId = @EvCoat,
    @DonationType = 2, @Lines = @GiftLines, @Description = N'Coats and blankets dropped at the church lobby.';
INSERT INTO #r3 EXEC Donor.usp_InHand_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @DonorId = @Peter, @DonorTypeId = 1, @IsOrgDonation = 1, @CategoryId = @CatBuilding,
    @DonationType = 3, @Amount = 2500.00, @Lines = @NoLines, @ChequeNumber = '1001', @AccountNumber = '000123456', @ChequeDate = @CheckOn,
    @Description = N'Annual building fund gift by check.';
INSERT INTO #r3 EXEC Donor.usp_InHand_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @DonorId = @Maria, @DonorTypeId = 2, @GroupId = @GrpFamily, @IsOrgDonation = 1,
    @CategoryId = @CatPantry, @DonationType = 1, @Amount = 200.00, @Lines = @NoLines, @Description = N'Family gift for the food pantry.';
IF (SELECT COUNT(*) FROM #r3 WHERE CAST(c1 AS int) = 1) <> 4 THROW 50000, 'In-hand donation failed.', 1;
DELETE FROM #r3;

------------------------------------------------------------------------------------------------------------------------
-- 11. Surveys: settings, the organisation's default survey, the coat drive's event survey, answers
------------------------------------------------------------------------------------------------------------------------
INSERT INTO #r1 EXEC Donor.usp_SurveySetting_Manage @ActionId = 2, @UserId = @Admin, @OrgId = @Org, @RoleId = 2, @IsDefaultEnabled = 1, @IsEventEnabled = 1;
IF NOT EXISTS (SELECT 1 FROM #r1 WHERE CAST(c1 AS int) = 1) THROW 50000, 'Survey settings failed.', 1;
DELETE FROM #r1;

DECLARE @DefQ Donor.SurveyQuestionList, @DefO Donor.SurveyOptionList, @EvQ Donor.SurveyQuestionList, @EvO Donor.SurveyOptionList;
INSERT INTO @DefQ (RowNo, QuestionId, QuestionText, QuestionType, SortOrder) VALUES
    (1, 0, N'How did you hear about this event?', 2, 1),
    (2, 0, N'Any message for the parish team?', 1, 2);
INSERT INTO @DefO (RowNo, SortOrder, OptionText) VALUES (1, 1, N'Parish Bulletin'), (1, 2, N'A Friend'), (1, 3, N'Email'), (1, 4, N'Social Media');
INSERT INTO #r2 EXEC Donor.usp_Survey_Manage @ActionId = 1, @UserId = @Admin, @OrgId = @Org, @RoleId = 2, @SurveyTitle = 'Demo Org Donor Experience',
    @Questions = @DefQ, @Options = @DefO;
SELECT @SurveyDefault = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1; DELETE FROM #r2;

INSERT INTO @EvQ (RowNo, QuestionId, QuestionText, QuestionType, SortOrder) VALUES
    (1, 0, N'How would you rate the Winter Coat Drive?', 2, 1),
    (2, 0, N'What should we collect next year?', 1, 2);
INSERT INTO @EvO (RowNo, SortOrder, OptionText) VALUES (1, 1, N'Excellent'), (1, 2, N'Good'), (1, 3, N'Fair');
INSERT INTO #r2 EXEC Donor.usp_Survey_Manage @ActionId = 1, @UserId = @Admin, @OrgId = @Org, @RoleId = 2, @EventId = @EvCoat, @SurveyTitle = 'Winter Coat Drive Feedback',
    @Questions = @EvQ, @Options = @EvO;
SELECT @SurveyEvent = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1; DELETE FROM #r2;
IF @SurveyDefault IS NULL OR @SurveyEvent IS NULL THROW 50000, 'Survey not created.', 1;

SELECT @Q1 = QuestionId FROM Survey.QuestionDetails WHERE SurveyId = @SurveyEvent AND SortOrder = 1;
SELECT @Q2 = QuestionId FROM Survey.QuestionDetails WHERE SurveyId = @SurveyEvent AND SortOrder = 2;
SELECT @Opt1 = OptionId FROM Donor.SurveyOption WHERE QuestionId = @Q1 AND SortOrder = 1;
SELECT @Opt2 = OptionId FROM Donor.SurveyOption WHERE QuestionId = @Q1 AND SortOrder = 2;
SELECT @DQ1 = QuestionId FROM Survey.QuestionDetails WHERE SurveyId = @SurveyDefault AND SortOrder = 1;
SELECT @DOpt1 = OptionId FROM Donor.SurveyOption WHERE QuestionId = @DQ1 AND SortOrder = 2;

DECLARE @AnsMaria Donor.SurveyAnswerList, @AnsGrace Donor.SurveyAnswerList, @AnsJohn Donor.SurveyAnswerList;
INSERT INTO @AnsMaria (QuestionId, OptionId, AnswerText) VALUES (@Q1, @Opt1, NULL), (@Q2, NULL, N'Children''s books and school supplies.');
INSERT INTO @AnsGrace (QuestionId, OptionId, AnswerText) VALUES (@Q1, @Opt2, NULL), (@Q2, NULL, N'Warm socks and gloves.');
INSERT INTO @AnsJohn (QuestionId, OptionId, AnswerText) VALUES (@DQ1, @DOpt1, NULL);
INSERT INTO #r1 EXEC Donor.usp_SurveyAnswer_Manage @ActionId = 2, @UserId = @Maria, @SurveyId = @SurveyEvent, @EventId = @EvCoat, @Answers = @AnsMaria;
INSERT INTO #r1 EXEC Donor.usp_SurveyAnswer_Manage @ActionId = 2, @UserId = @Grace, @SurveyId = @SurveyEvent, @EventId = @EvCoat, @Answers = @AnsGrace;
INSERT INTO #r1 EXEC Donor.usp_SurveyAnswer_Manage @ActionId = 2, @UserId = @John, @SurveyId = @SurveyDefault, @EventId = @EvGala, @Answers = @AnsJohn;
IF (SELECT COUNT(*) FROM #r1 WHERE CAST(c1 AS int) = 1) <> 3 THROW 50000, 'Survey answer failed.', 1;
DELETE FROM #r1;

------------------------------------------------------------------------------------------------------------------------
-- 12. Feedback (with an Admin reply) and a subscription history
------------------------------------------------------------------------------------------------------------------------
INSERT INTO #r2 EXEC Donor.usp_Feedback_Manage @ActionId = 1, @UserId = @Maria, @OrganizationId = @Org, @EventId = @EvCoat, @FeedbackTypeId = 1,
    @Feedback = 'Wonderful organisation of the coat drive, thank you to all the volunteers!';
SELECT @Fb = CAST(c2 AS int) FROM #r2 WHERE CAST(c1 AS int) = 1;
INSERT INTO #r2 EXEC Donor.usp_Feedback_Manage @ActionId = 1, @UserId = @John, @OrganizationId = @Org, @FeedbackTypeId = 2,
    @Feedback = 'It would help to get a yearly giving statement by e-mail.';
INSERT INTO #r2 EXEC Donor.usp_Feedback_Manage @ActionId = 1, @UserId = @Anna, @OrganizationId = @Org, @EventId = @EvGala, @FeedbackTypeId = 3,
    @Feedback = 'The gala dinner was a lovely evening for the whole parish.';
IF (SELECT COUNT(*) FROM #r2 WHERE CAST(c1 AS int) = 1) <> 3 OR @Fb IS NULL THROW 50000, 'Feedback failed.', 1;
DELETE FROM #r2;
INSERT INTO #r1 EXEC Donor.usp_Feedback_Manage @ActionId = 8, @UserId = @Admin, @OrgId = @Org, @RoleId = 2, @FeedbackId = @Fb,
    @Response = 'Thank you, Maria! We will share your words with the volunteers.';
IF NOT EXISTS (SELECT 1 FROM #r1 WHERE CAST(c1 AS int) = 1) THROW 50000, 'Feedback reply failed.', 1;
DELETE FROM #r1;

INSERT INTO #r2 EXEC Donor.usp_Subscription_Manage @ActionId = 4, @UserId = @John, @OrganizationId = @Org, @IsSubscribed = 0;
INSERT INTO #r2 EXEC Donor.usp_Subscription_Manage @ActionId = 4, @UserId = @John, @OrganizationId = @Org, @IsSubscribed = 1;
IF (SELECT COUNT(*) FROM #r2 WHERE CAST(c1 AS int) = 1) <> 2 THROW 50000, 'Subscription failed.', 1;
DELETE FROM #r2;

COMMIT TRANSACTION;

------------------------------------------------------------------------------------------------------------------------
-- Summary
------------------------------------------------------------------------------------------------------------------------
SELECT @Org AS OrganizationId, 'Demo Org' AS OrganizationName;
SELECT u.UserId, CASE WHEN u.UserId = @Admin THEN 'Admin' ELSE 'Donor' END AS Role, u.FirstName, u.LastName, u.Email,
       CAST(ISNULL(u.IsDMSAccess, 0) AS bit) AS IsActive
FROM dbo.UserDetails AS u
WHERE u.OrgId = @Org AND ISNULL(u.IsDeleted, 0) = 0
ORDER BY CASE WHEN u.UserId = @Admin THEN 0 ELSE 1 END, u.UserId;
SELECT (SELECT COUNT(*) FROM Donor.OrgDonationPurposeCategory WHERE OrgId = @Org) AS Categories,
       (SELECT COUNT(*) FROM Donor.Event WHERE OrgId = @Org) AS Events,
       (SELECT COUNT(*) FROM Donor.Donations WHERE DonateToOrgId = @Org) AS OnlineDonationRows,
       (SELECT COUNT(*) FROM Donor.InKindOrCashInHand WHERE OrganizationId = @Org) AS InHandDonations,
       (SELECT COUNT(*) FROM Donor.Commitments AS c INNER JOIN Donor.Event AS e ON e.EventId = c.EventId WHERE e.OrgId = @Org) AS ItemPledges,
       (SELECT COUNT(*) FROM Donor.GroupsDetails WHERE OrgId = @Org) AS Groups,
       (SELECT COUNT(*) FROM Donor.Feedback WHERE OrgId = @Org) AS Feedback,
       (SELECT COUNT(*) FROM Survey.SurveyDetails WHERE OrgId = @Org) AS Surveys;
