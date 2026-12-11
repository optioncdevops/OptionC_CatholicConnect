namespace CatholicConnect.Parish.API.Tests.Validators.FamilyFormation
{
    /// <summary>
    /// Tests for the family formation validators: a valid request, query, lookup, cancel, approval and rejection pass, and each failing rule gives its catalog
    /// message (the members, the relationships, the head, the destination, the family details, the proposed date, the partner reference and date of birth, the
    /// list, the status, the request, the note, the family code, the household).
    /// </summary>
    public class FamilyFormationValidatorTests
    {
        private static FamilyFormationDTO Request()
        {
            return new FamilyFormationDTO
            {
                FirstMemberId = 1,
                SecondMemberId = 2,
                FirstRelationshipTypeId = 12,
                SecondRelationshipTypeId = 13,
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
        public void Request_PartnerOfAnotherParish_WithReferenceAndDateOfBirth_IsValid()
        {
            var input = Request();
            input.SecondMemberCode = "M-9";
            input.SecondMemberDateOfBirth = new DateTime(1990, 1, 1);

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Request_MissingMembers_GiveTheCatalogMessages()
        {
            var input = Request();
            input.FirstMemberId = 0;
            input.SecondMemberId = 0;

            Assert.Contains(ParishMessages.FamilyFormationFirstMemberRequired, Messages(input));
            Assert.Contains(ParishMessages.FamilyFormationSecondMemberRequired, Messages(input));
        }

        [Fact]
        public void Request_SameMemberTwice_GivesTheCatalogMessage()
        {
            var input = Request();
            input.SecondMemberId = 1;

            Assert.Equal([ParishMessages.FamilyFormationSameMember], Messages(input));
        }

        [Fact]
        public void Request_NoRelationship_GivesTheCatalogMessage()
        {
            var input = Request();
            input.SecondRelationshipTypeId = 0;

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
        public void Request_ReferenceWithoutDateOfBirth_GivesTheCatalogMessage()
        {
            var input = Request();
            input.SecondMemberCode = "M-9";

            Assert.Equal([ParishMessages.FamilyFormationPartnerDateOfBirthRequired], Messages(input));
        }

        [Fact]
        public void Request_DateOfBirthWithoutReference_GivesTheCatalogMessage()
        {
            var input = Request();
            input.SecondMemberDateOfBirth = new DateTime(1990, 1, 1);

            Assert.Equal([ParishMessages.FamilyFormationPartnerCodeRequired], Messages(input));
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
        public void Partner_EachMissingPart_GivesTheCatalogMessage()
        {
            var validator = new FamilyFormationPartnerQueryDTOValidator();
            var valid = new FamilyFormationPartnerQueryDTO { ParishId = 4, MemberCode = "M-9", DateOfBirth = new DateTime(1990, 1, 1) };

            Assert.True(validator.Validate(valid).IsValid);
            Assert.Equal(ParishMessages.FamilyFormationPartnerParishRequired, validator.Validate(new FamilyFormationPartnerQueryDTO { MemberCode = "M-9", DateOfBirth = valid.DateOfBirth }).Errors.Single().ErrorMessage);
            Assert.Equal(ParishMessages.FamilyFormationPartnerCodeRequired, validator.Validate(new FamilyFormationPartnerQueryDTO { ParishId = 4, MemberCode = "  ", DateOfBirth = valid.DateOfBirth }).Errors.Single().ErrorMessage);
            Assert.Equal(ParishMessages.FamilyFormationPartnerCodeTooLong, validator.Validate(new FamilyFormationPartnerQueryDTO { ParishId = 4, MemberCode = new string('M', FamilyFormationLimits.MemberCodeMaxLength + 1), DateOfBirth = valid.DateOfBirth }).Errors.Single().ErrorMessage);
            Assert.Equal(ParishMessages.FamilyFormationPartnerDateOfBirthRequired, validator.Validate(new FamilyFormationPartnerQueryDTO { ParishId = 4, MemberCode = "M-9" }).Errors.Single().ErrorMessage);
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
