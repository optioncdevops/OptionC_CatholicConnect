namespace CatholicConnect.Parish.API.Tests.Validators.Registration
{
    /// <summary>
    /// Tests for the online registration validators: a valid family and member registration, query, approval and rejection pass, and each failing rule gives its
    /// catalog message (the key, the family contact rules, the people count and head, the person profile rules, the member e-mail, the kind and status ranges, the
    /// registration and family ids, the reason required and within the column size).
    /// </summary>
    public class RegistrationValidatorTests
    {
        private static FamilyMemberProfileDTO Person(bool isHead = false)
        {
            return new FamilyMemberProfileDTO
            {
                FirstName = "Mary",
                LastName = "Plan",
                DateOfBirth = new DateTime(1982, 2, 2),
                Gender = 1,
                EthnicityId = 1,
                RelationshipTypeId = 2,
                Mobile = "5551110002",
                BloodGroupId = 1,
                IsHead = isHead
            };
        }

        private static PublicFamilyRegistrationDTO Family()
        {
            return new PublicFamilyRegistrationDTO
            {
                Key = Guid.NewGuid(),
                Name = "Plan Newcomers",
                HomePhone = "5552220000",
                Email = "newcomers@plan.local",
                AddressLine1 = "9 Road",
                City = "Town",
                StateId = 1,
                ZipCode = "12345",
                CountryId = 1,
                Members = [Person(), Person(isHead: true)]
            };
        }

        private static PublicMemberRegistrationDTO Member()
        {
            return new PublicMemberRegistrationDTO
            {
                Key = Guid.NewGuid(),
                FirstName = "John",
                LastName = "Single",
                DateOfBirth = new DateTime(1990, 3, 3),
                Gender = 0,
                EthnicityId = 1,
                RelationshipTypeId = 8,
                Mobile = "5551110003",
                BloodGroupId = 1,
                Email = "john@plan.local"
            };
        }

        private static string[] Messages(PublicFamilyRegistrationDTO input)
        {
            return [.. new PublicFamilyRegistrationDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] Messages(PublicMemberRegistrationDTO input)
        {
            return [.. new PublicMemberRegistrationDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Family_Valid_IsValid()
        {
            Assert.Empty(Messages(Family()));
        }

        [Fact]
        public void Family_NoKey_GivesTheLinkMessage()
        {
            var input = Family();
            input.Key = Guid.Empty;

            Assert.Equal([ParishMessages.RegistrationLinkInvalid], Messages(input));
        }

        [Fact]
        public void Family_ContactRules_AreTheFamilyFormRules()
        {
            var input = Family();
            input.Name = string.Empty;
            input.HomePhone = "123";
            input.ZipCode = "1";

            Assert.Equal([ParishMessages.FamilyNameRequired, ParishMessages.HomePhoneInvalid, ParishMessages.ZipInvalidUnitedStates], Messages(input));
        }

        [Fact]
        public void Family_DifferentMailingAddressWithoutItsFields_GivesTheMessages()
        {
            var input = Family();
            input.IsMailingSameAsPhysical = false;

            Assert.Equal([ParishMessages.Address1Required, ParishMessages.CityRequired, ParishMessages.CountryRequired, ParishMessages.ZipRequired], Messages(input));
        }

        [Fact]
        public void Family_NoPerson_GivesTheNoMemberMessage()
        {
            var input = Family();
            input.Members = [];

            Assert.Equal([ParishMessages.NoMember], Messages(input));
        }

        [Fact]
        public void Family_MoreThanFiftyPeople_GivesTheTooManyMessage()
        {
            var input = Family();
            input.Members = [.. Enumerable.Range(0, FamilyLimits.NewFamilyMaxMembers + 1).Select(_ => Person())];

            Assert.Equal([ParishMessages.TooManyMembers], Messages(input));
        }

        [Fact]
        public void Family_TwoHeads_GivesTheOneHeadMessage()
        {
            var input = Family();
            input.Members = [Person(isHead: true), Person(isHead: true)];

            Assert.Equal([ParishMessages.OneHeadOnly], Messages(input));
        }

        [Fact]
        public void Family_APersonBreaksTheProfileRules_GivesTheMessagesOfTheFirstFailingPerson()
        {
            var input = Family();
            input.Members[0].FirstName = string.Empty;
            input.Members[0].DateOfBirth = DateTime.UtcNow.AddDays(3);
            input.Members[1].Mobile = "12";

            Assert.Equal([ParishMessages.FirstNameRequired, ParishMessages.DateOfBirthInFuture], Messages(input));
        }

        [Fact]
        public void Family_TheSecondPersonBreaksARule_GivesItsMessage()
        {
            var input = Family();
            input.Members[1].Mobile = "12";

            Assert.Equal([ParishMessages.MobileInvalid], Messages(input));
        }

        [Fact]
        public void Member_Valid_IsValid()
        {
            Assert.Empty(Messages(Member()));
        }

        [Fact]
        public void Member_NoKey_GivesTheLinkMessage()
        {
            var input = Member();
            input.Key = Guid.Empty;

            Assert.Equal([ParishMessages.RegistrationLinkInvalid], Messages(input));
        }

        [Fact]
        public void Member_NoEmail_GivesTheEmailRequiredMessage()
        {
            var input = Member();
            input.Email = null;

            Assert.Equal([ParishMessages.RegistrationEmailRequired], Messages(input));
        }

        [Fact]
        public void Member_ProfileRules_AreTheAddMemberRules()
        {
            var input = Member();
            input.Gender = 4;
            input.EthnicityId = 0;
            input.BloodGroupId = 0;
            input.MaritalStatus = 9;
            input.Email = "not-an-email";

            Assert.Equal([ParishMessages.GenderRequired, ParishMessages.EthnicityRequired, ParishMessages.ParishEmailInvalid, ParishMessages.BloodGroupRequired, ParishMessages.MaritalStatusInvalid], Messages(input));
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData((byte)1, (byte)1)]
        [InlineData((byte)2, (byte)3)]
        public void Query_InRange_IsValid(byte? kind, byte? status)
        {
            Assert.True(new RegistrationQueryDTOValidator().Validate(new RegistrationQueryDTO { Kind = kind, Status = status }).IsValid);
        }

        [Fact]
        public void Query_KindOutOfRange_GivesTheKindMessage()
        {
            var errors = new RegistrationQueryDTOValidator().Validate(new RegistrationQueryDTO { Kind = 3 }).Errors;

            Assert.Equal(ParishMessages.RegistrationKindInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void Query_StatusOutOfRange_GivesTheStatusMessage()
        {
            var errors = new RegistrationQueryDTOValidator().Validate(new RegistrationQueryDTO { Status = 0 }).Errors;

            Assert.Equal(ParishMessages.RequestStatusInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void FamilyQuery_PageSizeAboveTheMaximum_IsRefused()
        {
            Assert.False(new RegistrationFamilyQueryDTOValidator().Validate(new RegistrationFamilyQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
            Assert.True(new RegistrationFamilyQueryDTOValidator().Validate(new RegistrationFamilyQueryDTO { Search = "Pl" }).IsValid);
        }

        [Theory]
        [InlineData(4, null)]
        [InlineData(4, 2)]
        public void Approve_Valid_IsValid(int id, int? familyId)
        {
            Assert.True(new RegistrationApproveDTOValidator().Validate(new RegistrationApproveDTO { Id = id, FamilyId = familyId }).IsValid);
        }

        [Fact]
        public void Approve_NoIdAndAFamilyZero_GiveTheirMessages()
        {
            var errors = new RegistrationApproveDTOValidator().Validate(new RegistrationApproveDTO { Id = 0, FamilyId = 0 }).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.RegistrationInvalid, ParishMessages.FamilyInvalid], errors);
        }

        [Fact]
        public void Reject_Valid_IsValid()
        {
            Assert.True(new RegistrationRejectDTOValidator().Validate(new RegistrationRejectDTO { Id = 4, Reason = new string('a', RegistrationLimits.ReasonMaxLength) }).IsValid);
        }

        [Fact]
        public void Reject_NoReason_GivesTheReasonRequiredMessage()
        {
            var errors = new RegistrationRejectDTOValidator().Validate(new RegistrationRejectDTO { Id = 4 }).Errors;

            Assert.Equal(ParishMessages.RejectionReasonRequired, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void Reject_ReasonAboveTheColumnAndNoId_GiveTheirMessages()
        {
            var errors = new RegistrationRejectDTOValidator().Validate(new RegistrationRejectDTO { Id = 0, Reason = new string('a', RegistrationLimits.ReasonMaxLength + 1) }).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.RegistrationInvalid, ParishMessages.RegistrationReasonTooLong], errors);
        }
    }
}
