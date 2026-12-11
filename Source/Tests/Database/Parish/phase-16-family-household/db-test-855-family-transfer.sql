-- Check of script 855 (phase 16 step E): the family transfer request tables, menu rows 306 and 307 with their rights, the removal of the immediate transfer
-- (F5), and the ActionIds of Parish.usp_FamilyTransferRequest_Manage that return one result set: add (a Member must be the head; own parish, mission parish
-- and second active request refused), the member's list, cancel, approve, return, reject, the correction, accept with the code clashes (F6) and the move of
-- the family, its members and their sign-ins to the destination parish and diocese (F21), the family history with a direct transfer made before 855, the
-- notifications (F11). The paged lists (5, 11) and the details (4, three result sets) are checked by the E2E script e2e-phase16-family-transfer.ps1.
-- Every row is fictional and inserted inside ONE transaction that is rolled back at the end (the last query proves the rows are gone).
-- Run on the development database after script 855 (connection values only from the user-secrets of the Parish API, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-855-family-transfer.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);  -- a table variable keeps its rows through the ROLLBACK
BEGIN TRANSACTION;

-- 1. The objects and the menu rows.
INSERT INTO @Results (Name, Pass) SELECT N'T01 the two tables and the procedure exist, Parish.FamilyTransfer has RequestId', CASE WHEN OBJECT_ID(N'Parish.FamilyTransferRequest', N'U') IS NOT NULL
    AND OBJECT_ID(N'Parish.FamilyTransferRequestHistory', N'U') IS NOT NULL AND OBJECT_ID(N'Parish.usp_FamilyTransferRequest_Manage', N'P') IS NOT NULL
    AND COL_LENGTH(N'Parish.FamilyTransfer', N'RequestId') IS NOT NULL THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T02 the immediate transfer procedure is dropped (F5)', CASE WHEN OBJECT_ID(N'Parish.usp_FamilyTransfer_Manage', N'P') IS NULL THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T03 menus 306 (My Family, role 10 Read/Write) and 307 (roles 1, 6, 7, 11, 12 Read/Write, none for role 10)', CASE WHEN EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 306 AND ParentId = 300 AND RoutePath = N'/family-transfer')
    AND EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 307 AND ParentId IS NULL AND RoutePath = N'/family-transfers' AND Icon = N'RefreshCw')
    AND EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE ParishId IS NULL AND RoleId = 10 AND FeatureId = 306 AND AccessRight = 1)
    AND (SELECT COUNT(1) FROM Parish.ModuleRight WHERE ParishId IS NULL AND FeatureId = 307 AND AccessRight = 1 AND RoleId IN (1, 6, 7, 11, 12)) = 5
    AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE ParishId IS NULL AND FeatureId = 307 AND RoleId = 10) THEN 1 ELSE 0 END;

-- 2. Fictional data: parish P (diocese D1) with its mission parish M, parish Q (diocese D2).
DECLARE @d1 int, @d2 int, @p int, @m int, @q int, @adminP int, @staffP int, @pastorQ int, @uH int, @uN int, @f1 int, @f3 int, @a int, @b int, @clash int, @r int, @r2 int, @n int, @legacy int;
DECLARE @Adult date = DATEADD(YEAR, -40, CAST(SYSUTCDATETIME() AS date));
DECLARE @Out TABLE (Result int, Id int NULL);
DECLARE @Mine TABLE (Id int, Code nvarchar(20), FromParishName nvarchar(200), FromDioceseName nvarchar(200), ToParishName nvarchar(200), ToDioceseName nvarchar(200), Reason nvarchar(500),
                     ProposedOn date NULL, Status tinyint, StatusName nvarchar(40), RequestedAt datetime2(3), SourceNote nvarchar(500) NULL, DestinationNote nvarchar(500) NULL,
                     EffectiveOn date NULL, IsRequester bit);
DECLARE @Hist TABLE (Id int, Code nvarchar(20) NULL, FromDioceseName nvarchar(200), FromParishName nvarchar(200), ToDioceseName nvarchar(200), ToParishName nvarchar(200), TransferDate date NULL,
                     Reason nvarchar(500) NULL, InitiatedByName nvarchar(210) NULL, ApprovedByName nvarchar(210) NULL, AcceptedByName nvarchar(210) NULL, Status tinyint, StatusName nvarchar(40), At datetime2(3));
