-- Import Donors wizard and Revert Last Import of the Admin (Donor phase 1, PHASE.md 2.1 and 2.4, items D-A.20, D-A.40, D-A.18 revert).
-- Legacy re-specified (read with OBJECT_DEFINITION): Donor.ImportDonorDetails, Donor.GetDonorDetailstorevert (ActionId 1 and 2),
-- dbo.GetImportedUserDetails (ActionId 2, the e-mail check), dbo.RemoveDuplicateEmail.
-- Not carried over (PHASE.md 1.1, defects 8 to 11, 16, 17 of the analysis): the staging table dbo.ImportedUserDetails (the workbook is read and
-- validated in memory by the API, never stored); the $-joined CSV columns, dbo.System_PopString and its varchar(8000) truncation (now the table
-- type Donor.DonorImportRow); the organisation and the creator from the browser (@OrgId and @UserId of the token); the generated password and
-- its mail (imported accounts get no password: PasswordEncrypted NULL, owner decision 2); the NULL role and access of an imported membership
-- (now role 3, access 1, accepted); the second membership row for the new account's own home organisation; the unknown state stored as
-- New York (33) (the API refuses an unknown abbreviation); the revert that hard-deleted accounts with a cursor and no transaction (now one
-- transaction, soft delete); the GET that deleted rows of the revert list (accounts with a donation are now filtered out when read).
--
-- E-mail status (column Status of ActionId 1, the Application enum DonorImportEmailStatus): 1 New (no account: a new account is created),
-- 2 Member (an active member of the organisation: skipped and counted), 3 Existing (an account that is not a member: it joins with a
-- Ref row), 4 Deleted (a member deleted in this organisation: reactivated, legacy), 5 Unavailable (an account deleted in its home organisation,
-- which is another one: refused, as Add Donor outcome 11). The account of an e-mail is the one not deleted first, then the lowest UserId
-- (as Donor.usp_Donor_Manage 1); its membership in the organisation is its home row when its home is the organisation, else its Ref row of
-- the organisation (the one not deleted first, then the lowest Ref_DonorId).
-- Outcome codes (column Outcome, the Application enum DirectoryOutcome): 1 done, 2 nothing to revert.
--
-- Objects:
--   Donor.ImportEmailList (Email varchar(50))  table type of ActionId 1 (created only when missing; a table type cannot be altered).
--   Donor.usp_DonorImport_Manage (Admin; @OrgId and @UserId from the token), @ActionId in ascending order with no gaps:
--       1 = check e-mails (DefaultNumber.One, @Emails Donor.ImportEmailList): one row per distinct e-mail: Email, Status (above). Read only.
--       2 = commit (DefaultNumber.Two, @Rows Donor.DonorImportRow, rows already validated by the API; an e-mail sent twice is taken once):
--           in one transaction, the e-mails read with UPDLOCK, HOLDLOCK and classified again: New -> dbo.UserDetails (OrgId, MasterUserId 1,
--           the row's columns, PasswordEncrypted NULL, DMSRoleId 3, IsDMSAccess 1, JoinedDate = the Join Date or today (legacy), CreatedBy and
--           CreatedDate, SharedBy 0, SharedOn now, Sharedthrough 5, PhysicalState = the id of the StateAbbr in dbo.States_Full (IsState 1),
--           PhysicalCountry NULL (legacy), SameasPhysicalAddress 1 with the physical address copied to the mailing address, IsCreated 2);
--           Existing -> Donor.Ref_DonorDetails (InvitedBy and Createdby the caller, role 3, access 1, Isaccepted 1, JoinedOn the Join Date or
--           today); Deleted -> the home row or the Ref row IsDeleted 0 (legacy); Member and Unavailable -> skipped. The existing accounts keep
--           their profile and password (legacy). When at least one account or membership was created, Donor.LastImporteddonors of the
--           organisation is replaced by them (UserId, Email, Firstname, Lastname of the account; legacy: the list changes only when the
--           import created something). Answer: Outcome 1, CreatedCount (new accounts), JoinedCount (memberships created or restored),
--           SkippedCount (members, unavailable accounts and repeated e-mails).
--       3 = revert list (DefaultNumber.Three): the rows of Donor.LastImporteddonors of the organisation whose account has no donation
--           (Donor.Donations.DonorId or Donor.InKindOrCashInHand.DonatedDonorId with DonationType 1 to 3, the rows of the legacy view
--           Donor.OverAllDonations; legacy removed them from the list when it was read): UserId, Name "Last, First" (the names stored at the
--           import, legacy), Email; search = prefix of first name, last name or e-mail, sort name (default) / email, page and total count.
--       4 = revert (DefaultNumber.Four): in one transaction, for the users of the revert list without a donation: the accounts whose home is
--           the organisation (those the import created) IsDeleted 1 and their Ref rows of the organisation IsDeleted 1 (the memberships the
--           import created); the list of the organisation is cleared. 2 when no user is left to revert (nothing changes). Answer: Outcome,
--           RevertedCount.
--       Any other @ActionId is raised with THROW 50001.
-- Indexes relied on: IX_UserDetails_Email (002), IX_Ref_DonorDetails_DonorId (004), IX_Ref_DonorDetails_OrgId_DonorId and
-- IX_LastImporteddonors_OrgId (008), the primary key of dbo.UserDetails.
-- Plan check: see LOG.md of phase 1 (2026-11-16): the check reads one index seek per e-mail on IX_UserDetails_Email; the revert list reads
-- the organisation's rows of Donor.LastImporteddonors by IX_LastImporteddonors_OrgId; the donation tables (664 and 81 rows) have no index on
-- the donor and are scanned once per listed user (bounded by one import, at most 2,000 rows). The 100,000-row seed was not run (open).
-- Depends on: 002, 004, 008 (Donor.DonorImportRow, IX_LastImporteddonors_OrgId). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF TYPE_ID(N'Donor.ImportEmailList') IS NULL
    CREATE TYPE Donor.ImportEmailList AS TABLE (Email varchar(50) NOT NULL);
