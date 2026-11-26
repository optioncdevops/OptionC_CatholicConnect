-- Unicode user text (field audit 2026-11-25, owner decision: convert). Every Donor-owned column, procedure parameter, table-type column and
-- work-table column that holds free text a user types (and was varchar) becomes nvarchar of the same length, so a text in any script (Tamil,
-- accented letters) is stored and read back unchanged instead of turning into "?".
-- 1. Columns (ALTER COLUMN, same length, nullability kept, database collation; only while the column is still varchar; the script stops with
--    THROW 50001 if a column is in an index other than the one handled here):
--      Donor.Feedback.FeedBack and Response nvarchar(2000); Donor.GroupsDetails.GroupName nvarchar(100) and Purpose nvarchar(1000);
--      Donor.OrgDonationPurposeCategory.CategoryName nvarchar(100) (included column of IX_OrgDonationPurposeCategory_OrgId_IsDeleted: the
--      index is dropped before and re-created after, same definition as 014); Donor.InKindOrCashInHand.Description nvarchar(1000);
--      Donor.Ref_InKindOrGiftDetails.GiftType nvarchar(100); Donor.Ref_InHandChequeDetails.Reason nvarchar(500); Donor.Prayers.PrayerIntention
--      nvarchar(250); Donor.EventsSharedViaGroup.Description nvarchar(500); Survey.SurveyDetails.SurveyTitle nvarchar(100) (included column of
--      IX_SurveyDetails_OrgId_IsDeleted: dropped before and re-created after, same definition as 029); Survey.QuestionDetails.Question
--      nvarchar(250); Survey.DonorAnsweredDetails.Answer nvarchar(100).
--    The views and functions that read these tables are refreshed (sp_refreshsqlmodule) so their column metadata follows; one that cannot be
--    refreshed (a legacy object already broken) is reported with PRINT and left as it was.
-- 2. Table types (a type cannot be altered: while its text column is still varchar, the one procedure that uses it is dropped, the type is
--    dropped and re-created, and the procedure is re-created in part 3 of this script): Donor.SurveyQuestionList.QuestionText nvarchar(200)
--    (Donor.usp_Survey_Manage), Donor.SurveyAnswerList.AnswerText nvarchar(100) (Donor.usp_SurveyAnswer_Manage).
-- 3. Procedures re-created with CREATE OR ALTER from their latest text (012, 014, 015, 016, 021, 026, 028, 029, 030, 031, 032 are applied and
--    never edited), text unchanged except the types named here:
--      Donor.usp_Group_Manage (012): @GroupName nvarchar(100), @Purpose nvarchar(1000), @Search nvarchar(100).
--      Donor.usp_Category_Manage (014): @CategoryName nvarchar(100), @Search nvarchar(100).
--      Donor.usp_InHand_Manage (015): @GiftType nvarchar(100), @Description nvarchar(1000).
--      Donor.usp_Donation_Manage (016): @Reason nvarchar(500).
--      Donor.usp_Giving_Manage (021): @PrayerIntention nvarchar(200), @Comments nvarchar(200), @Search nvarchar(100), #Giving.GiftType
--          nvarchar(100). @Comments is stored in the legacy dbo.RecurringTransactions.RecurringStopedPurpose varchar(350), not converted (below).
--      Donor.usp_EventShare_Manage (026): @Description nvarchar(500), @Chosen.GroupName and #Shared.GroupName nvarchar(100).
--      Donor.usp_Feedback_Manage (028): @Feedback nvarchar(500), @Response nvarchar(500), @Replied nvarchar(2000).
--      Donor.usp_Survey_Manage (029): @SurveyTitle nvarchar(100).
--      Donor.usp_SurveyAnswer_Manage (030): @Given.AnswerText nvarchar(100), @Mine.Answer nvarchar(100).
--      Donor.usp_SurveyReport_Manage (031): #All.Answer and #Ans.Answer nvarchar(100).
--      Donor.usp_SurveyShare_Manage (032): #Groups.GroupName nvarchar(100).
--    Their ActionIds, parameters (names, order, defaults), outcomes and result sets are unchanged; any other @ActionId is still raised with
--    THROW 50001.
-- Not converted (reported to the owner): the shared dbo tables dbo.UserDetails (addresses, education, college, high school, occupation,
-- interests) and dbo.Organizations (name, address), and dbo.RecurringTransactions.RecurringStopedPurpose. They are common objects read by the
-- legacy applications and by dbo.usp_CfrSync_Manage (040 to 042, the CFR synchronisation that sends them to the other systems as they are);
-- changing them is a cross-application decision, so their Donor procedures keep varchar parameters. Names, cities, e-mails, phone and zip
-- codes stay varchar: the validators accept only ASCII letters, digits and signs in them (AuthenticationLimits.LettersPattern, EmailPattern,
-- ProfileLimits.PhonePattern, ZipCodePattern).
-- Indexes relied on: IX_OrgDonationPurposeCategory_OrgId_IsDeleted (re-created as in 014), IX_SurveyDetails_OrgId_IsDeleted (as in 029); the predicates and plans of the procedures are
-- unchanged (each converted column is compared with a parameter of its own type; the prefix searches on legacy varchar columns such as
-- dbo.Organizations.OrganizationName were already scans of unindexed columns). The 100,000-row check is waived by the owner for every Donor
-- phase.
-- Depends on: 008, 012, 014, 015, 016, 021, 026, 028, 029, 030, 031, 032 (and what they depend on). Safe to run more than once. Run with
-- sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- 1. Columns
DECLARE @Columns TABLE (RowNo int IDENTITY(1, 1) PRIMARY KEY, TableName sysname NOT NULL, ColumnName sysname NOT NULL);
INSERT INTO @Columns (TableName, ColumnName)
VALUES (N'Donor.Feedback', N'FeedBack'), (N'Donor.Feedback', N'Response'), (N'Donor.GroupsDetails', N'GroupName'), (N'Donor.GroupsDetails', N'Purpose'),
       (N'Donor.OrgDonationPurposeCategory', N'CategoryName'), (N'Donor.InKindOrCashInHand', N'Description'), (N'Donor.Ref_InKindOrGiftDetails', N'GiftType'),
       (N'Donor.Ref_InHandChequeDetails', N'Reason'), (N'Donor.Prayers', N'PrayerIntention'), (N'Donor.EventsSharedViaGroup', N'Description'),
       (N'Survey.SurveyDetails', N'SurveyTitle'), (N'Survey.QuestionDetails', N'Question'), (N'Survey.DonorAnsweredDetails', N'Answer');

IF EXISTS (SELECT 1 FROM sys.columns AS c WHERE c.object_id = OBJECT_ID(N'Donor.OrgDonationPurposeCategory') AND c.name = N'CategoryName' AND TYPE_NAME(c.user_type_id) = N'varchar')
   AND EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OrgDonationPurposeCategory_OrgId_IsDeleted' AND object_id = OBJECT_ID(N'Donor.OrgDonationPurposeCategory'))
    DROP INDEX IX_OrgDonationPurposeCategory_OrgId_IsDeleted ON Donor.OrgDonationPurposeCategory;

IF EXISTS (SELECT 1 FROM sys.columns AS c WHERE c.object_id = OBJECT_ID(N'Survey.SurveyDetails') AND c.name = N'SurveyTitle' AND TYPE_NAME(c.user_type_id) = N'varchar')
   AND EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SurveyDetails_OrgId_IsDeleted' AND object_id = OBJECT_ID(N'Survey.SurveyDetails'))
    DROP INDEX IX_SurveyDetails_OrgId_IsDeleted ON Survey.SurveyDetails;

DECLARE @RowNo int = 1, @Last int = (SELECT MAX(RowNo) FROM @Columns), @Table sysname, @Column sysname, @Sql nvarchar(max);
WHILE @RowNo <= @Last
BEGIN
    SELECT @Table = TableName, @Column = ColumnName FROM @Columns WHERE RowNo = @RowNo;

    IF EXISTS (SELECT 1 FROM sys.columns AS c WHERE c.object_id = OBJECT_ID(@Table) AND c.name = @Column AND TYPE_NAME(c.user_type_id) = N'varchar')
    BEGIN
        IF EXISTS (SELECT 1 FROM sys.index_columns AS ic INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                   WHERE ic.object_id = OBJECT_ID(@Table) AND c.name = @Column)
            THROW 50001, 'A column to convert is part of an index; convert it by hand.', 1;

        SELECT @Sql = N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(c.object_id)) + N'.' + QUOTENAME(OBJECT_NAME(c.object_id))
                    + N' ALTER COLUMN ' + QUOTENAME(c.name) + N' nvarchar(' + CASE WHEN c.max_length = -1 THEN N'max' ELSE CAST(c.max_length AS nvarchar(10)) END + N')'
                    + CASE WHEN c.is_nullable = 1 THEN N' NULL;' ELSE N' NOT NULL;' END
        FROM sys.columns AS c
        WHERE c.object_id = OBJECT_ID(@Table) AND c.name = @Column;

        EXEC sys.sp_executesql @Sql;
        PRINT CONCAT(@Table, N'.', @Column, N' converted to nvarchar.');
    END

    SET @RowNo += 1;
END

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OrgDonationPurposeCategory_OrgId_IsDeleted' AND object_id = OBJECT_ID(N'Donor.OrgDonationPurposeCategory'))
    CREATE INDEX IX_OrgDonationPurposeCategory_OrgId_IsDeleted ON Donor.OrgDonationPurposeCategory (OrgId, IsDeleted) INCLUDE (CategoryName);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SurveyDetails_OrgId_IsDeleted' AND object_id = OBJECT_ID(N'Survey.SurveyDetails'))
    CREATE INDEX IX_SurveyDetails_OrgId_IsDeleted ON Survey.SurveyDetails (OrgId, IsDeleted, IsDefault) INCLUDE (EventId, SurveyTitle, EMSEventId, ImageName);

DECLARE @Modules TABLE (RowNo int IDENTITY(1, 1) PRIMARY KEY, ModuleName nvarchar(300) NOT NULL);
INSERT INTO @Modules (ModuleName)
SELECT DISTINCT QUOTENAME(OBJECT_SCHEMA_NAME(d.referencing_id)) + N'.' + QUOTENAME(OBJECT_NAME(d.referencing_id))
FROM sys.sql_expression_dependencies AS d
INNER JOIN sys.objects AS o ON o.object_id = d.referencing_id
WHERE d.referenced_id IN (SELECT OBJECT_ID(TableName) FROM @Columns) AND o.type IN ('V', 'IF', 'TF', 'FN') AND OBJECTPROPERTY(o.object_id, 'IsSchemaBound') = 0;

DECLARE @Module nvarchar(300);
SELECT @RowNo = 1, @Last = (SELECT MAX(RowNo) FROM @Modules);
WHILE @RowNo <= @Last
BEGIN
    SELECT @Module = ModuleName FROM @Modules WHERE RowNo = @RowNo;
    BEGIN TRY
        EXEC sys.sp_refreshsqlmodule @name = @Module;
    END TRY
    BEGIN CATCH
        PRINT CONCAT(N'Not refreshed (left as it was): ', @Module, N': ', ERROR_MESSAGE());
    END CATCH
    SET @RowNo += 1;
END
GO

-- 2. Table types
IF EXISTS (SELECT 1 FROM sys.table_types AS tt INNER JOIN sys.columns AS c ON c.object_id = tt.type_table_object_id
           WHERE tt.user_type_id = TYPE_ID(N'Donor.SurveyQuestionList') AND c.name = N'QuestionText' AND TYPE_NAME(c.user_type_id) = N'varchar')
BEGIN
    DROP PROCEDURE IF EXISTS Donor.usp_Survey_Manage;
    DROP TYPE Donor.SurveyQuestionList;
END
GO

IF TYPE_ID(N'Donor.SurveyQuestionList') IS NULL
    CREATE TYPE Donor.SurveyQuestionList AS TABLE
    (
        RowNo        int           NOT NULL PRIMARY KEY,
        QuestionId   int           NOT NULL,
        QuestionText nvarchar(200) NOT NULL,
        QuestionType tinyint       NOT NULL,
        SortOrder    int           NOT NULL
    );
GO

IF EXISTS (SELECT 1 FROM sys.table_types AS tt INNER JOIN sys.columns AS c ON c.object_id = tt.type_table_object_id
           WHERE tt.user_type_id = TYPE_ID(N'Donor.SurveyAnswerList') AND c.name = N'AnswerText' AND TYPE_NAME(c.user_type_id) = N'varchar')
BEGIN
    DROP PROCEDURE IF EXISTS Donor.usp_SurveyAnswer_Manage;
    DROP TYPE Donor.SurveyAnswerList;
END
GO

IF TYPE_ID(N'Donor.SurveyAnswerList') IS NULL
    CREATE TYPE Donor.SurveyAnswerList AS TABLE
    (
        QuestionId int           NOT NULL,
        OptionId   int           NULL,
        AnswerText nvarchar(100) NULL
    );
GO

