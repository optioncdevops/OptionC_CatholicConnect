-- Donor.usp_DonorReport_Manage (text of 038), Donor.usp_DonationReport_Manage (035), Donor.usp_FailedDonationReport_Manage (036) and Donor.usp_GroupReport_Manage (037) version 2: the report grids are searched on
-- every column they show, not only the start of the donor's first or last name, e-mail, group, event or category (owner request, same approach as ../2.Script/168).
-- usp_DonorReport_Manage ActionId 2 (Donor List): the donor name (Last, First and First Last), Gender, Email, Phone Number (also masked), Address, City, State, Zip Code, Invited On, Group Associated, Donated Events,
-- Associated (Below 1 Year, 1 Year, n Years) and Funds Donated ($). ActionId 3 (Top Donors): the name, Phone Number, Email, Estimated Gifts Value and Funds Raised.
-- usp_DonationReport_Manage ActionId 1 to 4: the donor name, Email, Phone Number, Event Name, Category Name (organisation donations), Group Name (where the layout shows it), Relation Name (Donation By Family), Donated On,
-- Amount, and by kind: Donated As (cash / online reports) or Gift Type, Gift Quantity and Is Inkind (gift reports).
-- usp_FailedDonationReport_Manage: the donor name, Email, Phone Number, Event or Category, Group Name, Donated On, Failed Reason, Amount and by ActionId: Payment Type and Payment Status (Online) or Check Number (Check).
-- usp_GroupReport_Manage ActionId 2 (Donor Groups): Group Name, Group Type (Family Groups / Friends Groups), Group Purpose, Active Members and Inactive Members.
-- The wildcards of the typed text are escaped. The page and the TotalCount use the same predicate (each report fills one work table with the predicate, then pages and totals it). Nothing else changes: same parameters,
-- result sets, sorting, paging and every other ActionId as in 038, 035, 036 and 037. Dates are searched as MM/DD/YYYY and amounts as $1,234.50, the way the grids show them.
-- Cost: contains-match is not SARGable. Each report is scoped first (the organisation's members and donations, the organisation's groups), the date range filters stay in front, and the filter runs once on the work set.
-- The donation reports read Donor.fn_OrganizationDonation for the organisation, the largest set of the Donor service (all donations of an organisation in the chosen dates): check the plan on realistic volume.
-- Depends on: 038_Donor_DonorReportGroupScope.sql, 035_Donor_DonationReport.sql, 036_Donor_FailedDonationReport.sql, 037_Donor_GroupReport.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_DonorReport_Manage
    @ActionId         int,
    @OrgId            int,
    @UserId           int,
    @StateId          int            = NULL,
    @IsDeleted        bit            = NULL,
    @EventsFrom       int            = NULL,
    @EventsTo         int            = NULL,
    @AmountFrom       decimal(18, 2) = NULL,
    @AmountTo         decimal(18, 2) = NULL,
    @AssociationYears int            = NULL,
    @DateFrom         date           = NULL,
    @DateTo           date           = NULL,
    @PageNumber       int            = 1,
    @PageSize         int            = 10,
    @Search           nvarchar(100)  = NULL,
    @SortBy           varchar(50)    = NULL,
    @SortDescending   bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @DateToNext datetime = CASE WHEN @DateTo IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(@DateTo AS datetime)) END;

    IF @ActionId NOT IN (1, 2, 3)
        THROW 50001, 'Unknown ActionId.', 1;

    -- what every donor gave to the organisation (counted donations only): money, gift estimates, distinct events
    CREATE TABLE #Given (DonorId int NOT NULL PRIMARY KEY, Funds decimal(18, 2) NOT NULL, Gifts decimal(18, 2) NOT NULL, EventCount int NOT NULL);

    INSERT INTO #Given (DonorId, Funds, Gifts, EventCount)
    SELECT x.DonorId, SUM(CASE WHEN x.DonationTypeId <> 2 THEN x.Amount ELSE 0 END), SUM(CASE WHEN x.DonationTypeId = 2 THEN x.Amount ELSE 0 END),
           COUNT(DISTINCT CASE WHEN x.IsOrgDonation = 0 THEN x.EventId END)
    FROM Donor.fn_OrganizationDonation(@OrgId) AS x
    WHERE x.DonorId > 0
    GROUP BY x.DonorId;

    IF @ActionId IN (1, 2)
    BEGIN
        -- the listed members: role 2 or 3 with Donor access; an OptionC user only when he gave (legacy)
        CREATE TABLE #Member (DonorId int NOT NULL PRIMARY KEY, IsOptionCUser bit NOT NULL, IsDeleted bit NOT NULL, MemberSince datetime NULL,
                              AssociationYears int NOT NULL);

        INSERT INTO #Member (DonorId, IsOptionCUser, IsDeleted, MemberSince, AssociationYears)
        SELECT m.UserId, CAST(CASE WHEN m.IsHome = 1 THEN ISNULL(u.IsOptionCUser, 0) ELSE ISNULL(r.IsOptionCUser, 0) END AS bit),
               CAST(CASE WHEN m.IsDeleted = 1 OR m.IsAccountDeleted = 1 THEN 1 ELSE 0 END AS bit), m.MemberSince,
               CASE WHEN m.MemberSince IS NULL THEN 0
                    ELSE DATEDIFF(YEAR, m.MemberSince, @Today) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, m.MemberSince, @Today), CAST(m.MemberSince AS date)) > @Today THEN 1 ELSE 0 END END
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        LEFT JOIN Donor.Ref_DonorDetails AS r ON r.Ref_DonorId = m.RefId AND m.IsHome = 0
        WHERE m.RoleId IN (2, 3) AND m.IsDMSAccess = 1;

        DELETE mb FROM #Member AS mb WHERE mb.IsOptionCUser = 1 AND NOT EXISTS (SELECT 1 FROM #Given AS g WHERE g.DonorId = mb.DonorId);

        UPDATE #Member SET AssociationYears = 0 WHERE AssociationYears < 0;
    END

    IF @ActionId = 1        -- filter bounds
    BEGIN
        SELECT (SELECT COUNT(1) FROM Donor.Event AS e WHERE e.OrgId = @OrgId AND e.IsDeleted = 0) AS EventsCount,
               ISNULL((SELECT MAX(g.Funds) FROM #Given AS g INNER JOIN #Member AS mb ON mb.DonorId = g.DonorId), 0) AS MaxAmountDonated,
               ISNULL((SELECT MAX(mb.AssociationYears) FROM #Member AS mb), 0) AS YearCount;
    END
    ELSE IF @ActionId = 2   -- Donor List
    BEGIN
        SELECT mb.DonorId,
               CASE WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
               mb.IsOptionCUser,
               CASE WHEN ISNULL(u.Gender, 0) IN (0, 1) THEN 'Male' WHEN u.Gender = 2 THEN 'Female' ELSE 'Others' END AS GenderName,
               ISNULL(u.Email, '') AS Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber, ISNULL(u.PhysicalAddress1, '') AS Address,
               ISNULL(u.PhysicalCity, '') AS City, ISNULL(st.StateName, '') AS StateName, ISNULL(u.PhysicalZipCode, '') AS ZipCode,
               mb.MemberSince AS InvitedOn, ISNULL(gc.GroupCount, 0) AS GroupCount, ISNULL(g.EventCount, 0) AS DonatedEventCount,
               mb.AssociationYears, ISNULL(g.Funds, 0) AS FundsDonated
        INTO #List
        FROM #Member AS mb
        INNER JOIN dbo.UserDetails AS u ON u.UserId = mb.DonorId
        LEFT JOIN #Given AS g ON g.DonorId = mb.DonorId
        LEFT JOIN dbo.States_Full AS st ON st.ID = u.PhysicalState
        OUTER APPLY (SELECT COUNT(1) AS GroupCount
                     FROM Donor.DonorGroupMembers AS gm
                     INNER JOIN Donor.GroupsDetails AS gd ON gd.GroupId = gm.GroupId
                     WHERE gm.DonorId = mb.DonorId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND ISNULL(gm.IsDeleted, 0) = 0
                       AND gd.OrgId = @OrgId AND ISNULL(gd.IsDeleted, 0) = 0 AND ISNULL(gd.IsOptionCGroup, 0) = 0) AS gc
        WHERE (@IsDeleted IS NULL OR mb.IsDeleted = @IsDeleted)
          AND (@StateId IS NULL OR u.PhysicalState = @StateId)
          AND (@EventsFrom IS NULL OR ISNULL(g.EventCount, 0) >= @EventsFrom)
          AND (@EventsTo IS NULL OR ISNULL(g.EventCount, 0) <= @EventsTo)
          AND (@AmountFrom IS NULL OR ISNULL(g.Funds, 0) >= @AmountFrom)
          AND (@AmountTo IS NULL OR ISNULL(g.Funds, 0) <= @AmountTo)
          AND (@AssociationYears IS NULL OR mb.AssociationYears = @AssociationYears)
          AND (@DateFrom IS NULL OR mb.MemberSince >= @DateFrom)
          AND (@DateToNext IS NULL OR mb.MemberSince < @DateToNext)
          AND (@Pattern IS NULL OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern OR CASE WHEN ISNULL(u.Gender, 0) IN (0, 1) THEN N'Male' WHEN u.Gender = 2 THEN N'Female' ELSE N'Others' END LIKE @Pattern OR u.Email LIKE @Pattern OR (u.PhoneNumber LIKE @Pattern OR (LEN(u.PhoneNumber) = 10 AND u.PhoneNumber NOT LIKE N'%[^0-9]%' AND (N'(' + LEFT(u.PhoneNumber, 3) + N') ' + SUBSTRING(u.PhoneNumber, 4, 3) + N'-' + RIGHT(u.PhoneNumber, 4)) LIKE @Pattern))
               OR u.PhysicalAddress1 LIKE @Pattern OR u.PhysicalCity LIKE @Pattern OR st.StateName LIKE @Pattern OR u.PhysicalZipCode LIKE @Pattern
               OR CONVERT(nvarchar(10), mb.MemberSince, 101) LIKE @Pattern OR CAST(ISNULL(gc.GroupCount, 0) AS nvarchar(20)) LIKE @Pattern OR CAST(ISNULL(g.EventCount, 0) AS nvarchar(20)) LIKE @Pattern OR CASE WHEN mb.AssociationYears < 1 THEN N'Below 1 Year' WHEN mb.AssociationYears = 1 THEN N'1 Year' ELSE CAST(mb.AssociationYears AS nvarchar(10)) + N' Years' END LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(ISNULL(g.Funds, 0) AS money), 1)) LIKE @Pattern)
        OPTION (RECOMPILE);

        SELECT l.DonorId, l.DonorName, l.IsOptionCUser, l.GenderName, l.Email, l.PhoneNumber, l.Address, l.City, l.StateName, l.ZipCode, l.InvitedOn,
               l.GroupCount, l.DonatedEventCount, l.AssociationYears, l.FundsDonated
        FROM #List AS l
        ORDER BY CASE WHEN @SortBy = 'joined' AND @SortDescending = 0 THEN l.InvitedOn END ASC,
                 CASE WHEN @SortBy = 'joined' AND @SortDescending = 1 THEN l.InvitedOn END DESC,
                 CASE WHEN @SortBy = 'events' AND @SortDescending = 0 THEN l.DonatedEventCount END ASC,
                 CASE WHEN @SortBy = 'events' AND @SortDescending = 1 THEN l.DonatedEventCount END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN l.FundsDonated END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN l.FundsDonated END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('joined', 'events', 'amount') AND @SortDescending = 0 THEN l.DonorName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('joined', 'events', 'amount') AND @SortDescending = 1 THEN l.DonorName END DESC,
                 l.DonorId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(l.FundsDonated), 0) AS TotalAmount FROM #List AS l;
    END
    ELSE                    -- 3 Top Donors
    BEGIN
        SELECT g.DonorId,
               CASE WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
               ISNULL(u.PhoneNumber, '') AS PhoneNumber, u.Email, g.Gifts AS EstimatedGiftsValue, g.Funds AS FundsRaised
        INTO #Top
        FROM #Given AS g
        INNER JOIN dbo.UserDetails AS u ON u.UserId = g.DonorId
        WHERE ISNULL(u.Email, '') <> ''
          AND (@Pattern IS NULL OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern OR (u.PhoneNumber LIKE @Pattern OR (LEN(u.PhoneNumber) = 10 AND u.PhoneNumber NOT LIKE N'%[^0-9]%' AND (N'(' + LEFT(u.PhoneNumber, 3) + N') ' + SUBSTRING(u.PhoneNumber, 4, 3) + N'-' + RIGHT(u.PhoneNumber, 4)) LIKE @Pattern)) OR u.Email LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(g.Gifts AS money), 1)) LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(g.Funds AS money), 1)) LIKE @Pattern)
        OPTION (RECOMPILE);

        SELECT t.DonorId, t.DonorName, t.PhoneNumber, t.Email, t.EstimatedGiftsValue, t.FundsRaised
        FROM #Top AS t
        ORDER BY CASE WHEN @SortBy = 'funds' AND @SortDescending = 0 THEN t.FundsRaised END ASC,
                 CASE WHEN @SortBy = 'funds' AND @SortDescending = 1 THEN t.FundsRaised END DESC,
                 CASE WHEN @SortBy = 'gifts' AND @SortDescending = 0 THEN t.EstimatedGiftsValue END ASC,
                 CASE WHEN @SortBy = 'gifts' AND @SortDescending = 1 THEN t.EstimatedGiftsValue END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('funds', 'gifts') AND @SortDescending = 0 THEN t.DonorName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('funds', 'gifts') AND @SortDescending = 1 THEN t.DonorName END DESC,
                 t.DonorId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(t.FundsRaised), 0) AS TotalFunds, ISNULL(SUM(t.EstimatedGiftsValue), 0) AS TotalGifts FROM #Top AS t;
    END
