namespace CatholicConnect.JobPortal.API.Tests.Validators.Talent
{
    /// <summary>
    /// Tests for the Talent validators (PHASE.md D7-17): a valid query with and without filters, and each failing rule with its catalog message (the place pair
    /// and kinds, at most 5 skills, 6 employment and 3 workplace types, ids above 0 and not twice, keywords up to 100 after the trim the procedure applies, page
    /// size up to 50, its own sort "1" to "3"), the invite form, the invitation note and the Sent Invitations query.
    /// </summary>
    public class TalentValidatorsTests
    {
        /// <summary>Validates a Talent Search query and answers the messages.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The error messages.</returns>
        private static List<string> Errors(TalentQueryDTO query)
        {
            return [.. new TalentQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void TalentQuery_ValidWithEveryFilterOrNone_Passes()
        {
            Assert.Empty(Errors(new TalentQueryDTO()));
            Assert.Empty(Errors(new TalentQueryDTO { Search = "organ", PlaceKind = 3, PlaceId = 12, SkillIds = [1, 2, 3, 4, 5], EmploymentTypeIds = [1, 2, 3, 4, 5, 6], WorkplaceTypeIds = [1, 2, 3], SortBy = "3", PageSize = 50 }));
        }

        [Theory]
        [InlineData(1, null)]
        [InlineData(null, 5)]
        [InlineData(0, 5)]
        [InlineData(2, 5)]
        [InlineData(5, 5)]
        [InlineData(2, 0)]
        public void TalentQuery_PlaceNotAPairOfKindAndId_Fails(int? kind, int? id)
        {
            Assert.Equal([JobPortalMessages.TalentPlaceInvalid], Errors(new TalentQueryDTO { PlaceKind = kind, PlaceId = id }));
        }

        [Fact]
        public void TalentQuery_ListsOverTheirLimitsTwiceOrNotPositive_Fail()
        {
            Assert.Equal([JobPortalMessages.TalentSkillsInvalid], Errors(new TalentQueryDTO { SkillIds = [1, 2, 3, 4, 5, 6] }));
            Assert.Equal([JobPortalMessages.TalentSkillsInvalid], Errors(new TalentQueryDTO { SkillIds = [1, 1] }));
            Assert.Equal([JobPortalMessages.TalentSkillsInvalid], Errors(new TalentQueryDTO { SkillIds = [0] }));
            Assert.Equal([JobPortalMessages.TalentEmploymentTypesInvalid], Errors(new TalentQueryDTO { EmploymentTypeIds = [1, 2, 3, 4, 5, 6, 7] }));
            Assert.Equal([JobPortalMessages.TalentEmploymentTypesInvalid], Errors(new TalentQueryDTO { EmploymentTypeIds = [2, 2] }));
            Assert.Equal([JobPortalMessages.TalentWorkplaceTypesInvalid], Errors(new TalentQueryDTO { WorkplaceTypeIds = [1, 2, 3, 4] }));
            Assert.Equal([JobPortalMessages.TalentWorkplaceTypesInvalid], Errors(new TalentQueryDTO { WorkplaceTypeIds = [-1] }));
        }

        [Fact]
        public void TalentQuery_KeywordsOver100AfterTheSqlTrim_Fail()
        {
            Assert.Equal([ValidationMessages.SearchTooLong], Errors(new TalentQueryDTO { Search = new string('a', InvitationLimits.SearchMaxLength + 1) }));
            Assert.Empty(Errors(new TalentQueryDTO { Search = "\t " + new string('a', InvitationLimits.SearchMaxLength) + " \n" }));
        }

        [Theory]
        [InlineData(0, 20, "1")]
        [InlineData(1, 51, "1")]
        [InlineData(1, 20, "4")]
        [InlineData(1, 20, "Name")]
        public void TalentQuery_PagingOrSortOutOfRange_Fails(int pageNumber, int pageSize, string sortBy)
        {
            Assert.Single(Errors(new TalentQueryDTO { PageNumber = pageNumber, PageSize = pageSize, SortBy = sortBy }));
        }

        [Fact]
        public void InviteJobQuery_ChecksThePersonTheSearchAndThePageSize()
        {
            var validator = new TalentInviteJobQueryDTOValidator();

            Assert.True(validator.Validate(new TalentInviteJobQueryDTO { SeekerId = 3, Search = "organ", PageSize = 50 }).IsValid);
            Assert.Equal([JobPortalMessages.TalentPersonRequired], validator.Validate(new TalentInviteJobQueryDTO()).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ValidationMessages.SearchTooLong], validator.Validate(new TalentInviteJobQueryDTO { SeekerId = 3, Search = new string('a', 101) }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([JobPortalMessages.SeekerPageSizeInvalid], validator.Validate(new TalentInviteJobQueryDTO { SeekerId = 3, PageSize = 51 }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Invitation_ValidWithOrWithoutANote_Passes()
        {
            var validator = new InvitationDTOValidator();

            Assert.True(validator.Validate(new InvitationDTO { SeekerId = 3, JobId = 5 }).IsValid);
            Assert.True(validator.Validate(new InvitationDTO { SeekerId = 3, JobId = 5, Message = "Line one\r\n\tline two" }).IsValid);
            Assert.True(validator.Validate(new InvitationDTO { SeekerId = 3, JobId = 5, Message = " " + new string('m', InvitationLimits.MessageMaxLength) + "\n" }).IsValid);
        }

        [Fact]
        public void Invitation_EachBrokenRule_FailsWithItsMessage()
        {
            var validator = new InvitationDTOValidator();

            Assert.Equal([JobPortalMessages.TalentPersonRequired, JobPortalMessages.JobIdRequired], validator.Validate(new InvitationDTO()).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([JobPortalMessages.InvitationMessageInvalid], validator.Validate(new InvitationDTO { SeekerId = 3, JobId = 5, Message = new string('m', InvitationLimits.MessageMaxLength + 1) }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([JobPortalMessages.InvitationMessageInvalid], validator.Validate(new InvitationDTO { SeekerId = 3, JobId = 5, Message = "Hi\u0007" }).Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData("Hi\u200Bthere")]
        [InlineData("Hi\u200Ethere")]
        [InlineData("Hi\u202Ethere")]
        [InlineData("Hi\u2066there\u2069")]
        [InlineData("\uFEFFHi there")]
        [InlineData("Hi\u00ADthere")]
        public void Invitation_NoteWithAFormatCharacter_FailsWithItsMessage(string message)
        {
            var validator = new InvitationDTOValidator();

            Assert.Equal([JobPortalMessages.InvitationMessageInvalid], validator.Validate(new InvitationDTO { SeekerId = 3, JobId = 5, Message = message }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Invitation_EveryFormatCharacterButTheZeroWidthJoiner_IsRefused()
        {
            var validator = new InvitationDTOValidator();
            var formatCharacters = Enumerable.Range(char.MinValue, char.MaxValue + 1).Select(code => (char)code).Where(character => char.GetUnicodeCategory(character) == UnicodeCategory.Format).ToList();

            Assert.NotEmpty(formatCharacters);
            Assert.All(formatCharacters.Where(character => character != InvitationLimits.MessageAllowedFormatCharacter), character => Assert.False(validator.Validate(new InvitationDTO { SeekerId = 3, JobId = 5, Message = "Hi " + character }).IsValid));
            Assert.True(validator.Validate(new InvitationDTO { SeekerId = 3, JobId = 5, Message = "Family \U0001F468\u200D\U0001F469 welcome, caf\u00E9" }).IsValid);
        }

        [Fact]
        public void SentInvitationQuery_ChecksTheJobTheStatusTheSearchThePageAndTheSort()
        {
            var validator = new TalentSentInvitationQueryDTOValidator();

            Assert.True(validator.Validate(new TalentSentInvitationQueryDTO()).IsValid);
            Assert.True(validator.Validate(new TalentSentInvitationQueryDTO { JobId = 5, Status = 5, Search = "Dora", SortBy = "3", PageSize = 50 }).IsValid);
            Assert.Equal([JobPortalMessages.JobIdRequired], validator.Validate(new TalentSentInvitationQueryDTO { JobId = 0 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([JobPortalMessages.InvitationStatusInvalid], validator.Validate(new TalentSentInvitationQueryDTO { Status = 6 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([JobPortalMessages.InvitationStatusInvalid], validator.Validate(new TalentSentInvitationQueryDTO { Status = 0 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([JobPortalMessages.SeekerPageSizeInvalid], validator.Validate(new TalentSentInvitationQueryDTO { PageSize = 51 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([JobPortalMessages.TalentSortInvalid], validator.Validate(new TalentSentInvitationQueryDTO { SortBy = "4" }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