GO

CREATE OR ALTER PROCEDURE Donor.usp_DonorImport_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @Emails         Donor.ImportEmailList READONLY,
    @Rows           Donor.DonorImportRow READONLY,
    @PageNumber     int          = 1,
    @PageSize       int          = 10,
    @Search         varchar(100) = NULL,
    @SortBy         varchar(50)  = NULL,
    @SortDescending bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @CreatedCount int = 0, @JoinedCount int = 0, @SkippedCount int = 0, @RowCount int = 0, @Today date = CAST(GETDATE() AS date);

    IF @ActionId = 1        -- check e-mails
    BEGIN
        SELECT e.Email,
               CASE WHEN a.UserId IS NULL THEN 1
                    WHEN a.OrgId = @OrgId AND a.IsDeleted = 1 THEN 4
                    WHEN a.OrgId = @OrgId THEN 2
                    WHEN a.IsDeleted = 1 THEN 5
                    WHEN r.Ref_DonorId IS NULL THEN 3
                    WHEN r.IsDeleted = 1 THEN 4
                    ELSE 2 END AS Status
        FROM (SELECT DISTINCT LTRIM(RTRIM(x.Email)) AS Email FROM @Emails AS x) AS e
        OUTER APPLY (SELECT TOP (1) u.UserId, u.OrgId, CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END AS IsDeleted
                     FROM dbo.UserDetails AS u
                     WHERE u.Email = e.Email
                     ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId) AS a
        OUTER APPLY (SELECT TOP (1) rd.Ref_DonorId, CASE WHEN rd.IsDeleted = 1 THEN 1 ELSE 0 END AS IsDeleted
                     FROM Donor.Ref_DonorDetails AS rd
                     WHERE rd.DonorId = a.UserId AND rd.OrgId = @OrgId
                     ORDER BY CASE WHEN rd.IsDeleted = 1 THEN 1 ELSE 0 END, rd.Ref_DonorId) AS r;
    END
    ELSE IF @ActionId = 2   -- commit
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Work TABLE
            (
                Email varchar(50) NOT NULL PRIMARY KEY, FirstName varchar(50) NOT NULL, LastName varchar(50) NOT NULL, Gender int NOT NULL,
                DateOfBirth date NOT NULL, PhoneNumber varchar(10) NOT NULL, JoinDate date NULL, PhysicalAddress1 varchar(100) NULL,
                PhysicalAddress2 varchar(100) NULL, PhysicalCity varchar(50) NULL, StateId int NULL, PhysicalZipCode varchar(10) NULL,
                HomeNumber varchar(10) NULL, WorkNumber varchar(10) NULL, EducationLevel varchar(250) NULL, CollegeAttended varchar(250) NULL,
                HighSchoolAttended varchar(250) NULL, Occupation varchar(250) NULL, Interests varchar(250) NULL,
                Status int NULL, AccountId int NULL, RefId int NULL
            );
            DECLARE @Created TABLE (UserId int NOT NULL, Email varchar(50) NULL, FirstName varchar(50) NULL, LastName varchar(50) NULL);

            SELECT @RowCount = COUNT(*) FROM @Rows;

            INSERT INTO @Work (Email, FirstName, LastName, Gender, DateOfBirth, PhoneNumber, JoinDate, PhysicalAddress1, PhysicalAddress2, PhysicalCity,
                               StateId, PhysicalZipCode, HomeNumber, WorkNumber, EducationLevel, CollegeAttended, HighSchoolAttended, Occupation, Interests)
            SELECT x.Email, x.FirstName, x.LastName, x.Gender, x.DateOfBirth, x.PhoneNumber, x.JoinDate, NULLIF(x.PhysicalAddress1, ''),
                   NULLIF(x.PhysicalAddress2, ''), NULLIF(x.PhysicalCity, ''),
                   (SELECT TOP (1) s.ID FROM dbo.States_Full AS s WHERE s.StateAbbr = x.StateAbbr AND s.IsState = 1 ORDER BY s.ID),
                   NULLIF(x.PhysicalZipCode, ''), NULLIF(x.HomeNumber, ''), NULLIF(x.WorkNumber, ''), NULLIF(x.EducationLevel, ''),
                   NULLIF(x.CollegeAttended, ''), NULLIF(x.HighSchoolAttended, ''), NULLIF(x.Occupation, ''), NULLIF(x.Interests, '')
            FROM (SELECT r.*, ROW_NUMBER() OVER (PARTITION BY LTRIM(RTRIM(r.Email)) ORDER BY (SELECT NULL)) AS RowNo FROM @Rows AS r) AS x
            WHERE x.RowNo = 1;

            -- classified again under lock (the API's check may be stale)
            UPDATE w
            SET w.AccountId = a.UserId, w.RefId = r.Ref_DonorId,
                w.Status = CASE WHEN a.UserId IS NULL THEN 1
                                WHEN a.OrgId = @OrgId AND a.IsDeleted = 1 THEN 4
                                WHEN a.OrgId = @OrgId THEN 2
                                WHEN a.IsDeleted = 1 THEN 5
                                WHEN r.Ref_DonorId IS NULL THEN 3
                                WHEN r.IsDeleted = 1 THEN 4
                                ELSE 2 END
            FROM @Work AS w
            OUTER APPLY (SELECT TOP (1) u.UserId, u.OrgId, CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END AS IsDeleted
                         FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK)
                         WHERE u.Email = w.Email
                         ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId) AS a
            OUTER APPLY (SELECT TOP (1) rd.Ref_DonorId, CASE WHEN rd.IsDeleted = 1 THEN 1 ELSE 0 END AS IsDeleted
                         FROM Donor.Ref_DonorDetails AS rd WITH (UPDLOCK, HOLDLOCK)
                         WHERE rd.DonorId = a.UserId AND rd.OrgId = @OrgId
                         ORDER BY CASE WHEN rd.IsDeleted = 1 THEN 1 ELSE 0 END, rd.Ref_DonorId) AS r;

            -- New: the accounts, without a password
            INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Gender, Email, PasswordEncrypted, PhoneNumber, DOB, JoinedDate, DMSRoleId,
                                         IsDMSAccess, CreatedDate, CreatedBy, SharedBy, SharedOn, Sharedthrough, PhysicalAddress1, PhysicalAddress2,
                                         PhysicalCity, PhysicalZipCode, PhysicalState, PhysicalCountry, SameasPhysicalAddress, MailingAddress1,
                                         MailingAddress2, MailingCity, MailingZipCode, MailingState, MailingCountry, IsCreated, IsDeleted, Issubscribed,
                                         IsLastInsertedRow, IsOptionCUser, IsPublicUserSignUp, IsDMSRoleChanged, HomeNumber, WorkNumber, EducationLevel,
                                         CollegeAttended, HighSchoolAttended, Occupation, Interests)
            OUTPUT inserted.UserId, inserted.Email, inserted.FirstName, inserted.LastName INTO @Created (UserId, Email, FirstName, LastName)
            SELECT @OrgId, 1, w.FirstName, w.LastName, w.Gender, w.Email, NULL, w.PhoneNumber, w.DateOfBirth, ISNULL(w.JoinDate, @Today), 3,
                   1, GETDATE(), @UserId, 0, GETDATE(), 5, w.PhysicalAddress1, w.PhysicalAddress2,
                   w.PhysicalCity, w.PhysicalZipCode, w.StateId, NULL, 1, w.PhysicalAddress1,
                   w.PhysicalAddress2, w.PhysicalCity, w.PhysicalZipCode, w.StateId, NULL, 2, 0, 1,
                   0, 0, 0, 0, w.HomeNumber, w.WorkNumber, w.EducationLevel,
                   w.CollegeAttended, w.HighSchoolAttended, w.Occupation, w.Interests
            FROM @Work AS w
            WHERE w.Status = 1;
            SET @CreatedCount = @@ROWCOUNT;

            -- Existing: a membership of the organisation
            INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted, Issubscribed,
                                                JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
            SELECT w.AccountId, @OrgId, @UserId, GETDATE(), 0, @UserId, 0, 1, 1, ISNULL(w.JoinDate, @Today), 3, 1, 0, 0, 0
            FROM @Work AS w
            WHERE w.Status = 3;
            SET @JoinedCount = @@ROWCOUNT;

            INSERT INTO @Created (UserId, Email, FirstName, LastName)
            SELECT u.UserId, u.Email, u.FirstName, u.LastName
            FROM @Work AS w
            INNER JOIN dbo.UserDetails AS u ON u.UserId = w.AccountId
            WHERE w.Status = 3;

            -- Deleted: reactivated (legacy), not added to the revert list
            UPDATE u SET u.IsDeleted = 0, u.ModifiedDate = GETDATE()
            FROM dbo.UserDetails AS u
            INNER JOIN @Work AS w ON w.AccountId = u.UserId AND w.Status = 4 AND w.RefId IS NULL;
            SET @JoinedCount += @@ROWCOUNT;

            UPDATE rd SET rd.IsDeleted = 0
            FROM Donor.Ref_DonorDetails AS rd
            INNER JOIN @Work AS w ON w.RefId = rd.Ref_DonorId AND w.Status = 4;
            SET @JoinedCount += @@ROWCOUNT;

            SET @SkippedCount = @RowCount - @CreatedCount - @JoinedCount;

            IF EXISTS (SELECT 1 FROM @Created)
            BEGIN
                DELETE FROM Donor.LastImporteddonors WHERE OrgId = @OrgId;

                INSERT INTO Donor.LastImporteddonors (UserId, Email, Firstname, Lastname, OrgId)
                SELECT c.UserId, c.Email, c.FirstName, c.LastName, @OrgId FROM @Created AS c;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Outcome, @CreatedCount AS CreatedCount, @JoinedCount AS JoinedCount, @SkippedCount AS SkippedCount;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- revert list: one page, then the total count
    BEGIN
        SELECT l.UserId, CONCAT(ISNULL(l.Lastname, ''), ', ', ISNULL(l.Firstname, '')) AS Name, ISNULL(l.Email, '') AS Email
        FROM Donor.LastImporteddonors AS l
        WHERE l.OrgId = @OrgId AND l.UserId IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.DonorId = l.UserId)
          AND NOT EXISTS (SELECT 1 FROM Donor.InKindOrCashInHand AS i WHERE i.DonatedDonorId = l.UserId AND i.DonationType IN (1, 2, 3))
          AND (@Search IS NULL OR l.Firstname LIKE @Search + '%' OR l.Lastname LIKE @Search + '%' OR l.Email LIKE @Search + '%')
        ORDER BY CASE WHEN @SortBy = 'email' AND @SortDescending = 0 THEN l.Email END ASC,
                 CASE WHEN @SortBy = 'email' AND @SortDescending = 1 THEN l.Email END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 0 THEN l.Lastname END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 0 THEN l.Firstname END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 1 THEN l.Lastname END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 1 THEN l.Firstname END DESC,
                 l.UserId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.LastImporteddonors AS l
        WHERE l.OrgId = @OrgId AND l.UserId IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.DonorId = l.UserId)
          AND NOT EXISTS (SELECT 1 FROM Donor.InKindOrCashInHand AS i WHERE i.DonatedDonorId = l.UserId AND i.DonationType IN (1, 2, 3))
          AND (@Search IS NULL OR l.Firstname LIKE @Search + '%' OR l.Lastname LIKE @Search + '%' OR l.Email LIKE @Search + '%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 4   -- revert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Revert TABLE (UserId int NOT NULL PRIMARY KEY);

            INSERT INTO @Revert (UserId)
            SELECT DISTINCT l.UserId
            FROM Donor.LastImporteddonors AS l WITH (UPDLOCK, HOLDLOCK)
            WHERE l.OrgId = @OrgId AND l.UserId IS NOT NULL
              AND NOT EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.DonorId = l.UserId)
              AND NOT EXISTS (SELECT 1 FROM Donor.InKindOrCashInHand AS i WHERE i.DonatedDonorId = l.UserId AND i.DonationType IN (1, 2, 3));
            SET @RowCount = @@ROWCOUNT;

            IF @RowCount > 0
            BEGIN
                UPDATE u SET u.IsDeleted = 1, u.ModifiedDate = GETDATE()
                FROM dbo.UserDetails AS u
                INNER JOIN @Revert AS v ON v.UserId = u.UserId
                WHERE u.OrgId = @OrgId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL);

                UPDATE rd SET rd.IsDeleted = 1
                FROM Donor.Ref_DonorDetails AS rd
                INNER JOIN @Revert AS v ON v.UserId = rd.DonorId
                WHERE rd.OrgId = @OrgId AND (rd.IsDeleted = 0 OR rd.IsDeleted IS NULL);

                DELETE FROM Donor.LastImporteddonors WHERE OrgId = @OrgId;
            END

            COMMIT TRANSACTION;
            SELECT CASE WHEN @RowCount > 0 THEN 1 ELSE 2 END AS Outcome, @RowCount AS RevertedCount;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