END

GO

CREATE OR ALTER PROCEDURE Donor.usp_DonationReport_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @Kind           int           = 1,
    @DonorTypeId    int           = 1,
    @EventId        int           = NULL,
    @EventStatusId  int           = NULL,
    @CategoryId     int           = NULL,
    @GroupId        int           = NULL,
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
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @DateToNext datetime = CASE WHEN @DateTo IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(@DateTo AS datetime)) END;
    DECLARE @Found bit = 1;

    IF @ActionId NOT IN (1, 2, 3, 4)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1 AND @EventId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Donor.Event AS e WHERE e.EventId = @EventId AND e.OrgId = @OrgId)
        SET @Found = 0;
    ELSE IF @ActionId = 2 AND @CategoryId IS NOT NULL
            AND NOT EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c WHERE c.CategoryId = @CategoryId AND c.OrgId IN (@OrgId, -1))
        SET @Found = 0;
    ELSE IF @ActionId = 3 AND NOT EXISTS (SELECT 1 FROM Donor.GroupsDetails AS g
                                          WHERE g.GroupId = @GroupId AND g.OrgId = @OrgId AND ISNULL(g.IsDeleted, 0) = 0
                                            AND ISNULL(g.IsOptionCGroup, 0) = 0 AND g.IsFamilyGroup = 1)
        SET @Found = 0;
    ELSE IF @ActionId = 4 AND NOT EXISTS (SELECT 1 FROM Donor.fn_OrganizationMember(@OrgId) AS m WHERE m.UserId = @DonorId)
        SET @Found = 0;

    SELECT @Found AS Found;

    SELECT x.SourceId, x.RecordId, x.LineId, x.DonorId,
           CASE WHEN u.UserId IS NULL THEN '' WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
           ISNULL(u.Email, '') AS Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber, x.EventId, CAST(ISNULL(ev.EventName, '') AS nvarchar(200)) AS EventName,
           x.IsOrgDonation, x.CategoryId, ISNULL(cat.CategoryName, '') AS CategoryName, x.GroupId, ISNULL(g.GroupName, '') AS GroupName,
           CASE WHEN x.DonationTypeId = 2 THEN '' ELSE CASE x.DonationTypeId WHEN 1 THEN 'By Cash' WHEN 3 THEN 'By Check' WHEN 4 THEN 'By CC' WHEN 5 THEN 'By eCheck' ELSE '-' END END AS DonatedAs,
           x.IsInKind,
           CAST(CASE WHEN x.DonationTypeId <> 2 THEN '' WHEN x.IsInKind = 1 THEN ISNULL(it.ItemName, '') ELSE ISNULL(x.GiftType, '') END AS nvarchar(100)) AS GiftType,
           x.Quantity, x.DonatedOn, x.Amount,
           CAST('' AS varchar(50)) AS RelationName
    INTO #Rows
    FROM Donor.fn_OrganizationDonation(@OrgId) AS x
    LEFT JOIN Donor.Event AS ev ON ev.EventId = x.EventId AND x.IsOrgDonation = 0
    LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = x.CategoryId AND x.IsOrgDonation = 1
    LEFT JOIN Donor.EventItem AS it ON it.ItemId = x.ItemId
    LEFT JOIN dbo.UserDetails AS u ON u.UserId = x.DonorId
    LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = x.GroupId AND x.GroupId > 0
    WHERE @Found = 1
      AND ((@Kind = 1 AND x.DonationTypeId <> 2) OR (@Kind = 2 AND x.DonationTypeId = 2))
      AND (@DateFrom IS NULL OR x.DonatedOn >= @DateFrom)
      AND (@DateToNext IS NULL OR x.DonatedOn < @DateToNext)
      AND ((@ActionId = 1 AND x.IsOrgDonation = 0 AND x.DonorTypeId = @DonorTypeId
            AND (@EventId IS NULL OR x.EventId = @EventId)
            AND (@EventStatusId IS NULL OR CASE WHEN ev.StatusId = 2 AND ev.EndDate < @Today THEN 3 ELSE ev.StatusId END = @EventStatusId))
        OR (@ActionId = 2 AND x.IsOrgDonation = 1 AND x.DonorTypeId = @DonorTypeId AND (@CategoryId IS NULL OR x.CategoryId = @CategoryId))
        OR (@ActionId = 3 AND x.DonorTypeId = 2 AND x.GroupId = @GroupId)
        OR (@ActionId = 4 AND x.DonorId = @DonorId))
      AND (@Pattern IS NULL
        OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern OR u.Email LIKE @Pattern OR (u.PhoneNumber LIKE @Pattern OR (LEN(u.PhoneNumber) = 10 AND u.PhoneNumber NOT LIKE N'%[^0-9]%' AND (N'(' + LEFT(u.PhoneNumber, 3) + N') ' + SUBSTRING(u.PhoneNumber, 4, 3) + N'-' + RIGHT(u.PhoneNumber, 4)) LIKE @Pattern))
        OR (@ActionId IN (1, 3, 4) AND ev.EventName LIKE @Pattern)
        OR (@ActionId IN (2, 3, 4) AND cat.CategoryName LIKE @Pattern)
        OR (@ActionId IN (1, 2) AND @DonorTypeId = 2 AND g.GroupName LIKE @Pattern) OR (@ActionId = 4 AND g.GroupName LIKE @Pattern)
        OR (@ActionId = 3 AND (SELECT TOP (1) rt.RelationType FROM Donor.DonorGroupMembers AS gm INNER JOIN dbo.RelationTypes AS rt ON rt.RelationId = gm.RelationType WHERE gm.GroupId = @GroupId AND gm.DonorId = x.DonorId ORDER BY ISNULL(gm.IsDeleted, 0), gm.GMemberId DESC) LIKE @Pattern)
        OR CONVERT(nvarchar(10), x.DonatedOn, 101) LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(x.Amount AS money), 1)) LIKE @Pattern
        OR (@Kind = 1 AND CASE x.DonationTypeId WHEN 1 THEN N'By Cash' WHEN 3 THEN N'By Check' WHEN 4 THEN N'By CC' WHEN 5 THEN N'By eCheck' END LIKE @Pattern)
        OR (@Kind = 2 AND (CASE WHEN x.IsInKind = 1 THEN it.ItemName ELSE x.GiftType END LIKE @Pattern OR CAST(x.Quantity AS nvarchar(20)) LIKE @Pattern OR (@ActionId = 1 AND CASE WHEN x.IsInKind = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern))))
    OPTION (RECOMPILE);

    IF @ActionId = 1        -- Event Based: grouped by event (and group), fixed order
        SELECT r.SourceId, r.RecordId, r.LineId, r.DonorId, r.DonorName, r.Email, r.PhoneNumber, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryId,
               r.CategoryName, r.GroupId, r.GroupName, r.DonatedAs, r.IsInKind, r.GiftType, r.Quantity, r.DonatedOn, r.Amount,
               SUM(r.Amount) OVER (PARTITION BY r.EventId) AS EventTotal, SUM(r.Amount) OVER (PARTITION BY r.EventId, r.GroupId) AS GroupTotal
        FROM #Rows AS r
        ORDER BY r.EventName, r.EventId, r.GroupName, r.GroupId, r.DonorName, r.DonatedOn DESC, r.SourceId, r.RecordId DESC, r.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
    ELSE IF @ActionId = 2   -- Organization Based: grouped by category (and group), fixed order
        SELECT r.SourceId, r.RecordId, r.LineId, r.DonorId, r.DonorName, r.Email, r.PhoneNumber, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryId,
               r.CategoryName, r.GroupId, r.GroupName, r.DonatedAs, r.IsInKind, r.GiftType, r.Quantity, r.DonatedOn, r.Amount,
               SUM(r.Amount) OVER (PARTITION BY r.CategoryId) AS CategoryTotal, SUM(r.Amount) OVER (PARTITION BY r.CategoryId, r.GroupId) AS GroupTotal
        FROM #Rows AS r
        ORDER BY r.CategoryName, r.CategoryId, r.GroupName, r.GroupId, r.DonorName, r.DonatedOn DESC, r.SourceId, r.RecordId DESC, r.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
    ELSE IF @ActionId = 3   -- Donation By Family: the member's relation in the group
    BEGIN
        UPDATE r
        SET RelationName = ISNULL(rel.RelationType, '-')
        FROM #Rows AS r
        OUTER APPLY (SELECT TOP (1) rt.RelationType
                     FROM Donor.DonorGroupMembers AS gm
                     INNER JOIN dbo.RelationTypes AS rt ON rt.RelationId = gm.RelationType
                     WHERE gm.GroupId = @GroupId AND gm.DonorId = r.DonorId
                     ORDER BY ISNULL(gm.IsDeleted, 0), gm.GMemberId DESC) AS rel;

        SELECT r.SourceId, r.RecordId, r.LineId, r.DonorId, r.DonorName, r.Email, r.PhoneNumber, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryId,
               r.CategoryName, r.GroupId, r.GroupName, r.DonatedAs, r.IsInKind, r.GiftType, r.Quantity, r.DonatedOn, r.Amount, r.RelationName
        FROM #Rows AS r
        ORDER BY CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN r.DonatedOn END ASC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 1 THEN r.DonatedOn END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN r.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN r.Amount END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('date', 'amount') AND @SortDescending = 0 THEN r.DonorName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('date', 'amount') AND @SortDescending = 1 THEN r.DonorName END DESC,
                 r.DonatedOn DESC, r.SourceId, r.RecordId DESC, r.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
    END
    ELSE                    -- 4 Donation By Individuals
        SELECT r.SourceId, r.RecordId, r.LineId, r.DonorId, r.DonorName, r.Email, r.PhoneNumber, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryId,
               r.CategoryName, r.GroupId, r.GroupName, r.DonatedAs, r.IsInKind, r.GiftType, r.Quantity, r.DonatedOn, r.Amount
        FROM #Rows AS r
        ORDER BY CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN r.DonatedOn END ASC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 1 THEN r.DonatedOn END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN r.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN r.Amount END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('date', 'amount') AND @SortDescending = 0 THEN CASE WHEN r.IsOrgDonation = 1 THEN CAST(r.CategoryName AS nvarchar(200)) ELSE r.EventName END END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('date', 'amount') AND @SortDescending = 1 THEN CASE WHEN r.IsOrgDonation = 1 THEN CAST(r.CategoryName AS nvarchar(200)) ELSE r.EventName END END DESC,
                 r.DonatedOn DESC, r.SourceId, r.RecordId DESC, r.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

    SELECT COUNT(1) AS TotalCount, ISNULL(SUM(r.Amount), 0) AS TotalAmount FROM #Rows AS r;
