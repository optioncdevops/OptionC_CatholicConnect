namespace CatholicConnect.Parish.API.Tests.Validators.WorshipPlanner
{
    /// <summary>
    /// Tests for the worship planner validators: a valid service, clone, update, query, settings, schedule item, rehearsal, team and role pass; every rule gives
    /// its catalog message (the rules stop at the first failure of a field); every length passes at its limit and fails one character above it; the end of a
    /// service, of each settings pair and of a rehearsal must be after its start; the order number is 1 to 999 and the status 1 to 4; an item has at most twenty
    /// distinct positive songs and a team at most a hundred valid members with each user once; the identifiers are positive (a role may be 0 for an add); the
    /// two list queries keep the paging rules and accept only their own sort columns.
    /// </summary>
    public class WorshipPlannerValidatorTests
    {
        /// <summary>Gets the settings pairs as the start and end property names.</summary>
        public static TheoryData<string, string> SettingPairs { get; } = new()
        {
            { nameof(WorshipSettingDTO.WeekdayMassStartsAt), nameof(WorshipSettingDTO.WeekdayMassEndsAt) },
            { nameof(WorshipSettingDTO.WeekdayRehearsalStartsAt), nameof(WorshipSettingDTO.WeekdayRehearsalEndsAt) },
            { nameof(WorshipSettingDTO.SundayMassStartsAt), nameof(WorshipSettingDTO.SundayMassEndsAt) },
            { nameof(WorshipSettingDTO.SundayRehearsalStartsAt), nameof(WorshipSettingDTO.SundayRehearsalEndsAt) },
            { nameof(WorshipSettingDTO.SpecialMassStartsAt), nameof(WorshipSettingDTO.SpecialMassEndsAt) },
            { nameof(WorshipSettingDTO.SpecialRehearsalStartsAt), nameof(WorshipSettingDTO.SpecialRehearsalEndsAt) }
        };

        /// <summary>Gets identifiers that are not positive.</summary>
        public static TheoryData<int> NonPositive { get; } = [0, -1];

        /// <summary>Gets statuses outside 1 to 4.</summary>
        public static TheoryData<int> BadStatuses { get; } = [0, 5, 255];

        /// <summary>Gets every valid status.</summary>
        public static TheoryData<int> Statuses { get; } = [1, 2, 3, 4];

        #region Builders

        /// <summary>Fills the shared columns of a service form with valid values.</summary>
        /// <typeparam name="T">The form type.</typeparam>
        /// <param name="input">The form.</param>
        /// <returns>The same form.</returns>
        private static T Fill<T>(T input)
            where T : WorshipServiceBaseDTO
        {
            input.Title = "Sunday Mass";
            input.ServiceDate = new DateTime(2026, 11, 29);
            input.StartsAt = new TimeSpan(9, 0, 0);
            input.EndsAt = new TimeSpan(10, 30, 0);
            input.Place = "Main Church";
            input.ScheduleMemo = "<p>Entrance</p>";
            return input;
        }

        /// <summary>A valid add form of a service.</summary>
        /// <returns>The form.</returns>
        private static WorshipServiceDTO Service()
        {
            return Fill(new WorshipServiceDTO());
        }

        /// <summary>Fills the shared columns of a schedule item form with valid values.</summary>
        /// <typeparam name="T">The form type.</typeparam>
        /// <param name="input">The form.</param>
        /// <returns>The same form.</returns>
        private static T FillItem<T>(T input)
            where T : WorshipServiceItemBaseDTO
        {
            input.Title = "Entrance Hymn";
            input.Duration = "5 Minutes";
            input.OrderNo = 1;
            input.TeamId = 4;
            input.LedBy = "Choir";
            input.StatusId = 1;
            input.SongIds = [5, 6];
            return input;
        }

        /// <summary>A valid add form of a schedule item.</summary>
        /// <returns>The form.</returns>
        private static WorshipServiceItemDTO Item()
        {
            return FillItem(new WorshipServiceItemDTO { ServiceId = 3 });
        }

        /// <summary>Fills the shared columns of a rehearsal form with valid values.</summary>
        /// <typeparam name="T">The form type.</typeparam>
        /// <param name="input">The form.</param>
        /// <returns>The same form.</returns>
        private static T FillRehearsal<T>(T input)
            where T : RehearsalBaseDTO
        {
            input.ItemId = 9;
            input.Title = "Choir Practice";
            input.RehearsalDate = new DateTime(2026, 11, 27);
            input.StartsAt = new TimeSpan(18, 0, 0);
            input.EndsAt = new TimeSpan(19, 0, 0);
            input.StatusId = 1;
            input.Description = "Bring the new hymn book.";
            return input;
        }

        /// <summary>A valid add form of a rehearsal.</summary>
        /// <returns>The form.</returns>
        private static RehearsalDTO Rehearsal()
        {
            return FillRehearsal(new RehearsalDTO { ServiceId = 3 });
        }

        /// <summary>A number of valid members with distinct users.</summary>
        /// <param name="count">The number of members.</param>
        /// <returns>The members.</returns>
        private static List<WorshipTeamMemberDTO> Members(int count)
        {
            return [.. Enumerable.Range(1, count).Select(user => new WorshipTeamMemberDTO { UserId = user, RoleId = 2, IsActive = user % 2 == 0 })];
        }

        /// <summary>A valid add form of a parish-level team.</summary>
        /// <returns>The form.</returns>
        private static WorshipTeamDTO Team()
        {
            return new WorshipTeamDTO { Name = "Choir", Description = "The parish choir.", Members = Members(2) };
        }

        #endregion Builders

        #region Messages

        /// <summary>The messages of a validator for a value.</summary>
        /// <typeparam name="T">The validated type.</typeparam>
        /// <param name="validator">The validator.</param>
        /// <param name="input">The value.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages<T>(FluentValidation.AbstractValidator<T> validator, T input)
        {
            return [.. validator.Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a service add form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(WorshipServiceDTO input)
        {
            return Messages(new WorshipServiceDTOValidator(), input);
        }

        /// <summary>The messages of a schedule item add form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(WorshipServiceItemDTO input)
        {
            return Messages(new WorshipServiceItemDTOValidator(), input);
        }

        /// <summary>The messages of a rehearsal add form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(RehearsalDTO input)
        {
            return Messages(new RehearsalDTOValidator(), input);
        }

        /// <summary>The messages of a team add form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(WorshipTeamDTO input)
        {
            return Messages(new WorshipTeamDTOValidator(), input);
        }

        /// <summary>The messages of a role.</summary>
        /// <param name="input">The role.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(WorshipRoleDTO input)
        {
            return Messages(new WorshipRoleDTOValidator(), input);
        }

        /// <summary>The messages of the settings.</summary>
        /// <param name="input">The settings.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(WorshipSettingDTO input)
        {
            return Messages(new WorshipSettingDTOValidator(), input);
        }

        /// <summary>The messages of a services list query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(WorshipServiceQueryDTO input)
        {
            return Messages(new WorshipServiceQueryDTOValidator(), input);
        }

        /// <summary>The messages of a templates list query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(WorshipTemplateQueryDTO input)
        {
            return Messages(new WorshipTemplateQueryDTOValidator(), input);
        }

        /// <summary>Sets one time of the settings by property name.</summary>
        /// <param name="input">The settings.</param>
        /// <param name="property">The property name.</param>
        /// <param name="value">The time.</param>
        private static void SetTime(WorshipSettingDTO input, string property, TimeSpan? value)
        {
            typeof(WorshipSettingDTO).GetProperty(property)!.SetValue(input, value);
        }

        #endregion Messages

        #region Catalog and limits

        /// <summary>The validator messages are the catalog texts, in Title Case.</summary>
        [Fact]
        public void Messages_AreTheCatalogTexts()
        {
            Assert.Equal("End Time Must Be After Start Time.", ParishMessages.WorshipEndTimeInvalid);
            Assert.Equal("Office Timings Are Required.", ParishMessages.OfficeTimingsRequired);
            Assert.Equal("At Most 21 Office Timings Can Be Added.", ParishMessages.OfficeTimingsTooMany);
            Assert.Equal("Choose A Valid Day.", ParishMessages.OfficeTimingDayInvalid);
            Assert.Equal("Opening Time Is Required.", ParishMessages.OfficeTimingOpensRequired);
            Assert.Equal("Closing Time Is Required.", ParishMessages.OfficeTimingClosesRequired);
            Assert.Equal("Closing Time Must Be After Opening Time.", ParishMessages.OfficeTimingClosesInvalid);
            Assert.Equal("Office Timings Of The Same Day Must Not Overlap.", ParishMessages.OfficeTimingOverlap);
            Assert.Equal("One Or More Office Timings Are Not Valid.", ParishMessages.OfficeTimingInvalid);
            Assert.Equal("Status Is Required.", ParishMessages.WorshipStatusRequired);
            Assert.Equal("Service Title Is Required.", ParishMessages.WorshipServiceTitleRequired);
            Assert.Equal("Service Title Must Be 50 Characters Or Fewer.", ParishMessages.WorshipServiceTitleTooLong);
            Assert.Equal("Service Date Is Required.", ParishMessages.WorshipServiceDateRequired);
            Assert.Equal("Start Time Is Required.", ParishMessages.WorshipServiceStartRequired);
            Assert.Equal("End Time Is Required.", ParishMessages.WorshipServiceEndRequired);
            Assert.Equal("Place Is Required.", ParishMessages.WorshipServicePlaceRequired);
            Assert.Equal("Place Must Be 50 Characters Or Fewer.", ParishMessages.WorshipServicePlaceTooLong);
            Assert.Equal("Schedule Memo Must Be 20000 Characters Or Fewer.", ParishMessages.WorshipServiceMemoTooLong);
            Assert.Equal("The Selected Worship Service Is Not Valid.", ParishMessages.WorshipServiceInvalid);
            Assert.Equal("Title Is Required.", ParishMessages.WorshipItemTitleRequired);
            Assert.Equal("Title Must Be 100 Characters Or Fewer.", ParishMessages.WorshipItemTitleTooLong);
            Assert.Equal("Duration Is Required.", ParishMessages.WorshipItemDurationRequired);
            Assert.Equal("Duration Must Be 50 Characters Or Fewer.", ParishMessages.WorshipItemDurationTooLong);
            Assert.Equal("Order No Must Be Between 1 And 999.", ParishMessages.WorshipItemOrderInvalid);
            Assert.Equal("Team Is Required.", ParishMessages.WorshipItemTeamRequired);
            Assert.Equal("Led By Is Required.", ParishMessages.WorshipItemLedByRequired);
            Assert.Equal("Led By Must Be 100 Characters Or Fewer.", ParishMessages.WorshipItemLedByTooLong);
            Assert.Equal("At Most 20 Songs Can Be Added.", ParishMessages.WorshipItemSongsTooMany);
            Assert.Equal("A Song Can Be Added Only Once.", ParishMessages.WorshipItemSongDuplicate);
            Assert.Equal("A Selected Song Is Not A Song Of The Parish.", ParishMessages.WorshipItemSongInvalid);
            Assert.Equal("The Selected Schedule Item Is Not Valid.", ParishMessages.WorshipItemInvalid);
            Assert.Equal("Schedule Is Required.", ParishMessages.RehearsalItemRequired);
            Assert.Equal("Title Is Required.", ParishMessages.RehearsalTitleRequired);
            Assert.Equal("Title Must Be 100 Characters Or Fewer.", ParishMessages.RehearsalTitleTooLong);
            Assert.Equal("Rehearsal Date Is Required.", ParishMessages.RehearsalDateRequired);
            Assert.Equal("Description Must Be 500 Characters Or Fewer.", ParishMessages.RehearsalDescriptionTooLong);
            Assert.Equal("The Selected Rehearsal Is Not Valid.", ParishMessages.RehearsalInvalid);
            Assert.Equal("Team Name Is Required.", ParishMessages.WorshipTeamNameRequired);
            Assert.Equal("Team Name Must Be 100 Characters Or Fewer.", ParishMessages.WorshipTeamNameTooLong);
            Assert.Equal("Description Must Be 500 Characters Or Fewer.", ParishMessages.WorshipTeamDescriptionTooLong);
            Assert.Equal("At Most 100 Members Can Be Added.", ParishMessages.WorshipTeamMembersTooMany);
            Assert.Equal("A Member Can Be Added Only Once.", ParishMessages.WorshipTeamMemberDuplicate);
            Assert.Equal("Member Is Required.", ParishMessages.WorshipTeamMemberRequired);
            Assert.Equal("Role Is Required.", ParishMessages.WorshipTeamMemberRoleRequired);
            Assert.Equal("The Selected Team Is Not Valid.", ParishMessages.WorshipTeamInvalid);
            Assert.Equal("Role Name Is Required.", ParishMessages.WorshipRoleNameRequired);
            Assert.Equal("Role Name Must Be 50 Characters Or Fewer.", ParishMessages.WorshipRoleNameTooLong);
            Assert.Equal("The Selected Role Is Not Valid.", ParishMessages.WorshipRoleInvalid);
            Assert.Equal("Sort column is not valid.", ValidationMessages.SortByInvalid);
        }

        /// <summary>The limits are the column sizes, the request bounds and the sort columns.</summary>
        [Fact]
        public void Limits_AreTheColumnSizesAndBounds()
        {
            Assert.Equal(50, WorshipPlannerLimits.ServiceTitleMaxLength);
            Assert.Equal(50, WorshipPlannerLimits.PlaceMaxLength);
            Assert.Equal(20000, WorshipPlannerLimits.ScheduleMemoMaxLength);
            Assert.Equal(-1, WorshipPlannerLimits.UnboundedTextSize);
            Assert.Equal(100, WorshipPlannerLimits.TitleMaxLength);
            Assert.Equal(50, WorshipPlannerLimits.DurationMaxLength);
            Assert.Equal(100, WorshipPlannerLimits.LedByMaxLength);
            Assert.Equal(1, WorshipPlannerLimits.OrderNoMin);
            Assert.Equal(999, WorshipPlannerLimits.OrderNoMax);
            Assert.Equal(1, WorshipPlannerLimits.FirstStatus);
            Assert.Equal(4, WorshipPlannerLimits.LastStatus);
            Assert.Equal(20, WorshipPlannerLimits.SongsMax);
            Assert.Equal(500, WorshipPlannerLimits.DescriptionMaxLength);
            Assert.Equal(100, WorshipPlannerLimits.TeamNameMaxLength);
            Assert.Equal(100, WorshipPlannerLimits.MembersMax);
            Assert.Equal(50, WorshipPlannerLimits.RoleNameMaxLength);
            Assert.Equal("serviceDate", WorshipPlannerLimits.SortByServiceDate);
            Assert.Equal("title", WorshipPlannerLimits.SortByTitle);
            Assert.Equal("templatedAt", WorshipPlannerLimits.SortByTemplatedAt);
        }

        #endregion Catalog and limits

        #region Worship service

        /// <summary>A complete service is valid, and so is one without a schedule memo.</summary>
        [Fact]
        public void Service_Valid_IsValid()
        {
            var input = Service();

            Assert.Empty(Messages(input));
            input.ScheduleMemo = null;
            Assert.Empty(Messages(input));
        }

        /// <summary>An empty service gives every required message, in rule order.</summary>
        [Fact]
        public void Service_Empty_GivesEveryRequiredMessage()
        {
            Assert.Equal(
                [
                    ParishMessages.WorshipServiceTitleRequired, ParishMessages.WorshipServiceDateRequired, ParishMessages.WorshipServiceStartRequired,
                    ParishMessages.WorshipServiceEndRequired, ParishMessages.WorshipServicePlaceRequired
                ],
                Messages(new WorshipServiceDTO()));
        }

        /// <summary>A title or a place of white space only counts as missing.</summary>
        [Fact]
        public void Service_WhiteSpaceTitleOrPlace_GivesTheRequiredMessages()
        {
            var input = Service();
            input.Title = "   ";
            input.Place = "  ";

            Assert.Equal([ParishMessages.WorshipServiceTitleRequired, ParishMessages.WorshipServicePlaceRequired], Messages(input));
        }

        /// <summary>The title is valid at its limit and refused one character above it, with the length message only.</summary>
        [Fact]
        public void Service_TitleLimit_IsTheEdge()
        {
            var input = Service();
            input.Title = new string('a', WorshipPlannerLimits.ServiceTitleMaxLength);
            Assert.Empty(Messages(input));

            input.Title = new string('a', WorshipPlannerLimits.ServiceTitleMaxLength + 1);
            Assert.Equal([ParishMessages.WorshipServiceTitleTooLong], Messages(input));
        }

        /// <summary>The place is valid at its limit and refused one character above it.</summary>
        [Fact]
        public void Service_PlaceLimit_IsTheEdge()
        {
            var input = Service();
            input.Place = new string('a', WorshipPlannerLimits.PlaceMaxLength);
            Assert.Empty(Messages(input));

            input.Place = new string('a', WorshipPlannerLimits.PlaceMaxLength + 1);
            Assert.Equal([ParishMessages.WorshipServicePlaceTooLong], Messages(input));
        }

        /// <summary>The schedule memo is valid at its bound and refused one character above it.</summary>
        [Fact]
        public void Service_MemoLimit_IsTheEdge()
        {
            var input = Service();
            input.ScheduleMemo = new string('a', WorshipPlannerLimits.ScheduleMemoMaxLength);
            Assert.Empty(Messages(input));

            input.ScheduleMemo = new string('a', WorshipPlannerLimits.ScheduleMemoMaxLength + 1);
            Assert.Equal([ParishMessages.WorshipServiceMemoTooLong], Messages(input));
        }

        /// <summary>An end at or before the start gives the end-time message only.</summary>
        /// <param name="minutes">The end, in minutes after the start (0 or negative).</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-60)]
        public void Service_EndNotAfterStart_GivesTheEndTimeMessage(int minutes)
        {
            var input = Service();
            input.EndsAt = input.StartsAt!.Value.Add(TimeSpan.FromMinutes(minutes));

            Assert.Equal([ParishMessages.WorshipEndTimeInvalid], Messages(input));
        }

        /// <summary>An end one minute after the start is valid.</summary>
        [Fact]
        public void Service_EndAMinuteAfterStart_IsValid()
        {
            var input = Service();
            input.EndsAt = input.StartsAt!.Value.Add(TimeSpan.FromMinutes(1));

            Assert.Empty(Messages(input));
        }

        /// <summary>A missing start gives the start message only (the end is not compared); a missing end gives the end message only.</summary>
        [Fact]
        public void Service_MissingStartOrEnd_GivesItsMessageOnly()
        {
            var noStart = Service();
            noStart.StartsAt = null;
            var noEnd = Service();
            noEnd.EndsAt = null;

            Assert.Equal([ParishMessages.WorshipServiceStartRequired], Messages(noStart));
            Assert.Equal([ParishMessages.WorshipServiceEndRequired], Messages(noEnd));
        }

        /// <summary>A missing date gives the date message only.</summary>
        [Fact]
        public void Service_MissingDate_GivesTheDateMessage()
        {
            var input = Service();
            input.ServiceDate = null;

            Assert.Equal([ParishMessages.WorshipServiceDateRequired], Messages(input));
        }

        /// <summary>The shared validator holds the shared rules.</summary>
        [Fact]
        public void ServiceBase_HoldsTheSharedRules()
        {
            Assert.Empty(Messages(new WorshipServiceBaseDTOValidator(), Fill(new WorshipServiceBaseDTO())));
            Assert.Equal(5, Messages(new WorshipServiceBaseDTOValidator(), new WorshipServiceBaseDTO()).Length);
        }

        /// <summary>A valid edit form passes, with the template flag set or not.</summary>
        /// <param name="isTemplate">The template flag.</param>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ServiceUpdate_Valid_IsValid(bool isTemplate)
        {
            Assert.Empty(Messages(new WorshipServiceUpdateDTOValidator(), Fill(new WorshipServiceUpdateDTO { Id = 3, IsTemplate = isTemplate })));
        }

        /// <summary>An edit form without a positive identifier gives the service message only.</summary>
        /// <param name="id">The identifier.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void ServiceUpdate_NonPositiveId_GivesTheServiceMessage(int id)
        {
            Assert.Equal([ParishMessages.WorshipServiceInvalid], Messages(new WorshipServiceUpdateDTOValidator(), Fill(new WorshipServiceUpdateDTO { Id = id })));
        }

        /// <summary>An empty edit form gives the shared messages, then the service message.</summary>
        [Fact]
        public void ServiceUpdate_Empty_GivesTheSharedMessagesThenTheId()
        {
            Assert.Equal(
                [
                    ParishMessages.WorshipServiceTitleRequired, ParishMessages.WorshipServiceDateRequired, ParishMessages.WorshipServiceStartRequired,
                    ParishMessages.WorshipServiceEndRequired, ParishMessages.WorshipServicePlaceRequired, ParishMessages.WorshipServiceInvalid
                ],
                Messages(new WorshipServiceUpdateDTOValidator(), new WorshipServiceUpdateDTO()));
        }

        /// <summary>An edit form keeps the end-after-start and length rules.</summary>
        [Fact]
        public void ServiceUpdate_KeepsTheSharedRules()
        {
            var input = Fill(new WorshipServiceUpdateDTO { Id = 3 });
            input.EndsAt = input.StartsAt;
            input.Title = new string('a', WorshipPlannerLimits.ServiceTitleMaxLength + 1);

            Assert.Equal([ParishMessages.WorshipServiceTitleTooLong, ParishMessages.WorshipEndTimeInvalid], Messages(new WorshipServiceUpdateDTOValidator(), input));
        }

        /// <summary>A valid clone passes.</summary>
        [Fact]
        public void ServiceClone_Valid_IsValid()
        {
            Assert.Empty(Messages(new WorshipServiceCloneDTOValidator(), Fill(new WorshipServiceCloneDTO { SourceId = 3 })));
        }

        /// <summary>A clone without a positive source gives the service message only.</summary>
        /// <param name="sourceId">The source.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void ServiceClone_NonPositiveSource_GivesTheServiceMessage(int sourceId)
        {
            Assert.Equal([ParishMessages.WorshipServiceInvalid], Messages(new WorshipServiceCloneDTOValidator(), Fill(new WorshipServiceCloneDTO { SourceId = sourceId })));
        }

        /// <summary>A clone keeps the shared rules for the new service, then checks the source.</summary>
        [Fact]
        public void ServiceClone_KeepsTheSharedRules()
        {
            var input = Fill(new WorshipServiceCloneDTO());
            input.EndsAt = input.StartsAt!.Value.Subtract(TimeSpan.FromMinutes(5));

            Assert.Equal([ParishMessages.WorshipEndTimeInvalid, ParishMessages.WorshipServiceInvalid], Messages(new WorshipServiceCloneDTOValidator(), input));
            Assert.Equal(6, Messages(new WorshipServiceCloneDTOValidator(), new WorshipServiceCloneDTO()).Length);
        }

        #endregion Worship service

        #region Queries

        /// <summary>The services query accepts no sort column, serviceDate and title.</summary>
        /// <param name="sortBy">The sort column.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(WorshipPlannerLimits.SortByServiceDate)]
        [InlineData(WorshipPlannerLimits.SortByTitle)]
        public void ServiceQuery_KnownSort_IsValid(string? sortBy)
        {
            Assert.Empty(Messages(new WorshipServiceQueryDTO { SortBy = sortBy, SortDescending = true }));
        }

        /// <summary>The services query refuses any other sort column, the templates one and a differently cased one included.</summary>
        /// <param name="sortBy">The sort column.</param>
        [Theory]
        [InlineData(WorshipPlannerLimits.SortByTemplatedAt)]
        [InlineData("place")]
        [InlineData("Title")]
        [InlineData("ServiceDate")]
        [InlineData("id")]
        public void ServiceQuery_OtherSort_GivesTheSortMessage(string sortBy)
        {
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(new WorshipServiceQueryDTO { SortBy = sortBy }));
        }

        /// <summary>The templates query accepts no sort column, templatedAt and title.</summary>
        /// <param name="sortBy">The sort column.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(WorshipPlannerLimits.SortByTemplatedAt)]
        [InlineData(WorshipPlannerLimits.SortByTitle)]
        public void TemplateQuery_KnownSort_IsValid(string? sortBy)
        {
            Assert.Empty(Messages(new WorshipTemplateQueryDTO { SortBy = sortBy }));
        }

        /// <summary>The templates query refuses any other sort column, the services one and a differently cased one included.</summary>
        /// <param name="sortBy">The sort column.</param>
        [Theory]
        [InlineData(WorshipPlannerLimits.SortByServiceDate)]
        [InlineData("place")]
        [InlineData("Title")]
        [InlineData("TemplatedAt")]
        public void TemplateQuery_OtherSort_GivesTheSortMessage(string sortBy)
        {
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(new WorshipTemplateQueryDTO { SortBy = sortBy }));
        }

        /// <summary>Both queries keep the shared paging, search and sort rules (an unsafe sort column fails the pattern and the whitelist).</summary>
        [Fact]
        public void Queries_KeepThePagingRules()
        {
            Assert.Empty(Messages(new WorshipServiceQueryDTO { PageSize = Constant.Paging.MaxPageSize, Search = "Sun" }));
            Assert.Equal([ValidationMessages.PageSizeInvalid], Messages(new WorshipServiceQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }));
            Assert.Equal([ValidationMessages.PageNumberInvalid], Messages(new WorshipServiceQueryDTO { PageNumber = 0 }));
            Assert.Equal([ValidationMessages.SearchTooLong], Messages(new WorshipServiceQueryDTO { Search = new string('a', Constant.Paging.MaxSearchLength + 1) }));
            Assert.Equal([ValidationMessages.SortByInvalid, ValidationMessages.SortByInvalid], Messages(new WorshipServiceQueryDTO { SortBy = "title;drop" }));
            Assert.Empty(Messages(new WorshipTemplateQueryDTO { PageSize = Constant.Paging.MaxPageSize, Search = "Sun" }));
            Assert.Equal([ValidationMessages.PageSizeInvalid], Messages(new WorshipTemplateQueryDTO { PageSize = 0 }));
            Assert.Equal([ValidationMessages.PageNumberInvalid], Messages(new WorshipTemplateQueryDTO { PageNumber = 0 }));
            Assert.Equal([ValidationMessages.SortByInvalid, ValidationMessages.SortByInvalid], Messages(new WorshipTemplateQueryDTO { SortBy = "title;drop" }));
        }

        #endregion Queries

        #region Settings

        /// <summary>Settings with every time missing are valid: every time is optional.</summary>
        [Fact]
        public void Settings_AllMissing_AreValid()
        {
            Assert.Empty(Messages(new WorshipSettingDTO()));
        }

        /// <summary>Complete settings with every end after its start are valid.</summary>
        [Fact]
        public void Settings_Complete_AreValid()
        {
            var input = new WorshipSettingDTO
            {
                WeekdayMassStartsAt = new TimeSpan(7, 0, 0),
                WeekdayMassEndsAt = new TimeSpan(8, 0, 0),
                WeekdayRehearsalStartsAt = new TimeSpan(18, 0, 0),
                WeekdayRehearsalEndsAt = new TimeSpan(19, 0, 0),
                SundayMassStartsAt = new TimeSpan(9, 0, 0),
                SundayMassEndsAt = new TimeSpan(10, 30, 0),
                SundayRehearsalStartsAt = new TimeSpan(17, 0, 0),
                SundayRehearsalEndsAt = new TimeSpan(18, 0, 0),
                SpecialMassStartsAt = new TimeSpan(10, 0, 0),
                SpecialMassEndsAt = new TimeSpan(12, 0, 0),
                SpecialRehearsalStartsAt = new TimeSpan(16, 0, 0),
                SpecialRehearsalEndsAt = new TimeSpan(17, 30, 0)
            };

            Assert.Empty(Messages(input));
        }

        /// <summary>A pair whose end is at or before its start gives the end-time message only.</summary>
        /// <param name="start">The start property.</param>
        /// <param name="end">The end property.</param>
        [Theory]
        [MemberData(nameof(SettingPairs))]
        public void Settings_EndNotAfterStart_GivesTheEndTimeMessage(string start, string end)
        {
            var same = new WorshipSettingDTO();
            SetTime(same, start, new TimeSpan(9, 0, 0));
            SetTime(same, end, new TimeSpan(9, 0, 0));
            var before = new WorshipSettingDTO();
            SetTime(before, start, new TimeSpan(9, 0, 0));
            SetTime(before, end, new TimeSpan(8, 59, 0));

            Assert.Equal([ParishMessages.WorshipEndTimeInvalid], Messages(same));
            Assert.Equal([ParishMessages.WorshipEndTimeInvalid], Messages(before));
        }

        /// <summary>A pair whose end is a minute after its start is valid.</summary>
        /// <param name="start">The start property.</param>
        /// <param name="end">The end property.</param>
        [Theory]
        [MemberData(nameof(SettingPairs))]
        public void Settings_EndAfterStart_IsValid(string start, string end)
        {
            var input = new WorshipSettingDTO();
            SetTime(input, start, new TimeSpan(9, 0, 0));
            SetTime(input, end, new TimeSpan(9, 1, 0));

            Assert.Empty(Messages(input));
        }

        /// <summary>A pair with only one of its times is valid: the end is compared only when both are given.</summary>
        /// <param name="start">The start property.</param>
        /// <param name="end">The end property.</param>
        [Theory]
        [MemberData(nameof(SettingPairs))]
        public void Settings_OneTimeOfAPair_IsValid(string start, string end)
        {
            var onlyStart = new WorshipSettingDTO();
            SetTime(onlyStart, start, new TimeSpan(23, 0, 0));
            var onlyEnd = new WorshipSettingDTO();
            SetTime(onlyEnd, end, new TimeSpan(0, 30, 0));

            Assert.Empty(Messages(onlyStart));
            Assert.Empty(Messages(onlyEnd));
        }

        /// <summary>The pairs are checked separately: every invalid pair gives its own message.</summary>
        [Fact]
        public void Settings_EveryPairInvalid_GivesOneMessagePerPair()
        {
            var input = new WorshipSettingDTO();
            foreach (object[] row in SettingPairs)
            {
                SetTime(input, (string)row[0], new TimeSpan(10, 0, 0));
                SetTime(input, (string)row[1], new TimeSpan(9, 0, 0));
            }

            Assert.Equal(6, Messages(input).Length);
            Assert.All(Messages(input), message => Assert.Equal(ParishMessages.WorshipEndTimeInvalid, message));
        }

        /// <summary>A start of one pair is not compared with the end of another pair.</summary>
        [Fact]
        public void Settings_TimesOfDifferentPairs_AreNotCompared()
        {
            var input = new WorshipSettingDTO { WeekdayMassStartsAt = new TimeSpan(20, 0, 0), SundayMassEndsAt = new TimeSpan(8, 0, 0), SpecialRehearsalStartsAt = new TimeSpan(22, 0, 0), WeekdayRehearsalEndsAt = new TimeSpan(6, 0, 0) };

            Assert.Empty(Messages(input));
        }

        /// <summary>The limits of the office periods match script 862 (three per week day, days 1 to 7).</summary>
        [Fact]
        public void OfficeTimings_Limits_MatchTheScript()
        {
            Assert.Equal(21, WorshipPlannerLimits.OfficeTimingsMax);
            Assert.Equal(1, WorshipPlannerLimits.FirstWeekDay);
            Assert.Equal(7, WorshipPlannerLimits.LastWeekDay);
        }

        /// <summary>A morning and an afternoon period of one day and periods of other days are valid; the closing may meet the next opening.</summary>
        [Fact]
        public void OfficeTimings_SplitDayAndOtherDays_AreValid()
        {
            var input = new WorshipSettingDTO
            {
                OfficeTimings =
                [
                    Timing(1, new TimeSpan(9, 0, 0), new TimeSpan(12, 30, 0)),
                    Timing(1, new TimeSpan(12, 30, 0), new TimeSpan(17, 0, 0)),
                    Timing(7, new TimeSpan(9, 0, 0), new TimeSpan(12, 0, 0))
                ]
            };

            Assert.Empty(Messages(input));
        }

        /// <summary>A null list is refused; an empty list (the office keeps no hours) is valid.</summary>
        [Fact]
        public void OfficeTimings_NullOrEmpty()
        {
            Assert.Equal([ParishMessages.OfficeTimingsRequired], Messages(new WorshipSettingDTO { OfficeTimings = null! }));
            Assert.Empty(Messages(new WorshipSettingDTO { OfficeTimings = [] }));
        }

        /// <summary>At most 21 periods: 21 on distinct days and hours are valid, 22 are refused.</summary>
        [Fact]
        public void OfficeTimings_MoreThanTheLimit_AreRefused()
        {
            var limit = new WorshipSettingDTO { OfficeTimings = [.. Enumerable.Range(0, 21).Select(i => Timing((byte)((i % 7) + 1), new TimeSpan(6 + (i / 7 * 4), 0, 0), new TimeSpan(8 + (i / 7 * 4), 0, 0)))] };
            var over = new WorshipSettingDTO { OfficeTimings = [.. limit.OfficeTimings, Timing(1, new TimeSpan(20, 0, 0), new TimeSpan(21, 0, 0))] };

            Assert.Empty(Messages(limit));
            Assert.Equal([ParishMessages.OfficeTimingsTooMany], Messages(over));
        }

        /// <summary>A day outside 1 to 7 is refused.</summary>
        /// <param name="dayId">The day.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(8)]
        [InlineData(10)]
        public void OfficeTimings_DayOutsideTheWeek_IsRefused(int dayId)
        {
            var input = new WorshipSettingDTO { OfficeTimings = [Timing((byte)dayId, new TimeSpan(9, 0, 0), new TimeSpan(12, 0, 0))] };

            Assert.Equal([ParishMessages.OfficeTimingDayInvalid], Messages(input));
        }

        /// <summary>A missing opening or closing time is refused with its own message.</summary>
        [Fact]
        public void OfficeTimings_MissingTimes_AreRefused()
        {
            Assert.Equal([ParishMessages.OfficeTimingOpensRequired], Messages(new WorshipSettingDTO { OfficeTimings = [Timing(1, null, new TimeSpan(12, 0, 0))] }));
            Assert.Equal([ParishMessages.OfficeTimingClosesRequired], Messages(new WorshipSettingDTO { OfficeTimings = [Timing(1, new TimeSpan(9, 0, 0), null)] }));
        }

        /// <summary>A closing equal to or before the opening is refused.</summary>
        [Fact]
        public void OfficeTimings_ClosingNotAfterOpening_IsRefused()
        {
            Assert.Equal([ParishMessages.OfficeTimingClosesInvalid], Messages(new WorshipSettingDTO { OfficeTimings = [Timing(1, new TimeSpan(9, 0, 0), new TimeSpan(9, 0, 0))] }));
            Assert.Equal([ParishMessages.OfficeTimingClosesInvalid], Messages(new WorshipSettingDTO { OfficeTimings = [Timing(1, new TimeSpan(9, 0, 0), new TimeSpan(8, 0, 0))] }));
        }

        /// <summary>Two periods of the same day that overlap are refused; the same hours on different days are valid.</summary>
        [Fact]
        public void OfficeTimings_OverlapOnTheSameDay_IsRefused()
        {
            var overlap = new WorshipSettingDTO { OfficeTimings = [Timing(3, new TimeSpan(9, 0, 0), new TimeSpan(13, 0, 0)), Timing(3, new TimeSpan(12, 0, 0), new TimeSpan(17, 0, 0))] };
            var otherDays = new WorshipSettingDTO { OfficeTimings = [Timing(3, new TimeSpan(9, 0, 0), new TimeSpan(13, 0, 0)), Timing(4, new TimeSpan(9, 0, 0), new TimeSpan(13, 0, 0))] };

            Assert.Equal([ParishMessages.OfficeTimingOverlap], Messages(overlap));
            Assert.Empty(Messages(otherDays));
        }

        /// <summary>Builds one office period.</summary>
        /// <param name="dayId">The week day.</param>
        /// <param name="opensAt">The opening time.</param>
        /// <param name="closesAt">The closing time.</param>
        /// <returns>The period.</returns>
        private static OfficeTimingDTO Timing(byte dayId, TimeSpan? opensAt, TimeSpan? closesAt)
        {
            return new OfficeTimingDTO { DayId = dayId, OpensAt = opensAt, ClosesAt = closesAt };
        }

        #endregion Settings

        #region Schedule item

        /// <summary>A complete item is valid, and so is one without songs.</summary>
        [Fact]
        public void Item_Valid_IsValid()
        {
            var input = Item();

            Assert.Empty(Messages(input));
            input.SongIds = [];
            Assert.Empty(Messages(input));
        }

        /// <summary>An empty item gives every required message, in rule order, then the service message.</summary>
        [Fact]
        public void Item_Empty_GivesEveryRequiredMessage()
        {
            Assert.Equal(
                [
                    ParishMessages.WorshipItemTitleRequired, ParishMessages.WorshipItemDurationRequired, ParishMessages.WorshipItemOrderInvalid,
                    ParishMessages.WorshipItemTeamRequired, ParishMessages.WorshipItemLedByRequired, ParishMessages.WorshipStatusRequired,
                    ParishMessages.WorshipServiceInvalid
                ],
                Messages(new WorshipServiceItemDTO()));
        }

        /// <summary>Every status 1 to 4 is valid.</summary>
        /// <param name="status">The status.</param>
        [Theory]
        [MemberData(nameof(Statuses))]
        public void Item_EveryStatus_IsValid(int status)
        {
            var input = Item();
            input.StatusId = (byte)status;

            Assert.Empty(Messages(input));
        }

        /// <summary>A status outside 1 to 4 gives the status message only.</summary>
        /// <param name="status">The status.</param>
        [Theory]
        [MemberData(nameof(BadStatuses))]
        public void Item_StatusOutOfRange_GivesTheStatusMessage(int status)
        {
            var input = Item();
            input.StatusId = (byte)status;

            Assert.Equal([ParishMessages.WorshipStatusRequired], Messages(input));
        }

        /// <summary>The order number is valid from 1 to 999.</summary>
        /// <param name="orderNo">The order number.</param>
        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(500)]
        [InlineData(999)]
        public void Item_OrderInRange_IsValid(int orderNo)
        {
            var input = Item();
            input.OrderNo = orderNo;

            Assert.Empty(Messages(input));
        }

        /// <summary>An order number outside 1 to 999 gives the order message only.</summary>
        /// <param name="orderNo">The order number.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(1000)]
        [InlineData(int.MaxValue)]
        public void Item_OrderOutOfRange_GivesTheOrderMessage(int orderNo)
        {
            var input = Item();
            input.OrderNo = orderNo;

            Assert.Equal([ParishMessages.WorshipItemOrderInvalid], Messages(input));
        }

        /// <summary>A team or a service that is not positive gives its own message.</summary>
        /// <param name="value">The identifier.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void Item_NonPositiveTeamOrService_GivesItsMessage(int value)
        {
            var team = Item();
            team.TeamId = value;
            var service = Item();
            service.ServiceId = value;

            Assert.Equal([ParishMessages.WorshipItemTeamRequired], Messages(team));
            Assert.Equal([ParishMessages.WorshipServiceInvalid], Messages(service));
        }

        /// <summary>A title, a duration or a led by of white space only counts as missing.</summary>
        [Fact]
        public void Item_WhiteSpaceTexts_GiveTheRequiredMessages()
        {
            var input = Item();
            input.Title = " ";
            input.Duration = " ";
            input.LedBy = " ";

            Assert.Equal([ParishMessages.WorshipItemTitleRequired, ParishMessages.WorshipItemDurationRequired, ParishMessages.WorshipItemLedByRequired], Messages(input));
        }

        /// <summary>The title, the duration and led by are valid at their limits and refused one character above, each with its own message.</summary>
        [Fact]
        public void Item_TextLimits_AreTheEdge()
        {
            var input = Item();
            input.Title = new string('a', WorshipPlannerLimits.TitleMaxLength);
            input.Duration = new string('a', WorshipPlannerLimits.DurationMaxLength);
            input.LedBy = new string('a', WorshipPlannerLimits.LedByMaxLength);
            Assert.Empty(Messages(input));

            input.Title = new string('a', WorshipPlannerLimits.TitleMaxLength + 1);
            input.Duration = new string('a', WorshipPlannerLimits.DurationMaxLength + 1);
            input.LedBy = new string('a', WorshipPlannerLimits.LedByMaxLength + 1);
            Assert.Equal([ParishMessages.WorshipItemTitleTooLong, ParishMessages.WorshipItemDurationTooLong, ParishMessages.WorshipItemLedByTooLong], Messages(input));
        }

        /// <summary>Twenty distinct songs are valid and twenty-one give the too-many message only.</summary>
        [Fact]
        public void Item_SongsLimit_IsTheEdge()
        {
            var input = Item();
            input.SongIds = [.. Enumerable.Range(1, WorshipPlannerLimits.SongsMax)];
            Assert.Equal(20, input.SongIds.Count);
            Assert.Empty(Messages(input));

            input.SongIds = [.. Enumerable.Range(1, WorshipPlannerLimits.SongsMax + 1)];
            Assert.Equal(21, input.SongIds.Count);
            Assert.Equal([ParishMessages.WorshipItemSongsTooMany], Messages(input));
        }

        /// <summary>A song given twice gives the duplicate message only.</summary>
        [Fact]
        public void Item_DuplicateSong_GivesTheDuplicateMessage()
        {
            var input = Item();
            input.SongIds = [5, 6, 5];

            Assert.Equal([ParishMessages.WorshipItemSongDuplicate], Messages(input));
        }

        /// <summary>Too many songs stop the songs rule before the duplicate check.</summary>
        [Fact]
        public void Item_TooManySongsWithADuplicate_GivesTheTooManyMessageOnly()
        {
            var input = Item();
            input.SongIds = [.. Enumerable.Repeat(5, WorshipPlannerLimits.SongsMax + 1)];

            Assert.Equal([ParishMessages.WorshipItemSongsTooMany], Messages(input));
        }

        /// <summary>A song that is not positive gives the song message.</summary>
        /// <param name="songId">The song.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void Item_NonPositiveSong_GivesTheSongMessage(int songId)
        {
            var input = Item();
            input.SongIds = [5, songId];

            Assert.Equal([ParishMessages.WorshipItemSongInvalid], Messages(input));
        }

        /// <summary>A null song list gives the song message only.</summary>
        [Fact]
        public void Item_NullSongs_GivesTheSongMessage()
        {
            var input = Item();
            input.SongIds = null!;

            Assert.Equal([ParishMessages.WorshipItemSongInvalid], Messages(input));
        }

        /// <summary>The shared validator holds the shared rules and not the service.</summary>
        [Fact]
        public void ItemBase_HoldsTheSharedRulesOnly()
        {
            Assert.Empty(Messages(new WorshipServiceItemBaseDTOValidator(), FillItem(new WorshipServiceItemBaseDTO())));
            Assert.Equal(6, Messages(new WorshipServiceItemBaseDTOValidator(), new WorshipServiceItemBaseDTO()).Length);
        }

        /// <summary>A valid edit form passes without a service: the service is the item's.</summary>
        [Fact]
        public void ItemUpdate_Valid_IsValid()
        {
            Assert.Empty(Messages(new WorshipServiceItemUpdateDTOValidator(), FillItem(new WorshipServiceItemUpdateDTO { Id = 9 })));
        }

        /// <summary>An edit form without a positive identifier gives the item message only.</summary>
        /// <param name="id">The identifier.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void ItemUpdate_NonPositiveId_GivesTheItemMessage(int id)
        {
            Assert.Equal([ParishMessages.WorshipItemInvalid], Messages(new WorshipServiceItemUpdateDTOValidator(), FillItem(new WorshipServiceItemUpdateDTO { Id = id })));
        }

        /// <summary>An edit form keeps the shared rules, then checks the identifier.</summary>
        [Fact]
        public void ItemUpdate_KeepsTheSharedRules()
        {
            var input = FillItem(new WorshipServiceItemUpdateDTO());
            input.OrderNo = 1000;
            input.SongIds = [7, 7];

            Assert.Equal(
                [ParishMessages.WorshipItemOrderInvalid, ParishMessages.WorshipItemSongDuplicate, ParishMessages.WorshipItemInvalid],
                Messages(new WorshipServiceItemUpdateDTOValidator(), input));
        }

        #endregion Schedule item

        #region Rehearsal

        /// <summary>A complete rehearsal is valid, and so is one without times or a description.</summary>
        [Fact]
        public void Rehearsal_Valid_IsValid()
        {
            var input = Rehearsal();

            Assert.Empty(Messages(input));
            input.StartsAt = null;
            input.EndsAt = null;
            input.Description = null;
            Assert.Empty(Messages(input));
        }

        /// <summary>An empty rehearsal gives every required message, in rule order, then the service message.</summary>
        [Fact]
        public void Rehearsal_Empty_GivesEveryRequiredMessage()
        {
            Assert.Equal(
                [
                    ParishMessages.RehearsalItemRequired, ParishMessages.RehearsalTitleRequired, ParishMessages.RehearsalDateRequired,
                    ParishMessages.WorshipStatusRequired, ParishMessages.WorshipServiceInvalid
                ],
                Messages(new RehearsalDTO()));
        }

        /// <summary>A schedule item or a service that is not positive gives its own message.</summary>
        /// <param name="value">The identifier.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void Rehearsal_NonPositiveItemOrService_GivesItsMessage(int value)
        {
            var item = Rehearsal();
            item.ItemId = value;
            var service = Rehearsal();
            service.ServiceId = value;

            Assert.Equal([ParishMessages.RehearsalItemRequired], Messages(item));
            Assert.Equal([ParishMessages.WorshipServiceInvalid], Messages(service));
        }

        /// <summary>A missing date gives the date message, and a white-space title the title message.</summary>
        [Fact]
        public void Rehearsal_MissingDateOrTitle_GivesItsMessage()
        {
            var input = Rehearsal();
            input.RehearsalDate = null;
            input.Title = "  ";

            Assert.Equal([ParishMessages.RehearsalTitleRequired, ParishMessages.RehearsalDateRequired], Messages(input));
        }

        /// <summary>Every status 1 to 4 is valid.</summary>
        /// <param name="status">The status.</param>
        [Theory]
        [MemberData(nameof(Statuses))]
        public void Rehearsal_EveryStatus_IsValid(int status)
        {
            var input = Rehearsal();
            input.StatusId = (byte)status;

            Assert.Empty(Messages(input));
        }

        /// <summary>A status outside 1 to 4 gives the status message only.</summary>
        /// <param name="status">The status.</param>
        [Theory]
        [MemberData(nameof(BadStatuses))]
        public void Rehearsal_StatusOutOfRange_GivesTheStatusMessage(int status)
        {
            var input = Rehearsal();
            input.StatusId = (byte)status;

            Assert.Equal([ParishMessages.WorshipStatusRequired], Messages(input));
        }

        /// <summary>An end at or before the start gives the end-time message only.</summary>
        /// <param name="minutes">The end, in minutes after the start (0 or negative).</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Rehearsal_EndNotAfterStart_GivesTheEndTimeMessage(int minutes)
        {
            var input = Rehearsal();
            input.EndsAt = input.StartsAt!.Value.Add(TimeSpan.FromMinutes(minutes));

            Assert.Equal([ParishMessages.WorshipEndTimeInvalid], Messages(input));
        }

        /// <summary>Only a start or only an end is valid: the end is compared only when both are given.</summary>
        [Fact]
        public void Rehearsal_OneTime_IsValid()
        {
            var onlyStart = Rehearsal();
            onlyStart.EndsAt = null;
            var onlyEnd = Rehearsal();
            onlyEnd.StartsAt = null;

            Assert.Empty(Messages(onlyStart));
            Assert.Empty(Messages(onlyEnd));
        }

        /// <summary>The title and the description are valid at their limits and refused one character above, each with its own message.</summary>
        [Fact]
        public void Rehearsal_TextLimits_AreTheEdge()
        {
            var input = Rehearsal();
            input.Title = new string('a', WorshipPlannerLimits.TitleMaxLength);
            input.Description = new string('a', WorshipPlannerLimits.DescriptionMaxLength);
            Assert.Empty(Messages(input));

            input.Title = new string('a', WorshipPlannerLimits.TitleMaxLength + 1);
            input.Description = new string('a', WorshipPlannerLimits.DescriptionMaxLength + 1);
            Assert.Equal([ParishMessages.RehearsalTitleTooLong, ParishMessages.RehearsalDescriptionTooLong], Messages(input));
        }

        /// <summary>The shared validator holds the shared rules and not the service.</summary>
        [Fact]
        public void RehearsalBase_HoldsTheSharedRulesOnly()
        {
            Assert.Empty(Messages(new RehearsalBaseDTOValidator(), FillRehearsal(new RehearsalBaseDTO())));
            Assert.Equal(4, Messages(new RehearsalBaseDTOValidator(), new RehearsalBaseDTO()).Length);
        }

        /// <summary>A valid edit form passes without a service: the service is the rehearsal's.</summary>
        [Fact]
        public void RehearsalUpdate_Valid_IsValid()
        {
            Assert.Empty(Messages(new RehearsalUpdateDTOValidator(), FillRehearsal(new RehearsalUpdateDTO { Id = 11 })));
        }

        /// <summary>An edit form without a positive identifier gives the rehearsal message only.</summary>
        /// <param name="id">The identifier.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void RehearsalUpdate_NonPositiveId_GivesTheRehearsalMessage(int id)
        {
            Assert.Equal([ParishMessages.RehearsalInvalid], Messages(new RehearsalUpdateDTOValidator(), FillRehearsal(new RehearsalUpdateDTO { Id = id })));
        }

        /// <summary>An edit form keeps the shared rules, then checks the identifier.</summary>
        [Fact]
        public void RehearsalUpdate_KeepsTheSharedRules()
        {
            var input = FillRehearsal(new RehearsalUpdateDTO());
            input.EndsAt = input.StartsAt;

            Assert.Equal([ParishMessages.WorshipEndTimeInvalid, ParishMessages.RehearsalInvalid], Messages(new RehearsalUpdateDTOValidator(), input));
        }

        #endregion Rehearsal

        #region Team

        /// <summary>A complete parish-level team is valid, and so are one naming a service, one without a description and one without members.</summary>
        [Fact]
        public void Team_Valid_IsValid()
        {
            var input = Team();

            Assert.Empty(Messages(input));
            input.ServiceId = 3;
            Assert.Empty(Messages(input));
            input.Description = null;
            input.Members = [];
            Assert.Empty(Messages(input));
        }

        /// <summary>An empty team gives the name message only.</summary>
        [Fact]
        public void Team_Empty_GivesTheNameMessage()
        {
            Assert.Equal([ParishMessages.WorshipTeamNameRequired], Messages(new WorshipTeamDTO()));
            Assert.Equal([ParishMessages.WorshipTeamNameRequired], Messages(new WorshipTeamDTO { Name = "   " }));
        }

        /// <summary>The name and the description are valid at their limits and refused one character above, each with its own message.</summary>
        [Fact]
        public void Team_TextLimits_AreTheEdge()
        {
            var input = Team();
            input.Name = new string('a', WorshipPlannerLimits.TeamNameMaxLength);
            input.Description = new string('a', WorshipPlannerLimits.DescriptionMaxLength);
            Assert.Empty(Messages(input));

            input.Name = new string('a', WorshipPlannerLimits.TeamNameMaxLength + 1);
            input.Description = new string('a', WorshipPlannerLimits.DescriptionMaxLength + 1);
            Assert.Equal([ParishMessages.WorshipTeamNameTooLong, ParishMessages.WorshipTeamDescriptionTooLong], Messages(input));
        }

        /// <summary>A hundred members are valid and a hundred and one give the too-many message only.</summary>
        [Fact]
        public void Team_MembersLimit_IsTheEdge()
        {
            var input = Team();
            input.Members = Members(WorshipPlannerLimits.MembersMax);
            Assert.Equal(100, input.Members.Count);
            Assert.Empty(Messages(input));

            input.Members = Members(WorshipPlannerLimits.MembersMax + 1);
            Assert.Equal(101, input.Members.Count);
            Assert.Equal([ParishMessages.WorshipTeamMembersTooMany], Messages(input));
        }

        /// <summary>A user given twice gives the duplicate message only, even with another role or state.</summary>
        [Fact]
        public void Team_DuplicateUser_GivesTheDuplicateMessage()
        {
            var input = Team();
            input.Members = [new WorshipTeamMemberDTO { UserId = 21, RoleId = 2, IsActive = true }, new WorshipTeamMemberDTO { UserId = 21, RoleId = 3 }];

            Assert.Equal([ParishMessages.WorshipTeamMemberDuplicate], Messages(input));
        }

        /// <summary>Two users with the same role are valid: only the user must be unique.</summary>
        [Fact]
        public void Team_SameRoleForTwoUsers_IsValid()
        {
            var input = Team();
            input.Members = [new WorshipTeamMemberDTO { UserId = 21, RoleId = 2 }, new WorshipTeamMemberDTO { UserId = 22, RoleId = 2 }];

            Assert.Empty(Messages(input));
        }

        /// <summary>A null member list gives the member message only.</summary>
        [Fact]
        public void Team_NullMembers_GivesTheMemberMessage()
        {
            var input = Team();
            input.Members = null!;

            Assert.Equal([ParishMessages.WorshipTeamMemberRequired], Messages(input));
        }

        /// <summary>A member without a positive user or role gives its own message.</summary>
        /// <param name="value">The identifier.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void Team_MemberWithoutUserOrRole_GivesItsMessage(int value)
        {
            var user = Team();
            user.Members = [new WorshipTeamMemberDTO { UserId = value, RoleId = 2 }];
            var role = Team();
            role.Members = [new WorshipTeamMemberDTO { UserId = 21, RoleId = value }];

            Assert.Equal([ParishMessages.WorshipTeamMemberRequired], Messages(user));
            Assert.Equal([ParishMessages.WorshipTeamMemberRoleRequired], Messages(role));
        }

        /// <summary>An empty member gives the user and role messages, in rule order.</summary>
        [Fact]
        public void Team_EmptyMember_GivesTheUserAndRoleMessages()
        {
            var input = Team();
            input.Members = [new WorshipTeamMemberDTO()];

            Assert.Equal([ParishMessages.WorshipTeamMemberRequired, ParishMessages.WorshipTeamMemberRoleRequired], Messages(input));
        }

        /// <summary>A member row on its own needs a positive user and role.</summary>
        [Fact]
        public void Member_Rules_AreTheUserAndTheRole()
        {
            Assert.Empty(Messages(new WorshipTeamMemberDTOValidator(), new WorshipTeamMemberDTO { UserId = 21, RoleId = 2 }));
            Assert.Equal(
                [ParishMessages.WorshipTeamMemberRequired, ParishMessages.WorshipTeamMemberRoleRequired],
                Messages(new WorshipTeamMemberDTOValidator(), new WorshipTeamMemberDTO { UserId = -1, RoleId = 0 }));
        }

        /// <summary>A service that is given must be positive; no service (a parish-level team) is valid.</summary>
        /// <param name="serviceId">The service.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void Team_NonPositiveService_GivesTheServiceMessage(int serviceId)
        {
            var input = Team();
            input.ServiceId = serviceId;

            Assert.Equal([ParishMessages.WorshipServiceInvalid], Messages(input));
        }

        /// <summary>The shared validator holds the shared rules.</summary>
        [Fact]
        public void TeamBase_HoldsTheSharedRules()
        {
            Assert.Empty(Messages(new WorshipTeamBaseDTOValidator(), new WorshipTeamBaseDTO { Name = "Choir", Members = Members(1) }));
            Assert.Equal([ParishMessages.WorshipTeamNameRequired, ParishMessages.WorshipServiceInvalid], Messages(new WorshipTeamBaseDTOValidator(), new WorshipTeamBaseDTO { ServiceId = 0 }));
        }

        /// <summary>A valid edit form passes.</summary>
        [Fact]
        public void TeamUpdate_Valid_IsValid()
        {
            Assert.Empty(Messages(new WorshipTeamUpdateDTOValidator(), new WorshipTeamUpdateDTO { Id = 4, Name = "Choir", Members = Members(3), ServiceId = 3 }));
        }

        /// <summary>An edit form without a positive identifier gives the team message only.</summary>
        /// <param name="id">The identifier.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void TeamUpdate_NonPositiveId_GivesTheTeamMessage(int id)
        {
            Assert.Equal([ParishMessages.WorshipTeamInvalid], Messages(new WorshipTeamUpdateDTOValidator(), new WorshipTeamUpdateDTO { Id = id, Name = "Choir" }));
        }

        /// <summary>An edit form keeps the shared rules, then checks the identifier.</summary>
        [Fact]
        public void TeamUpdate_KeepsTheSharedRules()
        {
            var input = new WorshipTeamUpdateDTO { Name = "Choir", Members = Members(WorshipPlannerLimits.MembersMax + 1) };

            Assert.Equal([ParishMessages.WorshipTeamMembersTooMany, ParishMessages.WorshipTeamInvalid], Messages(new WorshipTeamUpdateDTOValidator(), input));
        }

        #endregion Team

        #region Role

        /// <summary>A new role (id 0) and a rename (positive id) are valid.</summary>
        /// <param name="id">The identifier.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        public void Role_Valid_IsValid(int id)
        {
            Assert.Empty(Messages(new WorshipRoleDTO { Id = id, Name = "Cantor" }));
        }

        /// <summary>A negative identifier gives the role message only.</summary>
        [Fact]
        public void Role_NegativeId_GivesTheRoleMessage()
        {
            Assert.Equal([ParishMessages.WorshipRoleInvalid], Messages(new WorshipRoleDTO { Id = -1, Name = "Cantor" }));
        }

        /// <summary>A role name is required; white space only counts as missing.</summary>
        /// <param name="name">The name.</param>
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Role_NoName_GivesTheRequiredMessage(string name)
        {
            Assert.Equal([ParishMessages.WorshipRoleNameRequired], Messages(new WorshipRoleDTO { Name = name }));
        }

        /// <summary>An empty role with a negative id gives both messages, in rule order.</summary>
        [Fact]
        public void Role_Empty_GivesBothMessages()
        {
            Assert.Equal([ParishMessages.WorshipRoleInvalid, ParishMessages.WorshipRoleNameRequired], Messages(new WorshipRoleDTO { Id = -1 }));
        }

        /// <summary>A role name is valid at its limit and refused one character above it.</summary>
        [Fact]
        public void Role_NameLimit_IsTheEdge()
        {
            Assert.Empty(Messages(new WorshipRoleDTO { Name = new string('a', WorshipPlannerLimits.RoleNameMaxLength) }));
            Assert.Equal([ParishMessages.WorshipRoleNameTooLong], Messages(new WorshipRoleDTO { Name = new string('a', WorshipPlannerLimits.RoleNameMaxLength + 1) }));
        }

        #endregion Role
    }
}