-- 3. Procedures
CREATE OR ALTER PROCEDURE Donor.usp_Group_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @GroupId        int           = NULL,
    @GroupName      nvarchar(100) = NULL,
    @Purpose        nvarchar(1000) = NULL,
    @IsFamilyGroup  bit           = 0,
    @MemberId       int           = NULL,
    @InvitationId   int           = NULL,
    @Accept         bit           = NULL,
    @Members        Donor.GroupMemberList READONLY,
    @MemberUpdates  Donor.GroupMemberUpdateList READONLY,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int, @GroupFound bit = 0, @GroupIsFamily bit, @GroupCreatedBy int, @MyMemberId int, @MyStatusId int, @MyIsAdmin bit,
            @IsGroupAdmin bit = 0, @RowsAffected int = 0, @Email varchar(50), @TargetDonorId int, @TargetIsCreator bit, @NewAdminId int;

    IF @GroupId IS NOT NULL
    BEGIN
        SELECT @GroupFound = 1, @GroupIsFamily = CAST(ISNULL(g.IsFamilyGroup, 0) AS bit), @GroupCreatedBy = g.CreatedBy
        FROM Donor.GroupsDetails AS g
        WHERE g.GroupId = @GroupId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL);

        -- the caller's own row of the group (at most one per account; the joined one first)
        SELECT TOP (1) @MyMemberId = gm.GMemberId, @MyStatusId = gm.StatusId, @MyIsAdmin = CAST(ISNULL(gm.IsGroupAdmin, 0) AS bit)
        FROM Donor.DonorGroupMembers AS gm
        WHERE gm.GroupId = @GroupId AND gm.DonorId = @UserId AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND gm.StatusId <> 5
        ORDER BY CASE gm.StatusId WHEN 2 THEN 0 WHEN 1 THEN 1 ELSE 2 END, gm.GMemberId;

        SET @IsGroupAdmin = CASE WHEN @GroupFound = 1 AND @MyStatusId = 2 AND @MyIsAdmin = 1 THEN 1 ELSE 0 END;
    END

    IF @ActionId = 1        -- create
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Donor.GroupsDetails (GroupName, GroupImage, CreatedBy, CreatedDate, IsDeleted, OrgId, Purpose, IsFamilyGroup, IsOptionCGroup)
            VALUES (@GroupName, '', @UserId, GETDATE(), 0, @OrgId, @Purpose, ISNULL(@IsFamilyGroup, 0), 0);
            SET @GroupId = CAST(SCOPE_IDENTITY() AS int);

            SELECT @Email = u.Email FROM dbo.UserDetails AS u WHERE u.UserId = @UserId;

            INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, InvitedAlready, StatusId, InvitedDate, AcceptedDate, IsGroupMemberExit,
                                                 IsDeleted, IsNewToSystem, IsMailSent, Email, InvitedBy, IsSuperAdmin, IsReaded, Issubscribed)
            VALUES (@GroupId, @UserId, 1, 1, 2, GETDATE(), GETDATE(), 0, 0, 0, 0, @Email, @UserId, 1, 1, 1);

            COMMIT TRANSACTION;
            SELECT 1 AS Outcome, @GroupId AS GroupId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        IF @GroupFound = 0 OR @MyMemberId IS NULL
            SET @Outcome = 2;
        ELSE IF @IsGroupAdmin = 0
            SET @Outcome = 3;
        ELSE
        BEGIN
            UPDATE Donor.GroupsDetails SET GroupName = @GroupName, Purpose = @Purpose WHERE GroupId = @GroupId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        IF @GroupFound = 0 OR (@MyMemberId IS NULL AND @GroupCreatedBy <> @UserId)
            SET @Outcome = 2;
        ELSE IF @GroupCreatedBy <> @UserId AND @IsGroupAdmin = 0
            SET @Outcome = 3;
        ELSE
        BEGIN
            UPDATE Donor.GroupsDetails SET IsDeleted = 1, DeletedBy = @UserId WHERE GroupId = @GroupId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE IF @ActionId = 4   -- get: header, then the members
    BEGIN
        DECLARE @CanView bit = CASE WHEN @GroupFound = 1 AND @MyStatusId IN (1, 2) THEN 1 ELSE 0 END;

        SELECT g.GroupId, g.GroupName, ISNULL(g.Purpose, '') AS Purpose, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup, g.CreatedDate,
               CAST(CASE WHEN g.CreatedBy = @UserId THEN 1 ELSE 0 END AS bit) AS IsCreator, @IsGroupAdmin AS IsGroupAdmin, @MyStatusId AS MyStatusId,
               @MyMemberId AS MyMemberId
        FROM Donor.GroupsDetails AS g
        WHERE @CanView = 1 AND g.GroupId = @GroupId;

        SELECT gm.GMemberId AS MemberId, gm.DonorId, CONCAT(ISNULL(u.LastName, ''), ', ', u.FirstName) AS Name, u.Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber,
               CAST(ISNULL(gm.IsGroupAdmin, 0) AS bit) AS IsGroupAdmin, CAST(CASE WHEN gm.IsSuperAdmin = 1 THEN 1 ELSE 0 END AS bit) AS IsCreator,
               NULLIF(gm.RelationType, 0) AS RelationType, ISNULL(rt.RelationType, '') AS RelationTypeName, gm.StatusId,
               CASE gm.StatusId WHEN 1 THEN 'Invited' WHEN 2 THEN 'Joined' WHEN 3 THEN 'Rejected' ELSE 'Exited' END AS StatusName,
               gm.AcceptedDate AS JoinedOn, gm.ExitDate
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN dbo.UserDetails AS u ON u.UserId = gm.DonorId
        LEFT JOIN dbo.RelationTypes AS rt ON rt.RelationId = gm.RelationType
        WHERE @CanView = 1 AND gm.GroupId = @GroupId AND gm.DonorId > 0 AND gm.StatusId <> 5 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
        ORDER BY CASE WHEN gm.IsSuperAdmin = 1 THEN 0 WHEN gm.IsGroupAdmin = 1 THEN 1 ELSE 2 END, u.LastName, u.FirstName, gm.GMemberId;
    END
    ELSE IF @ActionId IN (5, 6)   -- created groups / referred groups: one page, then the total count
    BEGIN
        DECLARE @Rows TABLE (GroupId int NOT NULL, MemberId int NOT NULL, StatusId int NOT NULL, IsGroupAdmin bit NOT NULL, IsSubscribed bit NOT NULL,
                             IsRead bit NOT NULL, InvitedById int NULL);

        INSERT INTO @Rows (GroupId, MemberId, StatusId, IsGroupAdmin, IsSubscribed, IsRead, InvitedById)
        SELECT gm.GroupId, gm.GMemberId, gm.StatusId, CAST(CASE WHEN gm.StatusId = 2 THEN ISNULL(gm.IsGroupAdmin, 0) ELSE 0 END AS bit),
               CAST(ISNULL(gm.Issubscribed, 1) AS bit), CAST(ISNULL(gm.IsReaded, 0) AS bit), gm.InvitedBy
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE gm.DonorId = @UserId AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
          AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND (@Search IS NULL OR g.GroupName LIKE @Search + '%')
          AND ((@ActionId = 5 AND g.CreatedBy = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0)
            OR (@ActionId = 6 AND (gm.StatusId = 1 OR (gm.StatusId = 2 AND g.CreatedBy <> @UserId AND ISNULL(gm.IsGroupMemberExit, 0) = 0))));

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup, ISNULL(g.Purpose, '') AS Purpose, g.CreatedDate,
               (SELECT COUNT(*) FROM Donor.DonorGroupMembers AS c
                WHERE c.GroupId = g.GroupId AND c.StatusId = 2 AND c.DonorId > 0 AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL)) AS ActiveMemberCount,
               CASE WHEN iv.UserId IS NULL THEN '' ELSE CONCAT(ISNULL(iv.LastName, ''), ', ', iv.FirstName) END AS InvitedBy,
               r.StatusId AS MyStatusId, r.MemberId AS MyMemberId, r.IsGroupAdmin, r.IsSubscribed, r.IsRead,
               CAST(CASE WHEN g.CreatedBy = @UserId THEN 1 ELSE 0 END AS bit) AS IsCreator
        FROM @Rows AS r
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = r.GroupId
        LEFT JOIN dbo.UserDetails AS iv ON iv.UserId = r.InvitedById AND @ActionId = 6
        ORDER BY CASE WHEN @SortBy = 'created' AND @SortDescending = 0 THEN g.CreatedDate END ASC,
                 CASE WHEN @SortBy = 'created' AND @SortDescending = 1 THEN g.CreatedDate END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'created' AND @SortDescending = 0 THEN g.GroupName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'created' AND @SortDescending = 1 THEN g.GroupName END DESC,
                 g.GroupId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 7   -- invite
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Invite TABLE (Email varchar(50) NOT NULL PRIMARY KEY, IsGroupAdmin bit NOT NULL, RelationType int NULL, AccountId int NULL,
                                   MemberId int NULL, MemberStatusId int NULL, PlaceholderId int NULL, Result tinyint NOT NULL DEFAULT (0));
            -- Result: 1 already invited or joined, 2 invited again, 3 placeholder linked, 4 new member, 5 pending (unknown e-mail)

            IF @GroupFound = 0 OR @MyMemberId IS NULL
                SET @Outcome = 2;
            ELSE IF @IsGroupAdmin = 0
                SET @Outcome = 3;
            ELSE
            BEGIN
                INSERT INTO @Invite (Email, IsGroupAdmin, RelationType)
                SELECT x.Email, x.IsGroupAdmin, x.RelationType
                FROM (SELECT LTRIM(RTRIM(m.Email)) AS Email, m.IsGroupAdmin, m.RelationType,
                             ROW_NUMBER() OVER (PARTITION BY LTRIM(RTRIM(m.Email)) ORDER BY m.IsGroupAdmin DESC) AS RowNo
                      FROM @Members AS m WHERE LTRIM(RTRIM(m.Email)) <> '') AS x
                WHERE x.RowNo = 1;

                UPDATE i SET i.AccountId = (SELECT TOP (1) u.UserId FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK) WHERE u.Email = i.Email
                                            ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId)
                FROM @Invite AS i;

                UPDATE i SET i.MemberId = gm.GMemberId, i.MemberStatusId = CASE WHEN gm.IsDeleted = 1 THEN 5 ELSE gm.StatusId END
                FROM @Invite AS i
                CROSS APPLY (SELECT TOP (1) x.GMemberId, x.StatusId, x.IsDeleted FROM Donor.DonorGroupMembers AS x WITH (UPDLOCK, HOLDLOCK)
                             WHERE x.GroupId = @GroupId AND x.DonorId = i.AccountId
                             ORDER BY CASE WHEN x.StatusId IN (1, 2) AND ISNULL(x.IsDeleted, 0) = 0 THEN 0 ELSE 1 END, x.GMemberId) AS gm
                WHERE i.AccountId IS NOT NULL;

                UPDATE i SET i.PlaceholderId = p.GMemberId
                FROM @Invite AS i
                CROSS APPLY (SELECT TOP (1) x.GMemberId FROM Donor.DonorGroupMembers AS x WITH (UPDLOCK, HOLDLOCK)
                             WHERE x.GroupId = @GroupId AND x.DonorId = 0 AND x.Email = i.Email AND x.StatusId = 1 AND (x.IsDeleted = 0 OR x.IsDeleted IS NULL)
                             ORDER BY x.GMemberId) AS p;

                UPDATE @Invite
                SET Result = CASE WHEN AccountId IS NULL AND PlaceholderId IS NOT NULL THEN 1
                                  WHEN AccountId IS NULL THEN 5
                                  WHEN MemberId IS NOT NULL AND MemberStatusId IN (1, 2) THEN 1
                                  WHEN MemberId IS NOT NULL THEN 2
                                  WHEN PlaceholderId IS NOT NULL THEN 3
                                  ELSE 4 END;

                -- rejected, exited or deleted members are invited again (legacy SaveGroupMemberDetails ActionId 2)
                UPDATE gm
                SET gm.StatusId = 1, gm.IsGroupAdmin = i.IsGroupAdmin, gm.IsGroupMemberExit = 0, gm.ExitDate = NULL, gm.RejectedDate = NULL, gm.IsDeleted = 0,
                    gm.Deletedby = 0, gm.InvitedBy = @UserId, gm.IsReaded = 0, gm.InvitedDate = GETDATE(), gm.AcceptedDate = NULL, gm.RelationType = 0,
                    gm.Issubscribed = 0
                FROM Donor.DonorGroupMembers AS gm
                INNER JOIN @Invite AS i ON i.MemberId = gm.GMemberId AND i.Result = 2;

                -- a placeholder of an e-mail that has an account by now is linked to the account
                UPDATE gm SET gm.DonorId = i.AccountId, gm.IsNewToSystem = 0, gm.IsGroupAdmin = i.IsGroupAdmin
                FROM Donor.DonorGroupMembers AS gm
                INNER JOIN @Invite AS i ON i.PlaceholderId = gm.GMemberId AND i.Result = 3;

                INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, InvitedAlready, StatusId, InvitedDate, IsGroupMemberExit, IsDeleted,
                                                     IsNewToSystem, IsMailSent, Email, InvitedBy, IsSuperAdmin, IsReaded, Issubscribed, RelationType)
                SELECT @GroupId, i.AccountId, i.IsGroupAdmin, 1, 1, GETDATE(), 0, 0, 0, 0, u.Email, @UserId, 0, 0, 1,
                       CASE WHEN @GroupIsFamily = 1 THEN i.RelationType END
                FROM @Invite AS i
                INNER JOIN dbo.UserDetails AS u ON u.UserId = i.AccountId
                WHERE i.Result = 4;

                INSERT INTO Donor.Ref_NewGroupMemberDetails (GroupId, Email, InvitedBy, InvitedOn, IsEmailSent)
                SELECT @GroupId, i.Email, @UserId, GETDATE(), 0
                FROM @Invite AS i
                WHERE i.Result = 5 AND NOT EXISTS (SELECT 1 FROM Donor.Ref_NewGroupMemberDetails AS n WHERE n.GroupId = @GroupId AND n.Email = i.Email);

                INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, InvitedAlready, StatusId, InvitedDate, IsGroupMemberExit, IsDeleted,
                                                     IsNewToSystem, IsMailSent, Email, InvitedBy, IsSuperAdmin, IsReaded, Issubscribed)
                SELECT @GroupId, 0, 0, 1, 1, GETDATE(), 0, 0, 1, 0, i.Email, @UserId, 0, 0, 1
                FROM @Invite AS i
                WHERE i.Result = 5;

                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;

            SELECT @Outcome AS Outcome, (SELECT COUNT(*) FROM @Invite WHERE Result IN (2, 3, 4)) AS Invited,
                   (SELECT COUNT(*) FROM @Invite WHERE Result = 5) AS Pending;
            SELECT i.Email FROM @Invite AS i WHERE i.Result = 1 ORDER BY i.Email;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- update members
    BEGIN
        IF @GroupFound = 0 OR @MyMemberId IS NULL
            SET @Outcome = 2;
        ELSE IF @IsGroupAdmin = 0
            SET @Outcome = 3;
        ELSE IF EXISTS (SELECT 1 FROM @MemberUpdates AS m WHERE m.RelationType IS NOT NULL AND m.RelationType NOT IN (101, 102))
            SET @Outcome = 7;
        ELSE
        BEGIN
            UPDATE gm
            SET gm.IsGroupAdmin = CASE WHEN gm.IsSuperAdmin = 1 THEN 1 ELSE m.IsGroupAdmin END,
                gm.RelationType = CASE WHEN @GroupIsFamily = 1 THEN m.RelationType ELSE gm.RelationType END
            FROM Donor.DonorGroupMembers AS gm
            INNER JOIN @MemberUpdates AS m ON m.MemberId = gm.GMemberId
            WHERE gm.GroupId = @GroupId AND gm.DonorId > 0 AND gm.StatusId IN (1, 2) AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL);

            SET @RowsAffected = @@ROWCOUNT;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, @RowsAffected AS RowsAffected;
    END
    ELSE IF @ActionId = 9   -- respond to the caller's own invitation
    BEGIN
        IF @GroupFound = 0 OR ISNULL(@MyStatusId, 0) <> 1
            SET @Outcome = 2;
        ELSE
        BEGIN
            IF @Accept = 1
                UPDATE Donor.DonorGroupMembers SET StatusId = 2, AcceptedDate = GETDATE(), IsReaded = 1 WHERE GMemberId = @MyMemberId;
            ELSE
                UPDATE Donor.DonorGroupMembers SET StatusId = 3, RejectedDate = GETDATE(), IsReaded = 1 WHERE GMemberId = @MyMemberId;

            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE IF @ActionId = 10  -- exit
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @GroupFound = 0
                SET @Outcome = 2;
            ELSE IF ISNULL(@MyStatusId, 0) <> 2
                SET @Outcome = 4;
            ELSE
            BEGIN
                UPDATE Donor.DonorGroupMembers SET StatusId = 4, ExitDate = GETDATE(), IsGroupMemberExit = 1, IsSuperAdmin = 0 WHERE GMemberId = @MyMemberId;

                IF @MyIsAdmin = 1
                BEGIN
                    SELECT TOP (1) @NewAdminId = gm.GMemberId
                    FROM Donor.DonorGroupMembers AS gm WITH (UPDLOCK, HOLDLOCK)
                    WHERE gm.GroupId = @GroupId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupAdmin, 0) = 0 AND gm.DonorId > 0
                      AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
                    ORDER BY gm.InvitedDate, gm.GMemberId;

                    IF @NewAdminId IS NOT NULL
                        UPDATE Donor.DonorGroupMembers SET IsGroupAdmin = 1 WHERE GMemberId = @NewAdminId;
                END

                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 11  -- remove a member
    BEGIN
        SELECT @TargetDonorId = gm.DonorId, @TargetIsCreator = CAST(CASE WHEN gm.IsSuperAdmin = 1 OR gm.DonorId = @GroupCreatedBy THEN 1 ELSE 0 END AS bit)
        FROM Donor.DonorGroupMembers AS gm
        WHERE gm.GMemberId = @MemberId AND gm.GroupId = @GroupId AND gm.DonorId > 0 AND gm.StatusId IN (1, 2) AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL);

        IF @GroupFound = 0 OR @MyMemberId IS NULL
            SET @Outcome = 2;
        ELSE IF @IsGroupAdmin = 0
            SET @Outcome = 3;
        ELSE IF @TargetDonorId IS NULL
            SET @Outcome = 2;
        ELSE IF @TargetDonorId = @UserId
            SET @Outcome = 6;
        ELSE IF @TargetIsCreator = 1
            SET @Outcome = 5;
        ELSE
        BEGIN
            UPDATE Donor.DonorGroupMembers SET IsDeleted = 1, Deletedby = @UserId, StatusId = 5 WHERE GMemberId = @MemberId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE IF @ActionId = 12  -- pending invitations
    BEGIN
        SET @Outcome = CASE WHEN @GroupFound = 0 OR @MyMemberId IS NULL THEN 2 WHEN @IsGroupAdmin = 0 THEN 3 ELSE 1 END;

        SELECT @Outcome AS Outcome;

        SELECT n.Id AS InvitationId, n.Email, CASE WHEN iv.UserId IS NULL THEN '' ELSE CONCAT(ISNULL(iv.LastName, ''), ', ', iv.FirstName) END AS InvitedBy,
               n.InvitedOn
        FROM Donor.Ref_NewGroupMemberDetails AS n
        LEFT JOIN dbo.UserDetails AS iv ON iv.UserId = n.InvitedBy
        WHERE @Outcome = 1 AND n.GroupId = @GroupId
          AND EXISTS (SELECT 1 FROM Donor.DonorGroupMembers AS p
                      WHERE p.GroupId = n.GroupId AND p.DonorId = 0 AND p.Email = n.Email AND p.StatusId = 1 AND (p.IsDeleted = 0 OR p.IsDeleted IS NULL))
        ORDER BY n.InvitedOn, n.Id;
    END
    ELSE IF @ActionId = 13  -- delete a pending invitation (both rows)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Email = n.Email FROM Donor.Ref_NewGroupMemberDetails AS n WITH (UPDLOCK, HOLDLOCK) WHERE n.Id = @InvitationId AND n.GroupId = @GroupId;

            IF @GroupFound = 0 OR @MyMemberId IS NULL
                SET @Outcome = 2;
            ELSE IF @IsGroupAdmin = 0
                SET @Outcome = 3;
            ELSE IF @Email IS NULL
                SET @Outcome = 2;
            ELSE
            BEGIN
                DELETE FROM Donor.DonorGroupMembers WHERE GroupId = @GroupId AND DonorId = 0 AND Email = @Email AND StatusId = 1;
                DELETE FROM Donor.Ref_NewGroupMemberDetails WHERE Id = @InvitationId AND GroupId = @GroupId;
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 14  -- mark the caller's own invitation read
    BEGIN
        IF @GroupFound = 0 OR ISNULL(@MyStatusId, 0) <> 1
            SET @Outcome = 2;
        ELSE
        BEGIN
            UPDATE Donor.DonorGroupMembers SET IsReaded = 1 WHERE GMemberId = @MyMemberId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_Category_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @CategoryId     int          = NULL,
    @CategoryName   nvarchar(100) = NULL,
    @IncludeDeleted bit          = 0,
    @PageNumber     int          = 1,
    @PageSize       int          = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)  = NULL,
    @SortDescending bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int;
    DECLARE @GlobalOrgId int = -1;

    IF @ActionId IN (1, 2)   -- create, update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c WITH (UPDLOCK, HOLDLOCK)
                                             WHERE c.CategoryId = @CategoryId AND c.OrgId = @OrgId AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL))
                SET @Outcome = 2;
            ELSE IF EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c WITH (UPDLOCK, HOLDLOCK)
                            WHERE c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL) AND c.CategoryName = @CategoryName
                              AND (@ActionId = 1 OR c.CategoryId <> @CategoryId))
                SET @Outcome = 3;
            ELSE IF @ActionId = 1
            BEGIN
                INSERT INTO Donor.OrgDonationPurposeCategory (CategoryName, OrgId, IsDeleted, CreatedOn)
                VALUES (@CategoryName, @OrgId, 0, GETDATE());

                SET @CategoryId = CAST(SCOPE_IDENTITY() AS int);
                SET @Outcome = 1;
            END
            ELSE
            BEGIN
                UPDATE Donor.OrgDonationPurposeCategory SET CategoryName = @CategoryName, LastUpdatedOn = GETDATE() WHERE CategoryId = @CategoryId;
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @CategoryId ELSE 0 END AS CategoryId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft, own row only)
    BEGIN
        UPDATE Donor.OrgDonationPurposeCategory
        SET IsDeleted = 1, LastUpdatedOn = GETDATE()
        WHERE CategoryId = @CategoryId AND OrgId = @OrgId AND (IsDeleted = 0 OR IsDeleted IS NULL);

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 2 END AS Outcome, @CategoryId AS CategoryId;
    END
    ELSE IF @ActionId = 4   -- get
        SELECT c.CategoryId, c.CategoryName, CAST(ISNULL(c.IsDeleted, 0) AS bit) AS IsDeleted,
               CAST(CASE WHEN c.OrgId = @GlobalOrgId THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.CategoryId = @CategoryId AND c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL);
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        SELECT c.CategoryId, c.CategoryName, CAST(ISNULL(c.IsDeleted, 0) AS bit) AS IsDeleted,
               CAST(CASE WHEN c.OrgId = @GlobalOrgId THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId)
          AND (@IncludeDeleted = 1 OR c.IsDeleted = 0 OR c.IsDeleted IS NULL)
          AND (@Search IS NULL OR c.CategoryName LIKE @Search + '%')
        ORDER BY CASE WHEN @SortDescending = 0 THEN c.CategoryName END ASC,
                 CASE WHEN @SortDescending = 1 THEN c.CategoryName END DESC,
                 c.CategoryId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId)
          AND (@IncludeDeleted = 1 OR c.IsDeleted = 0 OR c.IsDeleted IS NULL)
          AND (@Search IS NULL OR c.CategoryName LIKE @Search + '%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- picker
        SELECT c.CategoryId, c.CategoryName, CAST(CASE WHEN c.OrgId = @GlobalOrgId THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL)
        ORDER BY c.CategoryName, c.CategoryId;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_InHand_Manage
    @ActionId      int,
    @OrgId         int,
    @UserId        int,
    @IsNewDonor    bit            = 0,
    @DonorId       int            = NULL,
    @FirstName     varchar(50)    = NULL,
    @LastName      varchar(50)    = NULL,
    @Email         varchar(50)    = NULL,
    @PhoneNumber   varchar(10)    = NULL,
    @DonorTypeId   int            = NULL,
    @GroupId       int            = NULL,
    @IsOrgDonation bit            = 0,
    @EventId       int            = NULL,
    @CategoryId    int            = NULL,
    @DonationType  int            = NULL,
    @Amount        decimal(18, 2) = NULL,
    @GiftType      nvarchar(100)  = NULL,
    @GiftQuantity  int            = NULL,
    @Lines         Donor.InKindLineList READONLY,
    @ChequeNumber  varchar(30)    = NULL,
    @AccountNumber varchar(30)    = NULL,
    @ChequeDate    date           = NULL,
    @Description   nvarchar(1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @AccountId int, @AccountOrgId int, @AccountDeleted bit, @RefId int, @RefDeleted bit, @InHandId int,
            @IsInkindEvent bit = 0, @HasOfferedItems bit = 0, @Now datetime = GETDATE();

    IF @ActionId = 1        -- create
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            -- a. the donor
            IF @IsNewDonor = 1
            BEGIN
                SELECT TOP (1) @AccountId = u.UserId, @AccountOrgId = u.OrgId, @AccountDeleted = CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END
                FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK)
                WHERE u.Email = @Email
                ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId;

                SET @DonorTypeId = 1;
                SET @GroupId = 0;

                IF @AccountId IS NOT NULL AND @AccountOrgId <> @OrgId AND @AccountDeleted = 1
                    SET @Outcome = 8;
                ELSE IF @AccountId IS NOT NULL
                    SET @Outcome = 6;
            END
            ELSE IF @DonorTypeId = 1
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Donor.fn_OrganizationMember(@OrgId) AS m
                               WHERE m.UserId = @DonorId AND m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId = 3 AND m.IsDMSAccess = 1)
                    SET @Outcome = 2;
                SET @GroupId = 0;
            END
            ELSE IF @DonorTypeId = 2
            BEGIN
                IF NOT EXISTS (SELECT 1
                               FROM Donor.GroupsDetails AS g
                               INNER JOIN Donor.DonorGroupMembers AS gm ON gm.GroupId = g.GroupId
                               INNER JOIN Donor.fn_OrganizationMember(@OrgId) AS m ON m.UserId = gm.DonorId
                               WHERE g.GroupId = @GroupId AND g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                                 AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
                                 AND gm.DonorId = @DonorId AND gm.StatusId = 2 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
                                 AND m.IsDeleted = 0 AND m.IsAccountDeleted = 0)
                    SET @Outcome = 2;
            END
            ELSE
                SET @Outcome = 2;

            -- b. the purpose
            IF @Outcome IN (1, 6)
            BEGIN
                IF @IsOrgDonation = 0
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM Donor.Event AS e
                                   WHERE e.EventId = @EventId AND e.OrgId = @OrgId AND e.IsFundRaising = 1 AND e.IsDeleted = 0)
                        SET @Outcome = 2;
                    SET @CategoryId = 0;
                END
                ELSE
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c
                                   WHERE c.CategoryId = @CategoryId AND c.OrgId IN (@OrgId, -1) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL))
                        SET @Outcome = 2;
                    SET @EventId = 0;
                END
            END

            -- c. the gift lines
            IF @Outcome IN (1, 6)
            BEGIN
                IF @IsOrgDonation = 0 AND EXISTS (SELECT 1 FROM Donor.EventItem AS t WHERE t.EventId = @EventId AND t.IsActive = 1 AND t.IsDeleted = 0)
                    SET @HasOfferedItems = 1;

                IF @DonationType = 2 AND @HasOfferedItems = 1
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM @Lines)
                       OR EXISTS (SELECT 1 FROM @Lines AS l GROUP BY l.ItemId HAVING COUNT(*) > 1)
                       OR EXISTS (SELECT 1 FROM @Lines AS l
                                  WHERE NOT EXISTS (SELECT 1 FROM Donor.EventItem AS t
                                                    WHERE t.ItemId = l.ItemId AND t.EventId = @EventId AND t.IsActive = 1 AND t.IsDeleted = 0))
                        SET @Outcome = 5;
                    ELSE
                        SET @IsInkindEvent = 1;
                END
                ELSE IF EXISTS (SELECT 1 FROM @Lines)
                    SET @Outcome = 5;
            END

            -- d. the account of a new donor, then the header and its child rows
            IF @Outcome IN (1, 6)
            BEGIN
                IF @IsNewDonor = 1 AND @AccountId IS NULL
                BEGIN
                    INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, PhoneNumber, DMSRoleId, IsDMSAccess,
                                                 CreatedDate, CreatedBy, SharedBy, SharedOn, Sharedthrough, SharedEventId, SameasPhysicalAddress,
                                                 IsCreated, IsDeleted, Issubscribed, IsLastInsertedRow, IsOptionCUser, IsPublicUserSignUp, IsDMSRoleChanged)
                    VALUES (@OrgId, 1, @FirstName, @LastName, @Email, NULL, @PhoneNumber, 3, 1,
                            @Now, @UserId, 0, @Now, 0, @EventId, 1,
                            2, 0, 1, 0, 0, 0, 0);

                    SET @AccountId = CAST(SCOPE_IDENTITY() AS int);
                END
                ELSE IF @IsNewDonor = 1 AND @AccountOrgId = @OrgId
                BEGIN
                    IF @AccountDeleted = 1
                        UPDATE dbo.UserDetails SET IsDeleted = 0, ModifiedDate = @Now WHERE UserId = @AccountId;
                END
                ELSE IF @IsNewDonor = 1
                BEGIN
                    SELECT TOP (1) @RefId = r.Ref_DonorId, @RefDeleted = CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END
                    FROM Donor.Ref_DonorDetails AS r WITH (UPDLOCK, HOLDLOCK)
                    WHERE r.DonorId = @AccountId AND r.OrgId = @OrgId
                    ORDER BY CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END, r.Ref_DonorId;

                    IF @RefId IS NULL
                        INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                            Issubscribed, JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
                        VALUES (@AccountId, @OrgId, @UserId, @Now, 0, @UserId, 0, 1, 1, @Now, 3, 1, 0, 0, 0);
                    ELSE IF @RefDeleted = 1
                        UPDATE Donor.Ref_DonorDetails SET IsDeleted = 0 WHERE Ref_DonorId = @RefId;
                END
                ELSE
                    SET @AccountId = @DonorId;

                INSERT INTO Donor.InKindOrCashInHand (FromInHand, DonorTypeId, DonatedByGroup, DonatedDonorId, EventId, DonationType, OrganizationId,
                                                      ReceivedBy, ReceivedOn, Description, IsInkindEvent, IsOrgDonation, OrgDonationCategoryId)
                VALUES (1, @DonorTypeId, ISNULL(@GroupId, 0), @AccountId, @EventId, @DonationType, @OrgId,
                        @UserId, CASE WHEN @DonationType = 3 THEN CAST(@ChequeDate AS datetime) ELSE @Now END, NULLIF(@Description, ''),
                        @IsInkindEvent, @IsOrgDonation, ISNULL(@CategoryId, 0));

                SET @InHandId = CAST(SCOPE_IDENTITY() AS int);

                IF @DonationType = 1
                    INSERT INTO Donor.Ref_InHandCashDetails (Ref_InHandId, Amount) VALUES (@InHandId, @Amount);
                ELSE IF @DonationType = 2 AND @IsInkindEvent = 1
                    INSERT INTO Donor.Ref_InKindOrGiftDetails (Ref_InHandId, GiftType, GiftQuantity, InkindItemId, InkindQuantity, IsInkind, EstimatedAmount)
                    SELECT @InHandId, NULL, NULL, l.ItemId, l.Quantity, 0, l.EstimatedAmount
                    FROM @Lines AS l
                    ORDER BY l.ItemId;
                ELSE IF @DonationType = 2
                    INSERT INTO Donor.Ref_InKindOrGiftDetails (Ref_InHandId, GiftType, GiftQuantity, InkindItemId, InkindQuantity, IsInkind, EstimatedAmount)
                    VALUES (@InHandId, @GiftType, @GiftQuantity, NULL, NULL, 0, @Amount);
                ELSE IF @DonationType = 3
                    INSERT INTO Donor.Ref_InHandChequeDetails (Ref_InHandId, ChequeAmount, AccountNumber, ChequeNumber, ChequeDate, SubmittedOn, IsChequeStatus, Reason)
                    VALUES (@InHandId, @Amount, @AccountNumber, @ChequeNumber, @ChequeDate, CAST(@Now AS date), 0, NULL);
                ELSE
                    THROW 50002, 'Unknown DonationType.', 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome IN (1, 6) THEN @InHandId ELSE 0 END AS InHandId,
                   CASE WHEN @Outcome IN (1, 6) THEN @AccountId ELSE 0 END AS DonorId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- form lists: donors, groups
    BEGIN
        SELECT u.UserId, CASE WHEN ISNULL(u.LastName, '') = '' THEN u.FirstName ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS Name, u.Email
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId = 3 AND m.IsDMSAccess = 1
        ORDER BY u.LastName, u.FirstName, u.UserId;

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.GroupsDetails AS g
        WHERE g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND EXISTS (SELECT 1
                      FROM Donor.DonorGroupMembers AS gm
                      INNER JOIN Donor.fn_OrganizationMember(@OrgId) AS m ON m.UserId = gm.DonorId
                      WHERE gm.GroupId = g.GroupId AND gm.StatusId = 2 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
                        AND m.IsDeleted = 0 AND m.IsAccountDeleted = 0)
        ORDER BY g.GroupName, g.GroupId;
    END
    ELSE IF @ActionId = 3   -- joined members of a group
    BEGIN
        DECLARE @Found bit = CASE WHEN EXISTS (SELECT 1 FROM Donor.GroupsDetails AS g
                                               WHERE g.GroupId = @GroupId AND g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                                                 AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)) THEN 1 ELSE 0 END;

        SELECT @Found AS Found;

        SELECT u.UserId, CASE WHEN ISNULL(u.LastName, '') = '' THEN u.FirstName ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS Name, u.Email
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE @Found = 1 AND m.IsDeleted = 0 AND m.IsAccountDeleted = 0
          AND EXISTS (SELECT 1 FROM Donor.DonorGroupMembers AS gm
                      WHERE gm.GroupId = @GroupId AND gm.DonorId = m.UserId AND gm.StatusId = 2 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL))
        ORDER BY u.LastName, u.FirstName, u.UserId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_Donation_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @ChequeId       int          = NULL,
    @Approve        bit          = NULL,
    @Reason         nvarchar(500) = NULL,
    @DonorTypeId    int          = 1,
    @DonatedBy      int          = NULL,
    @DonorId        int          = NULL,
    @GroupId        int          = NULL,
    @EventId        int          = NULL,
    @EventStatusId  int          = NULL,
    @DateFrom       date         = NULL,
    @DateTo         date         = NULL,
    @PageNumber     int          = 1,
    @PageSize       int          = 10,
    @SortBy         varchar(50)  = NULL,
    @SortDescending bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @DateToNext datetime = CASE WHEN @DateTo IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(@DateTo AS datetime)) END;
    DECLARE @Outcome int, @Status int, @Found bit;
    DECLARE @OrganizationName varchar(300) = (SELECT TOP (1) CONCAT(o.OrganizationName, ' (', o.OrganizationId, ')')
                                              FROM dbo.Organizations AS o WHERE o.OrganizationId = @OrgId);

    IF @ActionId = 1        -- cheque status
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Status = ISNULL(q.IsChequeStatus, 0)
            FROM Donor.Ref_InHandChequeDetails AS q WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN Donor.InKindOrCashInHand AS h ON h.InHandId = q.Ref_InHandId
            WHERE q.Ref_InHandChequeId = @ChequeId AND h.OrganizationId = @OrgId AND h.DonationType = 3;

            IF @@ROWCOUNT = 0
                SET @Outcome = 2;
            ELSE IF @Status <> 0
                SET @Outcome = 7;
            ELSE
            BEGIN
                UPDATE Donor.Ref_InHandChequeDetails
                SET IsChequeStatus = CASE WHEN @Approve = 1 THEN 1 ELSE 2 END, Reason = CASE WHEN @Approve = 1 THEN '' ELSE @Reason END
                WHERE Ref_InHandChequeId = @ChequeId;

                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@ChequeId, 0) AS ChequeId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- online list: summed per donor (or group and member) and event
    BEGIN
        SELECT r.DonorId, r.GroupId, ISNULL(g.GroupName, '') AS GroupName,
               CASE WHEN u.UserId IS NULL THEN '' WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
               ISNULL(u.Email, '') AS Email, r.EventId, ISNULL(ev.EventName, '') AS EventName, r.IsOrgDonation, r.Amount, r.DonationCount
        FROM
        (
            SELECT x.DonorId, x.GroupId, x.EventId, x.IsOrgDonation, SUM(x.Amount) AS Amount, COUNT(*) AS DonationCount
            FROM Donor.fn_OrganizationDonation(@OrgId) AS x
            LEFT JOIN Donor.Event AS e ON e.EventId = x.EventId AND x.IsOrgDonation = 0
            WHERE x.SourceId = 1 AND x.DonorTypeId = @DonorTypeId
              AND (@DonatedBy IS NULL OR (@DonorTypeId = 1 AND x.DonorId = @DonatedBy) OR (@DonorTypeId = 2 AND x.GroupId = @DonatedBy))
              AND (@EventId IS NULL OR (@EventId = 0 AND x.IsOrgDonation = 1) OR (@EventId > 0 AND x.IsOrgDonation = 0 AND x.EventId = @EventId))
              AND (@EventStatusId IS NULL OR CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END = @EventStatusId)
              AND (@DateFrom IS NULL OR x.DonatedOn >= @DateFrom)
              AND (@DateToNext IS NULL OR x.DonatedOn < @DateToNext)
            GROUP BY x.DonorId, x.GroupId, x.EventId, x.IsOrgDonation
        ) AS r
        LEFT JOIN Donor.Event AS ev ON ev.EventId = r.EventId AND r.IsOrgDonation = 0
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = r.DonorId
        LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = r.GroupId AND r.GroupId > 0
        ORDER BY CASE WHEN @SortBy = 'donor' AND @SortDescending = 0 THEN CONCAT(u.LastName, ', ', u.FirstName) END ASC,
                 CASE WHEN @SortBy = 'donor' AND @SortDescending = 1 THEN CONCAT(u.LastName, ', ', u.FirstName) END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN r.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN r.Amount END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('donor', 'amount') AND @SortDescending = 0 THEN ISNULL(ev.EventName, '') END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('donor', 'amount') AND @SortDescending = 1 THEN ISNULL(ev.EventName, '') END DESC,
                 r.EventId, r.GroupId, r.DonorId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(r.Amount), 0) AS TotalAmount
        FROM
        (
            SELECT SUM(x.Amount) AS Amount
            FROM Donor.fn_OrganizationDonation(@OrgId) AS x
            LEFT JOIN Donor.Event AS e ON e.EventId = x.EventId AND x.IsOrgDonation = 0
            WHERE x.SourceId = 1 AND x.DonorTypeId = @DonorTypeId
              AND (@DonatedBy IS NULL OR (@DonorTypeId = 1 AND x.DonorId = @DonatedBy) OR (@DonorTypeId = 2 AND x.GroupId = @DonatedBy))
              AND (@EventId IS NULL OR (@EventId = 0 AND x.IsOrgDonation = 1) OR (@EventId > 0 AND x.IsOrgDonation = 0 AND x.EventId = @EventId))
              AND (@EventStatusId IS NULL OR CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END = @EventStatusId)
              AND (@DateFrom IS NULL OR x.DonatedOn >= @DateFrom)
              AND (@DateToNext IS NULL OR x.DonatedOn < @DateToNext)
            GROUP BY x.DonorId, x.GroupId, x.EventId, x.IsOrgDonation
        ) AS r
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 3   -- online history of one row of the online list
        SELECT x.RecordId AS DonationId, x.DonatedOn, x.Amount, ISNULL(NULLIF(x.PaymentMethod, ''), '-') AS PaymentMethod
        FROM Donor.fn_OrganizationDonation(@OrgId) AS x
        WHERE x.SourceId = 1 AND x.DonorTypeId = @DonorTypeId AND x.DonorId = @DonorId
          AND (@DonorTypeId = 1 OR x.GroupId = @GroupId)
          AND ((@EventId = 0 AND x.IsOrgDonation = 1) OR (@EventId > 0 AND x.IsOrgDonation = 0 AND x.EventId = @EventId))
          AND (@DateFrom IS NULL OR x.DonatedOn >= @DateFrom)
          AND (@DateToNext IS NULL OR x.DonatedOn < @DateToNext)
        ORDER BY x.DonatedOn, x.RecordId
        OPTION (RECOMPILE);
    ELSE IF @ActionId = 4   -- in-hand list: cash, gift lines, approved cheques
    BEGIN
        SELECT r.InHandId, r.LineId, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryName, r.GroupId, r.GroupName, r.DonorId, r.DonorName, r.Email,
               r.PhoneNumber, r.DonationTypeId, r.GiftName, r.IsInKind, r.Quantity, r.Amount, r.Description, r.DonatedOn
        FROM
        (
            SELECT x.RecordId AS InHandId, x.LineId, x.EventId, ISNULL(ev.EventName, '') AS EventName, x.IsOrgDonation, ISNULL(cat.CategoryName, '') AS CategoryName,
                   x.GroupId, ISNULL(g.GroupName, '') AS GroupName, x.DonorId,
                   CASE WHEN u.UserId IS NULL THEN '' WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
                   ISNULL(u.Email, '') AS Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber, x.DonationTypeId,
                   CASE x.DonationTypeId WHEN 1 THEN 'By Cash' WHEN 3 THEN 'By Check'
                        ELSE CASE WHEN x.IsInKind = 1 THEN ISNULL(it.ItemName, '') ELSE ISNULL(x.GiftType, '') END END AS GiftName,
                   x.IsInKind, x.Quantity, x.Amount, ISNULL(x.Description, '') AS Description, x.DonatedOn
            FROM Donor.fn_OrganizationDonation(@OrgId) AS x
            LEFT JOIN Donor.Event AS ev ON ev.EventId = x.EventId AND x.IsOrgDonation = 0
            LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = x.CategoryId AND x.IsOrgDonation = 1
            LEFT JOIN Donor.EventItem AS it ON it.ItemId = x.ItemId
            LEFT JOIN dbo.UserDetails AS u ON u.UserId = x.DonorId
            LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = x.GroupId AND x.GroupId > 0
            WHERE x.SourceId = 2 AND x.DonorTypeId = @DonorTypeId
              AND (@DonatedBy IS NULL OR (@DonorTypeId = 1 AND x.DonorId = @DonatedBy) OR (@DonorTypeId = 2 AND x.GroupId = @DonatedBy))
              AND (@EventId IS NULL OR (@EventId = 0 AND x.IsOrgDonation = 1) OR (@EventId > 0 AND x.IsOrgDonation = 0 AND x.EventId = @EventId))
              AND (@EventStatusId IS NULL OR CASE WHEN ev.StatusId = 2 AND ev.EndDate < @Today THEN 3 ELSE ev.StatusId END = @EventStatusId)
              AND (@DateFrom IS NULL OR x.DonatedOn >= @DateFrom)
              AND (@DateToNext IS NULL OR x.DonatedOn < @DateToNext)
        ) AS r
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN r.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN r.EventName END DESC,
                 CASE WHEN @SortBy = 'donor' AND @SortDescending = 0 THEN r.DonorName END ASC,
                 CASE WHEN @SortBy = 'donor' AND @SortDescending = 1 THEN r.DonorName END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN r.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN r.Amount END DESC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN r.DonatedOn END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'donor', 'amount') AND NOT (@SortBy = 'date' AND @SortDescending = 0) THEN r.DonatedOn END DESC,
                 r.InHandId DESC, r.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(x.Amount), 0) AS TotalAmount
        FROM Donor.fn_OrganizationDonation(@OrgId) AS x
        LEFT JOIN Donor.Event AS ev ON ev.EventId = x.EventId AND x.IsOrgDonation = 0
        WHERE x.SourceId = 2 AND x.DonorTypeId = @DonorTypeId
          AND (@DonatedBy IS NULL OR (@DonorTypeId = 1 AND x.DonorId = @DonatedBy) OR (@DonorTypeId = 2 AND x.GroupId = @DonatedBy))
          AND (@EventId IS NULL OR (@EventId = 0 AND x.IsOrgDonation = 1) OR (@EventId > 0 AND x.IsOrgDonation = 0 AND x.EventId = @EventId))
          AND (@EventStatusId IS NULL OR CASE WHEN ev.StatusId = 2 AND ev.EndDate < @Today THEN 3 ELSE ev.StatusId END = @EventStatusId)
          AND (@DateFrom IS NULL OR x.DonatedOn >= @DateFrom)
          AND (@DateToNext IS NULL OR x.DonatedOn < @DateToNext)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 5   -- cheque list: every status
    BEGIN
        SELECT r.ChequeId, r.InHandId, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryName, r.GroupId, r.GroupName, r.DonorId, r.DonorName, r.Email,
               r.ChequeNumber, r.SubmittedOn, r.ChequeDate, r.Description, r.Amount, r.StatusId, r.Reason
        FROM
        (
            SELECT q.Ref_InHandChequeId AS ChequeId, h.InHandId, h.EventId, ISNULL(ev.EventName, '') AS EventName, CAST(ISNULL(h.IsOrgDonation, 0) AS bit) AS IsOrgDonation,
                   ISNULL(cat.CategoryName, '') AS CategoryName, ISNULL(h.DonatedByGroup, 0) AS GroupId, ISNULL(g.GroupName, '') AS GroupName,
                   ISNULL(h.DonatedDonorId, 0) AS DonorId,
                   CASE WHEN u.UserId IS NULL THEN '' WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
                   ISNULL(u.Email, '') AS Email, q.ChequeNumber, CAST(q.SubmittedOn AS datetime) AS SubmittedOn, CAST(q.ChequeDate AS datetime) AS ChequeDate,
                   ISNULL(h.Description, '') AS Description, ISNULL(q.ChequeAmount, 0) AS Amount, ISNULL(q.IsChequeStatus, 0) AS StatusId,
                   ISNULL(q.Reason, '') AS Reason
            FROM Donor.Ref_InHandChequeDetails AS q
            INNER JOIN Donor.InKindOrCashInHand AS h ON h.InHandId = q.Ref_InHandId
            LEFT JOIN Donor.Event AS ev ON ev.EventId = h.EventId AND ISNULL(h.IsOrgDonation, 0) = 0
            LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = h.OrgDonationCategoryId AND h.IsOrgDonation = 1
            LEFT JOIN dbo.UserDetails AS u ON u.UserId = h.DonatedDonorId
            LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = h.DonatedByGroup AND h.DonatedByGroup > 0
            WHERE h.OrganizationId = @OrgId AND h.DonationType = 3 AND h.DonorTypeId = @DonorTypeId
              AND (@DonatedBy IS NULL OR (@DonorTypeId = 1 AND h.DonatedDonorId = @DonatedBy) OR (@DonorTypeId = 2 AND h.DonatedByGroup = @DonatedBy))
              AND (@EventId IS NULL OR (@EventId = 0 AND h.IsOrgDonation = 1) OR (@EventId > 0 AND ISNULL(h.IsOrgDonation, 0) = 0 AND h.EventId = @EventId))
              AND (@EventStatusId IS NULL OR CASE WHEN ev.StatusId = 2 AND ev.EndDate < @Today THEN 3 ELSE ev.StatusId END = @EventStatusId)
              AND (@DateFrom IS NULL OR q.SubmittedOn >= @DateFrom)
              AND (@DateTo IS NULL OR q.SubmittedOn <= @DateTo)
        ) AS r
        ORDER BY CASE WHEN @SortBy = 'donor' AND @SortDescending = 0 THEN r.DonorName END ASC,
                 CASE WHEN @SortBy = 'donor' AND @SortDescending = 1 THEN r.DonorName END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN r.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN r.Amount END DESC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 0 THEN r.StatusId END ASC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 1 THEN r.StatusId END DESC,
                 CASE WHEN @SortBy = 'submitted' AND @SortDescending = 0 THEN r.SubmittedOn END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('donor', 'amount', 'status') AND NOT (@SortBy = 'submitted' AND @SortDescending = 0) THEN r.SubmittedOn END DESC,
                 r.ChequeId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(q.ChequeAmount), 0) AS TotalAmount
        FROM Donor.Ref_InHandChequeDetails AS q
        INNER JOIN Donor.InKindOrCashInHand AS h ON h.InHandId = q.Ref_InHandId
        LEFT JOIN Donor.Event AS ev ON ev.EventId = h.EventId AND ISNULL(h.IsOrgDonation, 0) = 0
        WHERE h.OrganizationId = @OrgId AND h.DonationType = 3 AND h.DonorTypeId = @DonorTypeId
          AND (@DonatedBy IS NULL OR (@DonorTypeId = 1 AND h.DonatedDonorId = @DonatedBy) OR (@DonorTypeId = 2 AND h.DonatedByGroup = @DonatedBy))
          AND (@EventId IS NULL OR (@EventId = 0 AND h.IsOrgDonation = 1) OR (@EventId > 0 AND ISNULL(h.IsOrgDonation, 0) = 0 AND h.EventId = @EventId))
          AND (@EventStatusId IS NULL OR CASE WHEN ev.StatusId = 2 AND ev.EndDate < @Today THEN 3 ELSE ev.StatusId END = @EventStatusId)
          AND (@DateFrom IS NULL OR q.SubmittedOn >= @DateFrom)
          AND (@DateTo IS NULL OR q.SubmittedOn <= @DateTo)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId IN (6, 7)   -- single donor, group donations
    BEGIN
        IF @ActionId = 6
        BEGIN
            SET @Found = CASE WHEN EXISTS (SELECT 1 FROM Donor.fn_OrganizationMember(@OrgId) AS m
                                           WHERE m.UserId = @DonorId AND m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId IN (2, 3)) THEN 1 ELSE 0 END;
            SET @GroupId = NULL;
        END
        ELSE
        BEGIN
            SET @Found = CASE WHEN EXISTS (SELECT 1 FROM Donor.GroupsDetails AS g
                                           WHERE g.GroupId = @GroupId AND g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                                             AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)) THEN 1 ELSE 0 END;
            SET @DonorId = NULL;
        END

        SELECT @Found AS Found;

        IF @ActionId = 6
            SELECT p.UserId, p.FirstName, p.LastName, p.Email, p.PhoneNumber, p.PhysicalAddress1, p.PhysicalAddress2, p.PhysicalCity,
                   p.PhysicalStateName, p.PhysicalZipCode, p.PhysicalCountryName, p.HasPhoto
            FROM Donor.fn_DonorProfile(@DonorId) AS p
            WHERE @Found = 1;

        SELECT x.SourceId, x.RecordId, x.LineId, x.DonorId,
               CASE WHEN u.UserId IS NULL THEN '' WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
               ISNULL(u.Email, '') AS Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber, x.EventId, ISNULL(ev.EventName, '') AS EventName, x.IsOrgDonation,
               CASE WHEN x.IsOrgDonation = 1 THEN ISNULL(@OrganizationName, '') ELSE '' END AS OrganizationName, ISNULL(cat.CategoryName, '') AS CategoryName,
               x.GroupId, ISNULL(g.GroupName, '') AS GroupName, x.DonatedOn, x.DonationTypeId,
               CASE x.DonationTypeId WHEN 1 THEN 'By Cash' WHEN 2 THEN 'By Gift' WHEN 3 THEN 'By Check' WHEN 4 THEN 'By CC' WHEN 5 THEN 'By eCheck' ELSE '' END AS DonationTypeName,
               x.IsInKind,
               CASE WHEN x.DonationTypeId <> 2 THEN '' WHEN x.IsInKind = 1 THEN ISNULL(it.ItemName, '') ELSE ISNULL(x.GiftType, '') END AS GiftName,
               x.Quantity, ISNULL(x.ChequeNumber, '') AS ChequeNumber, x.Amount
        FROM Donor.fn_OrganizationDonation(@OrgId) AS x
        LEFT JOIN Donor.Event AS ev ON ev.EventId = x.EventId AND x.IsOrgDonation = 0
        LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = x.CategoryId AND x.IsOrgDonation = 1
        LEFT JOIN Donor.EventItem AS it ON it.ItemId = x.ItemId
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = x.DonorId
        LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = x.GroupId AND x.GroupId > 0
        WHERE @Found = 1
          AND ((@ActionId = 6 AND x.DonorId = @DonorId) OR (@ActionId = 7 AND x.DonorTypeId = 2 AND x.GroupId = @GroupId))
        ORDER BY CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN x.DonatedOn END ASC,
                 CASE WHEN NOT (@SortBy = 'date' AND @SortDescending = 0) THEN x.DonatedOn END DESC,
                 x.SourceId, x.RecordId DESC, x.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(x.Amount), 0) AS TotalAmount
        FROM Donor.fn_OrganizationDonation(@OrgId) AS x
        WHERE @Found = 1
          AND ((@ActionId = 6 AND x.DonorId = @DonorId) OR (@ActionId = 7 AND x.DonorTypeId = 2 AND x.GroupId = @GroupId))
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_Giving_Manage
    @ActionId          int,
    @UserId            int,
    @EventId           int            = NULL,
    @OrganizationId    int            = NULL,
    @CategoryId        int            = NULL,
    @DonorTypeId       int            = 1,
    @GroupId           int            = NULL,
    @Amount            decimal(18, 2) = NULL,
    @DonationFrequency tinyint        = 1,
    @TransactionOn     date           = NULL,
    @EffectiveFrom     date           = NULL,
    @AuthorizedUntil   date           = NULL,
    @RecurringDays     char(7)        = NULL,
    @RecurringDate     tinyint        = NULL,
    @PrayerIntention   nvarchar(200)  = NULL,
    @ScheduleId        int            = NULL,
    @DonationId        int            = NULL,
    @StopOn            date           = NULL,
    @Comments          nvarchar(200)  = NULL,
    @IsOnline          bit            = NULL,
    @DonationTypeId    int            = NULL,
    @StatusGroupId     int            = NULL,
    @IsActive          bit            = NULL,
    @ListKind          int            = NULL,
    @PageNumber        int            = 1,
    @PageSize          int            = 10,
    @Search            nvarchar(100)  = NULL,
    @SortBy            varchar(50)    = NULL,
    @SortDescending    bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- @ScheduleId and @DonationId name the record of ActionIds 2, 3 and 5; ActionId 1 uses the same names for what it creates, starting at 0 (020).
    DECLARE @EditScheduleId int = @ScheduleId, @EditDonationId int = @DonationId;
    SET @ScheduleId = 0;
    SET @DonationId = 0;

    DECLARE @Today date = CAST(GETDATE() AS date), @Now datetime = GETDATE();
    DECLARE @Outcome int = 1, @TargetOrg int, @IsOrgDonation bit = CASE WHEN ISNULL(@EventId, 0) > 0 THEN 0 ELSE 1 END;
    DECLARE @Count int = 0, @DonatedBy int;
    DECLARE @Instalments TABLE (InstalmentOn date NOT NULL PRIMARY KEY);
    DECLARE @Created TABLE (DonationId int NOT NULL PRIMARY KEY);
    DECLARE @PledgeId int, @PledgeSchedule int, @SchedId int, @Stopped bit = 0, @Frequency int, @IsPledge bit = 0, @PledgeOpen bit = 0,
            @Found bit = 0, @RecordEventId int, @RecordOrg int;

    -- The organisation given to: the organisation of a fund-raising, not-deleted event of the caller's organisations, or one of his organisations.
    IF @ActionId IN (1, 4)
    BEGIN
        IF @IsOrgDonation = 0
            SELECT @TargetOrg = e.OrgId
            FROM Donor.Event AS e
            WHERE e.EventId = @EventId AND e.IsFundRaising = 1 AND e.IsDeleted = 0
              AND e.OrgId IN (SELECT m.OrganizationId FROM Donor.fn_UserOrganization(@UserId) AS m WHERE m.IsDeleted = 0 AND m.Isaccepted = 1);
        ELSE
            SELECT @TargetOrg = m.OrganizationId
            FROM Donor.fn_UserOrganization(@UserId) AS m
            WHERE m.OrganizationId = @OrganizationId AND m.IsDeleted = 0 AND m.Isaccepted = 1;
    END

    -- The record of 2, 3 and 5: a money pledge of the caller named by its donation (with its own schedule, if any), or a schedule of the caller.
    IF @ActionId IN (2, 3, 5)
    BEGIN
        IF ISNULL(@EditDonationId, 0) > 0
        BEGIN
            SELECT @PledgeId = d.DonationId, @PledgeSchedule = d.RecurringTransactionId, @RecordEventId = d.EventId
            FROM Donor.Donations AS d
            WHERE d.DonationId = @EditDonationId AND d.DonorId = @UserId AND d.DonationFequency = 2 AND d.FuzeId IS NULL
              AND ISNULL(d.IsDeleted, 0) = 0 AND d.PaymentStatusId <> 3;

            SET @EditScheduleId = @PledgeSchedule;
        END

        IF ISNULL(@EditScheduleId, 0) > 0
            SELECT @SchedId = s.RecurringTransactionId, @Stopped = s.IsRecurringstopped, @RecordEventId = s.EventId,
                   @Frequency = COALESCE(s.DonationFrequency, (SELECT MAX(d.DonationFequency) FROM Donor.Donations AS d
                                                               WHERE d.RecurringTransactionId = s.RecurringTransactionId AND ISNULL(d.IsDeleted, 0) = 0))
            FROM dbo.RecurringTransactions AS s
            WHERE s.RecurringTransactionId = @EditScheduleId AND s.IsDeleted = 0
              AND (s.DonorId = @UserId
                   OR (s.DonorId IS NULL
                       AND EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.RecurringTransactionId = s.RecurringTransactionId AND d.DonorId = @UserId)
                       AND NOT EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.RecurringTransactionId = s.RecurringTransactionId AND d.DonorId <> @UserId)));

        IF ISNULL(@EditDonationId, 0) > 0
            SET @Found = CASE WHEN @PledgeId IS NULL THEN 0 ELSE 1 END;
        ELSE
            SET @Found = CASE WHEN @SchedId IS NULL THEN 0 ELSE 1 END;

        SET @IsPledge = CASE WHEN ISNULL(@EditDonationId, 0) > 0 OR ISNULL(@Frequency, 0) = 2 THEN 1 ELSE 0 END;

        -- a money pledge opened from its schedule (My Giving): its open instalment
        IF @Found = 1 AND @PledgeId IS NULL AND @IsPledge = 1
            SELECT TOP (1) @PledgeId = d.DonationId
            FROM Donor.Donations AS d
            WHERE d.RecurringTransactionId = @SchedId AND d.DonorId = @UserId AND d.PaymentStatusId = 7 AND d.ProviderReference IS NULL
              AND d.FuzeId IS NULL AND d.ACHTransactionRefId IS NULL AND ISNULL(d.IsDeleted, 0) = 0
            ORDER BY d.TransactionOn DESC, d.DonationId DESC;

        SET @PledgeOpen = CASE WHEN EXISTS (SELECT 1 FROM Donor.Donations AS d
                                            WHERE d.DonationId = @PledgeId AND d.PaymentStatusId = 7 AND d.ProviderReference IS NULL AND d.FuzeId IS NULL
                                              AND d.ACHTransactionRefId IS NULL AND ISNULL(d.IsDeleted, 0) = 0) THEN 1 ELSE 0 END;

        IF @Found = 1
        BEGIN
            SET @RecordOrg = COALESCE((SELECT e.OrgId FROM Donor.Event AS e WHERE e.EventId = @RecordEventId AND @RecordEventId > 0),
                                      (SELECT d.DonateToOrgId FROM Donor.Donations AS d WHERE d.DonationId = @PledgeId),
                                      (SELECT TOP (1) d.DonateToOrgId FROM Donor.Donations AS d
                                       WHERE d.RecurringTransactionId = @SchedId AND d.DonateToOrgId IS NOT NULL ORDER BY d.DonationId DESC));
            SET @EventId = ISNULL(@RecordEventId, 0);
            SET @IsOrgDonation = CASE WHEN ISNULL(@RecordEventId, 0) > 0 THEN 0 ELSE 1 END;
            SET @TargetOrg = @RecordOrg;
        END
    END

    IF @ActionId = 1        -- create a one-time donation or a schedule with its instalments
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @TargetOrg IS NULL
                SET @Outcome = 2;
            ELSE IF @DonorTypeId = 2
               AND NOT EXISTS (SELECT 1
                               FROM Donor.DonorGroupMembers AS gm
                               INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
                               WHERE gm.GroupId = @GroupId AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
                                 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                                 AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL))
                SET @Outcome = 2;
            ELSE IF @DonorTypeId NOT IN (1, 2) OR @DonationFrequency NOT BETWEEN 1 AND 5
                SET @Outcome = 5;
            ELSE IF @IsOrgDonation = 1
                    AND (@DonationFrequency <> 1
                         OR NOT EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c
                                        WHERE c.CategoryId = @CategoryId AND c.OrgId IN (@TargetOrg, -1) AND ISNULL(c.IsDeleted, 0) = 0))
                SET @Outcome = 5;

            IF @Outcome = 1 AND @DonationFrequency > 1
            BEGIN
                INSERT INTO @Instalments (InstalmentOn)
                SELECT DISTINCT f.InstalmentOn
                FROM Donor.fn_InstalmentDates(@DonationFrequency, @EffectiveFrom, @AuthorizedUntil, @TransactionOn, @RecurringDays, @RecurringDate) AS f
                WHERE f.InstalmentOn >= @Today;

                IF NOT EXISTS (SELECT 1 FROM @Instalments)
                    SET @Outcome = 5;
            END

            IF @Outcome = 1
            BEGIN
                SET @DonatedBy = CASE WHEN @DonorTypeId = 2 THEN @GroupId ELSE @UserId END;

                IF @DonationFrequency = 1
                BEGIN
                    INSERT INTO Donor.Donations (EventId, DonorId, DonorTypeId, DonatedBy, DonationFequency, Amount, TransactionOn, PaymentStatusId,
                                                 IsAutoPayment, IsAutowithdrawalComplete, DonateToOrgId, OrgDonationCategoryId, IsRecurringstopped,
                                                 IsTransactionCompleted, IsDeleted)
                    VALUES (CASE WHEN @IsOrgDonation = 1 THEN 0 ELSE @EventId END, @UserId, @DonorTypeId, @DonatedBy, 1, @Amount, @Now, 7,
                            0, 0, @TargetOrg, CASE WHEN @IsOrgDonation = 1 THEN @CategoryId END, 0, 0, 0);

                    SET @DonationId = CAST(SCOPE_IDENTITY() AS int);
                    SET @Count = 1;
                END
                ELSE
                BEGIN
                    INSERT INTO dbo.RecurringTransactions (EventId, Amount, EffectiveFrom, AuthorizedUntil, RecurringDate, IsRecurringstopped, IsDeleted,
                                                           RecurringMonth, RecurringDays, DonorId, DonationFrequency)
                    VALUES (@EventId, @Amount,
                            CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @EffectiveFrom END,
                            CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @AuthorizedUntil END,
                            CASE WHEN @DonationFrequency IN (4, 5) THEN @RecurringDate END, 0, 0,
                            CASE WHEN @DonationFrequency = 5 THEN MONTH(@EffectiveFrom) END,
                            CASE WHEN @DonationFrequency = 3 THEN @RecurringDays END, @UserId, @DonationFrequency);

                    SET @ScheduleId = CAST(SCOPE_IDENTITY() AS int);

                    INSERT INTO Donor.Donations (EventId, DonorId, DonorTypeId, DonatedBy, DonationFequency, Amount, TransactionOn, PaymentStatusId,
                                                 RecurringTransactionId, IsAutoPayment, IsAutowithdrawalComplete, DonateToOrgId, OrgDonationCategoryId,
                                                 IsRecurringstopped, IsTransactionCompleted, IsDeleted)
                    OUTPUT inserted.DonationId INTO @Created (DonationId)
                    SELECT @EventId, @UserId, @DonorTypeId, @DonatedBy, @DonationFrequency, @Amount, CAST(i.InstalmentOn AS datetime), 7,
                           @ScheduleId, 1, 0, @TargetOrg, NULL, 0, 0, 0
                    FROM @Instalments AS i
                    ORDER BY i.InstalmentOn;

                    SET @Count = @@ROWCOUNT;
                    SELECT @DonationId = MIN(c.DonationId) FROM @Created AS c;
                END

                IF NULLIF(LTRIM(RTRIM(@PrayerIntention)), '') IS NOT NULL
                    INSERT INTO Donor.Prayers (RecurringTransactionId, PrayerIntention, PostedOn, EventId, DonorId, DonationId, ScheduleId)
                    VALUES (NULL, LTRIM(RTRIM(@PrayerIntention)), @Now, CASE WHEN @IsOrgDonation = 1 THEN 0 ELSE @EventId END, @UserId,
                            CASE WHEN @DonationFrequency = 1 THEN @DonationId END, NULLIF(@ScheduleId, 0));
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, @DonationId AS DonationId, @ScheduleId AS ScheduleId, @Count AS InstalmentCount, ISNULL(@TargetOrg, 0) AS OrganizationId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId IN (2, 3)   -- 2 update a schedule or a money pledge in place; 3 stop a schedule
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            -- the state is read again under a lock, so two changes of the same schedule or pledge cannot interleave
            IF @SchedId IS NOT NULL
                SELECT @Stopped = s.IsRecurringstopped FROM dbo.RecurringTransactions AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.RecurringTransactionId = @SchedId;

            IF @PledgeId IS NOT NULL
                SELECT @PledgeOpen = CASE WHEN d.PaymentStatusId = 7 AND d.ProviderReference IS NULL AND d.FuzeId IS NULL AND d.ACHTransactionRefId IS NULL
                                               AND ISNULL(d.IsDeleted, 0) = 0 THEN 1 ELSE 0 END
                FROM Donor.Donations AS d WITH (UPDLOCK, HOLDLOCK)
                WHERE d.DonationId = @PledgeId;

            IF @Found = 0 OR (@ActionId = 3 AND @SchedId IS NULL)
                SET @Outcome = 2;
            ELSE IF @Stopped = 1 OR (@ActionId = 2 AND @IsPledge = 1 AND @PledgeOpen = 0)
                SET @Outcome = 3;
            ELSE IF @ActionId = 3 AND (@StopOn IS NULL OR @StopOn < @Today)
                SET @Outcome = 5;
            ELSE IF @ActionId = 2 AND @DonorTypeId = 2
               AND NOT EXISTS (SELECT 1
                               FROM Donor.DonorGroupMembers AS gm
                               INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
                               WHERE gm.GroupId = @GroupId AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
                                 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                                 AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL))
                SET @Outcome = 2;
            ELSE IF @ActionId = 2
                    AND (@DonorTypeId NOT IN (1, 2) OR @DonationFrequency NOT BETWEEN 1 AND 5 OR (@DonationFrequency = 1 AND @IsPledge = 0)
                         OR (@DonationFrequency = 2 AND (@TransactionOn IS NULL OR @TransactionOn < @Today)))
                SET @Outcome = 5;

            IF @Outcome = 1 AND @ActionId = 3
            BEGIN
                UPDATE dbo.RecurringTransactions
                SET IsRecurringstopped = 1, RecurringStoppedOn = CAST(@StopOn AS datetime), RecurringStopedPurpose = NULLIF(LTRIM(RTRIM(@Comments)), '')
                WHERE RecurringTransactionId = @SchedId;

                UPDATE Donor.Donations
                SET PaymentStatusId = 4, IsRecurringstopped = 1
                WHERE RecurringTransactionId = @SchedId AND PaymentStatusId = 7 AND ProviderReference IS NULL AND FuzeId IS NULL AND ACHTransactionRefId IS NULL
                  AND ISNULL(IsDeleted, 0) = 0 AND TransactionOn >= CAST(@StopOn AS datetime);

                SET @Count = @@ROWCOUNT;
                SET @ScheduleId = @SchedId;
            END

            IF @Outcome = 1 AND @ActionId = 2
            BEGIN
                SET @DonatedBy = CASE WHEN @DonorTypeId = 2 THEN @GroupId ELSE @UserId END;

                IF @DonationFrequency = 1   -- a money pledge paid now: the pledge row becomes a one-time donation in place
                BEGIN
                    UPDATE Donor.Donations
                    SET DonationFequency = 1, Amount = @Amount, TransactionOn = @Now, DonorTypeId = @DonorTypeId, DonatedBy = @DonatedBy, IsAutoPayment = 0,
                        RecurringTransactionId = NULL
                    WHERE DonationId = @PledgeId;

                    IF @SchedId IS NOT NULL
                    BEGIN
                        DELETE FROM Donor.Donations
                        WHERE RecurringTransactionId = @SchedId AND PaymentStatusId = 7 AND ProviderReference IS NULL AND FuzeId IS NULL
                          AND ACHTransactionRefId IS NULL AND ISNULL(IsDeleted, 0) = 0;

                        UPDATE dbo.RecurringTransactions
                        SET IsDeleted = 1
                        WHERE RecurringTransactionId = @SchedId
                          AND NOT EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.RecurringTransactionId = @SchedId);
                    END

                    SET @DonationId = @PledgeId;
                    SET @Count = 1;
                END
                ELSE IF @DonationFrequency = 2 AND @IsPledge = 1   -- a money pledge moved to its new date in place
                BEGIN
                    UPDATE Donor.Donations
                    SET Amount = @Amount, TransactionOn = CAST(@TransactionOn AS datetime), DonorTypeId = @DonorTypeId, DonatedBy = @DonatedBy
                    WHERE DonationId = @PledgeId;

                    IF @SchedId IS NOT NULL
                    BEGIN
                        DELETE FROM Donor.Donations
                        WHERE RecurringTransactionId = @SchedId AND DonationId <> @PledgeId AND PaymentStatusId = 7 AND ProviderReference IS NULL
                          AND FuzeId IS NULL AND ACHTransactionRefId IS NULL AND ISNULL(IsDeleted, 0) = 0;

                        UPDATE dbo.RecurringTransactions
                        SET Amount = @Amount, EffectiveFrom = CAST(@TransactionOn AS datetime), AuthorizedUntil = CAST(@TransactionOn AS datetime),
                            RecurringDate = NULL, RecurringMonth = NULL, RecurringDays = NULL, DonationFrequency = 2, DonorId = @UserId
                        WHERE RecurringTransactionId = @SchedId;
                    END

                    SET @DonationId = @PledgeId;
                    SET @ScheduleId = ISNULL(@SchedId, 0);
                    SET @Count = 1;
                END
                ELSE   -- the schedule keeps its id; its open instalments from today are replaced
                BEGIN
                    INSERT INTO @Instalments (InstalmentOn)
                    SELECT DISTINCT f.InstalmentOn
                    FROM Donor.fn_InstalmentDates(@DonationFrequency, @EffectiveFrom, @AuthorizedUntil, @TransactionOn, @RecurringDays, @RecurringDate) AS f
                    WHERE f.InstalmentOn >= @Today;

                    IF NOT EXISTS (SELECT 1 FROM @Instalments)
                        SET @Outcome = 5;
                    ELSE
                    BEGIN
                        IF @SchedId IS NULL   -- a legacy money pledge without a schedule gets one
                        BEGIN
                            INSERT INTO dbo.RecurringTransactions (EventId, Amount, EffectiveFrom, AuthorizedUntil, RecurringDate, IsRecurringstopped, IsDeleted,
                                                                   RecurringMonth, RecurringDays, DonorId, DonationFrequency)
                            VALUES (ISNULL(@RecordEventId, 0), @Amount,
                                    CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @EffectiveFrom END,
                                    CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @AuthorizedUntil END,
                                    CASE WHEN @DonationFrequency IN (4, 5) THEN @RecurringDate END, 0, 0,
                                    CASE WHEN @DonationFrequency = 5 THEN MONTH(@EffectiveFrom) END,
                                    CASE WHEN @DonationFrequency = 3 THEN @RecurringDays END, @UserId, @DonationFrequency);

                            SET @SchedId = CAST(SCOPE_IDENTITY() AS int);

                            UPDATE Donor.Donations SET RecurringTransactionId = @SchedId WHERE DonationId = @PledgeId;
                        END
                        ELSE
                            UPDATE dbo.RecurringTransactions
                            SET Amount = @Amount,
                                EffectiveFrom = CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @EffectiveFrom END,
                                AuthorizedUntil = CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @AuthorizedUntil END,
                                RecurringDate = CASE WHEN @DonationFrequency IN (4, 5) THEN @RecurringDate END,
                                RecurringMonth = CASE WHEN @DonationFrequency = 5 THEN MONTH(@EffectiveFrom) END,
                                RecurringDays = CASE WHEN @DonationFrequency = 3 THEN @RecurringDays END,
                                DonationFrequency = @DonationFrequency, DonorId = @UserId
                            WHERE RecurringTransactionId = @SchedId;

                        DELETE FROM Donor.Donations
                        WHERE RecurringTransactionId = @SchedId AND PaymentStatusId = 7 AND ProviderReference IS NULL AND FuzeId IS NULL
                          AND ACHTransactionRefId IS NULL AND ISNULL(IsDeleted, 0) = 0
                          AND (@IsPledge = 1 OR TransactionOn >= CAST(@Today AS datetime));

                        INSERT INTO Donor.Donations (EventId, DonorId, DonorTypeId, DonatedBy, DonationFequency, Amount, TransactionOn, PaymentStatusId,
                                                     RecurringTransactionId, IsAutoPayment, IsAutowithdrawalComplete, DonateToOrgId, OrgDonationCategoryId,
                                                     IsRecurringstopped, IsTransactionCompleted, IsDeleted)
                        OUTPUT inserted.DonationId INTO @Created (DonationId)
                        SELECT ISNULL(@RecordEventId, 0), @UserId, @DonorTypeId, @DonatedBy, @DonationFrequency, @Amount, CAST(i.InstalmentOn AS datetime), 7,
                               @SchedId, 1, 0, @TargetOrg, NULL, 0, 0, 0
                        FROM @Instalments AS i
                        WHERE NOT EXISTS (SELECT 1 FROM Donor.Donations AS d
                                          WHERE d.RecurringTransactionId = @SchedId AND ISNULL(d.IsDeleted, 0) = 0
                                            AND d.TransactionOn >= CAST(i.InstalmentOn AS datetime) AND d.TransactionOn < DATEADD(DAY, 1, CAST(i.InstalmentOn AS datetime)))
                        ORDER BY i.InstalmentOn;

                        SET @Count = @@ROWCOUNT;
                        SELECT @DonationId = ISNULL(MIN(c.DonationId), 0) FROM @Created AS c;
                        SET @ScheduleId = @SchedId;
                    END
                END

                IF @Outcome = 1   -- the prayer intention of the schedule or pledge (typed keys only) is replaced
                BEGIN
                    DELETE FROM Donor.Prayers
                    WHERE DonorId = @UserId AND ((@SchedId IS NOT NULL AND ScheduleId = @SchedId) OR (@PledgeId IS NOT NULL AND DonationId = @PledgeId));

                    IF NULLIF(LTRIM(RTRIM(@PrayerIntention)), '') IS NOT NULL
                        INSERT INTO Donor.Prayers (RecurringTransactionId, PrayerIntention, PostedOn, EventId, DonorId, DonationId, ScheduleId)
                        VALUES (NULL, LTRIM(RTRIM(@PrayerIntention)), @Now, ISNULL(@RecordEventId, 0), @UserId,
                                CASE WHEN @ScheduleId = 0 THEN @PledgeId END, NULLIF(@ScheduleId, 0));
                END
            END

            IF @Outcome <> 1 AND @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            ELSE
                COMMIT TRANSACTION;

            SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @DonationId ELSE 0 END AS DonationId,
                   CASE WHEN @Outcome = 1 THEN @ScheduleId ELSE 0 END AS ScheduleId, CASE WHEN @Outcome = 1 THEN @Count ELSE 0 END AS InstalmentCount,
                   ISNULL(@TargetOrg, 0) AS OrganizationId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId IN (4, 5)   -- 4 Make Donation form of an event or an organisation; 5 a schedule or money pledge for edit
    BEGIN
        IF @ActionId = 4
            SELECT CAST(CASE WHEN @TargetOrg IS NULL THEN 0 ELSE 1 END AS bit) AS Found;
        ELSE
            SELECT @Found AS Found, CAST(CASE WHEN @Found = 1 AND @Stopped = 0 AND (@IsPledge = 0 OR @PledgeOpen = 1) THEN 1 ELSE 0 END AS bit) AS IsEditable;

        SELECT CASE WHEN @IsOrgDonation = 1 THEN 0 ELSE e.EventId END AS EventId, ISNULL(e.EventName, '') AS EventName, @TargetOrg AS OrganizationId,
               ISNULL(o.OrganizationName, '') AS OrganizationName, CAST(e.StartDate AS datetime) AS StartDate, CAST(e.EndDate AS datetime) AS EndDate,
               e.StartTime, e.EndTime, ISNULL(e.Location, '') AS Location, ISNULL(e.Description, '') AS Description,
               CAST(CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END AS int) AS StatusId,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Donor.EventItem AS t WHERE t.EventId = e.EventId AND t.IsActive = 1 AND t.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS HasItems,
               @IsOrgDonation AS IsOrganizationDonation
        FROM (SELECT 1 AS One) AS x
        LEFT JOIN Donor.Event AS e ON @IsOrgDonation = 0 AND e.EventId = @EventId
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = @TargetOrg
        WHERE @TargetOrg IS NOT NULL;

        SELECT @TargetOrg AS OrganizationId, CASE WHEN mm.MMOrganizationId > 0 THEN mm.MMOrganizationId END AS ProviderOrganizationId,
               CASE WHEN u.MM_UserId > 0 THEN u.MM_UserId END AS ProviderUserId
        FROM (SELECT 1 AS One) AS x
        LEFT JOIN dbo.MattMoneyDetails AS mm ON mm.OrganizationId = @TargetOrg
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = @UserId
        WHERE @TargetOrg IS NOT NULL;

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE @TargetOrg IS NOT NULL AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
          AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
        ORDER BY g.GroupName, g.GroupId;

        SELECT c.CategoryId, c.CategoryName, CAST(CASE WHEN c.OrgId = -1 THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE @TargetOrg IS NOT NULL AND @IsOrgDonation = 1 AND c.OrgId IN (@TargetOrg, -1) AND ISNULL(c.IsDeleted, 0) = 0
        ORDER BY c.CategoryName, c.CategoryId;

        IF @ActionId = 5
            SELECT ISNULL(@SchedId, 0) AS ScheduleId, ISNULL(@PledgeId, 0) AS DonationId, @IsPledge AS IsMoneyPledge,
                   CAST(ISNULL(@Frequency, 2) AS int) AS DonationFrequency, COALESCE(p.Amount, s.Amount, 0) AS Amount,
                   CASE WHEN ISNULL(@Frequency, 2) = 2 THEN CAST(COALESCE(p.TransactionOn, s.EffectiveFrom) AS date) END AS TransactionOn,
                   CASE WHEN @Frequency IN (3, 4, 5) THEN CAST(s.EffectiveFrom AS date) END AS EffectiveFrom,
                   CASE WHEN @Frequency IN (3, 4, 5) THEN CAST(s.AuthorizedUntil AS date) END AS AuthorizedUntil,
                   CASE WHEN @Frequency = 3 THEN COALESCE(s.RecurringDays,
                                                          CASE WHEN s.RecurringDate BETWEEN 1 AND 1111111 AND CAST(s.RecurringDate AS varchar(7)) NOT LIKE '%[^01]%'
                                                               THEN RIGHT(CONCAT('0000000', s.RecurringDate), 7) END) END AS RecurringDays,
                   CASE WHEN @Frequency IN (4, 5) AND s.RecurringDate BETWEEN 1 AND 28 THEN s.RecurringDate END AS RecurringDate,
                   COALESCE(p.DonorTypeId, i.DonorTypeId, 1) AS DonorTypeId,
                   CASE WHEN COALESCE(p.DonorTypeId, i.DonorTypeId) = 2 THEN COALESCE(p.DonatedBy, i.DonatedBy) END AS GroupId,
                   ISNULL(pr.PrayerIntention, '') AS PrayerIntention, @Stopped AS IsStopped
            FROM (SELECT 1 AS One) AS x
            LEFT JOIN dbo.RecurringTransactions AS s ON s.RecurringTransactionId = @SchedId
            LEFT JOIN Donor.Donations AS p ON p.DonationId = @PledgeId
            OUTER APPLY (SELECT TOP (1) d.DonorTypeId, d.DonatedBy FROM Donor.Donations AS d
                         WHERE d.RecurringTransactionId = @SchedId ORDER BY d.TransactionOn DESC, d.DonationId DESC) AS i
            OUTER APPLY (SELECT TOP (1) r.PrayerIntention FROM Donor.Prayers AS r
                         WHERE r.DonorId = @UserId AND (r.ScheduleId = @SchedId OR r.DonationId = @PledgeId) ORDER BY r.PrayerId DESC) AS pr
            WHERE @Found = 1;
    END
    ELSE IF @ActionId = 6   -- My Giving single list: online one-time and in-hand donations of the caller or of the caller's groups
    BEGIN
        DECLARE @Groups TABLE (GroupId int NOT NULL PRIMARY KEY);

        IF @DonorTypeId = 2
            INSERT INTO @Groups (GroupId)
            SELECT DISTINCT gm.GroupId
            FROM Donor.DonorGroupMembers AS gm
            INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
            WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
              AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL);

        CREATE TABLE #Giving (SourceId int NOT NULL, RecordId int NOT NULL, LineId int NOT NULL, EventId int NOT NULL, IsOrgDonation bit NOT NULL,
                              OrganizationId int NULL, CategoryId int NOT NULL, GroupId int NOT NULL, DonatedOn datetime NULL, DonationTypeId int NOT NULL,
                              IsInKind bit NOT NULL, ItemId int NULL, GiftType nvarchar(100) NULL, Quantity int NULL, ChequeNumber varchar(30) NULL,
                              PaymentStatusId int NOT NULL, StatusGroupId int NOT NULL, Amount decimal(18, 2) NOT NULL);

        -- online one-time donations (frequency 0 or 1)
        INSERT INTO #Giving
        SELECT 1, d.DonationId, 0, d.EventId, CAST(CASE WHEN d.EventId = 0 THEN 1 ELSE 0 END AS bit),
               CASE WHEN d.EventId = 0 THEN d.DonateToOrgId ELSE e.OrgId END, ISNULL(d.OrgDonationCategoryId, 0),
               CASE WHEN d.DonorTypeId = 2 THEN d.DonatedBy ELSE 0 END, d.TransactionOn,
               CASE WHEN d.PaymentMethod IN ('Credit Card', 'Credit', '4') THEN 4 WHEN d.PaymentMethod IN ('eCheck', '5') THEN 5 ELSE 0 END,
               CAST(0 AS bit), NULL, NULL, NULL, NULL, d.PaymentStatusId,
               CASE WHEN d.PaymentStatusId IN (0, 1, 7) THEN 1 WHEN d.PaymentStatusId = 3 THEN 2 ELSE 3 END, ISNULL(d.Amount, 0)
        FROM Donor.Donations AS d
        LEFT JOIN Donor.Event AS e ON e.EventId = d.EventId AND d.EventId > 0
        WHERE ISNULL(d.IsDeleted, 0) = 0 AND ISNULL(d.DonationFequency, 1) <= 1
          AND ((@DonorTypeId = 1 AND d.DonorId = @UserId AND d.DonorTypeId = 1)
               OR (@DonorTypeId = 2 AND d.DonorTypeId = 2 AND d.DonatedBy IN (SELECT gr.GroupId FROM @Groups AS gr)));

        -- in hand: cash, gift lines, cheques (any status)
        INSERT INTO #Giving
        SELECT 2, h.InHandId, 0, h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit), h.OrganizationId, ISNULL(h.OrgDonationCategoryId, 0),
               ISNULL(h.DonatedByGroup, 0), h.ReceivedOn, 1, CAST(0 AS bit), NULL, NULL, NULL, NULL, 3, 2, ISNULL(c.Amount, 0)
        FROM Donor.InKindOrCashInHand AS h
        INNER JOIN Donor.Ref_InHandCashDetails AS c ON c.Ref_InHandId = h.InHandId
        WHERE h.DonationType = 1
          AND ((@DonorTypeId = 1 AND h.DonatedDonorId = @UserId AND ISNULL(h.DonorTypeId, 1) = 1)
               OR (@DonorTypeId = 2 AND h.DonorTypeId = 2 AND h.DonatedByGroup IN (SELECT gr.GroupId FROM @Groups AS gr)))
        UNION ALL
        SELECT 2, h.InHandId, g.Ref_InKindId, h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit), h.OrganizationId, ISNULL(h.OrgDonationCategoryId, 0),
               ISNULL(h.DonatedByGroup, 0), h.ReceivedOn, 2, CAST(ISNULL(h.IsInkindEvent, 0) AS bit), CASE WHEN h.IsInkindEvent = 1 THEN g.InkindItemId END,
               g.GiftType, CASE WHEN h.IsInkindEvent = 1 THEN g.InkindQuantity ELSE g.GiftQuantity END, NULL, 3, 2, ISNULL(g.EstimatedAmount, 0)
        FROM Donor.InKindOrCashInHand AS h
        INNER JOIN Donor.Ref_InKindOrGiftDetails AS g ON g.Ref_InHandId = h.InHandId
        WHERE h.DonationType = 2
          AND ((@DonorTypeId = 1 AND h.DonatedDonorId = @UserId AND ISNULL(h.DonorTypeId, 1) = 1)
               OR (@DonorTypeId = 2 AND h.DonorTypeId = 2 AND h.DonatedByGroup IN (SELECT gr.GroupId FROM @Groups AS gr)))
        UNION ALL
        SELECT 2, h.InHandId, q.Ref_InHandChequeId, h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit), h.OrganizationId, ISNULL(h.OrgDonationCategoryId, 0),
               ISNULL(h.DonatedByGroup, 0), h.ReceivedOn, 3, CAST(0 AS bit), NULL, NULL, NULL, q.ChequeNumber,
               CASE ISNULL(q.IsChequeStatus, 0) WHEN 1 THEN 3 WHEN 2 THEN 2 ELSE 1 END, CASE ISNULL(q.IsChequeStatus, 0) WHEN 1 THEN 2 WHEN 2 THEN 3 ELSE 1 END,
               ISNULL(q.ChequeAmount, 0)
        FROM Donor.InKindOrCashInHand AS h
        INNER JOIN Donor.Ref_InHandChequeDetails AS q ON q.Ref_InHandId = h.InHandId
        WHERE h.DonationType = 3
          AND ((@DonorTypeId = 1 AND h.DonatedDonorId = @UserId AND ISNULL(h.DonorTypeId, 1) = 1)
               OR (@DonorTypeId = 2 AND h.DonorTypeId = 2 AND h.DonatedByGroup IN (SELECT gr.GroupId FROM @Groups AS gr)));

        SELECT r.SourceId, r.RecordId, r.LineId, r.EventId, CASE WHEN r.IsOrgDonation = 1 THEN '' ELSE ISNULL(ev.EventName, '') END AS EventName,
               r.IsOrgDonation, ISNULL(o.OrganizationName, '') AS OrganizationName, ISNULL(cat.CategoryName, '') AS CategoryName, r.GroupId,
               ISNULL(gd.GroupName, '') AS GroupName, r.DonatedOn, r.DonationTypeId,
               CASE r.DonationTypeId WHEN 1 THEN 'By Cash' WHEN 2 THEN 'By Gift' WHEN 3 THEN 'By Check' WHEN 4 THEN 'By CC' WHEN 5 THEN 'By eCheck' ELSE 'Online' END AS DonationTypeName,
               r.IsInKind, CASE WHEN r.DonationTypeId <> 2 THEN '' WHEN r.IsInKind = 1 THEN ISNULL(it.ItemName, '') ELSE ISNULL(r.GiftType, '') END AS GiftName,
               r.Quantity, ISNULL(r.ChequeNumber, '') AS ChequeNumber, r.PaymentStatusId, ISNULL(ps.StatusName, '') AS StatusName, r.StatusGroupId, r.Amount
        INTO #Shown
        FROM #Giving AS r
        LEFT JOIN Donor.Event AS ev ON ev.EventId = r.EventId AND r.IsOrgDonation = 0
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = r.OrganizationId
        LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = r.CategoryId AND r.IsOrgDonation = 1
        LEFT JOIN Donor.EventItem AS it ON it.ItemId = r.ItemId
        LEFT JOIN Donor.GroupsDetails AS gd ON gd.GroupId = r.GroupId AND r.GroupId > 0
        LEFT JOIN Donor.PaymentStatus AS ps ON ps.PaymentStatusId = r.PaymentStatusId
        WHERE (@IsOnline IS NULL OR (@IsOnline = 1 AND r.SourceId = 1) OR (@IsOnline = 0 AND r.SourceId = 2))
          AND (@DonationTypeId IS NULL OR r.DonationTypeId = @DonationTypeId)
          AND (@StatusGroupId IS NULL OR r.StatusGroupId = @StatusGroupId)
          AND (@Search IS NULL OR ev.EventName LIKE @Search + '%' OR o.OrganizationName LIKE @Search + '%');

        SELECT s.SourceId, s.RecordId, s.LineId, s.EventId, s.EventName, s.IsOrgDonation, s.OrganizationName, s.CategoryName, s.GroupId, s.GroupName,
               s.DonatedOn, s.DonationTypeId, s.DonationTypeName, s.IsInKind, s.GiftName, s.Quantity, s.ChequeNumber, s.PaymentStatusId, s.StatusName,
               s.StatusGroupId, s.Amount
        FROM #Shown AS s
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN s.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN s.EventName END DESC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 0 THEN s.OrganizationName END ASC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 1 THEN s.OrganizationName END DESC,
                 CASE WHEN @SortBy = 'type' AND @SortDescending = 0 THEN s.DonationTypeId END ASC,
                 CASE WHEN @SortBy = 'type' AND @SortDescending = 1 THEN s.DonationTypeId END DESC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 0 THEN s.StatusGroupId END ASC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 1 THEN s.StatusGroupId END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN s.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN s.Amount END DESC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN s.DonatedOn END ASC,
                 CASE WHEN NOT (@SortBy = 'date' AND @SortDescending = 0) THEN s.DonatedOn END DESC,
                 s.SourceId, s.RecordId DESC, s.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(s.Amount), 0) AS TotalAmount FROM #Shown AS s;
    END
    ELSE IF @ActionId = 7   -- My Giving recurring list: the caller's schedules (frequencies 2 to 5) with every instalment
    BEGIN
        CREATE TABLE #Schedule (ScheduleId int NOT NULL PRIMARY KEY, EventId int NOT NULL, DonationFrequency int NOT NULL, DonorTypeId int NOT NULL,
                                GroupId int NOT NULL, Amount decimal(18, 2) NOT NULL, EffectiveFrom date NULL, AuthorizedUntil date NULL, IsStopped bit NOT NULL,
                                StoppedOn date NULL, StopComment varchar(350) NULL, IsActive bit NOT NULL, InstalmentCount int NOT NULL, PaidCount int NOT NULL,
                                NextInstalmentOn date NULL);

        INSERT INTO #Schedule
        SELECT s.RecurringTransactionId, s.EventId, COALESCE(s.DonationFrequency, x.Frequency, 2), ISNULL(x.DonorTypeId, 1), ISNULL(x.GroupId, 0), s.Amount,
               CAST(COALESCE(s.EffectiveFrom, x.FirstOn) AS date), CAST(COALESCE(s.AuthorizedUntil, x.LastOn) AS date), s.IsRecurringstopped,
               CAST(s.RecurringStoppedOn AS date), s.RecurringStopedPurpose,
               CAST(CASE WHEN s.IsRecurringstopped = 0 AND x.NextOn IS NOT NULL THEN 1 ELSE 0 END AS bit), ISNULL(x.InstalmentCount, 0),
               ISNULL(x.PaidCount, 0), CAST(x.NextOn AS date)
        FROM (SELECT t.RecurringTransactionId FROM dbo.RecurringTransactions AS t WHERE t.DonorId = @UserId
              UNION
              SELECT d.RecurringTransactionId FROM Donor.Donations AS d WHERE d.DonorId = @UserId AND d.RecurringTransactionId IS NOT NULL) AS m
        INNER JOIN dbo.RecurringTransactions AS s ON s.RecurringTransactionId = m.RecurringTransactionId AND s.IsDeleted = 0
        OUTER APPLY (SELECT MAX(d.DonationFequency) AS Frequency, MAX(d.DonorTypeId) AS DonorTypeId,
                            MAX(CASE WHEN d.DonorTypeId = 2 THEN d.DonatedBy END) AS GroupId, MIN(d.TransactionOn) AS FirstOn, MAX(d.TransactionOn) AS LastOn,
                            COUNT(1) AS InstalmentCount, SUM(CASE WHEN d.PaymentStatusId = 3 THEN 1 ELSE 0 END) AS PaidCount,
                            MIN(CASE WHEN d.PaymentStatusId = 7 AND d.ProviderReference IS NULL AND d.FuzeId IS NULL AND d.ACHTransactionRefId IS NULL
                                          AND d.TransactionOn >= CAST(@Today AS datetime) THEN d.TransactionOn END) AS NextOn,
                            MAX(CASE WHEN d.DonorId <> @UserId THEN 1 ELSE 0 END) AS IsForeign
                     FROM Donor.Donations AS d
                     WHERE d.RecurringTransactionId = s.RecurringTransactionId AND ISNULL(d.IsDeleted, 0) = 0) AS x
        WHERE (s.DonorId = @UserId OR (s.DonorId IS NULL AND x.InstalmentCount > 0 AND x.IsForeign = 0))
          AND ISNULL(x.DonorTypeId, 1) = @DonorTypeId;

        DECLARE @Page TABLE (ScheduleId int NOT NULL PRIMARY KEY);

        SELECT r.ScheduleId, r.EventId, ISNULL(ev.EventName, '') AS EventName, ISNULL(o.OrganizationName, '') AS OrganizationName, r.DonorTypeId, r.GroupId,
               ISNULL(gd.GroupName, '') AS GroupName, r.DonationFrequency, r.Amount, r.EffectiveFrom, r.AuthorizedUntil, r.IsStopped, r.StoppedOn,
               ISNULL(r.StopComment, '') AS StopComment, r.IsActive, r.InstalmentCount, r.PaidCount, r.NextInstalmentOn
        INTO #SchedulePage
        FROM #Schedule AS r
        LEFT JOIN Donor.Event AS ev ON ev.EventId = r.EventId
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = ev.OrgId
        LEFT JOIN Donor.GroupsDetails AS gd ON gd.GroupId = r.GroupId AND r.GroupId > 0
        WHERE (@IsActive IS NULL OR r.IsActive = @IsActive)
          AND (@Search IS NULL OR ev.EventName LIKE @Search + '%')
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN ev.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN ev.EventName END DESC,
                 CASE WHEN @SortBy = 'until' AND @SortDescending = 0 THEN r.AuthorizedUntil END ASC,
                 CASE WHEN @SortBy = 'until' AND @SortDescending = 1 THEN r.AuthorizedUntil END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN r.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN r.Amount END DESC,
                 CASE WHEN @SortBy = 'frequency' AND @SortDescending = 0 THEN r.DonationFrequency END ASC,
                 CASE WHEN @SortBy = 'frequency' AND @SortDescending = 1 THEN r.DonationFrequency END DESC,
                 CASE WHEN @SortBy = 'from' AND @SortDescending = 0 THEN r.EffectiveFrom END ASC,
                 CASE WHEN NOT (@SortBy = 'from' AND @SortDescending = 0) THEN r.EffectiveFrom END DESC,
                 r.ScheduleId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        INSERT INTO @Page (ScheduleId) SELECT p.ScheduleId FROM #SchedulePage AS p;

        SELECT p.ScheduleId, p.EventId, p.EventName, p.OrganizationName, p.DonorTypeId, p.GroupId, p.GroupName, p.DonationFrequency, p.Amount,
               p.EffectiveFrom, p.AuthorizedUntil, p.IsStopped, p.StoppedOn, p.StopComment, p.IsActive, p.InstalmentCount, p.PaidCount, p.NextInstalmentOn
        FROM #SchedulePage AS p
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN p.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN p.EventName END DESC,
                 CASE WHEN @SortBy = 'until' AND @SortDescending = 0 THEN p.AuthorizedUntil END ASC,
                 CASE WHEN @SortBy = 'until' AND @SortDescending = 1 THEN p.AuthorizedUntil END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN p.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN p.Amount END DESC,
                 CASE WHEN @SortBy = 'frequency' AND @SortDescending = 0 THEN p.DonationFrequency END ASC,
                 CASE WHEN @SortBy = 'frequency' AND @SortDescending = 1 THEN p.DonationFrequency END DESC,
                 CASE WHEN @SortBy = 'from' AND @SortDescending = 0 THEN p.EffectiveFrom END ASC,
                 CASE WHEN NOT (@SortBy = 'from' AND @SortDescending = 0) THEN p.EffectiveFrom END DESC,
                 p.ScheduleId DESC;

        SELECT COUNT(1) AS TotalCount
        FROM #Schedule AS r
        LEFT JOIN Donor.Event AS ev ON ev.EventId = r.EventId
        WHERE (@IsActive IS NULL OR r.IsActive = @IsActive)
          AND (@Search IS NULL OR ev.EventName LIKE @Search + '%');

        SELECT d.RecurringTransactionId AS ScheduleId, d.DonationId, d.TransactionOn, ISNULL(d.Amount, 0) AS Amount, d.PaymentStatusId,
               ISNULL(ps.StatusName, '') AS StatusName, d.FailedReason
        FROM @Page AS p
        INNER JOIN Donor.Donations AS d ON d.RecurringTransactionId = p.ScheduleId AND ISNULL(d.IsDeleted, 0) = 0
        LEFT JOIN Donor.PaymentStatus AS ps ON ps.PaymentStatusId = d.PaymentStatusId
        ORDER BY d.RecurringTransactionId, d.TransactionOn, d.DonationId;
    END
    ELSE IF @ActionId = 8   -- Failed Donations: the caller's rejected online donations, or his rejected in-hand cheques
    BEGIN
        CREATE TABLE #Failed (RecordId int NOT NULL, EventId int NOT NULL, IsOrgDonation bit NOT NULL, OrganizationId int NULL, CategoryId int NOT NULL,
                              ReferenceId varchar(100) NOT NULL, ChequeNumber varchar(30) NOT NULL, ChequeDate date NULL, FailedReason nvarchar(500) NOT NULL,
                              FailedOn datetime NULL, Amount decimal(18, 2) NOT NULL);

        IF @ListKind = 1
            INSERT INTO #Failed
            SELECT d.DonationId, d.EventId, CAST(CASE WHEN d.EventId = 0 THEN 1 ELSE 0 END AS bit), CASE WHEN d.EventId = 0 THEN d.DonateToOrgId ELSE e.OrgId END,
                   ISNULL(d.OrgDonationCategoryId, 0), COALESCE(d.ProviderReference, CAST(d.ACHTransactionRefId AS varchar(30)), ''), '', NULL,
                   ISNULL(d.FailedReason, ''), COALESCE(CAST(d.FailedOn AS datetime), d.TransactionCompletedOn, d.TransactionOn), ISNULL(d.Amount, 0)
            FROM Donor.Donations AS d
            LEFT JOIN Donor.Event AS e ON e.EventId = d.EventId AND d.EventId > 0
            WHERE d.DonorId = @UserId AND d.PaymentStatusId = 2 AND ISNULL(d.IsDeleted, 0) = 0;
        ELSE IF @ListKind = 2
            INSERT INTO #Failed
            SELECT q.Ref_InHandChequeId, h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit), h.OrganizationId, ISNULL(h.OrgDonationCategoryId, 0), '',
                   q.ChequeNumber, q.ChequeDate, ISNULL(q.Reason, ''), CAST(COALESCE(q.SubmittedOn, q.ChequeDate) AS datetime), ISNULL(q.ChequeAmount, 0)
            FROM Donor.InKindOrCashInHand AS h
            INNER JOIN Donor.Ref_InHandChequeDetails AS q ON q.Ref_InHandId = h.InHandId
            WHERE h.DonatedDonorId = @UserId AND h.DonationType = 3 AND q.IsChequeStatus = 2;

        SELECT f.RecordId, f.EventId, CASE WHEN f.IsOrgDonation = 1 THEN '' ELSE ISNULL(ev.EventName, '') END AS EventName,
               ISNULL(o.OrganizationName, '') AS OrganizationName, ISNULL(cat.CategoryName, '') AS CategoryName, f.ReferenceId, f.ChequeNumber,
               f.ChequeDate, f.FailedReason, f.FailedOn, f.Amount
        INTO #FailedShown
        FROM #Failed AS f
        LEFT JOIN Donor.Event AS ev ON ev.EventId = f.EventId AND f.IsOrgDonation = 0
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = f.OrganizationId
        LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = f.CategoryId AND f.IsOrgDonation = 1
        WHERE @Search IS NULL OR ev.EventName LIKE @Search + '%' OR o.OrganizationName LIKE @Search + '%';

        SELECT s.RecordId, s.EventId, s.EventName, s.OrganizationName, s.CategoryName, s.ReferenceId, s.ChequeNumber, s.ChequeDate, s.FailedReason,
               s.FailedOn, s.Amount
        FROM #FailedShown AS s
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN s.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN s.EventName END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN s.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN s.Amount END DESC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN s.FailedOn END ASC,
                 CASE WHEN NOT (@SortBy = 'date' AND @SortDescending = 0) THEN s.FailedOn END DESC,
                 s.RecordId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(s.Amount), 0) AS TotalAmount FROM #FailedShown AS s;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_EventShare_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @EventId        int           = NULL,
    @Channel        tinyint       = NULL,
    @Links          Donor.ShareLinkList READONLY,
    @TokenHash      char(64)      = NULL,
    @Groups         Donor.IdList READONLY,
    @GroupId        int           = NULL,
    @Description    nvarchar(500) = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Outcome int = 1, @EventOrgId int, @IsGlobal bit, @LinkId int, @Hash binary(32), @SharedBy int, @LinkChannel tinyint, @LinkOn date;
    DECLARE @IsJoined bit = 0, @IsReferred bit = 0, @RefId int, @RefDeleted bit, @RefAccepted int, @HomeOrgId int, @Level int;
    DECLARE @Orgs TABLE (OrganizationId int NOT NULL PRIMARY KEY);

    -- the organisations where a donor may share: home or membership accepted, not deleted, subscribed, with an active licence
    IF @ActionId IN (1, 4, 5) AND ISNULL(@RoleId, 0) <> 2
        INSERT INTO @Orgs (OrganizationId)
        SELECT m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        WHERE m.IsDeleted = 0 AND m.Isaccepted = 1 AND m.Issubscribed = 1
          AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today;

    IF @ActionId IN (1, 4, 5)
        SELECT @EventOrgId = e.OrgId, @IsGlobal = e.IsGlobalShare
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StatusId <> 4
          AND ((ISNULL(@RoleId, 0) = 2 AND @ActionId = 1 AND e.OrgId = @OrgId)
               OR (ISNULL(@RoleId, 0) <> 2 AND e.OrgId IN (SELECT g.OrganizationId FROM @Orgs AS g)));

    -- a valid link: the event alive and fund-raising, the licence active, the sharer still a member of the organisation
    IF @ActionId IN (2, 3)
    BEGIN
        SET @Hash = CONVERT(binary(32), @TokenHash, 2);

        SELECT @LinkId = l.ShareLinkId, @EventId = l.EventId, @EventOrgId = l.OrgId, @SharedBy = l.SharedBy, @LinkChannel = l.Channel,
               @LinkOn = CAST(l.CreatedOn AS date)
        FROM Donor.EventShareLink AS l
        INNER JOIN Donor.Event AS e ON e.EventId = l.EventId AND e.OrgId = l.OrgId
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = l.OrgId
        WHERE l.TokenHash = @Hash
          AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StatusId <> 4
          AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today
          AND EXISTS (SELECT 1 FROM Donor.fn_UserOrganization(l.SharedBy) AS s WHERE s.OrganizationId = l.OrgId AND s.IsDeleted = 0 AND s.Isaccepted = 1);
    END

    IF @ActionId = 1        -- create links (social, e-mail)
    BEGIN
        IF @EventOrgId IS NULL
            SET @Outcome = 2;
        ELSE IF ISNULL(@RoleId, 0) <> 2 AND @IsGlobal = 0
            SET @Outcome = 3;
        ELSE
            INSERT INTO Donor.EventShareLink (TokenHash, EventId, OrgId, SharedBy, Channel, RecipientEmail, CreatedOn)
            SELECT CONVERT(binary(32), k.TokenHash, 2), @EventId, @EventOrgId, @UserId, @Channel, NULLIF(k.RecipientEmail, ''), SYSDATETIME()
            FROM @Links AS k;

        SELECT @Outcome AS Outcome, ISNULL(@EventId, 0) AS EventId, CASE WHEN @Outcome = 1 THEN (SELECT COUNT(*) FROM @Links) ELSE 0 END AS LinkCount;
    END
    ELSE IF @ActionId = 2   -- resolve (anonymous): the two names only
        SELECT e.EventName, ISNULL(o.OrganizationName, '') AS OrganizationName
        FROM Donor.Event AS e
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
        WHERE e.EventId = @EventId AND @LinkId IS NOT NULL;
    ELSE IF @ActionId = 3   -- accept: the referral and the membership
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @LinkId IS NULL
                SET @Outcome = 2;
            ELSE
            BEGIN
                SELECT @HomeOrgId = u.OrgId FROM dbo.UserDetails AS u WHERE u.UserId = @UserId;

                SELECT TOP (1) @RefId = r.Ref_DonorId, @RefDeleted = CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END, @RefAccepted = ISNULL(r.Isaccepted, 0)
                FROM Donor.Ref_DonorDetails AS r WITH (UPDLOCK, HOLDLOCK)
                WHERE r.DonorId = @UserId AND r.OrgId = @EventOrgId
                ORDER BY CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END, CASE WHEN r.Isaccepted = 1 THEN 0 ELSE 1 END, r.Ref_DonorId;

                IF ISNULL(@HomeOrgId, 0) <> @EventOrgId AND @RefId IS NOT NULL AND @RefDeleted = 1
                    SET @Outcome = 4;
                ELSE
                BEGIN
                    IF ISNULL(@HomeOrgId, 0) <> @EventOrgId AND @RefId IS NULL
                    BEGIN
                        INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                            Issubscribed, JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
                        VALUES (@UserId, @EventOrgId, @SharedBy, GETDATE(), 0, @UserId, 0, 1, 1, GETDATE(), 3, 1, 0, 0, 0);
                        SET @IsJoined = 1;
                    END
                    ELSE IF ISNULL(@HomeOrgId, 0) <> @EventOrgId AND @RefAccepted <> 1
                    BEGIN
                        UPDATE Donor.Ref_DonorDetails SET Isaccepted = 1, JoinedOn = GETDATE() WHERE Ref_DonorId = @RefId;
                        SET @IsJoined = 1;
                    END

                    IF @SharedBy <> @UserId
                       AND NOT EXISTS (SELECT 1 FROM Donor.EventShareTreeView AS t WITH (UPDLOCK, HOLDLOCK) WHERE t.EventId = @EventId AND t.SharedTo = @UserId)
                    BEGIN
                        SELECT TOP (1) @Level = t.Level
                        FROM Donor.EventShareTreeView AS t
                        WHERE t.EventId = @EventId AND t.SharedTo = @SharedBy
                        ORDER BY t.SharedId;

                        INSERT INTO Donor.EventShareTreeView (EventId, SharedBy, SharedThrough, SharedTo, SharedOn, HitOn, Level)
                        VALUES (@EventId, @SharedBy, @LinkChannel, @UserId, @LinkOn, @Today, ISNULL(@Level + 1, 2));
                        SET @IsReferred = 1;
                    END
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome IN (1, 4) THEN @EventId ELSE 0 END AS EventId, @IsJoined AS IsJoined, @IsReferred AS IsReferred;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- group picker: the event, then the caller's joined groups of its organisation without the event
    BEGIN
        SELECT e.EventId, e.EventName FROM Donor.Event AS e WHERE e.EventId = @EventId AND @EventOrgId IS NOT NULL;

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE @EventOrgId IS NOT NULL AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
          AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND g.OrgId = @EventOrgId
          AND NOT EXISTS (SELECT 1 FROM Donor.EventsSharedViaGroup AS s WHERE s.EventId = @EventId AND s.GroupId = g.GroupId)
        ORDER BY CASE WHEN g.IsFamilyGroup = 1 THEN 0 ELSE 1 END, g.GroupName, g.GroupId;
    END
    ELSE IF @ActionId = 5   -- share to groups
    BEGIN
        DECLARE @Chosen TABLE (GroupId int NOT NULL PRIMARY KEY, GroupName nvarchar(100) NOT NULL, IsShared bit NOT NULL DEFAULT 0);

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO @Chosen (GroupId, GroupName)
            SELECT DISTINCT g.GroupId, g.GroupName
            FROM @Groups AS c
            INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = c.Id
            INNER JOIN Donor.DonorGroupMembers AS gm ON gm.GroupId = g.GroupId
            WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
              AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL) AND g.OrgId = @EventOrgId;

            IF @EventOrgId IS NULL OR NOT EXISTS (SELECT 1 FROM @Groups)
               OR (SELECT COUNT(*) FROM @Chosen) <> (SELECT COUNT(DISTINCT c.Id) FROM @Groups AS c)
                SET @Outcome = 2;
            ELSE
            BEGIN
                UPDATE c SET c.IsShared = 1
                FROM @Chosen AS c
                WHERE NOT EXISTS (SELECT 1 FROM Donor.EventsSharedViaGroup AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.EventId = @EventId AND s.GroupId = c.GroupId);

                INSERT INTO Donor.EventsSharedViaGroup (EventId, GroupId, SharedBy, Description, SharedOn)
                SELECT @EventId, c.GroupId, @UserId, NULLIF(LTRIM(RTRIM(@Description)), ''), GETDATE()
                FROM @Chosen AS c
                WHERE c.IsShared = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome;
            SELECT c.GroupId, c.GroupName, c.IsShared FROM @Chosen AS c WHERE @Outcome = 1 ORDER BY c.GroupName, c.GroupId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 6   -- shared events of the caller's joined, subscribed groups
    BEGIN
        CREATE TABLE #Shared (SharedId int NOT NULL PRIMARY KEY, GroupId int NOT NULL, GroupName nvarchar(100) NOT NULL, EventId int NOT NULL,
                              EventName nvarchar(50) NOT NULL, SharedOn datetime NULL);

        INSERT INTO #Shared (SharedId, GroupId, GroupName, EventId, EventName, SharedOn)
        SELECT s.SharedId, g.GroupId, g.GroupName, e.EventId, e.EventName, s.SharedOn
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        INNER JOIN Donor.EventsSharedViaGroup AS s ON s.GroupId = g.GroupId
        INNER JOIN Donor.Event AS e ON e.EventId = s.EventId
        WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
          AND ISNULL(gm.Issubscribed, 1) = 1 AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
          AND e.IsDeleted = 0 AND e.IsFundRaising = 1
          AND (@GroupId IS NULL OR g.GroupId = @GroupId)
          AND (@Search IS NULL OR e.EventName LIKE @Search + N'%');

        CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, SharedId int NOT NULL);

        INSERT INTO #Page (SharedId)
        SELECT x.SharedId
        FROM #Shared AS x
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN x.EventName END DESC,
                 CASE WHEN @SortBy = 'group' AND @SortDescending = 0 THEN x.GroupName END ASC,
                 CASE WHEN @SortBy = 'group' AND @SortDescending = 1 THEN x.GroupName END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'group') AND @SortDescending = 0 THEN x.SharedOn END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'group') AND @SortDescending = 1 THEN x.SharedOn END ASC,
                 x.SharedId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT x.GroupId, x.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup, x.EventId, x.EventName, e.Description,
               NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), '') AS SharedByName, x.SharedOn, s.Description AS ShareDescription
        FROM #Page AS p
        INNER JOIN #Shared AS x ON x.SharedId = p.SharedId
        INNER JOIN Donor.EventsSharedViaGroup AS s ON s.SharedId = x.SharedId
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = x.GroupId
        INNER JOIN Donor.Event AS e ON e.EventId = x.EventId
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = s.SharedBy
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount FROM #Shared;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_Feedback_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @OrganizationId int           = NULL,
    @EventId        int           = NULL,
    @FeedbackTypeId int           = NULL,
    @Feedback       nvarchar(500) = NULL,
    @FeedbackId     int           = NULL,
    @Response       nvarchar(500) = NULL,
    @DonorId        int           = NULL,
    @DateFrom       date          = NULL,
    @DateTo         date          = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @NewId int = 0, @Allowed int, @Replied nvarchar(2000), @FoundOrg int;

    -- the organisation a donor names (1, 3): home or accepted, not-deleted membership
    IF @ActionId IN (1, 3) AND ISNULL(@RoleId, 0) <> 2
        SELECT TOP (1) @Allowed = m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        WHERE m.OrganizationId = @OrganizationId AND m.IsDeleted = 0 AND m.Isaccepted = 1;
    ELSE IF @ActionId = 3
        SET @Allowed = NULLIF(@OrgId, 0);

    IF @ActionId = 1        -- save
    BEGIN
        IF @Allowed IS NULL
           OR @FeedbackTypeId NOT IN (1, 2, 3)
           OR (@EventId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Donor.Event AS e
                                                    WHERE e.EventId = @EventId AND e.OrgId = @Allowed AND e.IsFundRaising = 1 AND e.IsDeleted = 0))
            SET @Outcome = 2;
        ELSE
        BEGIN
            INSERT INTO Donor.Feedback (DonorId, FeedbackTypeId, PostedOn, FeedBack, OrgId, EventId, PostedTime)
            VALUES (@UserId, @FeedbackTypeId, CAST(GETDATE() AS date), LTRIM(RTRIM(@Feedback)), @Allowed, @EventId, CAST(GETDATE() AS time(0)));
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
        END

        SELECT @Outcome AS Outcome, @NewId AS FeedbackId;
    END
    ELSE IF @ActionId = 2   -- my organisations with Total / Responded
        SELECT o.OrganizationId, ISNULL(o.OrganizationName, '') AS OrganizationName,
               COUNT(f.FeedbackId) AS TotalCount,
               SUM(CASE WHEN f.RespondedBy IS NOT NULL THEN 1 ELSE 0 END) AS RespondedCount
        FROM (SELECT DISTINCT m.OrganizationId FROM Donor.fn_UserOrganization(@UserId) AS m WHERE m.IsDeleted = 0 AND m.Isaccepted = 1) AS g
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = g.OrganizationId
        LEFT JOIN Donor.Feedback AS f ON f.DonorId = @UserId AND f.OrgId = g.OrganizationId
        GROUP BY o.OrganizationId, o.OrganizationName
        ORDER BY o.OrganizationName, o.OrganizationId;
    ELSE IF @ActionId = 3   -- event picker of an organisation
    BEGIN
        SELECT @Allowed AS OrganizationId WHERE @Allowed IS NOT NULL;

        SELECT e.EventId, e.EventName
        FROM Donor.Event AS e
        WHERE @Allowed IS NOT NULL AND e.OrgId = @Allowed AND e.IsFundRaising = 1 AND e.IsDeleted = 0
        ORDER BY e.EventName, e.EventId;
    END
    ELSE IF @ActionId = 4   -- my feedback (paged)
    BEGIN
        SELECT f.FeedbackId, f.OrgId AS OrganizationId, ISNULL(o.OrganizationName, '') AS OrganizationName, e.EventName, f.FeedbackTypeId,
               CASE f.FeedbackTypeId WHEN 1 THEN 'Appreciation' WHEN 2 THEN 'Improvement' WHEN 3 THEN 'Positive Notes' ELSE '' END AS FeedbackTypeName,
               f.FeedBack AS Feedback, CAST(f.PostedOn AS datetime) + CAST(ISNULL(f.PostedTime, CAST('00:00' AS time)) AS datetime) AS PostedOn,
               f.Response, NULLIF(LTRIM(RTRIM(CONCAT(r.FirstName, ' ', r.LastName))), '') AS RespondedByName, f.RespondedOn
        FROM Donor.Feedback AS f
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = f.OrgId
        LEFT JOIN Donor.Event AS e ON e.EventId = f.EventId AND e.OrgId = f.OrgId
        LEFT JOIN dbo.UserDetails AS r ON r.UserId = f.RespondedBy
        WHERE f.DonorId = @UserId
          AND (@OrganizationId IS NULL OR f.OrgId = @OrganizationId)
          AND (@Search IS NULL OR f.FeedBack LIKE @Search + '%')
        ORDER BY CASE WHEN @SortDescending = 0 THEN f.PostedOn END DESC,
                 CASE WHEN @SortDescending = 0 THEN f.FeedbackId END DESC,
                 CASE WHEN @SortDescending = 1 THEN f.PostedOn END ASC,
                 f.FeedbackId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.Feedback AS f
        WHERE f.DonorId = @UserId
          AND (@OrganizationId IS NULL OR f.OrgId = @OrganizationId)
          AND (@Search IS NULL OR f.FeedBack LIKE @Search + '%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId IN (5, 6)   -- Admin: donor summary or feedback list in the filter
    BEGIN
        CREATE TABLE #Rows (FeedbackId int NOT NULL PRIMARY KEY, DonorId int NOT NULL, PostedOn date NULL, IsResponded bit NOT NULL,
                            DonorName varchar(110) NOT NULL);

        INSERT INTO #Rows (FeedbackId, DonorId, PostedOn, IsResponded, DonorName)
        SELECT f.FeedbackId, f.DonorId, f.PostedOn, CASE WHEN f.RespondedBy IS NOT NULL THEN 1 ELSE 0 END,
               ISNULL(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), '')
        FROM Donor.Feedback AS f
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = f.DonorId
        WHERE f.OrgId = @OrgId AND @OrgId > 0
          AND (@DateFrom IS NULL OR f.PostedOn >= @DateFrom)
          AND (@DateTo IS NULL OR f.PostedOn <= @DateTo)
          AND (@DonorId IS NULL OR f.DonorId = @DonorId)
          AND (@EventId IS NULL OR f.EventId = @EventId)
          AND (@FeedbackTypeId IS NULL OR f.FeedbackTypeId = @FeedbackTypeId)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%')
        OPTION (RECOMPILE);

        IF @ActionId = 5
        BEGIN
            SELECT x.DonorId, x.DonorName, x.TotalCount, x.RespondedCount
            FROM (SELECT r.DonorId, MAX(r.DonorName) AS DonorName, COUNT(*) AS TotalCount, SUM(CAST(r.IsResponded AS int)) AS RespondedCount
                  FROM #Rows AS r GROUP BY r.DonorId) AS x
            ORDER BY CASE WHEN @SortBy = 'total' AND @SortDescending = 0 THEN x.TotalCount END ASC,
                     CASE WHEN @SortBy = 'total' AND @SortDescending = 1 THEN x.TotalCount END DESC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'total' AND @SortDescending = 0 THEN x.DonorName END ASC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'total' AND @SortDescending = 1 THEN x.DonorName END DESC,
                     x.DonorId
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

            SELECT COUNT(DISTINCT r.DonorId) AS TotalCount FROM #Rows AS r;
        END
        ELSE
        BEGIN
            CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, FeedbackId int NOT NULL);

            INSERT INTO #Page (FeedbackId)
            SELECT r.FeedbackId
            FROM #Rows AS r
            ORDER BY CASE WHEN @SortBy = 'donor' AND @SortDescending = 0 THEN r.DonorName END ASC,
                     CASE WHEN @SortBy = 'donor' AND @SortDescending = 1 THEN r.DonorName END DESC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'donor' AND @SortDescending = 0 THEN r.PostedOn END DESC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'donor' AND @SortDescending = 0 THEN r.FeedbackId END DESC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'donor' AND @SortDescending = 1 THEN r.PostedOn END ASC,
                     r.FeedbackId
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

            SELECT f.FeedbackId, f.DonorId, r.DonorName AS PostedByName, e.EventName, f.FeedbackTypeId,
                   CASE f.FeedbackTypeId WHEN 1 THEN 'Appreciation' WHEN 2 THEN 'Improvement' WHEN 3 THEN 'Positive Notes' ELSE '' END AS FeedbackTypeName,
                   f.FeedBack AS Feedback, CAST(f.PostedOn AS datetime) + CAST(ISNULL(f.PostedTime, CAST('00:00' AS time)) AS datetime) AS PostedOn,
                   f.Response, NULLIF(LTRIM(RTRIM(CONCAT(a.FirstName, ' ', a.LastName))), '') AS RespondedByName, f.RespondedOn,
                   CAST(CASE WHEN f.RespondedBy IS NULL THEN 1 ELSE 0 END AS bit) AS CanReply
            FROM #Page AS p
            INNER JOIN #Rows AS r ON r.FeedbackId = p.FeedbackId
            INNER JOIN Donor.Feedback AS f ON f.FeedbackId = p.FeedbackId
            LEFT JOIN Donor.Event AS e ON e.EventId = f.EventId AND e.OrgId = f.OrgId
            LEFT JOIN dbo.UserDetails AS a ON a.UserId = f.RespondedBy
            ORDER BY p.RowNo;

            SELECT COUNT(1) AS TotalCount FROM #Rows;
        END
    END
    ELSE IF @ActionId = 7   -- donor picker: the donors who posted to the organisation
        SELECT x.DonorId, x.DonorName
        FROM (SELECT DISTINCT f.DonorId, ISNULL(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), '') AS DonorName
              FROM Donor.Feedback AS f
              LEFT JOIN dbo.UserDetails AS u ON u.UserId = f.DonorId
              WHERE f.OrgId = @OrgId AND @OrgId > 0) AS x
        ORDER BY x.DonorName, x.DonorId;
    ELSE IF @ActionId = 8   -- reply (one per feedback)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @FoundOrg = f.OrgId, @Replied = CASE WHEN f.RespondedBy IS NOT NULL OR NULLIF(LTRIM(RTRIM(f.Response)), '') IS NOT NULL THEN 'Y' END
            FROM Donor.Feedback AS f WITH (UPDLOCK, HOLDLOCK)
            WHERE f.FeedbackId = @FeedbackId AND f.OrgId = @OrgId AND @OrgId > 0;

            IF @FoundOrg IS NULL
                SET @Outcome = 2;
            ELSE IF @Replied IS NOT NULL
                SET @Outcome = 3;
            ELSE
                UPDATE Donor.Feedback SET Response = LTRIM(RTRIM(@Response)), RespondedOn = GETDATE(), RespondedBy = @UserId WHERE FeedbackId = @FeedbackId;

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome;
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