DECLARE @HistDenied TABLE (Id int NULL);

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Transfer Test Diocese One'); SET @d1 = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Transfer Test Diocese Two'); SET @d2 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d1, N'ZFTP1', N'ZZ Transfer Parish P', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d1, @p, N'ZFTM1', N'ZZ Transfer Mission M', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @m = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d2, N'ZFTQ1', N'ZZ Transfer Parish Q', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @q = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d1, @p, N'zz.ft.admin@test.local', 0x01, N'Ada', N'AdminP', 1); SET @adminP = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d1, @p, N'zz.ft.staff@test.local', 0x01, N'Sam', N'StaffP', 7); SET @staffP = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d2, @q, N'zz.ft.pastor@test.local', 0x01, N'Pat', N'PastorQ', 6); SET @pastorQ = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d1, @p, N'zz.ft.head@test.local', 0x01, N'Hal', N'Move', 10); SET @uH = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d1, @p, N'zz.ft.son@test.local', 0x01, N'Ned', N'Move', 10); SET @uN = SCOPE_IDENTITY();

INSERT INTO Parish.Family (ParishId, MissionParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy)
VALUES (@p, @m, N'ZFT1', N'Move One', N'1', N'zz.ft1@test.local', N'1', N'T', N'1', 1, @adminP); SET @f1 = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy, UserId)
VALUES (@p, @f1, N'ZFT-A', N'Hal', N'Move', @Adult, 1, 1, 1, N'1', 1, @adminP, @uH); SET @a = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy, UserId)
VALUES (@p, @f1, N'ZFT-B', N'Ned', N'Move', @Adult, 1, 1, 8, N'1', 1, @adminP, @uN); SET @b = SCOPE_IDENTITY();
UPDATE Parish.Family SET HeadMemberId = @a, UpdatedBy = @adminP WHERE Id = @f1;
-- A family of Q, used for the member code clash.
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy)
VALUES (@q, N'ZFT3', N'Stay Three', N'1', N'zz.ft3@test.local', N'1', N'T', N'1', 1, @pastorQ); SET @f3 = SCOPE_IDENTITY();
-- A direct transfer made before script 855 (Q to P, no request).
INSERT INTO Parish.FamilyTransfer (FamilyId, FromParishId, FromMissionParishId, ToParishId, ToMissionParishId, PastorFeedback, CreatedBy)
VALUES (@f1, @q, NULL, @p, NULL, N'Old direct move', @pastorQ); SET @legacy = SCOPE_IDENTITY();

-- 3. ActionId 1: add.
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uN, @RoleId = 10, @ToParishId = @q, @Reason = N'Move';
INSERT INTO @Results (Name, Pass) SELECT N'T04 a Member who is not the head cannot ask (-4)', CASE WHEN (SELECT Result FROM @Out) = -4 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uH, @RoleId = 10, @ToParishId = @p, @Reason = N'Move';
INSERT INTO @Results (Name, Pass) SELECT N'T05 the family''s own parish is refused (-2)', CASE WHEN (SELECT Result FROM @Out) = -2 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uH, @RoleId = 10, @ToParishId = @m, @Reason = N'Move';
INSERT INTO @Results (Name, Pass) SELECT N'T06 a mission parish is not a destination (-1)', CASE WHEN (SELECT Result FROM @Out) = -1 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FamilyId = @f3, @ToParishId = @q, @Reason = N'Move';
INSERT INTO @Results (Name, Pass) SELECT N'T07 staff cannot ask for a family of another parish (0)', CASE WHEN (SELECT Result FROM @Out) = 0 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uH, @RoleId = 10, @FamilyId = @f3, @ToParishId = @q, @Reason = N'New job', @Remarks = N'Soon';
SELECT @r = Id FROM @Out WHERE Result = 1; DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T08 the head asks for the own family (a family id sent is ignored): Pending Source, an FT code, the history and the source''s Admin told', CASE WHEN EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest
    WHERE Id = @r AND FamilyId = @f1 AND FromParishId = @p AND ToParishId = @q AND Status = 1 AND Code LIKE N'FT[0-9][0-9][0-9][0-9]%' AND RequestedBy = @uH)
    AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequestHistory WHERE RequestId = @r AND Action = 1 AND ByUserId = @uH)
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @adminP AND Title LIKE N'New Family Transfer Request FT%' AND LinkPath = N'/family-transfers') THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FamilyId = @f1, @ToParishId = @q, @Reason = N'Again';
INSERT INTO @Results (Name, Pass) SELECT N'T09 a second active request for the family is refused (-3)', CASE WHEN (SELECT Result FROM @Out) = -3 THEN 1 ELSE 0 END; DELETE FROM @Out;

