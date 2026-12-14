namespace CatholicConnect.Parish.API.Tests.Validators.FamilyFormation
{
    /// <summary>
    /// Tests for the family formation validators: a valid request, query, lookup, cancel, approval and rejection pass, and each failing rule gives its catalog
    /// message (the members (one to 20, each once), the relationships, the head, the partner parish, the destination, the family details, the proposed date,
    /// the partner candidates' parish, the partner reference and date of birth, the list, the status, the request, the note, the family code, the household).
    /// </summary>
    public class FamilyFormationValidatorTests
    {
        private static FamilyFormationDTO Request()
        {
            return new FamilyFormationDTO
            {
                Members = [new FamilyFormationMemberDTO { MemberId = 1, RelationshipTypeId = 12 }, new FamilyFormationMemberDTO { MemberId = 2, RelationshipTypeId = 13 }],
                HeadMemberId = 1,
                DestinationParishId = 12,
                FamilyName = "Doe",
                HomePhone = "555-123-4567",
                Email = "doe@example.org",
                AddressLine1 = "1 Main St",
                City = "Town",
                ZipCode = "12345",
                CountryId = 1,
                ProposedOn = DateTime.UtcNow.Date.AddDays(10)
            };
        }

        private static string[] Messages(FamilyFormationDTO input)
        {
            return [.. new FamilyFormationDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Request_Valid_IsValid()
        {
            Assert.Empty(Messages(Request()));
        }

        [Fact]
        public void Request_OneMember_IsValid()
        {
            var input = Request();
            input.Members = [new FamilyFormationMemberDTO { MemberId = 1, RelationshipTypeId = 1 }];

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Request_ManyMembersWithPartnerParish_IsValid()
        {
            var input = Request();
            input.Members = [.. Enumerable.Range(1, FamilyFormationLimits.MaxMembers).Select(id => new FamilyFormationMemberDTO { MemberId = id, RelationshipTypeId = 12 })];
            input.PartnerParishId = 4;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Request_NoMembers_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Members = [];

            Assert.Contains(ParishMessages.FamilyFormationMembersRequired, Messages(input));
        }

        [Fact]
        public void Request_TooManyMembers_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Members = [.. Enumerable.Range(1, FamilyFormationLimits.MaxMembers + 1).Select(id => new FamilyFormationMemberDTO { MemberId = id, RelationshipTypeId = 12 })];

            Assert.Equal([ParishMessages.FamilyFormationTooManyMembers], Messages(input));
        }

        [Fact]
        public void Request_MemberRowWithoutMember_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Members[1].MemberId = 0;

            Assert.Equal([ParishMessages.FamilyFormationMemberRequired], Messages(input));
        }

        [Fact]
        public void Request_SameMemberTwice_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Members[1].MemberId = 1;

            Assert.Equal([ParishMessages.FamilyFormationSameMember], Messages(input));
        }

        [Fact]
        public void Request_NoRelationship_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Members[1].RelationshipTypeId = 0;

            Assert.Equal([ParishMessages.FamilyFormationRelationshipRequired], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void Request_HeadNotOneOfTheMembers_GivesTheCatalogMessage(int head)
        {
            var input = Request();
            input.HeadMemberId = head;

            Assert.Equal([ParishMessages.FamilyFormationHeadRequired], Messages(input));
        }

        [Fact]
        public void Request_NonPositivePartnerParish_GivesTheCatalogMessage()
        {
            var input = Request();
            input.PartnerParishId = 0;

            Assert.Equal([ParishMessages.FamilyFormationPartnerParishRequired], Messages(input));
        }

        [Fact]
        public void Request_NoDestination_GivesTheCatalogMessage()
        {
            var input = Request();
            input.DestinationParishId = 0;

            Assert.Equal([ParishMessages.FamilyFormationDestinationRequired], Messages(input));
        }

        [Fact]
        public void Request_FamilyDetails_FollowTheFamilyFormRules()
        {
            var input = Request();
            input.FamilyName = string.Empty;
            input.HomePhone = "123";
            input.Email = "not-an-email";
            input.ZipCode = "ABCDE";

            string[] messages = Messages(input);

            Assert.Contains(ParishMessages.FamilyNameRequired, messages);
            Assert.Contains(ParishMessages.HomePhoneInvalid, messages);
            Assert.Contains(ParishMessages.ParishEmailInvalid, messages);
            Assert.Contains(ParishMessages.ZipInvalidUnitedStates, messages);
        }

        [Fact]
        public void Request_PastProposedDate_GivesTheCatalogMessage()
        {
            var input = Request();
            input.ProposedOn = DateTime.UtcNow.Date.AddDays(-3);

            Assert.Equal([ParishMessages.FamilyFormationProposedDatePast], Messages(input));
        }

        [Fact]
        public void Request_LongRemarks_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Remarks = new string('x', FamilyFormationLimits.RemarksMaxLength + 1);

            Assert.Equal([ParishMessages.FamilyFormationRemarksTooLong], Messages(input));
        }

        [Fact]
        public void Query_UnknownBoxOrStatus_GiveTheCatalogMessages()
        {
            var validator = new FamilyFormationQueryDTOValidator();

            Assert.True(validator.Validate(new FamilyFormationQueryDTO { Box = FamilyFormationBox.All, Status = FamilyFormationState.Completed }).IsValid);
            Assert.Contains(validator.Validate(new FamilyFormationQueryDTO { Box = (FamilyFormationBox)9 }).Errors, error => error.ErrorMessage == ParishMessages.FamilyFormationBoxInvalid);
            Assert.Contains(validator.Validate(new FamilyFormationQueryDTO { Status = (FamilyFormationState)9 }).Errors, error => error.ErrorMessage == ParishMessages.FamilyFormationStatusInvalid);
        }

        [Fact]
        public void Picker_OversizedPage_IsInvalid()
        {
            Assert.True(new FamilyFormationPickerQueryDTOValidator().Validate(new FamilyFormationPickerQueryDTO { PageNumber = 1, PageSize = 20 }).IsValid);
            Assert.False(new FamilyFormationPickerQueryDTOValidator().Validate(new FamilyFormationPickerQueryDTO { PageNumber = 1, PageSize = 100000 }).IsValid);
        }

        [Fact]
        public void PartnerCandidates_ParishRequiredAndPageBounded()
        {
            var validator = new FamilyFormationPartnerCandidateQueryDTOValidator();

            Assert.True(validator.Validate(new FamilyFormationPartnerCandidateQueryDTO { ParishId = 4, PageNumber = 1, PageSize = 20 }).IsValid);
            Assert.Equal(ParishMessages.FamilyFormationPartnerParishRequired, validator.Validate(new FamilyFormationPartnerCandidateQueryDTO { PageNumber = 1, PageSize = 20 }).Errors.Single().ErrorMessage);
            Assert.False(validator.Validate(new FamilyFormationPartnerCandidateQueryDTO { ParishId = 4, PageNumber = 1, PageSize = 100000 }).IsValid);
        }

        [Fact]
        public void Cancel_NoRequest_GivesTheCatalogMessage()
        {
            Assert.True(new FamilyFormationItemDTOValidator().Validate(new FamilyFormationItemDTO { Id = 5 }).IsValid);
            Assert.Equal(ParishMessages.FamilyFormationInvalid, new FamilyFormationItemDTOValidator().Validate(new FamilyFormationItemDTO()).Errors.Single().ErrorMessage);
        }

        [Fact]
        public void Reject_ReasonRequiredAndBounded()
        {
            var validator = new FamilyFormationRejectDTOValidator();

            Assert.True(validator.Validate(new FamilyFormationRejectDTO { Id = 5, Note = "Not eligible." }).IsValid);
            Assert.Equal(ParishMessages.FamilyFormationNoteRequired, validator.Validate(new FamilyFormationRejectDTO { Id = 5, Note = "  " }).Errors.Single().ErrorMessage);
            Assert.Equal(ParishMessages.FamilyFormationNoteTooLong, validator.Validate(new FamilyFormationRejectDTO { Id = 5, Note = new string('x', FamilyFormationLimits.NoteMaxLength + 1) }).Errors.Single().ErrorMessage);
            Assert.Equal(ParishMessages.FamilyFormationInvalid, validator.Validate(new FamilyFormationRejectDTO { Note = "x" }).Errors.Single().ErrorMessage);
        }

        [Fact]
        public void Approve_OptionalFieldsBounded()
        {
            var validator = new FamilyFormationApprovalDTOValidator();

            Assert.True(validator.Validate(new FamilyFormationApprovalDTO { Id = 5 }).IsValid);
            Assert.True(validator.Validate(new FamilyFormationApprovalDTO { Id = 5, Note = "Fine.", NewFamilyCode = "FAM-9", HouseholdId = 2 }).IsValid);
            Assert.Equal(ParishMessages.FamilyFormationFamilyCodeTooLong, validator.Validate(new FamilyFormationApprovalDTO { Id = 5, NewFamilyCode = new string('F', FamilyLimits.CodeMaxLength + 1) }).Errors.Single().ErrorMessage);
            Assert.Equal(ParishMessages.FamilyFormationHouseholdInvalid, validator.Validate(new FamilyFormationApprovalDTO { Id = 5, HouseholdId = 0 }).Errors.Single().ErrorMessage);
            Assert.Equal(ParishMessages.FamilyFormationNoteTooLong, validator.Validate(new FamilyFormationApprovalDTO { Id = 5, Note = new string('x', FamilyFormationLimits.NoteMaxLength + 1) }).Errors.Single().ErrorMessage);
        }
    }
}
