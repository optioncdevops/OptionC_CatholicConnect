-- Event: the search box of the Attendees grid and of the Badges people grid matches every column the grid shows, anywhere in the text and in any case (script 168 is the model).
-- Event.usp_Attendee_Manage ActionId 1 (the Attendees grid and the Check-In grid): name ("Last, First" and "First Last"), e-mail, ticket name, Free / Paid, attendee code, Added By (Participant, Staff, Import) and the check-in moment ("Not Checked In", or the UTC date and time as stored;
-- the grid shows it in the browser time zone). Event.usp_Badge_Manage ActionId 1: name ("First Last" and "Last, First"), e-mail (attendees only) and role (Participant, Speaker). The "-" the grid shows for a missing e-mail is not searched.
-- The wildcards of the typed text are escaped, so a typed %, _ or [ is an ordinary character. The page and the total count use the same predicate (both read the one hit list). Nothing else changes: the same parameters,
-- result sets, filters, sorting, paging and every other ActionId as in script 122_Event_Attendee_CancelledBooking_LegacyED.sql.
-- Cost: a contains-match cannot use an index seek. Every list is bounded by one event (EventId first, then the live booking); an event holds thousands of attendees at most.
-- Depends on: 122_Event_Attendee_CancelledBooking_LegacyED.sql, 530_Event_SearchAllColumns_SupportDataRoleUser.sql (Event.fn_SearchDateText). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Event.usp_Attendee_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @EventId        int           = NULL,
    @Id             int           = NULL,
    @TicketId       int           = NULL,
    @FirstName      nvarchar(50)  = NULL,
    @LastName       nvarchar(50)  = NULL,
    @Email          nvarchar(255) = NULL,
    @Code           varchar(12)   = NULL,
    @Answers        nvarchar(max) = NULL,
    @Rows           nvarchar(max) = NULL,
    @IsPaid         bit           = NULL,
    @CheckedIn      bit           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(30)   = NULL,
    @SortDescending bit           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Allowed bit = 0, @Result int = 0, @Source tinyint, @Participants int, @MaxRegistrations int, @Sold int,
            @Ordered int, @Duplicates int = 0, @BookingId int, @ItemId int, @AttendeeId int, @Checked datetime2(3), @Completed bit = 0, @NewId int,
            @SortKey varchar(12) = CASE WHEN @SortBy IN ('ticket', 'email', 'checkedInAt') THEN @SortBy ELSE 'name' END, @Desc bit = ISNULL(@SortDescending, 0);

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    SELECT @Allowed = 1, @Completed = CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit)
    FROM dbo.Event AS e
    INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
    WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

    -- The people of ActionIds 3 and 6 (one row for an add) and their answers; Row is the worksheet row of an import, 0 for an add.
    DECLARE @People TABLE (Row int NOT NULL PRIMARY KEY, TicketId int NULL, FirstName nvarchar(50) NOT NULL, LastName nvarchar(50) NOT NULL, Email nvarchar(255) NULL);
    DECLARE @PersonAnswers TABLE (Row int NOT NULL, QuestionId int NOT NULL, Answer nvarchar(1000) NOT NULL, PRIMARY KEY (Row, QuestionId));
    DECLARE @Errors TABLE (Row int NOT NULL, Message nvarchar(200) NOT NULL);

    IF @ActionId IN (3, 4, 6)
    BEGIN
        IF @ActionId = 6
        BEGIN
            INSERT INTO @People (Row, TicketId, FirstName, LastName, Email)
            SELECT j.Row, j.TicketId, ISNULL(LTRIM(RTRIM(j.FirstName)), N''), ISNULL(LTRIM(RTRIM(j.LastName)), N''), NULLIF(LTRIM(RTRIM(j.Email)), N'')
            FROM OPENJSON(@Rows) WITH (Row int '$.Row', TicketId int '$.TicketId', FirstName nvarchar(50) '$.FirstName', LastName nvarchar(50) '$.LastName', Email nvarchar(255) '$.Email') AS j;

            -- blank answers are no answer; a question named twice keeps its first answer
            INSERT INTO @PersonAnswers (Row, QuestionId, Answer)
            SELECT x.Row, x.QuestionId, x.Answer
            FROM (SELECT r.Row, a.QuestionId, LTRIM(RTRIM(a.Answer)) AS Answer,
                         ROW_NUMBER() OVER (PARTITION BY r.Row, a.QuestionId ORDER BY CAST(q.[key] AS int)) AS Position
                  FROM OPENJSON(@Rows) AS p
                  CROSS APPLY OPENJSON(p.value) WITH (Row int '$.Row') AS r
                  CROSS APPLY OPENJSON(p.value, '$.Answers') AS q
                  CROSS APPLY OPENJSON(q.value) WITH (QuestionId int '$.QuestionId', Answer nvarchar(1000) '$.Answer') AS a
                  WHERE a.QuestionId IS NOT NULL AND NULLIF(LTRIM(RTRIM(a.Answer)), N'') IS NOT NULL) AS x
            WHERE x.Position = 1;
        END
        ELSE
        BEGIN
            IF @ActionId = 3
                INSERT INTO @People (Row, TicketId, FirstName, LastName, Email) VALUES (0, @TicketId, ISNULL(LTRIM(RTRIM(@FirstName)), N''), ISNULL(LTRIM(RTRIM(@LastName)), N''), NULLIF(LTRIM(RTRIM(@Email)), N''));

            INSERT INTO @PersonAnswers (Row, QuestionId, Answer)
            SELECT 0, x.QuestionId, x.Answer
            FROM (SELECT a.QuestionId, LTRIM(RTRIM(a.Answer)) AS Answer, ROW_NUMBER() OVER (PARTITION BY a.QuestionId ORDER BY CAST(q.[key] AS int)) AS Position
                  FROM OPENJSON(@Answers) AS q
                  CROSS APPLY OPENJSON(q.value) WITH (QuestionId int '$.QuestionId', Answer nvarchar(1000) '$.Answer') AS a
                  WHERE a.QuestionId IS NOT NULL AND NULLIF(LTRIM(RTRIM(a.Answer)), N'') IS NOT NULL) AS x
            WHERE x.Position = 1;
        END
    END

    IF @ActionId = 1   -- list
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        -- the attendees that match the search on any column of the grid (the live attendees of this one event only)
        DECLARE @Hits TABLE (Id int NOT NULL PRIMARY KEY);
        IF @SearchPattern IS NOT NULL AND @Allowed = 1
            INSERT INTO @Hits (Id)
            SELECT a.Id
            FROM Event.Attendee AS a
            INNER JOIN Event.Booking AS b ON b.Id = a.BookingId AND b.Status <> 3
            INNER JOIN Event.Ticket AS t ON t.Id = a.TicketId
            INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
            WHERE a.EventId = @EventId
              AND (CONCAT(a.LastName, N', ', a.FirstName) LIKE @SearchPattern OR CONCAT(a.FirstName, N' ', a.LastName) LIKE @SearchPattern OR a.Email LIKE @SearchPattern
                   OR sd.Name LIKE @SearchPattern OR CASE WHEN t.IsPaid = 1 THEN N'Paid' ELSE N'Free' END LIKE @SearchPattern OR a.AttendeeCode LIKE @SearchPattern
                   OR CASE b.Source WHEN 1 THEN N'Participant' WHEN 2 THEN N'Staff' WHEN 3 THEN N'Import' ELSE N'' END LIKE @SearchPattern
                   OR CASE WHEN a.CheckedInAt IS NULL THEN N'Not Checked In' ELSE N'Checked In' END LIKE @SearchPattern
                   OR (a.CheckedInAt IS NOT NULL AND Event.fn_SearchDateText(CAST(a.CheckedInAt AS datetime2(0)), 1) LIKE @SearchPattern));

        -- the tickets the ticket and paid filters allow (an event has at most 50): a short set the plan can seek with, instead of a probe of Event.Ticket per attendee
        DECLARE @FilterTickets TABLE (Id int NOT NULL PRIMARY KEY);
        IF (@TicketId IS NOT NULL OR @IsPaid IS NOT NULL) AND @Allowed = 1
            INSERT INTO @FilterTickets (Id) SELECT t.Id FROM Event.Ticket AS t WHERE t.EventId = @EventId AND (@TicketId IS NULL OR t.Id = @TicketId) AND (@IsPaid IS NULL OR t.IsPaid = @IsPaid);

        -- the page of ids first, then the display columns of those rows only
        WITH Page AS
        (
            SELECT a.Id,
                   ROW_NUMBER() OVER (ORDER BY
                       CASE WHEN @SortKey = 'name' AND @Desc = 0 THEN a.LastName END ASC,
                       CASE WHEN @SortKey = 'name' AND @Desc = 0 THEN a.FirstName END ASC,
                       CASE WHEN @SortKey = 'name' AND @Desc = 1 THEN a.LastName END DESC,
                       CASE WHEN @SortKey = 'name' AND @Desc = 1 THEN a.FirstName END DESC,
                       CASE WHEN @SortKey = 'ticket' AND @Desc = 0 THEN (SELECT sd.Name FROM Event.Ticket AS t INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId WHERE t.Id = a.TicketId) END ASC,
                       CASE WHEN @SortKey = 'ticket' AND @Desc = 1 THEN (SELECT sd.Name FROM Event.Ticket AS t INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId WHERE t.Id = a.TicketId) END DESC,
                       CASE WHEN @SortKey = 'email' AND @Desc = 0 THEN a.Email END ASC,
                       CASE WHEN @SortKey = 'email' AND @Desc = 1 THEN a.Email END DESC,
                       CASE WHEN @SortKey = 'checkedInAt' AND @Desc = 0 THEN a.CheckedInAt END ASC,
                       CASE WHEN @SortKey = 'checkedInAt' AND @Desc = 1 THEN a.CheckedInAt END DESC,
                       a.Id) AS Position
            FROM Event.Attendee AS a
            WHERE a.EventId = @EventId AND @Allowed = 1
              AND ((@TicketId IS NULL AND @IsPaid IS NULL) OR a.TicketId IN (SELECT x.Id FROM @FilterTickets AS x))
              AND (@CheckedIn IS NULL OR (@CheckedIn = 1 AND a.CheckedInAt IS NOT NULL) OR (@CheckedIn = 0 AND a.CheckedInAt IS NULL))
              AND (@Search IS NULL OR a.Id IN (SELECT h.Id FROM @Hits AS h))
              AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3)
            ORDER BY Position
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT a.Id, a.AttendeeCode, a.TicketId, sd.Name AS TicketName, a.TicketNumber, t.IsPaid, a.FirstName, a.LastName, a.Email, b.Source, a.CheckedInAt, a.CreatedAt
        FROM Page AS g
        INNER JOIN Event.Attendee AS a ON a.Id = g.Id
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        INNER JOIN Event.Ticket AS t ON t.Id = a.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        ORDER BY g.Position
        OPTION (RECOMPILE);

        SELECT COUNT_BIG(*) AS TotalCount
        FROM Event.Attendee AS a
        WHERE a.EventId = @EventId AND @Allowed = 1
          AND ((@TicketId IS NULL AND @IsPaid IS NULL) OR a.TicketId IN (SELECT x.Id FROM @FilterTickets AS x))
          AND (@CheckedIn IS NULL OR (@CheckedIn = 1 AND a.CheckedInAt IS NOT NULL) OR (@CheckedIn = 0 AND a.CheckedInAt IS NULL))
          AND (@Search IS NULL OR a.Id IN (SELECT h.Id FROM @Hits AS h))
          AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- by id: header, the attendee, its answers, the questions, the live tickets
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT a.Id, a.AttendeeCode, a.TicketId, sd.Name AS TicketName, a.TicketNumber, t.IsPaid, a.FirstName, a.LastName, a.Email, b.Source, a.CheckedInAt, a.CreatedAt
        FROM Event.Attendee AS a
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        INNER JOIN Event.Ticket AS t ON t.Id = a.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE a.Id = @Id AND a.EventId = @EventId AND b.Status <> 3 AND @Allowed = 1;

        SELECT aa.AttendeeId, aa.QuestionId, aa.Answer
        FROM Event.AttendeeAnswer AS aa
        INNER JOIN Event.Attendee AS a ON a.Id = aa.AttendeeId
        WHERE aa.AttendeeId = @Id AND a.EventId = @EventId AND @Allowed = 1
        ORDER BY aa.QuestionId;

        SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder
        FROM Event.RegistrationQuestion AS q
        WHERE q.EventId = @EventId AND @Allowed = 1
        ORDER BY q.SortOrder, q.Id;

        SELECT t.Id, sd.Name, t.IsPaid, t.Price, t.Quantity
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Allowed = 1
        ORDER BY sd.Name, t.Id;
    END
    ELSE IF @ActionId IN (3, 6)   -- add one attendee (staff booking) / import many (staff bookings): the same sale rules
    BEGIN
        SET @Source = CASE WHEN @ActionId = 3 THEN 2 ELSE 3 END;

        BEGIN TRANSACTION;

        SELECT @Participants = d.NumberOfParticipants, @MaxRegistrations = ISNULL(rs.MaxRegistrations, 0)
        FROM dbo.Event AS e WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN Event.EventDetail AS d ON d.EventId = e.Id
        LEFT JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        IF @ActionId = 6
        BEGIN
            INSERT INTO @Errors (Row, Message)
            SELECT p.Row, N'Ticket Is Not A Ticket Of This Event.'
            FROM @People AS p
            LEFT JOIN Event.Ticket AS t ON t.Id = p.TicketId AND t.EventId = @EventId AND t.IsDeleted = 0
            WHERE t.Id IS NULL;

            INSERT INTO @Errors (Row, Message)
            SELECT p.Row, N'First Name And Last Name Are Required.' FROM @People AS p WHERE p.FirstName = N'' OR p.LastName = N'';

            IF NOT EXISTS (SELECT 1 FROM @People)
                INSERT INTO @Errors (Row, Message) VALUES (1, N'The File Has No Rows To Import.');
        END

        IF @Participants IS NULL
            SET @Result = 0;
        ELSE IF @Completed = 1
            SET @Result = -6;
        ELSE IF @ActionId = 3 AND EXISTS (SELECT 1 FROM @People AS p LEFT JOIN Event.Ticket AS t ON t.Id = p.TicketId AND t.EventId = @EventId AND t.IsDeleted = 0 WHERE t.Id IS NULL)
            SET @Result = -16;
        ELSE IF @ActionId = 6 AND EXISTS (SELECT 1 FROM @Errors)
            SET @Result = -22;
        ELSE
        BEGIN
            SELECT @Ordered = COUNT(*) FROM @People;
            SELECT @Sold = COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = @EventId AND b.Status <> 3;

            IF (@Participants > 0 AND @Sold + @Ordered > @Participants) OR (@MaxRegistrations > 0 AND @Sold + @Ordered > @MaxRegistrations)
               OR EXISTS (SELECT 1
                          FROM (SELECT p.TicketId, COUNT(*) AS Quantity FROM @People AS p GROUP BY p.TicketId) AS l
                          INNER JOIN Event.Ticket AS t ON t.Id = l.TicketId
                          WHERE t.Quantity > 0
                            AND l.Quantity + (SELECT COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
                                              WHERE a.TicketId = l.TicketId AND b.Status <> 3) > t.Quantity)
                SET @Result = -17;
            ELSE IF EXISTS (SELECT 1 FROM @People AS p CROSS JOIN Event.RegistrationQuestion AS q
                            WHERE q.EventId = @EventId AND q.IsRequired = 1
                              AND NOT EXISTS (SELECT 1 FROM @PersonAnswers AS a WHERE a.Row = p.Row AND a.QuestionId = q.Id))
                SET @Result = -18;
            ELSE IF EXISTS (SELECT 1 FROM @PersonAnswers AS a
                            LEFT JOIN Event.RegistrationQuestion AS q ON q.Id = a.QuestionId AND q.EventId = @EventId
                            WHERE q.Id IS NULL
                               OR (q.InputType IN (2, 3) AND NOT EXISTS (SELECT 1 FROM STRING_SPLIT(q.Options, N',') AS o WHERE LTRIM(RTRIM(o.value)) = a.Answer))
                               OR (q.InputType = 4 AND (a.Answer NOT LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' OR TRY_CONVERT(date, a.Answer, 23) IS NULL)))
                SET @Result = -19;
            ELSE
            BEGIN
                -- e-mail addresses already used in the event, or used by an earlier row of the file (a warning count, P6-7)
                SELECT @Duplicates = COUNT(*)
                FROM @People AS p
                WHERE p.Email IS NOT NULL
                  AND (EXISTS (SELECT 1 FROM Event.Attendee AS a WHERE a.EventId = @EventId AND a.Email = p.Email)
                       OR EXISTS (SELECT 1 FROM @People AS q WHERE q.Email = p.Email AND q.Row < p.Row));

                DECLARE @Numbers TABLE (TicketId int NOT NULL PRIMARY KEY, LastNumber int NOT NULL);
                INSERT INTO @Numbers (TicketId, LastNumber)
                SELECT l.TicketId, ISNULL((SELECT MAX(a.TicketNumber) FROM Event.Attendee AS a WHERE a.TicketId = l.TicketId), 0)
                FROM (SELECT DISTINCT p.TicketId FROM @People AS p) AS l;

                -- one staff booking per person: Confirmed, amounts 0, no discount, the staff user as creator
                DECLARE @BookingMap TABLE (Row int NOT NULL PRIMARY KEY, BookingId int NOT NULL);
                MERGE Event.Booking AS target
                USING (SELECT p.Row, c.BookingCode
                       FROM @People AS p
                       CROSS APPLY (SELECT 'BK' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(r.Bytes, n.Position, 1) AS int) % 32) + 1, 1), '')
                                                  WITHIN GROUP (ORDER BY n.Position) AS BookingCode
                                    FROM (SELECT CRYPT_GEN_RANDOM(10, CAST(NEWID() AS varbinary(16)) + CAST(p.Row AS varbinary(4))) AS Bytes) AS r
                                    CROSS JOIN (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS n (Position)) AS c) AS source
                ON 1 = 0
                WHEN NOT MATCHED THEN
                    INSERT (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount, Source, CreatedBy)
                    VALUES (@EventId, NULL, source.BookingCode, 2, 0, 0, 0, @Source, @UserId)
                OUTPUT source.Row, inserted.Id INTO @BookingMap (Row, BookingId);

                DECLARE @ItemMap TABLE (BookingId int NOT NULL PRIMARY KEY, ItemId int NOT NULL);
                INSERT INTO Event.BookingItem (BookingId, TicketId, Quantity, UnitPrice, TicketAmount, DiscountAmount, TotalAmount)
                OUTPUT inserted.BookingId, inserted.Id INTO @ItemMap (BookingId, ItemId)
                SELECT m.BookingId, p.TicketId, 1, 0, 0, 0, 0
                FROM @People AS p
                INNER JOIN @BookingMap AS m ON m.Row = p.Row;

                -- the ticket numbers continue after the highest number of the ticket, in the order of the rows; one random code per attendee
                DECLARE @NewAttendees TABLE (AttendeeId int NOT NULL, Row int NOT NULL);
                MERGE Event.Attendee AS target
                USING (SELECT p.Row, m.BookingId, i.ItemId, p.TicketId, n.LastNumber + ROW_NUMBER() OVER (PARTITION BY p.TicketId ORDER BY p.Row) AS TicketNumber,
                              p.FirstName, p.LastName, p.Email, c.AttendeeCode
                       FROM @People AS p
                       INNER JOIN @BookingMap AS m ON m.Row = p.Row
                       INNER JOIN @ItemMap AS i ON i.BookingId = m.BookingId
                       INNER JOIN @Numbers AS n ON n.TicketId = p.TicketId
                       CROSS APPLY (SELECT 'AT' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(r.Bytes, k.Position, 1) AS int) % 32) + 1, 1), '')
                                                  WITHIN GROUP (ORDER BY k.Position) AS AttendeeCode
                                    FROM (SELECT CRYPT_GEN_RANDOM(10, CAST(NEWID() AS varbinary(16)) + CAST(p.Row AS varbinary(4))) AS Bytes) AS r
                                    CROSS JOIN (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS k (Position)) AS c) AS source
                ON 1 = 0
                WHEN NOT MATCHED THEN
                    INSERT (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName, Email)
                    VALUES (source.BookingId, source.ItemId, @EventId, source.TicketId, source.TicketNumber, source.AttendeeCode, source.FirstName, source.LastName, source.Email)
                OUTPUT inserted.Id, source.Row INTO @NewAttendees (AttendeeId, Row);

                INSERT INTO Event.AttendeeAnswer (AttendeeId, QuestionId, Answer)
                SELECT n.AttendeeId, a.QuestionId, a.Answer
                FROM @PersonAnswers AS a
                INNER JOIN @NewAttendees AS n ON n.Row = a.Row;

                SET @Result = CASE WHEN @ActionId = 3 THEN (SELECT TOP (1) AttendeeId FROM @NewAttendees) ELSE @Ordered END;
            END
        END

        COMMIT TRANSACTION;   -- a refusal wrote nothing: the commit only releases the event lock

        IF @ActionId = 3
            SELECT @Result AS Result;
        ELSE
        BEGIN
            SELECT @Result AS Result, @Duplicates AS DuplicateEmails;
            SELECT e.Row, e.Message FROM @Errors AS e WHERE @Result = -22 ORDER BY e.Row, e.Message;
        END
    END
    ELSE IF @ActionId = 4   -- update
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.Attendee AS a WHERE a.Id = @Id AND a.EventId = @EventId AND @Allowed = 1 AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3))
            SELECT 0 AS Result;
        ELSE IF @Completed = 1
            SELECT -6 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM Event.RegistrationQuestion AS q
                        WHERE q.EventId = @EventId AND q.IsRequired = 1 AND NOT EXISTS (SELECT 1 FROM @PersonAnswers AS a WHERE a.QuestionId = q.Id))
            SELECT -18 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM @PersonAnswers AS a
                        LEFT JOIN Event.RegistrationQuestion AS q ON q.Id = a.QuestionId AND q.EventId = @EventId
                        WHERE q.Id IS NULL
                           OR (q.InputType IN (2, 3) AND NOT EXISTS (SELECT 1 FROM STRING_SPLIT(q.Options, N',') AS o WHERE LTRIM(RTRIM(o.value)) = a.Answer))
                           OR (q.InputType = 4 AND (a.Answer NOT LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' OR TRY_CONVERT(date, a.Answer, 23) IS NULL)))
            SELECT -19 AS Result;
        ELSE
        BEGIN
            BEGIN TRANSACTION;
            UPDATE Event.Attendee
            SET FirstName = LTRIM(RTRIM(@FirstName)), LastName = LTRIM(RTRIM(@LastName)), Email = NULLIF(LTRIM(RTRIM(@Email)), N''), UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            DELETE FROM Event.AttendeeAnswer WHERE AttendeeId = @Id;

            INSERT INTO Event.AttendeeAnswer (AttendeeId, QuestionId, Answer)
            SELECT @Id, a.QuestionId, a.Answer FROM @PersonAnswers AS a;
            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END
    END
    ELSE IF @ActionId = 5   -- delete (a staff-added or imported attendee that is not checked in)
    BEGIN
        SELECT @BookingId = a.BookingId, @ItemId = a.BookingItemId, @Checked = a.CheckedInAt, @Source = b.Source
        FROM Event.Attendee AS a
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        WHERE a.Id = @Id AND a.EventId = @EventId AND @Allowed = 1;

        IF @BookingId IS NULL
            SELECT 0 AS Result;
        ELSE IF @Completed = 1
            SELECT -6 AS Result;
        ELSE IF @Source = 1
            SELECT -14 AS Result;
        ELSE IF @Checked IS NOT NULL
            SELECT -15 AS Result;
        ELSE
        BEGIN
            BEGIN TRANSACTION;
            DELETE FROM Event.AttendeeAnswer WHERE AttendeeId = @Id;
            DELETE FROM Event.Attendee WHERE Id = @Id;

            -- the staff booking goes with its last attendee
            IF NOT EXISTS (SELECT 1 FROM Event.Attendee AS a WHERE a.BookingId = @BookingId)
            BEGIN
                DELETE bd FROM Event.BookingDiscount AS bd INNER JOIN Event.BookingItem AS i ON i.Id = bd.BookingItemId WHERE i.BookingId = @BookingId;
                DELETE FROM Event.BookingItem WHERE BookingId = @BookingId;
                DELETE FROM Event.Booking WHERE Id = @BookingId;
            END
            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END
    END
    ELSE IF @ActionId = 7   -- check in by code (this event only) or by id
    BEGIN
        SELECT @AttendeeId = a.Id, @Checked = a.CheckedInAt
        FROM Event.Attendee AS a
        WHERE @Allowed = 1 AND a.EventId = @EventId AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3)
          AND ((@Code IS NOT NULL AND a.AttendeeCode = UPPER(LTRIM(RTRIM(@Code)))) OR (@Code IS NULL AND a.Id = @Id));

        IF @AttendeeId IS NULL
            SET @Result = 0;
        ELSE IF @Completed = 1
            SET @Result = -6;
        ELSE IF @Checked IS NOT NULL
            SET @Result = -15;
        ELSE
        BEGIN
            -- one indexed update; the predicate makes two scanners at once check the attendee in only once
            UPDATE Event.Attendee SET CheckedInAt = SYSUTCDATETIME(), CheckedInBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @AttendeeId AND CheckedInAt IS NULL;
            SET @Result = CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -15 END;
        END

        SELECT @Result AS Result, a.Id, a.AttendeeCode, a.TicketId, sd.Name AS TicketName, a.TicketNumber, t.IsPaid, a.FirstName, a.LastName, a.Email, b.Source, a.CheckedInAt, a.CreatedAt
        FROM (VALUES (1)) AS v (One)
        LEFT JOIN Event.Attendee AS a ON a.Id = @AttendeeId
        LEFT JOIN Event.Booking AS b ON b.Id = a.BookingId
        LEFT JOIN Event.Ticket AS t ON t.Id = a.TicketId
        LEFT JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId;
    END
    ELSE IF @ActionId = 8   -- undo check-in
    BEGIN
        SELECT @AttendeeId = a.Id, @Checked = a.CheckedInAt FROM Event.Attendee AS a WHERE a.Id = @Id AND a.EventId = @EventId AND @Allowed = 1 AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3);

        IF @AttendeeId IS NULL
            SET @Result = 0;
        ELSE IF @Completed = 1
            SET @Result = -6;
        ELSE IF @Checked IS NULL
            SET @Result = -21;
        ELSE
        BEGIN
            UPDATE Event.Attendee SET CheckedInAt = NULL, CheckedInBy = NULL, UpdatedAt = SYSUTCDATETIME() WHERE Id = @AttendeeId AND CheckedInAt IS NOT NULL;
            SET @Result = CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -21 END;
        END

        SELECT @Result AS Result, a.Id, a.AttendeeCode, a.TicketId, sd.Name AS TicketName, a.TicketNumber, t.IsPaid, a.FirstName, a.LastName, a.Email, b.Source, a.CheckedInAt, a.CreatedAt
        FROM (VALUES (1)) AS v (One)
        LEFT JOIN Event.Attendee AS a ON a.Id = @AttendeeId
        LEFT JOIN Event.Booking AS b ON b.Id = a.BookingId
        LEFT JOIN Event.Ticket AS t ON t.Id = a.TicketId
        LEFT JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId;
    END
    ELSE IF @ActionId = 9   -- the import template: header, tickets, questions
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT t.Id, sd.Name, t.IsPaid
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Allowed = 1
        ORDER BY sd.Name, t.Id;

        SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder
        FROM Event.RegistrationQuestion AS q
        WHERE q.EventId = @EventId AND @Allowed = 1
        ORDER BY q.SortOrder, q.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Badge_Manage
    @ActionId       int,
    @ParishId       int            = NULL,
    @UserId         int            = NULL,
    @EventId        int            = NULL,
    @Id             int            = NULL,
    @Title          nvarchar(100)  = NULL,
    @BodyText       nvarchar(500)  = NULL,
    @TextColor      char(7)        = NULL,
    @FontSize       tinyint        = NULL,
    @Alignment      tinyint        = NULL,
    @FileName       nvarchar(260)  = NULL,
    @Role           int            = NULL,
    @Keys           nvarchar(max)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         varchar(30)    = NULL,
    @SortDescending bit            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Allowed bit = 0, @Completed bit = 0, @NewId int, @Result int = 0, @Stale nvarchar(260), @IsSystem bit,
            @SortKey varchar(12) = CASE WHEN @SortBy = 'role' THEN 'role' ELSE 'name' END, @Desc bit = ISNULL(@SortDescending, 0), @RoleFilter int = ISNULL(@Role, 0);

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    SELECT @Allowed = 1, @Completed = CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit)
    FROM dbo.Event AS e
    INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
    WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

    IF @ActionId = 1   -- people of the event: attendees and speakers
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        -- the people that match the search on any column of the grid: name, e-mail (attendees) and role (Participant / Speaker)
        DECLARE @AttendeeHits TABLE (Id int NOT NULL PRIMARY KEY);
        DECLARE @SpeakerHits TABLE (Id int NOT NULL PRIMARY KEY);
        IF @SearchPattern IS NOT NULL AND @Allowed = 1
        BEGIN
            INSERT INTO @AttendeeHits (Id)
            SELECT a.Id FROM Event.Attendee AS a
            WHERE a.EventId = @EventId
              AND (CONCAT(a.FirstName, N' ', a.LastName) LIKE @SearchPattern OR CONCAT(a.LastName, N', ', a.FirstName) LIKE @SearchPattern OR a.Email LIKE @SearchPattern OR N'Participant' LIKE @SearchPattern);

            INSERT INTO @SpeakerHits (Id)
            SELECT s.Id FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0
              AND (CONCAT(s.FirstName, N' ', s.LastName) LIKE @SearchPattern OR CONCAT(s.LastName, N', ', s.FirstName) LIKE @SearchPattern OR N'Speaker' LIKE @SearchPattern);
        END

        ;WITH People AS
        (
            SELECT CAST(a.Id AS bigint) AS RowId, CAST(1 AS tinyint) AS RoleId, a.FirstName, a.LastName, a.Email
            FROM Event.Attendee AS a
            WHERE a.EventId = @EventId AND @Allowed = 1 AND @RoleFilter IN (0, 1)
              AND (@Search IS NULL OR a.Id IN (SELECT h.Id FROM @AttendeeHits AS h))
              AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3)
            UNION ALL
            SELECT CAST(s.Id AS bigint), CAST(2 AS tinyint), s.FirstName, s.LastName, CAST(NULL AS nvarchar(255))
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND @RoleFilter IN (0, 2)
              AND (@Search IS NULL OR s.Id IN (SELECT h.Id FROM @SpeakerHits AS h))
        )
        SELECT CASE WHEN p.RoleId = 1 THEN 'A' ELSE 'S' END + CAST(p.RowId AS varchar(12)) AS [Key], CONCAT(p.FirstName, N' ', p.LastName) AS Name, p.Email,
               CASE WHEN p.RoleId = 1 THEN N'Participant' ELSE N'Speaker' END AS Role
        FROM People AS p
        ORDER BY CASE WHEN @SortKey = 'role' AND @Desc = 0 THEN p.RoleId END ASC,
                 CASE WHEN @SortKey = 'role' AND @Desc = 1 THEN p.RoleId END DESC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 0 THEN p.LastName END ASC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 0 THEN p.FirstName END ASC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 1 THEN p.LastName END DESC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 1 THEN p.FirstName END DESC,
                 p.RoleId, p.RowId
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT (SELECT COUNT_BIG(*) FROM Event.Attendee AS a
                WHERE a.EventId = @EventId AND @Allowed = 1 AND @RoleFilter IN (0, 1)
                  AND (@Search IS NULL OR a.Id IN (SELECT h.Id FROM @AttendeeHits AS h))
                  AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3))
             + (SELECT COUNT_BIG(*) FROM Event.Speaker AS s
                WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND @RoleFilter IN (0, 2)
                  AND (@Search IS NULL OR s.Id IN (SELECT h.Id FROM @SpeakerHits AS h))) AS TotalCount
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- the templates of the event: system first
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT TOP (200) t.Id, t.Title, t.IsSystem, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasBackground
        FROM Event.BadgeTemplate AS t
        WHERE @Allowed = 1 AND t.EventId IS NULL
        UNION ALL
        SELECT TOP (200) t.Id, t.Title, t.IsSystem, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit)
        FROM Event.BadgeTemplate AS t
        WHERE @Allowed = 1 AND t.EventId = @EventId
        ORDER BY IsSystem DESC, Title, Id;
    END
    ELSE IF @ActionId = 3   -- one template
    BEGIN
        SELECT t.Id, t.Title, t.IsSystem, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasBackground
        FROM Event.BadgeTemplate AS t
        WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId);
    END
    ELSE IF @ActionId = 4   -- add a template
    BEGIN
        IF @Allowed = 0
            SET @Result = 0;
        ELSE IF EXISTS (SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.EventId = @EventId AND t.Title = LTRIM(RTRIM(@Title))
                        UNION ALL
                        SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.EventId IS NULL AND t.Title = LTRIM(RTRIM(@Title)))
            SET @Result = -23;
        ELSE
        BEGIN
            INSERT INTO Event.BadgeTemplate (EventId, Title, BodyText, TextColor, FontSize, Alignment, BackgroundFile, IsSystem, CreatedBy)
            VALUES (@EventId, LTRIM(RTRIM(@Title)), @BodyText, @TextColor, @FontSize, @Alignment, @FileName, 0, @UserId);
            SET @Result = CAST(SCOPE_IDENTITY() AS int);
        END

        SELECT @Result AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
    END
    ELSE IF @ActionId = 5   -- delete a template
    BEGIN
        SELECT @NewId = t.Id, @IsSystem = t.IsSystem, @Stale = t.BackgroundFile
        FROM Event.BadgeTemplate AS t
        WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId);

        IF @NewId IS NULL
            SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        ELSE IF @IsSystem = 1
            SELECT -24 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        ELSE
        BEGIN
            DELETE FROM Event.BadgeTemplate WHERE Id = @Id AND EventId = @EventId AND IsSystem = 0;
            SELECT 1 AS Result, @Stale AS FileName;
        END
    END
    ELSE IF @ActionId = 6   -- print data: the header with the template, then the people of the keys
    BEGIN
        SELECT e.Name AS EventName, ISNULL(loc.Name, N'') AS Location, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasBackground
        FROM dbo.Event AS e
        INNER JOIN Event.BadgeTemplate AS t ON t.Id = @Id AND (t.EventId IS NULL OR t.EventId = e.Id)
        LEFT JOIN Event.SupportData AS loc ON loc.Id = e.LocationId
        WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT CASE WHEN x.Kind = 'A' THEN 'A' ELSE 'S' END + CAST(x.RowId AS varchar(12)) AS [Key],
               CASE WHEN x.Kind = 'A' THEN CONCAT(a.FirstName, N' ', a.LastName) ELSE CONCAT(s.FirstName, N' ', s.LastName) END AS Name,
               CASE WHEN x.Kind = 'A' THEN N'Participant' ELSE N'Speaker' END AS Role
        FROM (SELECT TOP (200) CAST(k.[key] AS int) AS Position, LEFT(k.value, 1) AS Kind, TRY_CAST(SUBSTRING(k.value, 2, 9) AS int) AS RowId
              FROM OPENJSON(@Keys) AS k
              ORDER BY CAST(k.[key] AS int)) AS x
        LEFT JOIN Event.Attendee AS a ON x.Kind = 'A' AND a.Id = x.RowId AND a.EventId = @EventId AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3)
        LEFT JOIN Event.Speaker AS s ON x.Kind = 'S' AND s.Id = x.RowId AND s.EventId = @EventId AND s.IsDeleted = 0
        WHERE @Allowed = 1 AND (a.Id IS NOT NULL OR s.Id IS NOT NULL)
          AND EXISTS (SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.Id = @Id AND (t.EventId IS NULL OR t.EventId = @EventId))
        ORDER BY x.Position;
    END
    ELSE IF @ActionId = 7   -- the background file of a template
    BEGIN
        SELECT CAST(1 AS int) AS Result, t.BackgroundFile AS FileName
        FROM Event.BadgeTemplate AS t
        WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId)
        UNION ALL
        SELECT 0, CAST(NULL AS nvarchar(260))
        WHERE NOT EXISTS (SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId));
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