-- 4. ActionId 6: the family's requests.
INSERT INTO @Mine EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 6, @ParishId = @p, @UserId = @uH, @RoleId = 10;
INSERT INTO @Results (Name, Pass) SELECT N'T10 the head sees the request as its requester', CASE WHEN (SELECT COUNT(1) FROM @Mine) = 1 AND EXISTS (SELECT 1 FROM @Mine WHERE Id = @r AND IsRequester = 1
    AND StatusName = N'Pending Source Parish Approval' AND ToDioceseName = N'ZZ Transfer Test Diocese Two') THEN 1 ELSE 0 END; DELETE FROM @Mine;
INSERT INTO @Mine EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 6, @ParishId = @p, @UserId = @uN, @RoleId = 10;
INSERT INTO @Results (Name, Pass) SELECT N'T11 another member of the family sees it, not as the requester; staff see none here', CASE WHEN EXISTS (SELECT 1 FROM @Mine WHERE Id = @r AND IsRequester = 0) THEN 1 ELSE 0 END; DELETE FROM @Mine;
INSERT INTO @Mine EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 6, @ParishId = @p, @UserId = @adminP, @RoleId = 1;
UPDATE @Results SET Pass = CASE WHEN Pass = 1 AND NOT EXISTS (SELECT 1 FROM @Mine) THEN 1 ELSE 0 END WHERE Name LIKE N'T11 %'; DELETE FROM @Mine;

-- 5. The decisions in the wrong place or state.
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 7, @ParishId = @p, @UserId = @uH, @RoleId = 10, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T12 a Member never decides (-4)', CASE WHEN (SELECT Result FROM @Out) = -4 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 7, @ParishId = @q, @UserId = @pastorQ, @RoleId = 6, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T13 the destination cannot approve for the source (0)', CASE WHEN (SELECT Result FROM @Out) = 0 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 10, @ParishId = @q, @UserId = @pastorQ, @RoleId = 6, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T14 the destination cannot accept before the source approved (-5)', CASE WHEN (SELECT Result FROM @Out) = -5 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @uN, @RoleId = 10, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T15 a member who did not ask cannot cancel (0)', CASE WHEN (SELECT Result FROM @Out) = 0 THEN 1 ELSE 0 END; DELETE FROM @Out;

-- 6. ActionId 8 (return by the source) and 2 (the correction).
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 8, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @Id = @r, @Note = N'Add the date';
INSERT INTO @Results (Name, Pass) SELECT N'T16 the source returns it: Returned, its note, the history, the head told on /family-transfer', CASE WHEN (SELECT Result FROM @Out) = 1
    AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest WHERE Id = @r AND Status = 3 AND SourceNote = N'Add the date' AND SourceDecidedBy = @adminP)
    AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequestHistory WHERE RequestId = @r AND Action = 4)
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @uH AND Title LIKE N'% Returned For Correction' AND LinkPath = N'/family-transfer') THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 2, @ParishId = @p, @UserId = @uN, @RoleId = 10, @Id = @r, @ToParishId = @q, @Reason = N'New job';
INSERT INTO @Results (Name, Pass) SELECT N'T17 a member who did not ask cannot correct it (0)', CASE WHEN (SELECT Result FROM @Out) = 0 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 2, @ParishId = @p, @UserId = @uH, @RoleId = 10, @Id = @r, @ToParishId = @q, @Reason = N'New job in town', @ProposedOn = '2099-01-01';
INSERT INTO @Results (Name, Pass) SELECT N'T18 the requester corrects it: Pending Source again, the decision cleared, history 2', CASE WHEN (SELECT Result FROM @Out) = 1
    AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest WHERE Id = @r AND Status = 1 AND Reason = N'New job in town' AND ProposedOn = '2099-01-01' AND SourceNote IS NULL AND SourceDecidedBy IS NULL)
    AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequestHistory WHERE RequestId = @r AND Action = 2) THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 2, @ParishId = @p, @UserId = @uH, @RoleId = 10, @Id = @r, @ToParishId = @q, @Reason = N'Again';
INSERT INTO @Results (Name, Pass) SELECT N'T19 a request that is not returned cannot be corrected (-5)', CASE WHEN (SELECT Result FROM @Out) = -5 THEN 1 ELSE 0 END; DELETE FROM @Out;

