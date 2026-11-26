-- Donor.usp_Group_Manage (text of 012) version 2: the Created Groups and Referred Groups grids (ActionId 5 and 6) are searched on every column they show, not only the start of the group name
-- (owner request, same approach as ../2.Script/168). @Search now matches, anywhere in the text and in any case, the Group Name, Group Type (Family Group / Friends Group), Purpose, Active Members
-- (the count the grid shows), Created Date (MM/DD/YYYY) and, for the Referred Groups list (ActionId 6), Invited By (Last, First) and Status (Invited / Joined).
-- The wildcards of the typed text are escaped. The filter stays in the one place that fills @Rows, so the page and the TotalCount (the count of @Rows) still use the same predicate.
-- Nothing else changes: same parameters, result sets, sorting, paging and every other ActionId as in 012. (The group list of the Donors area, usp_Donor_Manage ActionId 9, is in 051.)
-- Cost: contains-match is not SARGable; the caller's own memberships (DonorGroupMembers.DonorId) are read first, so the scan is bounded by the groups of one donor. Check the plan on realistic volume.
-- Depends on: 012_Donor_Group.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Group_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @GroupId        int           = NULL,
    @GroupName      varchar(100)  = NULL,
    @Purpose        varchar(1000) = NULL,
    @IsFamilyGroup  bit           = 0,
    @MemberId       int           = NULL,
    @InvitationId   int           = NULL,
    @Accept         bit           = NULL,
    @Members        Donor.GroupMemberList READONLY,
    @MemberUpdates  Donor.GroupMemberUpdateList READONLY,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         varchar(100)  = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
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
        LEFT JOIN dbo.UserDetails AS iv ON iv.UserId = gm.InvitedBy AND @ActionId = 6
        WHERE gm.DonorId = @UserId AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
          AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND (@Pattern IS NULL OR g.GroupName LIKE @Pattern
               OR CASE WHEN ISNULL(g.IsFamilyGroup, 0) = 1 THEN N'Family Group' ELSE N'Friends Group' END LIKE @Pattern OR g.Purpose LIKE @Pattern
               OR CAST((SELECT COUNT(*) FROM Donor.DonorGroupMembers AS c WHERE c.GroupId = g.GroupId AND c.StatusId = 2 AND c.DonorId > 0 AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL)) AS nvarchar(10)) LIKE @Pattern
               OR CONVERT(nvarchar(10), g.CreatedDate, 101) LIKE @Pattern
               OR (@ActionId = 6 AND (CASE WHEN iv.UserId IS NULL THEN N'' ELSE CONCAT(ISNULL(iv.LastName, N''), N', ', iv.FirstName) END LIKE @Pattern
                                      OR CASE WHEN gm.StatusId = 1 THEN N'Invited' ELSE N'Joined' END LIKE @Pattern)))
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