CREATE OR ALTER PROCEDURE Donor.usp_Survey_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @SurveyId       int           = NULL,
    @EventId        int           = NULL,
    @SurveyTitle    nvarchar(100) = NULL,
    @Questions      Donor.SurveyQuestionList READONLY,
    @Options        Donor.SurveyOptionList READONLY,
    @Image          varchar(100)  = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Outcome int = 1, @Found int, @FoundOrg int, @IsDefault bit, @NewId int = 0, @Previous varchar(100), @DefaultId int;
    DECLARE @Role int = ISNULL(@RoleId, 0);

    SELECT TOP (1) @DefaultId = s.SurveyId
    FROM Survey.SurveyDetails AS s
    WHERE s.IsDefault = 1 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL
    ORDER BY s.SurveyId;

    -- the caller's survey (2, 3, 4, 9): an Admin's live event survey of his organisation, or the default survey of the SuperAdmin
    IF @ActionId IN (2, 3, 4, 9)
        SELECT @Found = s.SurveyId, @FoundOrg = s.OrgId, @IsDefault = ISNULL(s.IsDefault, 0)
        FROM Survey.SurveyDetails AS s
        WHERE s.SurveyId = @SurveyId AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL
          AND ((@Role = 2 AND ISNULL(s.IsDefault, 0) = 0 AND s.OrgId = @OrgId AND @OrgId > 0)
               OR (@Role = 1 AND s.SurveyId = @DefaultId));

    IF @ActionId IN (1, 2)
    BEGIN
        CREATE TABLE #Map (RowNo int NOT NULL PRIMARY KEY, QuestionId int NOT NULL);

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                IF @Role = 2
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM Donor.Event AS e
                                   WHERE e.EventId = @EventId AND e.OrgId = @OrgId AND @OrgId > 0 AND e.IsFundRaising = 1 AND e.IsDeleted = 0 AND e.StatusId IN (2, 3))
                        SET @Outcome = 2;
                    ELSE IF EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s WITH (UPDLOCK, HOLDLOCK)
                                    WHERE s.EventId = @EventId AND s.OrgId = @OrgId AND ISNULL(s.IsDefault, 0) = 0 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL)
                        SET @Outcome = 4;
                    ELSE IF EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s WITH (UPDLOCK, HOLDLOCK)
                                    WHERE s.OrgId = @OrgId AND s.SurveyTitle = LTRIM(RTRIM(@SurveyTitle)) AND ISNULL(s.IsDefault, 0) = 0 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL)
                        SET @Outcome = 3;
                END
                ELSE IF @Role = 1
                BEGIN
                    IF @DefaultId IS NOT NULL OR EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.IsDefault = 1 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL)
                        SET @Outcome = 5;
                END
                ELSE
                    SET @Outcome = 2;

                IF @Outcome = 1
                BEGIN
                    INSERT INTO Survey.SurveyDetails (OrgId, SurveyTitle, ImageName, CreatedBy, CreatedOn, StatusId, IsDeleted, EventId, IsDefault, EMSEventId)
                    VALUES (CASE WHEN @Role = 2 THEN @OrgId ELSE 0 END, LTRIM(RTRIM(@SurveyTitle)), NULL, @UserId, GETDATE(), 0, 0,
                            CASE WHEN @Role = 2 THEN @EventId ELSE 0 END, CASE WHEN @Role = 1 THEN 1 ELSE 0 END, NULL);
                    SET @NewId = CAST(SCOPE_IDENTITY() AS int);

                    MERGE Survey.QuestionDetails AS target
                    USING (SELECT i.RowNo, i.QuestionText, i.QuestionType, i.SortOrder FROM @Questions AS i) AS source
                    ON 1 = 0
                    WHEN NOT MATCHED THEN
                        INSERT (SurveyId, Question, QuestionType, QuestionOptions, IsDeleted, SortOrder)
                        VALUES (@NewId, LTRIM(RTRIM(source.QuestionText)), CAST(source.QuestionType AS varchar(3)), N'', 0, source.SortOrder)
                    OUTPUT source.RowNo, inserted.QuestionId INTO #Map (RowNo, QuestionId);

                    INSERT INTO Donor.SurveyOption (QuestionId, SortOrder, OptionText)
                    SELECT m.QuestionId, o.SortOrder, LTRIM(RTRIM(o.OptionText))
                    FROM @Options AS o
                    INNER JOIN #Map AS m ON m.RowNo = o.RowNo
                    INNER JOIN @Questions AS i ON i.RowNo = o.RowNo AND i.QuestionType IN (2, 3);
                END
            END
            ELSE   -- update
            BEGIN
                DECLARE @Live TABLE (QuestionId int NOT NULL PRIMARY KEY, HasAnswers bit NOT NULL, RowNo int NULL, IsChanged bit NOT NULL DEFAULT 0);

                INSERT INTO @Live (QuestionId, HasAnswers)
                SELECT q.QuestionId, CASE WHEN EXISTS (SELECT 1 FROM Survey.DonorAnsweredDetails AS a WHERE a.QuestionId = q.QuestionId) THEN 1 ELSE 0 END
                FROM Survey.QuestionDetails AS q WITH (UPDLOCK, HOLDLOCK)
                WHERE q.SurveyId = @Found AND ISNULL(q.IsDeleted, 0) = 0;

                IF @Found IS NULL
                   OR EXISTS (SELECT 1 FROM @Questions AS i WHERE i.QuestionId > 0 AND NOT EXISTS (SELECT 1 FROM @Live AS l WHERE l.QuestionId = i.QuestionId))
                    SET @Outcome = 2;
                ELSE IF @IsDefault = 0
                        AND EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s WITH (UPDLOCK, HOLDLOCK)
                                    WHERE s.OrgId = @FoundOrg AND s.SurveyId <> @Found AND s.SurveyTitle = LTRIM(RTRIM(@SurveyTitle))
                                      AND ISNULL(s.IsDefault, 0) = 0 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL)
                    SET @Outcome = 3;
                ELSE
                BEGIN
                    UPDATE Survey.SurveyDetails SET SurveyTitle = LTRIM(RTRIM(@SurveyTitle)) WHERE SurveyId = @Found;

                    UPDATE l
                    SET l.RowNo = i.RowNo,
                        l.IsChanged = CASE WHEN ISNULL(q.Question, '') COLLATE Latin1_General_CS_AS <> LTRIM(RTRIM(i.QuestionText)) COLLATE Latin1_General_CS_AS
                                             OR ISNULL(q.QuestionType, '') <> CAST(i.QuestionType AS varchar(3))
                                             OR EXISTS (SELECT o.SortOrder, o.OptionText COLLATE Latin1_General_CS_AS FROM Donor.SurveyOption AS o WHERE o.QuestionId = l.QuestionId
                                                        EXCEPT
                                                        SELECT n.SortOrder, LTRIM(RTRIM(n.OptionText)) COLLATE Latin1_General_CS_AS FROM @Options AS n WHERE n.RowNo = i.RowNo AND i.QuestionType IN (2, 3))
                                             OR EXISTS (SELECT n.SortOrder, LTRIM(RTRIM(n.OptionText)) COLLATE Latin1_General_CS_AS FROM @Options AS n WHERE n.RowNo = i.RowNo AND i.QuestionType IN (2, 3)
                                                        EXCEPT
                                                        SELECT o.SortOrder, o.OptionText COLLATE Latin1_General_CS_AS FROM Donor.SurveyOption AS o WHERE o.QuestionId = l.QuestionId)
                                           THEN 1 ELSE 0 END
                    FROM @Live AS l
                    INNER JOIN @Questions AS i ON i.QuestionId = l.QuestionId
                    INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = l.QuestionId;

                    -- removed or changed answered questions are kept, soft-deleted, for their answers
                    UPDATE q SET q.IsDeleted = 1
                    FROM Survey.QuestionDetails AS q
                    INNER JOIN @Live AS l ON l.QuestionId = q.QuestionId
                    WHERE l.HasAnswers = 1 AND (l.RowNo IS NULL OR l.IsChanged = 1);

                    -- removed unanswered questions are deleted with their options
                    DELETE o FROM Donor.SurveyOption AS o INNER JOIN @Live AS l ON l.QuestionId = o.QuestionId WHERE l.HasAnswers = 0 AND (l.RowNo IS NULL OR l.IsChanged = 1);
                    DELETE q FROM Survey.QuestionDetails AS q INNER JOIN @Live AS l ON l.QuestionId = q.QuestionId WHERE l.HasAnswers = 0 AND l.RowNo IS NULL;

                    -- changed unanswered questions are updated in place (their options were deleted above and are inserted again below)
                    UPDATE q SET q.Question = LTRIM(RTRIM(i.QuestionText)), q.QuestionType = CAST(i.QuestionType AS varchar(3)), q.SortOrder = i.SortOrder
                    FROM Survey.QuestionDetails AS q
                    INNER JOIN @Live AS l ON l.QuestionId = q.QuestionId
                    INNER JOIN @Questions AS i ON i.RowNo = l.RowNo
                    WHERE l.HasAnswers = 0 AND l.IsChanged = 1;

                    INSERT INTO #Map (RowNo, QuestionId)
                    SELECT l.RowNo, l.QuestionId FROM @Live AS l WHERE l.HasAnswers = 0 AND l.IsChanged = 1;

                    -- unchanged questions keep their row and options; only the order follows the editor
                    UPDATE q SET q.SortOrder = i.SortOrder
                    FROM Survey.QuestionDetails AS q
                    INNER JOIN @Live AS l ON l.QuestionId = q.QuestionId
                    INNER JOIN @Questions AS i ON i.RowNo = l.RowNo
                    WHERE l.IsChanged = 0;

                    -- new questions and the new versions of changed answered questions
                    MERGE Survey.QuestionDetails AS target
                    USING (SELECT i.RowNo, i.QuestionText, i.QuestionType, i.SortOrder
                           FROM @Questions AS i
                           WHERE i.QuestionId = 0 OR EXISTS (SELECT 1 FROM @Live AS l WHERE l.RowNo = i.RowNo AND l.HasAnswers = 1 AND l.IsChanged = 1)) AS source
                    ON 1 = 0
                    WHEN NOT MATCHED THEN
                        INSERT (SurveyId, Question, QuestionType, QuestionOptions, IsDeleted, SortOrder)
                        VALUES (@Found, LTRIM(RTRIM(source.QuestionText)), CAST(source.QuestionType AS varchar(3)), N'', 0, source.SortOrder)
                    OUTPUT source.RowNo, inserted.QuestionId INTO #Map (RowNo, QuestionId);

                    INSERT INTO Donor.SurveyOption (QuestionId, SortOrder, OptionText)
                    SELECT m.QuestionId, o.SortOrder, LTRIM(RTRIM(o.OptionText))
                    FROM @Options AS o
                    INNER JOIN #Map AS m ON m.RowNo = o.RowNo
                    INNER JOIN @Questions AS i ON i.RowNo = o.RowNo AND i.QuestionType IN (2, 3);
                END
            END

            COMMIT TRANSACTION;
            IF @ActionId = 1
                SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @NewId ELSE 0 END AS SurveyId;
            ELSE
                SELECT @Outcome AS Outcome;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft), refused when answered
    BEGIN
        IF @Found IS NULL OR @Role <> 2
            SET @Outcome = 2;
        ELSE IF EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId WHERE q.SurveyId = @Found)
            SET @Outcome = 6;
        ELSE
            UPDATE Survey.SurveyDetails SET IsDeleted = 1 WHERE SurveyId = @Found;

        SELECT @Outcome AS Outcome;
    END
    ELSE IF @ActionId = 4   -- get by id: header, questions, options
    BEGIN
        SELECT s.SurveyId, s.SurveyTitle, ISNULL(s.EventId, 0) AS EventId, e.EventName, CAST(ISNULL(s.IsDefault, 0) AS bit) AS IsDefault,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage
        FROM Survey.SurveyDetails AS s
        LEFT JOIN Donor.Event AS e ON e.EventId = s.EventId AND e.OrgId = s.OrgId
        WHERE s.SurveyId = @Found;

        SELECT q.QuestionId, ISNULL(q.Question, '') AS QuestionText, ISNULL(TRY_CAST(q.QuestionType AS int), 1) AS QuestionType, q.SortOrder,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Survey.DonorAnsweredDetails AS a WHERE a.QuestionId = q.QuestionId) THEN 1 ELSE 0 END AS bit) AS HasAnswers
        FROM Survey.QuestionDetails AS q
        WHERE q.SurveyId = @Found AND ISNULL(q.IsDeleted, 0) = 0
        ORDER BY q.SortOrder, q.QuestionId;

        SELECT o.OptionId, o.QuestionId, o.OptionText, o.SortOrder
        FROM Donor.SurveyOption AS o
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = o.QuestionId
        WHERE q.SurveyId = @Found AND ISNULL(q.IsDeleted, 0) = 0
        ORDER BY o.QuestionId, o.SortOrder;
    END
    ELSE IF @ActionId = 5   -- list of the organisation's event surveys (paged)
    BEGIN
        CREATE TABLE #Surveys (SurveyId int NOT NULL PRIMARY KEY, SurveyTitle varchar(100) NOT NULL, EventId int NOT NULL, EventName nvarchar(50) NULL,
                               CreatedOn datetime NULL);

        INSERT INTO #Surveys (SurveyId, SurveyTitle, EventId, EventName, CreatedOn)
        SELECT s.SurveyId, s.SurveyTitle, ISNULL(s.EventId, 0), e.EventName, s.CreatedOn
        FROM Survey.SurveyDetails AS s
        LEFT JOIN Donor.Event AS e ON e.EventId = s.EventId AND e.OrgId = s.OrgId
        WHERE s.OrgId = @OrgId AND @OrgId > 0 AND @Role = 2 AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL
          AND (@Search IS NULL OR s.SurveyTitle LIKE @Search + '%')
        OPTION (RECOMPILE);

        CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, SurveyId int NOT NULL);

        INSERT INTO #Page (SurveyId)
        SELECT x.SurveyId
        FROM #Surveys AS x
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN x.EventName END DESC,
                 CASE WHEN @SortBy = 'created' AND @SortDescending = 0 THEN x.CreatedOn END ASC,
                 CASE WHEN @SortBy = 'created' AND @SortDescending = 1 THEN x.CreatedOn END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'created') AND @SortDescending = 0 THEN x.SurveyTitle END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'created') AND @SortDescending = 1 THEN x.SurveyTitle END DESC,
                 x.SurveyId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT x.SurveyId, x.SurveyTitle, x.EventId, x.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage,
               ISNULL(qc.QuestionCount, 0) AS QuestionCount, ISNULL(ac.AnsweredCount, 0) AS AnsweredCount,
               CAST(CASE WHEN ISNULL(ac.AnsweredCount, 0) = 0 THEN 1 ELSE 0 END AS bit) AS CanDelete
        FROM #Page AS p
        INNER JOIN #Surveys AS x ON x.SurveyId = p.SurveyId
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = x.SurveyId
        OUTER APPLY (SELECT COUNT(*) AS QuestionCount FROM Survey.QuestionDetails AS q WHERE q.SurveyId = x.SurveyId AND ISNULL(q.IsDeleted, 0) = 0) AS qc
        OUTER APPLY (SELECT COUNT(*) AS AnsweredCount
                     FROM (SELECT DISTINCT a.DonorId, a.EventId
                           FROM Survey.QuestionDetails AS q
                           INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
                           WHERE q.SurveyId = x.SurveyId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL) AS r) AS ac
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount FROM #Surveys;
    END
    ELSE IF @ActionId = 6   -- event picker of the builder
        SELECT e.EventId, e.EventName
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND @OrgId > 0 AND @Role = 2 AND e.IsFundRaising = 1 AND e.IsDeleted = 0 AND e.StatusId IN (2, 3)
          AND NOT EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s
                          WHERE s.EventId = e.EventId AND s.OrgId = e.OrgId AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL)
        ORDER BY e.EventName, e.EventId;
    ELSE IF @ActionId = 7   -- the default survey id
        SELECT CASE WHEN @Role = 1 THEN ISNULL(@DefaultId, 0) ELSE 0 END AS SurveyId;
    ELSE IF @ActionId = 8   -- Default Survey tab: the organisation's events with answers to the default survey
    BEGIN
        CREATE TABLE #Answered (EventId int NOT NULL PRIMARY KEY, EventName nvarchar(50) NOT NULL, RespondentCount int NOT NULL);

        INSERT INTO #Answered (EventId, EventName, RespondentCount)
        SELECT e.EventId, e.EventName, COUNT(DISTINCT a.DonorId)
        FROM Survey.QuestionDetails AS q
        INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
        INNER JOIN Donor.Event AS e ON e.EventId = a.EventId
        WHERE q.SurveyId = @DefaultId AND @Role = 2 AND @OrgId > 0 AND e.OrgId = @OrgId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL
          AND (@Search IS NULL OR e.EventName LIKE @Search + N'%')
        GROUP BY e.EventId, e.EventName
        OPTION (RECOMPILE);

        SELECT @DefaultId AS SurveyId, s.SurveyTitle, x.EventId, x.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage, x.RespondentCount
        FROM #Answered AS x
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = @DefaultId
        ORDER BY CASE WHEN @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN @SortDescending = 1 THEN x.EventName END DESC,
                 x.EventId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Answered;
    END
    ELSE IF @ActionId = 9   -- set the image name
    BEGIN
        IF @Found IS NULL
            SET @Outcome = 2;
        ELSE
        BEGIN
            SELECT @Previous = NULLIF(LTRIM(RTRIM(s.ImageName)), '') FROM Survey.SurveyDetails AS s WHERE s.SurveyId = @Found;
            UPDATE Survey.SurveyDetails SET ImageName = @Image WHERE SurveyId = @Found;
        END

        SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @Previous END AS PreviousFileName;
    END
    ELSE IF @ActionId = 10  -- the image name for a read, by role
    BEGIN
        DECLARE @Orgs TABLE (OrganizationId int NOT NULL PRIMARY KEY);

        IF @Role NOT IN (1, 2)
            INSERT INTO @Orgs (OrganizationId)
            SELECT DISTINCT m.OrganizationId
            FROM Donor.fn_UserOrganization(@UserId) AS m
            INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
            WHERE m.IsDeleted = 0 AND m.Isaccepted = 1 AND m.Issubscribed = 1
              AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today;

        SELECT NULLIF(LTRIM(RTRIM(s.ImageName)), '') AS FileName
        FROM Survey.SurveyDetails AS s
        WHERE s.SurveyId = @SurveyId AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL AND NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NOT NULL
          AND ((@Role = 2 AND ((ISNULL(s.IsDefault, 0) = 0 AND s.OrgId = @OrgId AND @OrgId > 0) OR s.SurveyId = @DefaultId))
               OR (@Role = 1 AND s.SurveyId = @DefaultId)
               OR (@Role NOT IN (1, 2)
                   AND (s.SurveyId = @DefaultId
                        OR EXISTS (SELECT 1 FROM Donor.Event AS e INNER JOIN @Orgs AS g ON g.OrganizationId = e.OrgId
                                   WHERE e.EventId = s.EventId AND e.OrgId = s.OrgId AND e.IsFundRaising = 1 AND e.IsDeleted = 0 AND e.StatusId <> 4)
                        OR EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
                                   WHERE q.SurveyId = s.SurveyId AND a.DonorId = @UserId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL)
                        OR EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails AS d WHERE d.SurveyId = s.SurveyId AND d.DonorId = @UserId AND ISNULL(d.IsDeleted, 0) = 0))));
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_SurveyAnswer_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @SurveyId       int           = NULL,
    @EventId        int           = NULL,
    @Answers        Donor.SurveyAnswerList READONLY,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Outcome int = 1, @EventOrgId int, @Kind int, @DefaultOn int, @EventOn int, @Offered int, @Allowed int;
    DECLARE @Orgs TABLE (OrganizationId int NOT NULL PRIMARY KEY);

    -- the survey offered for a visible event (1, 2): the event's switch, the organisation's setting, a live survey with a live question
    IF @ActionId IN (1, 2)
    BEGIN
        INSERT INTO @Orgs (OrganizationId)
        SELECT DISTINCT m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        WHERE m.IsDeleted = 0 AND m.Isaccepted = 1 AND m.Issubscribed = 1
          AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today;

        SELECT @EventOrgId = e.OrgId
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StatusId <> 4
          AND e.OrgId IN (SELECT g.OrganizationId FROM @Orgs AS g);

        IF @EventOrgId IS NOT NULL
        BEGIN
            SELECT @Kind = ISNULL(fs.IsEventSurvey, 0) FROM Donor.EventFundRaisingStatus AS fs WHERE fs.OrgId = @EventOrgId AND fs.EventId = @EventId;
            SELECT @DefaultOn = ISNULL(r.Isdefault, 0), @EventOn = ISNULL(r.Isevent, 0)
            FROM Survey.SurveySetting AS r
            WHERE r.OrgId = @EventOrgId AND ISNULL(r.Isdeleted, 0) = 0;

            IF ISNULL(@Kind, 0) = 1 AND ISNULL(@EventOn, 1) = 1
                SELECT TOP (1) @Offered = s.SurveyId
                FROM Survey.SurveyDetails AS s
                WHERE s.EventId = @EventId AND s.OrgId = @EventOrgId AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL
                ORDER BY s.SurveyId;
            ELSE IF ISNULL(@Kind, 0) <> 1 AND ISNULL(@DefaultOn, 1) = 1
                SELECT TOP (1) @Offered = s.SurveyId
                FROM Survey.SurveyDetails AS s
                WHERE s.IsDefault = 1 AND s.IsDeleted = 0 AND s.EMSEventId IS NULL
                ORDER BY s.SurveyId;

            IF @Offered IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q WHERE q.SurveyId = @Offered AND ISNULL(q.IsDeleted, 0) = 0)
                SET @Offered = NULL;
        END
    END

    IF @ActionId = 1        -- the survey offered for an event
    BEGIN
        IF @Offered IS NOT NULL
           AND EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q
                       INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
                       WHERE q.SurveyId = @Offered AND a.DonorId = @UserId AND a.EventId = @EventId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL)
            SET @Offered = NULL;

        SELECT @EventId AS EventId WHERE @EventOrgId IS NOT NULL;

        SELECT s.SurveyId, s.SurveyTitle, @EventId AS EventId, e.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage
        FROM Survey.SurveyDetails AS s
        INNER JOIN Donor.Event AS e ON e.EventId = @EventId
        WHERE s.SurveyId = @Offered;

        SELECT q.QuestionId, ISNULL(q.Question, '') AS QuestionText, ISNULL(TRY_CAST(q.QuestionType AS int), 1) AS QuestionType, CAST(0 AS bit) AS IsRemoved
        FROM Survey.QuestionDetails AS q
        WHERE q.SurveyId = @Offered AND ISNULL(q.IsDeleted, 0) = 0
        ORDER BY q.SortOrder, q.QuestionId;

        SELECT o.OptionId, o.QuestionId, o.OptionText
        FROM Donor.SurveyOption AS o
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = o.QuestionId
        WHERE q.SurveyId = @Offered AND ISNULL(q.IsDeleted, 0) = 0
        ORDER BY o.QuestionId, o.SortOrder;
    END
    ELSE IF @ActionId = 2   -- save the answers
    BEGIN
        DECLARE @Given TABLE (QuestionId int NOT NULL PRIMARY KEY, QuestionType int NOT NULL, TextCount int NOT NULL, OptionCount int NOT NULL,
                              AnswerText nvarchar(100) NULL);
        DECLARE @Saved TABLE (AnswerId int NOT NULL, QuestionId int NOT NULL PRIMARY KEY);

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @SurveyId = @Offered
                SET @Allowed = @Offered;
            ELSE
                SELECT @Allowed = s.SurveyId
                FROM Survey.SurveyDetails AS s
                INNER JOIN Donor.Event AS e ON e.EventId = s.EventId AND e.OrgId = s.OrgId
                WHERE s.SurveyId = @SurveyId AND s.EventId = @EventId AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL
                  AND e.IsDeleted = 0 AND e.IsFundRaising = 1
                  AND EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails AS d WHERE d.SurveyId = s.SurveyId AND d.DonorId = @UserId AND ISNULL(d.IsDeleted, 0) = 0);

            INSERT INTO @Given (QuestionId, QuestionType, TextCount, OptionCount, AnswerText)
            SELECT a.QuestionId, ISNULL(TRY_CAST(q.QuestionType AS int), 1),
                   SUM(CASE WHEN NULLIF(LTRIM(RTRIM(a.AnswerText)), '') IS NOT NULL THEN 1 ELSE 0 END),
                   SUM(CASE WHEN a.OptionId IS NOT NULL THEN 1 ELSE 0 END),
                   MAX(NULLIF(LTRIM(RTRIM(a.AnswerText)), ''))
            FROM @Answers AS a
            INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = a.QuestionId AND q.SurveyId = @Allowed AND ISNULL(q.IsDeleted, 0) = 0
            GROUP BY a.QuestionId, q.QuestionType;

            IF @Allowed IS NULL
               OR NOT EXISTS (SELECT 1 FROM @Answers)
               OR (SELECT COUNT(DISTINCT a.QuestionId) FROM @Answers AS a) <> (SELECT COUNT(*) FROM @Given)
               OR EXISTS (SELECT 1 FROM @Answers AS a WHERE a.OptionId IS NOT NULL
                            AND NOT EXISTS (SELECT 1 FROM Donor.SurveyOption AS o WHERE o.OptionId = a.OptionId AND o.QuestionId = a.QuestionId))
                SET @Outcome = 2;
            ELSE IF EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q
                            INNER JOIN Survey.DonorAnsweredDetails AS a WITH (UPDLOCK, HOLDLOCK) ON a.QuestionId = q.QuestionId
                            WHERE q.SurveyId = @Allowed AND a.DonorId = @UserId AND a.EventId = @EventId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL)
                SET @Outcome = 7;
            ELSE IF EXISTS (SELECT 1 FROM @Given AS g WHERE g.QuestionType = 2 AND g.OptionCount > 1)
                SET @Outcome = 9;
            ELSE IF EXISTS (SELECT 1 FROM @Given AS g
                            WHERE (g.QuestionType = 1 AND (g.TextCount <> 1 OR g.OptionCount > 0))
                               OR (g.QuestionType IN (2, 3) AND (g.TextCount > 0 OR g.OptionCount = 0)))
                SET @Outcome = 8;
            ELSE
            BEGIN
                INSERT INTO Survey.DonorAnsweredDetails (QuestionId, DonorId, Answer, IsDeleted, EventId, EMSEventId, ParticipantId)
                OUTPUT inserted.AnswerId, inserted.QuestionId INTO @Saved (AnswerId, QuestionId)
                SELECT g.QuestionId, @UserId, CASE WHEN g.QuestionType = 1 THEN g.AnswerText ELSE '' END, 0, @EventId, NULL, NULL
                FROM @Given AS g;

                INSERT INTO Donor.SurveyAnswerOption (AnswerId, OptionId)
                SELECT DISTINCT v.AnswerId, a.OptionId
                FROM @Answers AS a
                INNER JOIN @Saved AS v ON v.QuestionId = a.QuestionId
                WHERE a.OptionId IS NOT NULL;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- my answered surveys (paged)
    BEGIN
        CREATE TABLE #Mine (SurveyId int NOT NULL, EventId int NOT NULL, SurveyTitle varchar(100) NOT NULL, EventName nvarchar(50) NULL,
                            PRIMARY KEY (SurveyId, EventId));

        INSERT INTO #Mine (SurveyId, EventId, SurveyTitle, EventName)
        SELECT DISTINCT s.SurveyId, ISNULL(a.EventId, 0), s.SurveyTitle, e.EventName
        FROM Survey.DonorAnsweredDetails AS a
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = a.QuestionId
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = q.SurveyId
        LEFT JOIN Donor.Event AS e ON e.EventId = a.EventId
        WHERE a.DonorId = @UserId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL
          AND s.IsDeleted = 0 AND s.EMSEventId IS NULL
          AND (@Search IS NULL OR s.SurveyTitle LIKE @Search + '%')
        OPTION (RECOMPILE);

        SELECT x.SurveyId, x.SurveyTitle, x.EventId, x.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage
        FROM #Mine AS x
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = x.SurveyId
        ORDER BY CASE WHEN @SortBy = 'title' AND @SortDescending = 0 THEN x.SurveyTitle END ASC,
                 CASE WHEN @SortBy = 'title' AND @SortDescending = 1 THEN x.SurveyTitle END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'title' AND @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'title' AND @SortDescending = 1 THEN x.EventName END DESC,
                 x.SurveyId, x.EventId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Mine;
    END
    ELSE IF @ActionId = 4   -- my answers of one survey and event (read only)
    BEGIN
        DECLARE @Mine TABLE (AnswerId int NOT NULL PRIMARY KEY, QuestionId int NOT NULL, Answer nvarchar(100) NOT NULL);

        INSERT INTO @Mine (AnswerId, QuestionId, Answer)
        SELECT a.AnswerId, a.QuestionId, a.Answer
        FROM Survey.DonorAnsweredDetails AS a
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = a.QuestionId
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = q.SurveyId
        WHERE a.DonorId = @UserId AND a.EventId = @EventId AND q.SurveyId = @SurveyId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL
          AND s.IsDeleted = 0 AND s.EMSEventId IS NULL;

        SELECT s.SurveyId, s.SurveyTitle, @EventId AS EventId, e.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage
        FROM Survey.SurveyDetails AS s
        LEFT JOIN Donor.Event AS e ON e.EventId = @EventId
        WHERE s.SurveyId = @SurveyId AND EXISTS (SELECT 1 FROM @Mine);

        SELECT q.QuestionId, ISNULL(q.Question, '') AS QuestionText, ISNULL(TRY_CAST(q.QuestionType AS int), 1) AS QuestionType,
               CAST(ISNULL(q.IsDeleted, 0) AS bit) AS IsRemoved
        FROM Survey.QuestionDetails AS q
        WHERE q.SurveyId = @SurveyId AND EXISTS (SELECT 1 FROM @Mine)
          AND (ISNULL(q.IsDeleted, 0) = 0 OR q.QuestionId IN (SELECT m.QuestionId FROM @Mine AS m))
        ORDER BY q.SortOrder, q.QuestionId;

        SELECT o.OptionId, o.QuestionId, o.OptionText
        FROM Donor.SurveyOption AS o
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = o.QuestionId
        WHERE q.SurveyId = @SurveyId AND EXISTS (SELECT 1 FROM @Mine)
          AND (ISNULL(q.IsDeleted, 0) = 0 OR q.QuestionId IN (SELECT m.QuestionId FROM @Mine AS m))
        ORDER BY o.QuestionId, o.SortOrder;

        SELECT m.QuestionId, CASE WHEN x.OptionId IS NULL THEN NULLIF(m.Answer, '') END AS AnswerText, x.OptionId
        FROM @Mine AS m
        LEFT JOIN Donor.SurveyAnswerOption AS x ON x.AnswerId = m.AnswerId
        ORDER BY m.QuestionId, x.OptionId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_SurveyReport_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @SurveyId       int           = NULL,
    @EventId        int           = NULL,
    @QuestionId     int           = NULL,
    @OptionId       int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Role int = ISNULL(@RoleId, 0), @DefaultId int, @Found int, @IsDefault bit, @ScopeOrg int;

    SELECT TOP (1) @DefaultId = s.SurveyId
    FROM Survey.SurveyDetails AS s
    WHERE s.IsDefault = 1 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL
    ORDER BY s.SurveyId;

    IF @ActionId = 1        -- survey picker
    BEGIN
        SELECT x.SurveyId, x.SurveyTitle, x.IsDefault
        FROM
        (
            SELECT s.SurveyId, s.SurveyTitle, CAST(0 AS bit) AS IsDefault
            FROM Survey.SurveyDetails AS s
            WHERE @Role = 2 AND @OrgId > 0 AND s.OrgId = @OrgId AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL
            UNION ALL
            SELECT s.SurveyId, s.SurveyTitle, CAST(1 AS bit)
            FROM Survey.SurveyDetails AS s
            WHERE s.SurveyId = @DefaultId
              AND (@Role = 1
                   OR (@Role = 2 AND @OrgId > 0
                       AND EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q
                                   INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
                                   INNER JOIN Donor.Event AS e ON e.EventId = a.EventId
                                   WHERE q.SurveyId = @DefaultId AND e.OrgId = @OrgId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL)))
        ) AS x
        ORDER BY x.IsDefault, x.SurveyTitle, x.SurveyId;
        RETURN;
    END

    IF @ActionId NOT IN (2, 3, 4)
        THROW 50001, 'Unknown ActionId.', 1;

    SELECT @Found = s.SurveyId, @IsDefault = ISNULL(s.IsDefault, 0)
    FROM Survey.SurveyDetails AS s
    WHERE s.SurveyId = @SurveyId AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL
      AND ((@Role = 2 AND ((ISNULL(s.IsDefault, 0) = 0 AND s.OrgId = @OrgId AND @OrgId > 0) OR s.SurveyId = @DefaultId))
           OR (@Role = 1 AND s.SurveyId = @DefaultId));

    SET @ScopeOrg = CASE WHEN @Role = 2 AND @IsDefault = 1 THEN @OrgId END;

    -- every answer in scope (any event), then the answers of the chosen event
    CREATE TABLE #All (AnswerId int NOT NULL PRIMARY KEY, QuestionId int NOT NULL, DonorId int NOT NULL, EventId int NOT NULL, Answer nvarchar(100) NOT NULL);

    INSERT INTO #All (AnswerId, QuestionId, DonorId, EventId, Answer)
    SELECT a.AnswerId, a.QuestionId, a.DonorId, ISNULL(a.EventId, 0), a.Answer
    FROM Survey.QuestionDetails AS q
    INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
    LEFT JOIN Donor.Event AS e ON e.EventId = a.EventId
    WHERE q.SurveyId = @Found AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL
      AND (@ScopeOrg IS NULL OR e.OrgId = @ScopeOrg);

    CREATE TABLE #Ans (AnswerId int NOT NULL PRIMARY KEY, QuestionId int NOT NULL, DonorId int NOT NULL, EventId int NOT NULL, Answer nvarchar(100) NOT NULL);

    INSERT INTO #Ans (AnswerId, QuestionId, DonorId, EventId, Answer)
    SELECT x.AnswerId, x.QuestionId, x.DonorId, x.EventId, x.Answer FROM #All AS x WHERE @EventId IS NULL OR x.EventId = @EventId;

    IF @ActionId IN (2, 4)  -- the summary: header, events, questions, options
    BEGIN
        CREATE TABLE #Questions (QuestionId int NOT NULL PRIMARY KEY, AnsweredCount int NOT NULL);

        INSERT INTO #Questions (QuestionId, AnsweredCount)
        SELECT q.QuestionId, ISNULL(c.AnsweredCount, 0)
        FROM Survey.QuestionDetails AS q
        OUTER APPLY (SELECT COUNT(*) AS AnsweredCount FROM (SELECT DISTINCT n.DonorId, n.EventId FROM #Ans AS n WHERE n.QuestionId = q.QuestionId) AS r) AS c
        WHERE q.SurveyId = @Found
          AND (ISNULL(q.IsDeleted, 0) = 0 OR EXISTS (SELECT 1 FROM #All AS x WHERE x.QuestionId = q.QuestionId))
          AND (@ActionId = 4 OR @QuestionId IS NULL OR q.QuestionId = @QuestionId);

        SELECT s.SurveyId, s.SurveyTitle FROM Survey.SurveyDetails AS s WHERE s.SurveyId = @Found;

        SELECT e.EventId, e.EventName
        FROM (SELECT DISTINCT x.EventId FROM #All AS x) AS d
        INNER JOIN Donor.Event AS e ON e.EventId = d.EventId
        ORDER BY e.EventName, e.EventId;

        SELECT q.QuestionId, ISNULL(q.Question, '') AS QuestionText, ISNULL(TRY_CAST(q.QuestionType AS int), 1) AS QuestionType,
               CAST(ISNULL(q.IsDeleted, 0) AS bit) AS IsRemoved, t.AnsweredCount
        FROM #Questions AS t
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = t.QuestionId
        ORDER BY CASE WHEN ISNULL(q.IsDeleted, 0) = 0 THEN 0 ELSE 1 END, q.SortOrder, q.QuestionId;

        SELECT o.OptionId, o.QuestionId, o.OptionText, ISNULL(c.AnsweredCount, 0) AS AnsweredCount,
               CAST(CASE WHEN t.AnsweredCount = 0 THEN 0 ELSE ROUND(ISNULL(c.AnsweredCount, 0) * 100.0 / t.AnsweredCount, 2) END AS decimal(5, 2)) AS Percentage
        FROM #Questions AS t
        INNER JOIN Donor.SurveyOption AS o ON o.QuestionId = t.QuestionId
        OUTER APPLY (SELECT COUNT(*) AS AnsweredCount
                     FROM (SELECT DISTINCT n.DonorId, n.EventId
                           FROM #Ans AS n
                           INNER JOIN Donor.SurveyAnswerOption AS x ON x.AnswerId = n.AnswerId
                           WHERE x.OptionId = o.OptionId) AS r) AS c
        ORDER BY o.QuestionId, o.SortOrder;
    END

    IF @ActionId IN (3, 4)  -- the respondents and their answers
    BEGIN
        CREATE TABLE #Resp (RowNo int IDENTITY(1, 1) NOT NULL, DonorId int NOT NULL, EventId int NOT NULL, DonorName varchar(110) NOT NULL,
                            EventName nvarchar(50) NULL, PRIMARY KEY (DonorId, EventId));
        CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, DonorId int NOT NULL, EventId int NOT NULL);

        INSERT INTO #Resp (DonorId, EventId, DonorName, EventName)
        SELECT d.DonorId, d.EventId, ISNULL(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), ''), e.EventName
        FROM (SELECT DISTINCT n.DonorId, n.EventId
              FROM #Ans AS n
              WHERE (@ActionId = 4 OR @QuestionId IS NULL OR n.QuestionId = @QuestionId)
                AND (@ActionId = 4 OR @OptionId IS NULL
                     OR EXISTS (SELECT 1 FROM Donor.SurveyAnswerOption AS x WHERE x.AnswerId = n.AnswerId AND x.OptionId = @OptionId))) AS d
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = d.DonorId
        LEFT JOIN Donor.Event AS e ON e.EventId = d.EventId
        WHERE @ActionId = 4 OR @Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%';

        IF @ActionId = 3
            SELECT @Found AS SurveyId WHERE @Found IS NOT NULL;

        IF @ActionId = 3
            INSERT INTO #Page (DonorId, EventId)
            SELECT r.DonorId, r.EventId
            FROM #Resp AS r
            ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN r.EventName END ASC,
                     CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN r.EventName END DESC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'event' AND @SortDescending = 0 THEN r.DonorName END ASC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'event' AND @SortDescending = 1 THEN r.DonorName END DESC,
                     r.DonorId, r.EventId
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE
            INSERT INTO #Page (DonorId, EventId)
            SELECT TOP (10000) r.DonorId, r.EventId FROM #Resp AS r ORDER BY r.DonorName, r.DonorId, r.EventId;

        SELECT r.DonorId, r.DonorName, r.EventId, r.EventName
        FROM #Page AS p
        INNER JOIN #Resp AS r ON r.DonorId = p.DonorId AND r.EventId = p.EventId
        ORDER BY p.RowNo;

        IF @ActionId = 3
            SELECT COUNT(1) AS TotalCount FROM #Resp;

        SELECT n.DonorId, n.EventId, n.QuestionId, CASE WHEN x.OptionId IS NULL THEN NULLIF(n.Answer, '') END AS AnswerText, x.OptionId
        FROM #Page AS p
        INNER JOIN #Ans AS n ON n.DonorId = p.DonorId AND n.EventId = p.EventId
        LEFT JOIN Donor.SurveyAnswerOption AS x ON x.AnswerId = n.AnswerId
        ORDER BY p.RowNo, n.QuestionId, x.OptionId;
    END
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_SurveyShare_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @SurveyId       int           = NULL,
    @Donors         Donor.IdList READONLY,
    @Groups         Donor.IdList READONLY,
    @Recipients     Donor.SurveyShareRecipientList READONLY,
    @TokenHash      char(64)      = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @Found int, @Hash binary(32), @LinkId int, @LinkSurvey int, @LinkDonor int, @LinkOrg int, @Count int = 0;
    DECLARE @Members TABLE (DonorId int NOT NULL PRIMARY KEY);

    -- the survey of 1 to 4: a live event survey of the Admin's organisation
    IF @ActionId IN (1, 2, 3, 4)
    BEGIN
        SELECT @Found = s.SurveyId
        FROM Survey.SurveyDetails AS s
        WHERE s.SurveyId = @SurveyId AND ISNULL(@RoleId, 0) = 2 AND @OrgId > 0 AND s.OrgId = @OrgId
          AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL;

        -- the eligible donors: accepted, not-deleted Donor members with an active account
        IF @Found IS NOT NULL
            INSERT INTO @Members (DonorId)
            SELECT m.UserId
            FROM Donor.fn_OrganizationMember(@OrgId) AS m
            WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.Isaccepted = 1 AND m.RoleId = 3;
    END

    IF @ActionId = 1        -- donor picker
    BEGIN
        CREATE TABLE #Donors (DonorId int NOT NULL PRIMARY KEY, DonorName varchar(110) NOT NULL);

        INSERT INTO #Donors (DonorId, DonorName)
        SELECT u.UserId, ISNULL(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), '')
        FROM @Members AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.DonorId
        WHERE NOT EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails AS d WHERE d.SurveyId = @Found AND d.DonorId = m.DonorId AND ISNULL(d.IsDeleted, 0) = 0)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%' OR u.Email LIKE @Search + '%');

        SELECT x.DonorId, x.DonorName
        FROM #Donors AS x
        ORDER BY CASE WHEN @SortDescending = 0 THEN x.DonorName END ASC,
                 CASE WHEN @SortDescending = 1 THEN x.DonorName END DESC,
                 x.DonorId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Donors;
    END
    ELSE IF @ActionId = 2   -- group picker
    BEGIN
        CREATE TABLE #Groups (GroupId int NOT NULL PRIMARY KEY, GroupName nvarchar(100) NOT NULL, IsFamilyGroup bit NOT NULL);

        INSERT INTO #Groups (GroupId, GroupName, IsFamilyGroup)
        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit)
        FROM Donor.GroupsDetails AS g
        WHERE @Found IS NOT NULL AND g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND NOT EXISTS (SELECT 1 FROM Survey.GroupSurveySharedDetails AS s WHERE s.SurveyId = @Found AND s.GroupId = g.GroupId AND ISNULL(s.IsDeleted, 0) = 0)
          AND (@Search IS NULL OR g.GroupName LIKE @Search + '%');

        SELECT x.GroupId, x.GroupName, x.IsFamilyGroup
        FROM #Groups AS x
        ORDER BY CASE WHEN @SortDescending = 0 THEN x.GroupName END ASC,
                 CASE WHEN @SortDescending = 1 THEN x.GroupName END DESC,
                 x.GroupId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Groups;
    END
    ELSE IF @ActionId IN (3, 4)
    BEGIN
        DECLARE @Chosen TABLE (GroupId int NOT NULL PRIMARY KEY);

        INSERT INTO @Chosen (GroupId)
        SELECT DISTINCT g.GroupId
        FROM @Groups AS c
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = c.Id
        WHERE @Found IS NOT NULL AND g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL);

        IF @Found IS NULL
           OR EXISTS (SELECT 1 FROM @Donors AS d WHERE NOT EXISTS (SELECT 1 FROM @Members AS m WHERE m.DonorId = d.Id))
           OR (SELECT COUNT(*) FROM @Chosen) <> (SELECT COUNT(DISTINCT c.Id) FROM @Groups AS c)
           OR (@ActionId = 4 AND EXISTS (SELECT 1 FROM @Recipients AS r WHERE NOT EXISTS (SELECT 1 FROM @Members AS m WHERE m.DonorId = r.DonorId)))
            SET @Outcome = 2;

        IF @ActionId = 3    -- resolve the recipients
        BEGIN
            SELECT @Outcome AS Outcome;

            SELECT x.DonorId
            FROM
            (
                SELECT d.Id AS DonorId FROM @Donors AS d
                UNION
                SELECT gm.DonorId
                FROM @Chosen AS c
                INNER JOIN Donor.DonorGroupMembers AS gm ON gm.GroupId = c.GroupId
                WHERE gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND ISNULL(gm.Issubscribed, 1) = 1
            ) AS x
            INNER JOIN @Members AS m ON m.DonorId = x.DonorId
            WHERE @Outcome = 1
              AND NOT EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails AS s WHERE s.SurveyId = @Found AND s.DonorId = x.DonorId AND ISNULL(s.IsDeleted, 0) = 0)
            ORDER BY x.DonorId;
        END
        ELSE                -- share
        BEGIN
            DECLARE @New TABLE (DonorId int NOT NULL PRIMARY KEY, TokenHash char(64) NOT NULL);

            BEGIN TRY
                BEGIN TRANSACTION;

                IF @Outcome = 1
                BEGIN
                    INSERT INTO @New (DonorId, TokenHash)
                    SELECT r.DonorId, r.TokenHash
                    FROM @Recipients AS r
                    WHERE NOT EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.SurveyId = @Found AND s.DonorId = r.DonorId);

                    INSERT INTO Survey.DonorSurveySharedDetails (SurveyId, DonorId, IsRead, IsDeleted)
                    SELECT @Found, n.DonorId, 0, 0 FROM @New AS n;

                    INSERT INTO Donor.SurveyShareLink (TokenHash, SurveyId, OrgId, DonorId, SharedBy, CreatedOn)
                    SELECT CONVERT(binary(32), n.TokenHash, 2), @Found, @OrgId, n.DonorId, @UserId, SYSDATETIME() FROM @New AS n;

                    SET @Count = (SELECT COUNT(*) FROM @New);

                    INSERT INTO Survey.GroupSurveySharedDetails (SurveyId, GroupId, IsDeleted)
                    SELECT @Found, c.GroupId, 0
                    FROM @Chosen AS c
                    WHERE NOT EXISTS (SELECT 1 FROM Survey.GroupSurveySharedDetails AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.SurveyId = @Found AND s.GroupId = c.GroupId);
                END

                COMMIT TRANSACTION;
                SELECT @Outcome AS Outcome, @Count AS RecipientCount;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                THROW;
            END CATCH
        END
    END
    ELSE IF @ActionId IN (5, 6)
    BEGIN
        SET @Hash = CONVERT(binary(32), @TokenHash, 2);

        -- a valid link: the survey live, its event not deleted, the share row not deleted
        SELECT @LinkId = l.ShareLinkId, @LinkSurvey = l.SurveyId, @LinkDonor = l.DonorId, @LinkOrg = l.OrgId
        FROM Donor.SurveyShareLink AS l
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = l.SurveyId AND s.OrgId = l.OrgId
        INNER JOIN Donor.Event AS e ON e.EventId = s.EventId AND e.OrgId = s.OrgId
        INNER JOIN Survey.DonorSurveySharedDetails AS d ON d.SurveyId = l.SurveyId AND d.DonorId = l.DonorId
        WHERE l.TokenHash = @Hash AND s.IsDeleted = 0 AND s.EMSEventId IS NULL AND e.IsDeleted = 0 AND ISNULL(d.IsDeleted, 0) = 0;

        IF @ActionId = 5    -- resolve (anonymous): the two names only
            SELECT s.SurveyTitle, ISNULL(o.OrganizationName, '') AS OrganizationName
            FROM Survey.SurveyDetails AS s
            LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = s.OrgId
            WHERE s.SurveyId = @LinkSurvey AND @LinkId IS NOT NULL;
        ELSE                -- open (the recipient only)
        BEGIN
            IF @LinkId IS NOT NULL AND @LinkDonor = @UserId
                UPDATE Survey.DonorSurveySharedDetails SET IsRead = 1 WHERE SurveyId = @LinkSurvey AND DonorId = @UserId;

            SELECT s.SurveyId, s.EventId
            FROM Survey.SurveyDetails AS s
            WHERE s.SurveyId = @LinkSurvey AND @LinkId IS NOT NULL AND @LinkDonor = @UserId;
        END
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