-- 7. ActionId 7 (approve) and the state checks after it.
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 7, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @Id = @r, @Note = N'Fine';
INSERT INTO @Results (Name, Pass) SELECT N'T20 the source approves: Pending Destination, the destination''s Pastor and the head told', CASE WHEN (SELECT Result FROM @Out) = 1
    AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest WHERE Id = @r AND Status = 2 AND SourceDecidedBy = @staffP AND SourceNote = N'Fine')
    AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequestHistory WHERE RequestId = @r AND Action = 3)
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @pastorQ AND ParishId = @q AND Title LIKE N'% Approved By The Source Parish' AND LinkPath = N'/family-transfers')
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @uH AND Title LIKE N'% Approved By The Source Parish') THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @uH, @RoleId = 10, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T21 a request with the destination cannot be canceled (-5)', CASE WHEN (SELECT Result FROM @Out) = -5 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 9, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @Id = @r, @Note = N'Changed my mind';
INSERT INTO @Results (Name, Pass) SELECT N'T22 the source cannot reject once it approved (-5)', CASE WHEN (SELECT Result FROM @Out) = -5 THEN 1 ELSE 0 END; DELETE FROM @Out;

-- 8. ActionId 10: the code clashes (F6), then the acceptance (F21).
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy)
VALUES (@q, N'ZFT1', N'Clash', N'1', N'zz.ftc@test.local', N'1', N'T', N'1', 1, @pastorQ); SET @clash = SCOPE_IDENTITY();
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 10, @ParishId = @q, @UserId = @pastorQ, @RoleId = 6, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T23 a family code taken at the destination refuses the acceptance (-99)', CASE WHEN (SELECT Result FROM @Out) = -99
    AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest WHERE Id = @r AND Status = 2) THEN 1 ELSE 0 END; DELETE FROM @Out;
UPDATE Parish.Family SET IsDeleted = 1 WHERE Id = @clash;
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@q, @f3, N'ZFT-B', N'Other', N'Person', @Adult, 1, 1, 1, N'1', 1, @pastorQ); SET @clash = SCOPE_IDENTITY();
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 10, @ParishId = @q, @UserId = @pastorQ, @RoleId = 6, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T24 a member code taken at the destination refuses the acceptance (-13)', CASE WHEN (SELECT Result FROM @Out) = -13 THEN 1 ELSE 0 END; DELETE FROM @Out;
UPDATE Parish.Member SET IsDeleted = 1 WHERE Id = @clash;
INSERT INTO dbo.UserRole (UserId, RoleId) VALUES (@uH, 7);
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 10, @ParishId = @q, @UserId = @pastorQ, @RoleId = 6, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T24b a member''s sign-in that also holds a staff role refuses the acceptance (-6, script 858)', CASE WHEN (SELECT Result FROM @Out) = -6
    AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest WHERE Id = @r AND Status = 2) THEN 1 ELSE 0 END; DELETE FROM @Out;
DELETE FROM dbo.UserRole WHERE UserId = @uH AND RoleId = 7;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 10, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T25 the source cannot accept (0)', CASE WHEN (SELECT Result FROM @Out) = 0 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 10, @ParishId = @q, @UserId = @pastorQ, @RoleId = 6, @Id = @r, @Note = N'Welcome';
INSERT INTO @Results (Name, Pass) SELECT N'T26 the destination accepts: Completed today, history 7', CASE WHEN (SELECT Result FROM @Out) = 1
    AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest WHERE Id = @r AND Status = 6 AND DestinationDecidedBy = @pastorQ AND DestinationNote = N'Welcome' AND EffectiveOn = CAST(SYSUTCDATETIME() AS date))
    AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequestHistory WHERE RequestId = @r AND Action = 7) THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T27 the family moves (mission parish cleared), its members and their sign-ins move to Q and diocese D2', CASE WHEN EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @f1 AND ParishId = @q AND MissionParishId IS NULL)
    AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE FamilyId = @f1 AND IsDeleted = 0 AND ParishId <> @q)
    AND (SELECT COUNT(1) FROM dbo.UserDetails WHERE Id IN (@uH, @uN) AND ParishId = @q AND DioceseId = @d2) = 2 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T28 the transfer log row carries the request; the source''s Admin and the family are told', CASE WHEN EXISTS (SELECT 1 FROM Parish.FamilyTransfer WHERE FamilyId = @f1 AND RequestId = @r AND FromParishId = @p AND ToParishId = @q AND FromMissionParishId = @m)
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @adminP AND Title LIKE N'% Completed')
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @uN AND Title LIKE N'% Completed') THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 10, @ParishId = @q, @UserId = @pastorQ, @RoleId = 6, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T29 a completed request cannot be accepted again (-5)', CASE WHEN (SELECT Result FROM @Out) = -5 THEN 1 ELSE 0 END; DELETE FROM @Out;