END

GO

CREATE OR ALTER PROCEDURE Donor.usp_FailedDonationReport_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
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
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @DateToNext datetime = CASE WHEN @DateTo IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(@DateTo AS datetime)) END;

    IF @ActionId NOT IN (1, 2)
        THROW 50001, 'Unknown ActionId.', 1;

    CREATE TABLE #Failed (RecordId int NOT NULL PRIMARY KEY, DonorId int NOT NULL, GroupId int NOT NULL, EventId int NOT NULL, IsOrgDonation bit NOT NULL,
                          CategoryId int NOT NULL, DonatedOn datetime NULL, PaymentType varchar(50) NOT NULL, PaymentStatusId int NOT NULL,
                          FailedReason nvarchar(500) NOT NULL, ChequeNumber varchar(30) NOT NULL, Amount decimal(18, 2) NOT NULL);

    IF @ActionId = 1        -- Online Donations: completed, neither Funded nor Pending (legacy rule, owner Q2)
    BEGIN
        INSERT INTO #Failed
        SELECT d.DonationId, ISNULL(d.DonorId, 0), CASE WHEN d.DonorTypeId = 2 THEN ISNULL(d.DonatedBy, 0) ELSE 0 END, d.EventId, 0, 0, d.TransactionOn,
               ISNULL(NULLIF(d.PaymentMethod, ''), '-'), d.PaymentStatusId, ISNULL(d.FailedReason, ''), '', ISNULL(d.Amount, 0)
        FROM Donor.Event AS e
        INNER JOIN Donor.Donations AS d ON d.EventId = e.EventId
        WHERE e.OrgId = @OrgId AND d.PaymentStatusId NOT IN (3, 7) AND d.IsTransactionCompleted = 1
          AND (@DateFrom IS NULL OR d.TransactionOn >= @DateFrom)
          AND (@DateToNext IS NULL OR d.TransactionOn < @DateToNext);

        INSERT INTO #Failed
        SELECT d.DonationId, ISNULL(d.DonorId, 0), CASE WHEN d.DonorTypeId = 2 THEN ISNULL(d.DonatedBy, 0) ELSE 0 END, 0, 1, ISNULL(d.OrgDonationCategoryId, 0),
               d.TransactionOn, ISNULL(NULLIF(d.PaymentMethod, ''), '-'), d.PaymentStatusId, ISNULL(d.FailedReason, ''), '', ISNULL(d.Amount, 0)
        FROM Donor.Donations AS d
        WHERE d.DonateToOrgId = @OrgId AND d.EventId = 0 AND d.PaymentStatusId NOT IN (3, 7) AND d.IsTransactionCompleted = 1
          AND (@DateFrom IS NULL OR d.TransactionOn >= @DateFrom)
          AND (@DateToNext IS NULL OR d.TransactionOn < @DateToNext);
    END
    ELSE                    -- 2 Check Donations: rejected in-hand cheques
        INSERT INTO #Failed
        SELECT q.Ref_InHandChequeId, ISNULL(h.DonatedDonorId, 0), ISNULL(h.DonatedByGroup, 0), ISNULL(h.EventId, 0), CAST(ISNULL(h.IsOrgDonation, 0) AS bit),
               ISNULL(h.OrgDonationCategoryId, 0), CAST(q.SubmittedOn AS datetime), '', 0, ISNULL(q.Reason, ''), ISNULL(q.ChequeNumber, ''),
               ISNULL(q.ChequeAmount, 0)
        FROM Donor.InKindOrCashInHand AS h
        INNER JOIN Donor.Ref_InHandChequeDetails AS q ON q.Ref_InHandId = h.InHandId
        WHERE h.OrganizationId = @OrgId AND h.DonationType = 3 AND q.IsChequeStatus = 2
          AND (@DateFrom IS NULL OR q.SubmittedOn >= @DateFrom)
          AND (@DateTo IS NULL OR q.SubmittedOn <= @DateTo);

    SELECT f.RecordId, f.DonorId,
           CASE WHEN u.UserId IS NULL THEN '' WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
           ISNULL(u.Email, '') AS Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber, f.EventId, CAST(ISNULL(ev.EventName, '') AS nvarchar(200)) AS EventName,
           f.IsOrgDonation, ISNULL(cat.CategoryName, '') AS CategoryName, f.GroupId, ISNULL(g.GroupName, '') AS GroupName, f.DonatedOn, f.PaymentType,
           f.PaymentStatusId, CASE WHEN @ActionId = 2 THEN '' ELSE ISNULL(ps.StatusName, '-') END AS PaymentStatusName, f.FailedReason, f.ChequeNumber,
           f.Amount
    INTO #Shown
    FROM #Failed AS f
    LEFT JOIN dbo.UserDetails AS u ON u.UserId = f.DonorId
    LEFT JOIN Donor.Event AS ev ON ev.EventId = f.EventId AND f.IsOrgDonation = 0
    LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = f.CategoryId AND f.IsOrgDonation = 1
    LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = f.GroupId AND f.GroupId > 0
    LEFT JOIN Donor.PaymentStatus AS ps ON ps.PaymentStatusId = f.PaymentStatusId
    WHERE @Pattern IS NULL OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern OR u.Email LIKE @Pattern OR (u.PhoneNumber LIKE @Pattern OR (LEN(u.PhoneNumber) = 10 AND u.PhoneNumber NOT LIKE N'%[^0-9]%' AND (N'(' + LEFT(u.PhoneNumber, 3) + N') ' + SUBSTRING(u.PhoneNumber, 4, 3) + N'-' + RIGHT(u.PhoneNumber, 4)) LIKE @Pattern))
       OR (f.IsOrgDonation = 0 AND ev.EventName LIKE @Pattern) OR (f.IsOrgDonation = 1 AND cat.CategoryName LIKE @Pattern) OR g.GroupName LIKE @Pattern OR CONVERT(nvarchar(10), f.DonatedOn, 101) LIKE @Pattern OR f.FailedReason LIKE @Pattern
       OR (@ActionId = 1 AND (CASE WHEN LOWER(f.PaymentType) IN (N'4', N'credit card', N'credit') THEN N'Credit Card' WHEN LOWER(f.PaymentType) IN (N'5', N'echeck') THEN N'eCheck' END LIKE @Pattern OR ps.StatusName LIKE @Pattern))
       OR (@ActionId = 2 AND f.ChequeNumber LIKE @Pattern)
       OR (N'$' + CONVERT(nvarchar(40), CAST(f.Amount AS money), 1)) LIKE @Pattern;

    SELECT s.RecordId, s.DonorId, s.DonorName, s.Email, s.PhoneNumber, s.EventId, s.EventName, s.IsOrgDonation, s.CategoryName, s.GroupId, s.GroupName,
           s.DonatedOn, s.PaymentType, s.PaymentStatusId, s.PaymentStatusName, s.FailedReason, s.ChequeNumber, s.Amount
    FROM #Shown AS s
    ORDER BY CASE WHEN @SortBy = 'donor' AND @SortDescending = 0 THEN s.DonorName END ASC,
             CASE WHEN @SortBy = 'donor' AND @SortDescending = 1 THEN s.DonorName END DESC,
             CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN s.Amount END ASC,
             CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN s.Amount END DESC,
             CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN s.DonatedOn END ASC,
             CASE WHEN ISNULL(@SortBy, '') NOT IN ('donor', 'amount') AND NOT (@SortBy = 'date' AND @SortDescending = 0) THEN s.DonatedOn END DESC,
             s.RecordId DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

    SELECT COUNT(1) AS TotalCount, ISNULL(SUM(s.Amount), 0) AS TotalAmount FROM #Shown AS s;
