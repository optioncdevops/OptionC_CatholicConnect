-- Event: the search box of the Speakers, Sponsors, Tickets, Discounts and Invitations grids matches every column the grid shows, anywhere in the text and in any case (script 168 is the model).
-- Speaker ActionId 5 (first name, last name, full name, email, job title, organization) and 6 (existing users: name, email); Sponsor ActionId 5 (name, type of sponsorship, type of donation, the amount as "1,250.00" or "1250.00",
-- or "count x item"); Ticket ActionId 5 (ticket type, quantity or Unlimited, tickets sold, price or Free, sales start and end in the event time zone, per order "1 - 10", ticket code); Discount ActionId 5 (code, offer type,
-- ticket, value as shown, ticket numbers, valid "MM/DD/YYYY - MM/DD/YYYY"); Invitation ActionId 3 (email, subject, Sent / Not Sent, invited on, sent on; the two UTC audit dates are matched as stored in UTC, the grid shows them in the browser time zone).
-- The currency code the grid appends to an amount is not searched. The wildcards of the typed text are escaped. The page and the total count use the same predicate (the Tickets count reads the sold count of the page).
-- Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in scripts 108_Event_Content_LegacyED.sql, 133_Event_ListSummary_TicketsSold_LegacyED.sql, 111_Event_Orders_LegacyED.sql, 110_Event_Ticketing_LegacyED.sql.
-- Cost: a contains-match cannot use an index seek. Every list is bounded by one event (EventId) first: speakers, sponsors, discounts and tickets (at most 50) are tens of rows, invitation recipients can be thousands.
-- Depends on: 530_Event_SearchAllColumns_SupportDataRoleUser.sql (Event.fn_SearchDateText). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Event.usp_Speaker_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @EventId        int           = NULL,
    @Id             int           = NULL,
    @SpeakerUserId  int           = NULL,
    @FirstName      nvarchar(100) = NULL,
    @LastName       nvarchar(100) = NULL,
    @Email          nvarchar(255) = NULL,
    @JobTitle       nvarchar(250) = NULL,
    @Organization   nvarchar(100) = NULL,
    @Profile        nvarchar(500) = NULL,
    @FileName       nvarchar(255) = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Previous nvarchar(255), @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @FirstName = LTRIM(RTRIM(@FirstName));
    SET @LastName = LTRIM(RTRIM(@LastName));
    SET @Email = LTRIM(RTRIM(@Email));
    SET @JobTitle = NULLIF(LTRIM(RTRIM(@JobTitle)), N'');
    SET @Organization = NULLIF(LTRIM(RTRIM(@Organization)), N'');
    SET @Profile = NULLIF(LTRIM(RTRIM(@Profile)), N'');

    -- The write guard of ActionIds 1, 2, 3 and 7: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3, 7)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND SpeakersEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            IF @SpeakerUserId IS NOT NULL
            BEGIN
                SELECT @FirstName = u.FirstName, @LastName = ISNULL(u.LastName, N''), @Email = u.Email
                FROM dbo.UserDetails AS u
                WHERE u.UserId = @SpeakerUserId AND u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL);

                IF @@ROWCOUNT = 0
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                    RETURN;
                END
            END

            IF EXISTS (SELECT 1 FROM Event.Speaker WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND IsDeleted = 0 AND Email = @Email)
               OR (@SpeakerUserId IS NOT NULL AND EXISTS (SELECT 1 FROM Event.Speaker WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND IsDeleted = 0 AND UserId = @SpeakerUserId))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            INSERT INTO Event.Speaker (EventId, UserId, FirstName, LastName, Email, JobTitle, Organization, Profile, CreatedBy)
            VALUES (@EventId, @SpeakerUserId, @FirstName, @LastName, @Email, @JobTitle, @Organization, @Profile, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.Speaker WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            IF @SpeakerUserId IS NOT NULL
            BEGIN
                SELECT @FirstName = u.FirstName, @LastName = ISNULL(u.LastName, N''), @Email = u.Email
                FROM dbo.UserDetails AS u
                WHERE u.UserId = @SpeakerUserId AND u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL);

                IF @@ROWCOUNT = 0
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                    RETURN;
                END
            END

            IF EXISTS (SELECT 1 FROM Event.Speaker WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND IsDeleted = 0 AND Email = @Email AND Id <> @Id)
               OR (@SpeakerUserId IS NOT NULL AND EXISTS (SELECT 1 FROM Event.Speaker WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND IsDeleted = 0 AND UserId = @SpeakerUserId AND Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            UPDATE Event.Speaker
            SET UserId = @SpeakerUserId, FirstName = @FirstName, LastName = @LastName, Email = @Email, JobTitle = @JobTitle, Organization = @Organization, Profile = @Profile,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            UPDATE Event.Speaker SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT s.Id, s.UserId, CAST(CASE WHEN s.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsExistingUser, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization,
               s.Profile, s.LogoFileName
        FROM Event.Speaker AS s
        WHERE s.Id = @Id AND s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1;
    END
    ELSE IF @ActionId = 5   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.SpeakersEnabled, 1) AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        -- One statement per sort and direction, so each reads one index in its order (no sort operator); an unknown sort falls back to the name. The e-mail is unique among
        -- the live speakers of an event (UX_Speaker_EventId_Email), so it is its own tie-breaker and the e-mail sort reads that index in order.
        IF @SortBy = N'email' AND @SortDescending = 1
            SELECT s.Id, s.UserId, CAST(CASE WHEN s.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsExistingUser, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization, s.Profile, s.LogoFileName
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.FirstName LIKE @SearchPattern OR s.LastName LIKE @SearchPattern OR LTRIM(RTRIM(s.FirstName + N' ' + ISNULL(s.LastName, N''))) LIKE @SearchPattern OR s.Email LIKE @SearchPattern OR s.JobTitle LIKE @SearchPattern OR s.Organization LIKE @SearchPattern)
            ORDER BY s.Email DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'email'
            SELECT s.Id, s.UserId, CAST(CASE WHEN s.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsExistingUser, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization, s.Profile, s.LogoFileName
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.FirstName LIKE @SearchPattern OR s.LastName LIKE @SearchPattern OR LTRIM(RTRIM(s.FirstName + N' ' + ISNULL(s.LastName, N''))) LIKE @SearchPattern OR s.Email LIKE @SearchPattern OR s.JobTitle LIKE @SearchPattern OR s.Organization LIKE @SearchPattern)
            ORDER BY s.Email ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortDescending = 1
            SELECT s.Id, s.UserId, CAST(CASE WHEN s.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsExistingUser, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization, s.Profile, s.LogoFileName
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.FirstName LIKE @SearchPattern OR s.LastName LIKE @SearchPattern OR LTRIM(RTRIM(s.FirstName + N' ' + ISNULL(s.LastName, N''))) LIKE @SearchPattern OR s.Email LIKE @SearchPattern OR s.JobTitle LIKE @SearchPattern OR s.Organization LIKE @SearchPattern)
            ORDER BY s.LastName DESC, s.FirstName DESC, s.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT s.Id, s.UserId, CAST(CASE WHEN s.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsExistingUser, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization, s.Profile, s.LogoFileName
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.FirstName LIKE @SearchPattern OR s.LastName LIKE @SearchPattern OR LTRIM(RTRIM(s.FirstName + N' ' + ISNULL(s.LastName, N''))) LIKE @SearchPattern OR s.Email LIKE @SearchPattern OR s.JobTitle LIKE @SearchPattern OR s.Organization LIKE @SearchPattern)
            ORDER BY s.LastName ASC, s.FirstName ASC, s.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Speaker AS s
        WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.FirstName LIKE @SearchPattern OR s.LastName LIKE @SearchPattern OR LTRIM(RTRIM(s.FirstName + N' ' + ISNULL(s.LastName, N''))) LIKE @SearchPattern OR s.Email LIKE @SearchPattern OR s.JobTitle LIKE @SearchPattern OR s.Organization LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- existing users: active users of the parish, one page, then the total count
    BEGIN
        IF @SortDescending = 0
            SELECT u.UserId AS Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, u.Email,
                   CAST(CASE WHEN @Allowed = 1 AND EXISTS (SELECT 1 FROM Event.Speaker AS s WHERE s.EventId = @EventId AND s.UserId = u.UserId AND s.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS IsSpeaker
            FROM dbo.UserDetails AS u
            WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @SearchPattern OR u.Email LIKE @SearchPattern)
            ORDER BY u.LastName ASC, u.FirstName ASC, u.UserId ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT u.UserId AS Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, u.Email,
                   CAST(CASE WHEN @Allowed = 1 AND EXISTS (SELECT 1 FROM Event.Speaker AS s WHERE s.EventId = @EventId AND s.UserId = u.UserId AND s.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS IsSpeaker
            FROM dbo.UserDetails AS u
            WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @SearchPattern OR u.Email LIKE @SearchPattern)
            ORDER BY u.LastName DESC, u.FirstName DESC, u.UserId DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @SearchPattern OR u.Email LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- set the logo (NULL removes it): returns the previous FileName so the service removes that file
    BEGIN
        BEGIN TRY
            SELECT @Previous = LogoFileName, @NewId = Id FROM Event.Speaker WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            UPDATE Event.Speaker SET LogoFileName = @FileName, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- get the logo FileName (for serving): one result set, one row
    BEGIN
        SET @Previous = (SELECT s.LogoFileName FROM Event.Speaker AS s WHERE s.Id = @Id AND s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1);
        SELECT CAST(CASE WHEN @Previous IS NULL THEN 0 ELSE 1 END AS int) AS Result, @Previous AS FileName;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Sponsor_Manage
    @ActionId        int,
    @ParishId        int            = NULL,
    @UserId          int            = NULL,
    @EventId         int            = NULL,
    @Id              int            = NULL,
    @Name            nvarchar(100)  = NULL,
    @SponsorshipType tinyint        = NULL,
    @DonationType    tinyint        = NULL,
    @Amount          decimal(18, 2) = NULL,
    @ItemName        nvarchar(150)  = NULL,
    @ItemCount       int            = NULL,
    @FileName        nvarchar(255)  = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Previous nvarchar(255), @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @Name = LTRIM(RTRIM(@Name));
    -- Only the fields of the chosen donation type are kept (the check constraint CK_Sponsor_Donation holds the same rule).
    SET @Amount = CASE WHEN @DonationType = 1 THEN @Amount END;
    SET @ItemName = CASE WHEN @DonationType = 2 THEN NULLIF(LTRIM(RTRIM(@ItemName)), N'') END;
    SET @ItemCount = CASE WHEN @DonationType = 2 THEN @ItemCount END;

    -- The write guard of ActionIds 1, 2, 3 and 6: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3, 6)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND SponsorsEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            INSERT INTO Event.Sponsor (EventId, Name, SponsorshipType, DonationType, Amount, ItemName, ItemCount, CreatedBy)
            VALUES (@EventId, @Name, @SponsorshipType, @DonationType, @Amount, @ItemName, @ItemCount, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            UPDATE Event.Sponsor
            SET Name = @Name, SponsorshipType = @SponsorshipType, DonationType = @DonationType, Amount = @Amount, ItemName = @ItemName, ItemCount = @ItemCount,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            UPDATE Event.Sponsor SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT s.Id, s.Name, CAST(s.SponsorshipType AS int) AS SponsorshipType, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
        FROM Event.Sponsor AS s
        WHERE s.Id = @Id AND s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1;
    END
    ELSE IF @ActionId = 5   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.SponsorsEnabled, 1) AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        -- One statement per sort and direction, so each reads one index in its order (no sort operator); an unknown sort falls back to the name.
        IF @SortBy = N'sponsorshipType' AND @SortDescending = 1
            SELECT s.Id, s.Name, CAST(s.SponsorshipType AS int) AS SponsorshipType, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR CASE s.SponsorshipType WHEN 1 THEN N'Title Sponsor' ELSE N'Associate Sponsor' END LIKE @SearchPattern OR CASE s.DonationType WHEN 1 THEN N'Amount' ELSE N'In Kind Gifts' END LIKE @SearchPattern
        OR (s.DonationType = 1 AND CONCAT(CONVERT(varchar(32), CAST(s.Amount AS money), 1), N' ', CAST(CAST(s.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern) OR (s.DonationType = 2 AND CONCAT(CAST(s.ItemCount AS varchar(11)), N' x ', s.ItemName) LIKE @SearchPattern))
            ORDER BY s.SponsorshipType DESC, s.Name DESC, s.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'sponsorshipType'
            SELECT s.Id, s.Name, CAST(s.SponsorshipType AS int) AS SponsorshipType, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR CASE s.SponsorshipType WHEN 1 THEN N'Title Sponsor' ELSE N'Associate Sponsor' END LIKE @SearchPattern OR CASE s.DonationType WHEN 1 THEN N'Amount' ELSE N'In Kind Gifts' END LIKE @SearchPattern
        OR (s.DonationType = 1 AND CONCAT(CONVERT(varchar(32), CAST(s.Amount AS money), 1), N' ', CAST(CAST(s.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern) OR (s.DonationType = 2 AND CONCAT(CAST(s.ItemCount AS varchar(11)), N' x ', s.ItemName) LIKE @SearchPattern))
            ORDER BY s.SponsorshipType ASC, s.Name ASC, s.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortDescending = 1
            SELECT s.Id, s.Name, CAST(s.SponsorshipType AS int) AS SponsorshipType, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR CASE s.SponsorshipType WHEN 1 THEN N'Title Sponsor' ELSE N'Associate Sponsor' END LIKE @SearchPattern OR CASE s.DonationType WHEN 1 THEN N'Amount' ELSE N'In Kind Gifts' END LIKE @SearchPattern
        OR (s.DonationType = 1 AND CONCAT(CONVERT(varchar(32), CAST(s.Amount AS money), 1), N' ', CAST(CAST(s.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern) OR (s.DonationType = 2 AND CONCAT(CAST(s.ItemCount AS varchar(11)), N' x ', s.ItemName) LIKE @SearchPattern))
            ORDER BY s.Name DESC, s.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT s.Id, s.Name, CAST(s.SponsorshipType AS int) AS SponsorshipType, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR CASE s.SponsorshipType WHEN 1 THEN N'Title Sponsor' ELSE N'Associate Sponsor' END LIKE @SearchPattern OR CASE s.DonationType WHEN 1 THEN N'Amount' ELSE N'In Kind Gifts' END LIKE @SearchPattern
        OR (s.DonationType = 1 AND CONCAT(CONVERT(varchar(32), CAST(s.Amount AS money), 1), N' ', CAST(CAST(s.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern) OR (s.DonationType = 2 AND CONCAT(CAST(s.ItemCount AS varchar(11)), N' x ', s.ItemName) LIKE @SearchPattern))
            ORDER BY s.Name ASC, s.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Sponsor AS s
        WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR CASE s.SponsorshipType WHEN 1 THEN N'Title Sponsor' ELSE N'Associate Sponsor' END LIKE @SearchPattern OR CASE s.DonationType WHEN 1 THEN N'Amount' ELSE N'In Kind Gifts' END LIKE @SearchPattern
        OR (s.DonationType = 1 AND CONCAT(CONVERT(varchar(32), CAST(s.Amount AS money), 1), N' ', CAST(CAST(s.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern) OR (s.DonationType = 2 AND CONCAT(CAST(s.ItemCount AS varchar(11)), N' x ', s.ItemName) LIKE @SearchPattern))
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- set the logo (NULL removes it): returns the previous FileName so the service removes that file
    BEGIN
        BEGIN TRY
            SELECT @Previous = LogoFileName, @NewId = Id FROM Event.Sponsor WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            UPDATE Event.Sponsor SET LogoFileName = @FileName, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- get the logo FileName (for serving): one result set, one row
    BEGIN
        SET @Previous = (SELECT s.LogoFileName FROM Event.Sponsor AS s WHERE s.Id = @Id AND s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1);
        SELECT CAST(CASE WHEN @Previous IS NULL THEN 0 ELSE 1 END AS int) AS Result, @Previous AS FileName;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Ticket_Manage
    @ActionId        int,
    @ParishId        int            = NULL,
    @UserId          int            = NULL,
    @EventId         int            = NULL,
    @Id              int            = NULL,
    @TicketTypeId    int            = NULL,
    @IsPaid          bit            = NULL,
    @Price           decimal(18, 2) = NULL,
    @Quantity        int            = NULL,
    @Description     nvarchar(500)  = NULL,
    @SalesStartLocal datetime2(0)   = NULL,
    @SalesEndLocal   datetime2(0)   = NULL,
    @MinPerOrder     smallint       = NULL,
    @MaxPerOrder     smallint       = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Now datetime2(0) = SYSUTCDATETIME(),
            @TimeZoneId nvarchar(50), @EventEndsUtc datetime2(0), @Participants int, @SalesStartUtc datetime2(0), @SalesEndUtc datetime2(0), @OldEndUtc datetime2(0),
            @Barcode varchar(12), @Random varbinary(10) = CRYPT_GEN_RANDOM(10);

    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    -- A free ticket has no price (the check constraint CK_Ticket_Price holds the same rule).
    SET @Price = CASE WHEN @IsPaid = 1 THEN @Price ELSE 0 END;

    -- The write guard of ActionIds 1, 2 and 3: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1, @TimeZoneId = e.TimeZoneId, @EventEndsUtc = e.EndsAtUtc
        FROM dbo.Event AS e WITH (UPDLOCK)
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND RegistrationFormEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END

        SELECT @Participants = d.NumberOfParticipants FROM Event.EventDetail AS d WHERE d.EventId = @EventId;
        IF @ActionId IN (1, 2)
        BEGIN
            SET @SalesStartUtc = CAST(@SalesStartLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            SET @SalesEndUtc = CAST(@SalesEndLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @TicketTypeId AND OrgId = @ParishId AND NodeId = 8)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF @SalesEndUtc <= @Now OR @SalesEndUtc > @EventEndsUtc OR @SalesStartUtc >= @SalesEndUtc
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF (SELECT COUNT(1) FROM (SELECT TOP (50) t.Id FROM Event.Ticket AS t WHERE t.EventId = @EventId AND t.IsDeleted = 0) AS l) >= 50
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Ticket WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND TicketTypeId = @TicketTypeId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @Quantity > 0 AND @Quantity + (SELECT ISNULL(SUM(CAST(t.Quantity AS bigint)), 0) FROM Event.Ticket AS t WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND t.Quantity > 0) > @Participants
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -10 AS Result;
                RETURN;
            END

            -- The ticket code: "TK" and 10 characters of the Crockford base-32 alphabet (no I, L, O, U), one per random byte.
            SELECT @Barcode = 'TK' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(@Random, n.Position, 1) AS int) % 32) + 1, 1), '') WITHIN GROUP (ORDER BY n.Position)
            FROM (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS n (Position);

            INSERT INTO Event.Ticket (EventId, TicketTypeId, IsPaid, Price, Quantity, Description, SalesStartUtc, SalesEndUtc, MinPerOrder, MaxPerOrder, Barcode, CreatedBy)
            VALUES (@EventId, @TicketTypeId, @IsPaid, @Price, @Quantity, @Description, @SalesStartUtc, @SalesEndUtc, @MinPerOrder, @MaxPerOrder, @Barcode, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Ticket_EventId_TicketTypeId%'
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            SELECT @OldEndUtc = t.SalesEndUtc FROM Event.Ticket AS t WITH (UPDLOCK) WHERE t.Id = @Id AND t.EventId = @EventId AND t.IsDeleted = 0;
            IF @OldEndUtc IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @TicketTypeId AND OrgId = @ParishId AND NodeId = 8)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            -- The end must be in the future only when it changes (an open sale keeps its period; a ticket whose sale has ended can still be corrected).
            IF (@SalesEndUtc <> @OldEndUtc AND @SalesEndUtc <= @Now) OR @SalesEndUtc > @EventEndsUtc OR @SalesStartUtc >= @SalesEndUtc
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Ticket WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND TicketTypeId = @TicketTypeId AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @Quantity > 0 AND @Quantity + (SELECT ISNULL(SUM(CAST(t.Quantity AS bigint)), 0) FROM Event.Ticket AS t WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND t.Quantity > 0 AND t.Id <> @Id) > @Participants
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -10 AS Result;
                RETURN;
            END

            UPDATE Event.Ticket
            SET TicketTypeId = @TicketTypeId, IsPaid = @IsPaid, Price = @Price, Quantity = @Quantity, Description = @Description, SalesStartUtc = @SalesStartUtc,
                SalesEndUtc = @SalesEndUtc, MinPerOrder = @MinPerOrder, MaxPerOrder = @MaxPerOrder, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Ticket_EventId_TicketTypeId%'
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft): the ticket and its live discounts
    BEGIN
        BEGIN TRY
            UPDATE Event.Ticket SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            IF @NewId > 0
                UPDATE Event.Discount SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE TicketId = @Id AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT t.Id, t.TicketTypeId, sd.Name, t.IsPaid, t.Price, t.Quantity, t.Description,
               CONVERT(char(10), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS SalesStartDate,
               CONVERT(char(5), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS SalesStartTime,
               CONVERT(char(10), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS SalesEndDate,
               CONVERT(char(5), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS SalesEndTime,
               CAST(t.MinPerOrder AS int) AS MinPerOrder, CAST(t.MaxPerOrder AS int) AS MaxPerOrder, t.Barcode
        FROM Event.Ticket AS t
        INNER JOIN dbo.Event AS e ON e.Id = t.EventId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.Id = @Id AND t.EventId = @EventId AND t.IsDeleted = 0 AND e.OrgId = @ParishId AND e.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.RegistrationFormEnabled, 1) AS bit) AS IsModuleEnabled,
               d.NumberOfParticipants,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EventEndDate,
               CONVERT(char(5), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EventEndTime, e.TimeZoneId
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        LEFT JOIN Event.EventDetail AS d ON d.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT @TimeZoneId = e.TimeZoneId FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        -- An event holds at most 50 live tickets: the page is the matching tickets of one event (the TOP (50) derived table reads them first, by a seek of
        -- UX_Ticket_EventId_TicketTypeId, so the plan never walks the tickets of other events), joined to their type by its primary key and sorted.
        -- The sort column comes from a fixed whitelist (name, price, salesStart); an unknown name falls back to the name; Id is the tie-breaker.
        SELECT t.Id, t.TicketTypeId, sd.Name, t.IsPaid, t.Price, t.Quantity, t.Description,
               CONVERT(char(10), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesStartDate,
               CONVERT(char(5), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesStartTime,
               CONVERT(char(10), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesEndDate,
               CONVERT(char(5), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesEndTime,
               CAST(t.MinPerOrder AS int) AS MinPerOrder, CAST(t.MaxPerOrder AS int) AS MaxPerOrder, t.Barcode,
               CAST(ISNULL(s.Sold, 0) AS int) AS SoldCount
        FROM (SELECT TOP (50) l.Id, l.TicketTypeId, l.IsPaid, l.Price, l.Quantity, l.Description, l.SalesStartUtc, l.SalesEndUtc, l.MinPerOrder, l.MaxPerOrder, l.Barcode
              FROM Event.Ticket AS l
              WHERE l.EventId = @EventId AND l.IsDeleted = 0 AND @Allowed = 1) AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        -- Tickets sold: the attendees (one per seat) of the bookings that are not Cancelled, counted once per ticket of the event (a seek of IX_Attendee_EventId, then the primary key of Event.Booking);
        -- the same rule as the Remaining count of the booking pages. At most 50 tickets, so the grouped table is one small set joined to the page.
        LEFT JOIN (SELECT a.TicketId, COUNT_BIG(*) AS Sold
                   FROM Event.Attendee AS a
                   INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
                   WHERE a.EventId = @EventId AND b.Status <> 3 AND @Allowed = 1
                   GROUP BY a.TicketId) AS s ON s.TicketId = t.Id
        WHERE sd.OrgId = @ParishId AND sd.NodeId = 8 AND (@SearchPattern IS NULL OR sd.Name LIKE @SearchPattern OR CASE WHEN t.Quantity = 0 THEN N'Unlimited' ELSE CAST(t.Quantity AS nvarchar(11)) END LIKE @SearchPattern OR CAST(ISNULL(s.Sold, 0) AS nvarchar(20)) LIKE @SearchPattern
        OR CASE WHEN t.IsPaid = 1 THEN CONCAT(CONVERT(varchar(32), CAST(t.Price AS money), 1), N' ', CAST(CAST(t.Price AS decimal(19, 2)) AS varchar(32))) ELSE N'Free' END LIKE @SearchPattern
        OR Event.fn_SearchDateText(CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern
        OR CONCAT(CAST(t.MinPerOrder AS varchar(5)), N' - ', CAST(t.MaxPerOrder AS varchar(5))) LIKE @SearchPattern OR t.Barcode LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'price' AND @SortDescending = 0 THEN t.Price END ASC,
                 CASE WHEN @SortBy = N'price' AND @SortDescending = 1 THEN t.Price END DESC,
                 CASE WHEN @SortBy = N'salesStart' AND @SortDescending = 0 THEN t.SalesStartUtc END ASC,
                 CASE WHEN @SortBy = N'salesStart' AND @SortDescending = 1 THEN t.SalesStartUtc END DESC,
                 CASE WHEN ISNULL(@SortBy, N'') NOT IN (N'price', N'salesStart') AND @SortDescending = 0 THEN sd.Name END ASC,
                 CASE WHEN ISNULL(@SortBy, N'') NOT IN (N'price', N'salesStart') AND @SortDescending = 1 THEN sd.Name END DESC,
                 CASE WHEN @SortDescending = 0 THEN t.Id END ASC,
                 CASE WHEN @SortDescending = 1 THEN t.Id END DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Allowed = 1 AND sd.OrgId = @ParishId AND sd.NodeId = 8 AND (@SearchPattern IS NULL OR sd.Name LIKE @SearchPattern OR CASE WHEN t.Quantity = 0 THEN N'Unlimited' ELSE CAST(t.Quantity AS nvarchar(11)) END LIKE @SearchPattern OR CAST((SELECT COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.TicketId = t.Id AND a.EventId = @EventId AND b.Status <> 3) AS nvarchar(20)) LIKE @SearchPattern
        OR CASE WHEN t.IsPaid = 1 THEN CONCAT(CONVERT(varchar(32), CAST(t.Price AS money), 1), N' ', CAST(CAST(t.Price AS decimal(19, 2)) AS varchar(32))) ELSE N'Free' END LIKE @SearchPattern
        OR Event.fn_SearchDateText(CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern
        OR CONCAT(CAST(t.MinPerOrder AS varchar(5)), N' - ', CAST(t.MaxPerOrder AS varchar(5))) LIKE @SearchPattern OR t.Barcode LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- ticket types: seed node 8 once (the default set of script 080), then the ticket types of the parish
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = 8)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 8)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, 8);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name)
                    SELECT @ParishId, 8, d.Name
                    FROM (VALUES (N'General Admission'), (N'VIP'), (N'Early Bird'), (N'Student')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 8 AND s.Name = d.Name);
                END

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                -- The unique indexes make a second copy harmless: only another error is real.
                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH
        END

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.OrgId = @ParishId AND s.NodeId = 8
        ORDER BY s.Name, s.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Discount_Manage
    @ActionId       int,
    @ParishId       int            = NULL,
    @UserId         int            = NULL,
    @EventId        int            = NULL,
    @Id             int            = NULL,
    @TicketId       int            = NULL,
    @Code           nvarchar(30)   = NULL,
    @OfferType      tinyint        = NULL,
    @BuyQuantity    smallint       = NULL,
    @GetQuantity    smallint       = NULL,
    @Value          decimal(18, 2) = NULL,
    @AppliesTo      tinyint        = NULL,
    @TicketNumbers  nvarchar(30)   = NULL,
    @ValidFrom      date           = NULL,
    @ValidTo        date           = NULL,
    @UsageLimit     int            = NULL,
    @Quantity       int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize,
            @TicketPaid bit, @TicketPrice decimal(18, 2), @TicketQuantity int, @TicketName nvarchar(50), @MinPerOrder smallint, @MaxPerOrder smallint,
            @TimeZoneId nvarchar(50), @DiscountsOn bit, @Today date;
    DECLARE @Ranges TABLE (FromNumber int NOT NULL PRIMARY KEY, ToNumber int NOT NULL);

    SET @Code = LTRIM(RTRIM(@Code));
    -- Only the fields of the chosen offer type are kept (the check constraint CK_Discount_Offer holds the same rule).
    SET @BuyQuantity = CASE WHEN @OfferType = 1 THEN @BuyQuantity END;
    SET @GetQuantity = CASE WHEN @OfferType = 1 THEN @GetQuantity END;
    SET @Value = CASE WHEN @OfferType IN (2, 3) THEN @Value END;
    SET @AppliesTo = CASE WHEN @OfferType IN (2, 3) THEN @AppliesTo END;
    SET @TicketNumbers = CASE WHEN @AppliesTo IN (2, 3) THEN REPLACE(@TicketNumbers, N' ', N'') END;

    -- The write guard of ActionIds 1, 2 and 3: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND DiscountsEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId IN (1, 2)  -- insert or update: the same rules, then the row and its ranges
    BEGIN
        BEGIN TRY
            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Event.Discount WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            SELECT @TicketPaid = t.IsPaid, @TicketPrice = t.Price, @TicketQuantity = t.Quantity
            FROM Event.Ticket AS t WITH (UPDLOCK)
            WHERE t.Id = @TicketId AND t.EventId = @EventId AND t.IsDeleted = 0;
            IF @TicketPaid IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Discount WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND Code = @Code AND IsDeleted = 0 AND Id <> ISNULL(@Id, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @TicketPaid = 0 OR (@OfferType = 2 AND @Value >= @TicketPrice)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -12 AS Result;
                RETURN;
            END

            -- The ticket numbers as ranges: all (offer 1, or applies to all), a list (one row per distinct number) or one range "a-b".
            IF @OfferType = 1 OR @AppliesTo = 1
                INSERT INTO @Ranges (FromNumber, ToNumber) VALUES (1, 2147483647);
            ELSE IF @AppliesTo = 2
                INSERT INTO @Ranges (FromNumber, ToNumber)
                SELECT DISTINCT TRY_CAST(s.value AS int), TRY_CAST(s.value AS int) FROM STRING_SPLIT(@TicketNumbers, N',') AS s WHERE TRY_CAST(s.value AS int) >= 1;
            ELSE IF @AppliesTo = 3
                INSERT INTO @Ranges (FromNumber, ToNumber)
                SELECT TRY_CAST(LEFT(@TicketNumbers, CHARINDEX(N'-', @TicketNumbers) - 1) AS int), TRY_CAST(SUBSTRING(@TicketNumbers, CHARINDEX(N'-', @TicketNumbers) + 1, 10) AS int)
                WHERE CHARINDEX(N'-', @TicketNumbers) > 1;

            IF @AppliesTo IN (2, 3) AND @TicketQuantity > 0 AND EXISTS (SELECT 1 FROM @Ranges WHERE ToNumber > @TicketQuantity)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -13 AS Result;
                RETURN;
            END

            -- A ticket number has at most one live discount of its ticket (whatever the validity): the ranges of the other live discounts must not meet these.
            IF EXISTS (SELECT 1
                       FROM Event.Discount AS d
                       INNER JOIN Event.DiscountRange AS x ON x.DiscountId = d.Id
                       INNER JOIN @Ranges AS r ON x.FromNumber <= r.ToNumber AND r.FromNumber <= x.ToNumber
                       WHERE d.TicketId = @TicketId AND d.IsDeleted = 0 AND d.Id <> ISNULL(@Id, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -11 AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO Event.Discount (EventId, TicketId, Code, OfferType, BuyQuantity, GetQuantity, Value, AppliesTo, TicketNumbers, ValidFrom, ValidTo, UsageLimit, CreatedBy)
                VALUES (@EventId, @TicketId, @Code, @OfferType, @BuyQuantity, @GetQuantity, @Value, @AppliesTo, @TicketNumbers, @ValidFrom, @ValidTo, @UsageLimit, @UserId);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Event.Discount
                SET TicketId = @TicketId, Code = @Code, OfferType = @OfferType, BuyQuantity = @BuyQuantity, GetQuantity = @GetQuantity, Value = @Value, AppliesTo = @AppliesTo,
                    TicketNumbers = @TicketNumbers, ValidFrom = @ValidFrom, ValidTo = @ValidTo, UsageLimit = @UsageLimit, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
                DELETE FROM Event.DiscountRange WHERE DiscountId = @Id;
                SET @NewId = @Id;
            END

            INSERT INTO Event.DiscountRange (DiscountId, FromNumber, ToNumber) SELECT @NewId, r.FromNumber, r.ToNumber FROM @Ranges AS r;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @ActionId = 1 THEN @NewId ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Discount_EventId_Code%'
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            UPDATE Event.Discount SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT d.Id, d.Code, d.TicketId, sd.Name AS TicketName, CAST(d.OfferType AS int) AS OfferType, CAST(d.BuyQuantity AS int) AS BuyQuantity,
               CAST(d.GetQuantity AS int) AS GetQuantity, d.Value, CAST(d.AppliesTo AS int) AS AppliesTo, d.TicketNumbers,
               CONVERT(char(10), d.ValidFrom, 23) AS ValidFrom, CONVERT(char(10), d.ValidTo, 23) AS ValidTo, d.UsageLimit
        FROM Event.Discount AS d
        INNER JOIN Event.Ticket AS t ON t.Id = d.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE d.Id = @Id AND d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1;
    END
    ELSE IF @ActionId = 5   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.DiscountsEnabled, 1) AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        -- One statement per direction, so each reads UX_Discount_EventId_Code in its order (no sort operator); the code is unique among the live discounts of the
        -- event, so it is its own tie-breaker. The page rows are joined to their ticket and its type by primary key for the ticket name.
        IF @SortDescending = 1
            SELECT p.Id, p.Code, p.TicketId, sd.Name AS TicketName, CAST(p.OfferType AS int) AS OfferType, CAST(p.BuyQuantity AS int) AS BuyQuantity,
                   CAST(p.GetQuantity AS int) AS GetQuantity, p.Value, CAST(p.AppliesTo AS int) AS AppliesTo, p.TicketNumbers,
                   CONVERT(char(10), p.ValidFrom, 23) AS ValidFrom, CONVERT(char(10), p.ValidTo, 23) AS ValidTo, p.UsageLimit
            FROM (SELECT d.Id, d.Code, d.TicketId, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value, d.AppliesTo, d.TicketNumbers, d.ValidFrom, d.ValidTo, d.UsageLimit
                  FROM Event.Discount AS d
                  WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR d.Code LIKE @SearchPattern OR CASE d.OfferType WHEN 1 THEN N'Buy X Get Y Free' WHEN 2 THEN N'Reduction' ELSE N'Percentage' END LIKE @SearchPattern
                       OR EXISTS (SELECT 1 FROM Event.Ticket AS dt INNER JOIN Event.SupportData AS ds ON ds.Id = dt.TicketTypeId WHERE dt.Id = d.TicketId AND ds.Name LIKE @SearchPattern)
                       OR CASE d.OfferType WHEN 1 THEN CONCAT(N'Buy ', CAST(d.BuyQuantity AS varchar(5)), N' Get ', CAST(d.GetQuantity AS varchar(5)), N' Free')
                                           WHEN 3 THEN CONCAT(CONVERT(varchar(32), CAST(d.Value AS float)), N'%') ELSE CONCAT(CONVERT(varchar(32), CAST(d.Value AS money), 1), N' ', CAST(CAST(d.Value AS decimal(19, 2)) AS varchar(32))) END LIKE @SearchPattern
                       OR CASE WHEN d.AppliesTo IN (2, 3) THEN d.TicketNumbers ELSE N'All Tickets' END LIKE @SearchPattern
                       OR (d.ValidFrom IS NOT NULL OR d.ValidTo IS NOT NULL) AND CONCAT(ISNULL(CONVERT(nvarchar(10), d.ValidFrom, 101), N'-'), N' - ', ISNULL(CONVERT(nvarchar(10), d.ValidTo, 101), N'-')) LIKE @SearchPattern)
                  ORDER BY d.Code DESC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Ticket AS t ON t.Id = p.TicketId
            INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
            ORDER BY p.Code DESC
            OPTION (RECOMPILE);
        ELSE
            SELECT p.Id, p.Code, p.TicketId, sd.Name AS TicketName, CAST(p.OfferType AS int) AS OfferType, CAST(p.BuyQuantity AS int) AS BuyQuantity,
                   CAST(p.GetQuantity AS int) AS GetQuantity, p.Value, CAST(p.AppliesTo AS int) AS AppliesTo, p.TicketNumbers,
                   CONVERT(char(10), p.ValidFrom, 23) AS ValidFrom, CONVERT(char(10), p.ValidTo, 23) AS ValidTo, p.UsageLimit
            FROM (SELECT d.Id, d.Code, d.TicketId, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value, d.AppliesTo, d.TicketNumbers, d.ValidFrom, d.ValidTo, d.UsageLimit
                  FROM Event.Discount AS d
                  WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR d.Code LIKE @SearchPattern OR CASE d.OfferType WHEN 1 THEN N'Buy X Get Y Free' WHEN 2 THEN N'Reduction' ELSE N'Percentage' END LIKE @SearchPattern
                       OR EXISTS (SELECT 1 FROM Event.Ticket AS dt INNER JOIN Event.SupportData AS ds ON ds.Id = dt.TicketTypeId WHERE dt.Id = d.TicketId AND ds.Name LIKE @SearchPattern)
                       OR CASE d.OfferType WHEN 1 THEN CONCAT(N'Buy ', CAST(d.BuyQuantity AS varchar(5)), N' Get ', CAST(d.GetQuantity AS varchar(5)), N' Free')
                                           WHEN 3 THEN CONCAT(CONVERT(varchar(32), CAST(d.Value AS float)), N'%') ELSE CONCAT(CONVERT(varchar(32), CAST(d.Value AS money), 1), N' ', CAST(CAST(d.Value AS decimal(19, 2)) AS varchar(32))) END LIKE @SearchPattern
                       OR CASE WHEN d.AppliesTo IN (2, 3) THEN d.TicketNumbers ELSE N'All Tickets' END LIKE @SearchPattern
                       OR (d.ValidFrom IS NOT NULL OR d.ValidTo IS NOT NULL) AND CONCAT(ISNULL(CONVERT(nvarchar(10), d.ValidFrom, 101), N'-'), N' - ', ISNULL(CONVERT(nvarchar(10), d.ValidTo, 101), N'-')) LIKE @SearchPattern)
                  ORDER BY d.Code ASC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Ticket AS t ON t.Id = p.TicketId
            INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
            ORDER BY p.Code ASC
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Discount AS d
        WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR d.Code LIKE @SearchPattern OR CASE d.OfferType WHEN 1 THEN N'Buy X Get Y Free' WHEN 2 THEN N'Reduction' ELSE N'Percentage' END LIKE @SearchPattern
                       OR EXISTS (SELECT 1 FROM Event.Ticket AS dt INNER JOIN Event.SupportData AS ds ON ds.Id = dt.TicketTypeId WHERE dt.Id = d.TicketId AND ds.Name LIKE @SearchPattern)
                       OR CASE d.OfferType WHEN 1 THEN CONCAT(N'Buy ', CAST(d.BuyQuantity AS varchar(5)), N' Get ', CAST(d.GetQuantity AS varchar(5)), N' Free')
                                           WHEN 3 THEN CONCAT(CONVERT(varchar(32), CAST(d.Value AS float)), N'%') ELSE CONCAT(CONVERT(varchar(32), CAST(d.Value AS money), 1), N' ', CAST(CAST(d.Value AS decimal(19, 2)) AS varchar(32))) END LIKE @SearchPattern
                       OR CASE WHEN d.AppliesTo IN (2, 3) THEN d.TicketNumbers ELSE N'All Tickets' END LIKE @SearchPattern
                       OR (d.ValidFrom IS NOT NULL OR d.ValidTo IS NOT NULL) AND CONCAT(ISNULL(CONVERT(nvarchar(10), d.ValidFrom, 101), N'-'), N' - ', ISNULL(CONVERT(nvarchar(10), d.ValidTo, 101), N'-')) LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- ticket options of the discount form: the live tickets of the event (at most 50)
    BEGIN
        SELECT t.Id, sd.Name, t.IsPaid, t.Price, t.Quantity
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Allowed = 1
        ORDER BY sd.Name, t.Id;
    END
    ELSE IF @ActionId = 7   -- price preview of one order of a ticket
    BEGIN
        SELECT @TicketName = sd.Name, @TicketPrice = t.Price, @MinPerOrder = t.MinPerOrder, @MaxPerOrder = t.MaxPerOrder, @TimeZoneId = e.TimeZoneId,
               @DiscountsOn = CAST(ISNULL(st.DiscountsEnabled, 1) AS bit)
        FROM dbo.Event AS e
        INNER JOIN Event.Ticket AS t ON t.EventId = e.Id
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0 AND t.Id = @TicketId AND t.IsDeleted = 0;

        IF @TicketName IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @Quantity < @MinPerOrder OR @Quantity > @MaxPerOrder
        BEGIN
            SELECT -14 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity;
            RETURN;
        END

        SET @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
        DECLARE @FirstNumber int = ISNULL((SELECT MAX(a.TicketNumber) FROM Event.Attendee AS a WHERE a.TicketId = @TicketId), 0) + 1;

        SELECT 1 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity, @TicketPrice * @Quantity AS TicketAmount,
               CAST(ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS DiscountAmount, CAST(@TicketPrice * @Quantity - ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS TotalAmount,
               STRING_AGG(f.Code, N', ') WITHIN GROUP (ORDER BY f.Code) AS DiscountCodes
        FROM Event.fn_TicketOrderDiscount(@TicketId, @TicketPrice, @FirstNumber, @Quantity, @Today, @DiscountsOn) AS f;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Invitation_Manage
    @ActionId       int,
    @ParishId       int            = NULL,
    @UserId         int            = NULL,
    @EventId        int            = NULL,
    @Id             int            = NULL,
    @Subject        nvarchar(150)  = NULL,
    @Message        nvarchar(2000) = NULL,
    @Recipients     nvarchar(max)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;
    DECLARE @List TABLE (Email nvarchar(255) NOT NULL PRIMARY KEY);

    SET @Subject = LTRIM(RTRIM(@Subject));
    SET @Message = NULLIF(LTRIM(RTRIM(@Message)), N'');
    IF @ActionId IN (1, 2)
        INSERT INTO @List (Email)
        SELECT DISTINCT CAST(LTRIM(RTRIM(s.value)) AS nvarchar(255)) FROM STRING_SPLIT(@Recipients, N',') AS s WHERE LTRIM(RTRIM(s.value)) <> N'';

    IF @ActionId = 1        -- insert the invitation and its recipients (all Not Sent)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF Event.fn_EventIsCompleted(@EventId) = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.InvitationRecipient AS r WITH (UPDLOCK, HOLDLOCK) INNER JOIN @List AS l ON l.Email = r.Email WHERE r.EventId = @EventId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            INSERT INTO Event.Invitation (EventId, Subject, Message, CreatedBy) VALUES (@EventId, @Subject, @Message, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Event.InvitationRecipient (InvitationId, EventId, Email) SELECT @NewId, @EventId, l.Email FROM @List AS l;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- mark the recipients the mail service sent
    BEGIN
        UPDATE r
        SET Status = 2, SentAt = SYSUTCDATETIME()
        FROM Event.InvitationRecipient AS r
        INNER JOIN @List AS l ON l.Email = r.Email
        WHERE r.InvitationId = @Id AND r.EventId = @EventId
          AND EXISTS (SELECT 1 FROM dbo.Event AS e WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0);

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 3   -- list: the event header, one page of the recipients, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(1 AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

        -- One statement per sort and direction, so each reads one index in its order (no sort operator); the page rows are joined to their invitation by its
        -- primary key for the subject and the date. An unknown sort falls back to the newest first.
        IF @SortBy = N'email' AND @SortDescending = 1
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR r.Email LIKE @SearchPattern OR CASE WHEN r.Status = 2 THEN N'Sent' ELSE N'Not Sent' END LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(r.SentAt AS datetime2(0)), 1) LIKE @SearchPattern
                         OR EXISTS (SELECT 1 FROM Event.Invitation AS i WHERE i.Id = r.InvitationId AND (i.Subject LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(i.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern)))
                  ORDER BY r.Email DESC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Email DESC
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'email'
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR r.Email LIKE @SearchPattern OR CASE WHEN r.Status = 2 THEN N'Sent' ELSE N'Not Sent' END LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(r.SentAt AS datetime2(0)), 1) LIKE @SearchPattern
                         OR EXISTS (SELECT 1 FROM Event.Invitation AS i WHERE i.Id = r.InvitationId AND (i.Subject LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(i.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern)))
                  ORDER BY r.Email ASC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Email ASC
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'createdAt' AND @SortDescending = 0
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR r.Email LIKE @SearchPattern OR CASE WHEN r.Status = 2 THEN N'Sent' ELSE N'Not Sent' END LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(r.SentAt AS datetime2(0)), 1) LIKE @SearchPattern
                         OR EXISTS (SELECT 1 FROM Event.Invitation AS i WHERE i.Id = r.InvitationId AND (i.Subject LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(i.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern)))
                  ORDER BY r.Id ASC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Id ASC
            OPTION (RECOMPILE);
        ELSE
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR r.Email LIKE @SearchPattern OR CASE WHEN r.Status = 2 THEN N'Sent' ELSE N'Not Sent' END LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(r.SentAt AS datetime2(0)), 1) LIKE @SearchPattern
                         OR EXISTS (SELECT 1 FROM Event.Invitation AS i WHERE i.Id = r.InvitationId AND (i.Subject LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(i.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern)))
                  ORDER BY r.Id DESC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Id DESC
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.InvitationRecipient AS r
        WHERE r.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR r.Email LIKE @SearchPattern OR CASE WHEN r.Status = 2 THEN N'Sent' ELSE N'Not Sent' END LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(r.SentAt AS datetime2(0)), 1) LIKE @SearchPattern
                         OR EXISTS (SELECT 1 FROM Event.Invitation AS i WHERE i.Id = r.InvitationId AND (i.Subject LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(i.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern)))
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 4   -- the event header of the share page
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted
        FROM dbo.Event AS e
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