-- 9. ActionId 12: the family history.
INSERT INTO @Hist EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 12, @ParishId = @q, @UserId = @pastorQ, @RoleId = 6, @FamilyId = @f1;
INSERT INTO @Results (Name, Pass) SELECT N'T30 the family''s new parish sees the request and the direct transfer before 855 (negative id)', CASE WHEN (SELECT COUNT(1) FROM @Hist) = 2
    AND EXISTS (SELECT 1 FROM @Hist WHERE Id = @r AND Status = 6 AND ApprovedByName = N'StaffP, Sam' AND AcceptedByName = N'PastorQ, Pat' AND InitiatedByName = N'Move, Hal')
    AND EXISTS (SELECT 1 FROM @Hist WHERE Id = -@legacy AND Code IS NULL AND StatusName = N'Completed (Direct Transfer)') THEN 1 ELSE 0 END;
INSERT INTO @HistDenied EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 12, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @FamilyId = @f1;
INSERT INTO @Results (Name, Pass) SELECT N'T31 the old parish sees no history of a family that left', CASE WHEN NOT EXISTS (SELECT 1 FROM @HistDenied) THEN 1 ELSE 0 END;

-- 10. A new request after completion; ActionId 9 (reject at the source) and 3 (cancel by staff).
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 1, @ParishId = @q, @UserId = @pastorQ, @RoleId = 6, @FamilyId = @f1, @ToParishId = @p, @Reason = N'Back home';
SELECT @r2 = Id FROM @Out WHERE Result = 1; DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T32 a completed request does not block a new one (staff of the new parish ask)', CASE WHEN @r2 IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest WHERE Id = @r2 AND FromParishId = @q AND Status = 1) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 9, @ParishId = @q, @UserId = @pastorQ, @RoleId = 6, @Id = @r2, @Note = N'No';
INSERT INTO @Results (Name, Pass) SELECT N'T33 the source rejects: Rejected, history 5', CASE WHEN (SELECT Result FROM @Out) = 1 AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest WHERE Id = @r2 AND Status = 4)
    AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequestHistory WHERE RequestId = @r2 AND Action = 5) THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 1, @ParishId = @q, @UserId = @pastorQ, @RoleId = 6, @FamilyId = @f1, @ToParishId = @p, @Reason = N'Back home again';
SELECT @r2 = Id FROM @Out WHERE Result = 1; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 3, @ParishId = @q, @UserId = @pastorQ, @RoleId = 6, @Id = @r2;
INSERT INTO @Results (Name, Pass) SELECT N'T34 staff of the source cancel a pending request: Canceled, history 6', CASE WHEN (SELECT Result FROM @Out) = 1 AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest WHERE Id = @r2 AND Status = 5)
    AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequestHistory WHERE RequestId = @r2 AND Action = 6) THEN 1 ELSE 0 END; DELETE FROM @Out;
SELECT @n = COUNT(1) FROM Parish.FamilyTransferRequest WHERE FromParishId = @q;
INSERT INTO @Results (Name, Pass) SELECT N'T35 the codes are per source parish and never reused', CASE WHEN @n = 2 AND (SELECT COUNT(DISTINCT Code) FROM Parish.FamilyTransferRequest WHERE FromParishId = @q) = 2 THEN 1 ELSE 0 END;

-- 11. A Member acts on a request only while still the head of its family (security review of step E).
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 1, @ParishId = @q, @UserId = @uH, @RoleId = 10, @ToParishId = @p, @Reason = N'Home again';
SELECT @r2 = Id FROM @Out WHERE Result = 1; DELETE FROM @Out;
UPDATE Parish.Family SET HeadMemberId = @b, UpdatedBy = @pastorQ WHERE Id = @f1;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 3, @ParishId = @q, @UserId = @uH, @RoleId = 10, @Id = @r2;
INSERT INTO @Out EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 3, @ParishId = @q, @UserId = @uH, @RoleId = NULL, @Id = @r2;
INSERT INTO @Results (Name, Pass) SELECT N'T36 a former head cannot cancel the own request (0), nor with no role (treated as a Member)', CASE WHEN @r2 IS NOT NULL AND (SELECT COUNT(1) FROM @Out WHERE Result = 0) = 2
    AND EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest WHERE Id = @r2 AND Status = 1) THEN 1 ELSE 0 END; DELETE FROM @Out;

ROLLBACK TRANSACTION;

INSERT INTO @Results (Name, Pass) SELECT N'T37 the rollback left no test row', CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Name LIKE N'ZZ Transfer Test Diocese%')
    AND NOT EXISTS (SELECT 1 FROM Parish.Family WHERE Code IN (N'ZFT1', N'ZFT3') AND Email LIKE N'zz.ft%@test.local') THEN 1 ELSE 0 END;

SELECT No, Name, CASE WHEN Pass = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @Results ORDER BY No;
SELECT SUM(CAST(Pass AS int)) AS Passed, COUNT(1) AS Total FROM @Results;