END

GO

CREATE OR ALTER PROCEDURE Donor.usp_GroupReport_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @GroupId        int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- group picker
        SELECT g.GroupId, ISNULL(g.GroupName, '') AS GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.GroupsDetails AS g
        WHERE g.OrgId = @OrgId AND ISNULL(g.IsDeleted, 0) = 0 AND ISNULL(g.IsOptionCGroup, 0) = 0
        ORDER BY g.GroupName, g.GroupId;
    ELSE IF @ActionId = 2   -- Donor Groups
    BEGIN
        DECLARE @Found bit = CASE WHEN @GroupId IS NULL OR EXISTS (SELECT 1 FROM Donor.GroupsDetails AS g
                                                                    WHERE g.GroupId = @GroupId AND g.OrgId = @OrgId AND ISNULL(g.IsDeleted, 0) = 0
                                                                      AND ISNULL(g.IsOptionCGroup, 0) = 0) THEN 1 ELSE 0 END;

        SELECT @Found AS Found;

        SELECT g.GroupId, ISNULL(g.GroupName, '') AS GroupName, ISNULL(g.Purpose, '') AS Purpose, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup,
               ISNULL(c.ActiveCount, 0) AS ActiveCount, ISNULL(c.InactiveCount, 0) AS InactiveCount
        INTO #Groups
        FROM Donor.GroupsDetails AS g
        OUTER APPLY (SELECT SUM(CASE WHEN gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 THEN 1 ELSE 0 END) AS ActiveCount,
                            SUM(CASE WHEN gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 THEN 0 ELSE 1 END) AS InactiveCount
                     FROM Donor.DonorGroupMembers AS gm
                     WHERE gm.GroupId = g.GroupId AND ISNULL(gm.IsDeleted, 0) = 0 AND gm.DonorId <> 0) AS c
        WHERE @Found = 1 AND g.OrgId = @OrgId AND ISNULL(g.IsDeleted, 0) = 0 AND ISNULL(g.IsOptionCGroup, 0) = 0
          AND (@GroupId IS NULL OR g.GroupId = @GroupId)
          AND (@Pattern IS NULL OR g.GroupName LIKE @Pattern OR CASE WHEN ISNULL(g.IsFamilyGroup, 0) = 1 THEN N'Family Groups' ELSE N'Friends Groups' END LIKE @Pattern OR g.Purpose LIKE @Pattern
               OR CAST(ISNULL(c.ActiveCount, 0) AS nvarchar(20)) LIKE @Pattern OR CAST(ISNULL(c.InactiveCount, 0) AS nvarchar(20)) LIKE @Pattern)
        OPTION (RECOMPILE);

        SELECT r.GroupId, r.GroupName, r.Purpose, r.IsFamilyGroup, r.ActiveCount, r.InactiveCount
        FROM #Groups AS r
        ORDER BY r.IsFamilyGroup DESC,
                 CASE WHEN @SortBy = 'active' AND @SortDescending = 0 THEN r.ActiveCount END ASC,
                 CASE WHEN @SortBy = 'active' AND @SortDescending = 1 THEN r.ActiveCount END DESC,
                 CASE WHEN @SortBy = 'inactive' AND @SortDescending = 0 THEN r.InactiveCount END ASC,
                 CASE WHEN @SortBy = 'inactive' AND @SortDescending = 1 THEN r.InactiveCount END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('active', 'inactive') AND @SortDescending = 0 THEN r.GroupName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('active', 'inactive') AND @SortDescending = 1 THEN r.GroupName END DESC,
                 r.GroupId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Groups AS r;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO
