namespace CatholicConnect.Parish.API.Tests.Validators.Registration
{
    /// <summary>
    /// Tests for the online registration validators: a valid family and member registration, query, approval and rejection pass, and each failing rule gives its
    /// catalog message (the key, the family contact rules, the people count and head, the person profile rules, the member e-mail, the member address with the
    /// family address rules, the member study level, program, occupation and income, the kind and status ranges, the registration and family ids, the reason
    /// required and within the column size).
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
                Email = "john@plan.local",
                AddressLine1 = "4 Lane",
                City = "Town",
                StateId = 1,
                ZipCode = "12345",
                CountryId = 1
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

            Assert.Equal([ParishMessages.GenderRequired, ParishMessages.EthnicityRequired, ParishMessages.ParishEmailInvalid, ParishMessages.ParishSelectionInvalid, ParishMessages.MaritalStatusInvalid], Messages(input));
        }

        [Fact]
        public void Member_NoAddress_GivesTheAddressRequiredMessagesOfTheFamilyForm()
        {
            var input = Member();
            input.AddressLine1 = string.Empty;
            input.City = string.Empty;
            input.StateId = null;
            input.ZipCode = string.Empty;
            input.CountryId = 0;

            Assert.Equal([ParishMessages.Address1Required, ParishMessages.CityRequired, ParishMessages.CountryRequired, ParishMessages.ZipRequired], Messages(input));
        }

        [Fact]
        public void Member_AddressAtTheFamilyColumnSizes_IsValid()
        {
            var input = Member();
            input.AddressLine1 = new string('a', FamilyLimits.AddressMaxLength);
            input.AddressLine2 = new string('b', FamilyLimits.AddressMaxLength);
            input.City = new string('c', FamilyLimits.CityMaxLength);
            input.StateId = null;
            input.ZipCode = new string('9', FamilyLimits.ZipMaxLength);
            input.CountryId = 2;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Member_AddressAboveTheFamilyColumnSizesAndStateZero_GiveTheFamilyMessages()
        {
            var input = Member();
            input.AddressLine1 = new string('a', FamilyLimits.AddressMaxLength + 1);
            input.AddressLine2 = new string('b', FamilyLimits.AddressMaxLength + 1);
            input.City = new string('c', FamilyLimits.CityMaxLength + 1);
            input.StateId = 0;
            input.ZipCode = new string('9', FamilyLimits.ZipMaxLength + 1);
            input.CountryId = 2;

            Assert.Equal([ParishMessages.ParishAddressTooLong, ParishMessages.ParishAddressTooLong, ParishMessages.ParishCityTooLong, ParishMessages.StateInvalidValue, ParishMessages.ParishZipTooLong], Messages(input));
        }

        [Fact]
        public void Member_UnitedStatesZipNotInItsFormat_GivesTheUnitedStatesZipMessage()
        {
            var input = Member();
            input.ZipCode = "1";

            Assert.Equal([ParishMessages.ZipInvalidUnitedStates], Messages(input));
        }

        [Fact]
        public void Member_StudyLevelProgramOccupationAndIncomeGiven_IsValid()
        {
            var input = Member();
            input.StudyLevelId = 3;
            input.ProgramId = 7;
            input.OccupationId = 5;
            input.AnnualIncome = MemberLimits.AnnualIncomeMax;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Member_IncomeZero_IsValid()
        {
            var input = Member();
            input.AnnualIncome = 0;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Member_StudyLevelProgramAndOccupationZero_GiveTheSelectionMessage()
        {
            var input = Member();
            input.StudyLevelId = 0;
            input.ProgramId = 0;
            input.OccupationId = 0;

            Assert.Equal([ParishMessages.ParishSelectionInvalid, ParishMessages.ParishSelectionInvalid, ParishMessages.ParishSelectionInvalid], Messages(input));
        }

        [Fact]
        public void Member_IncomeNegative_GivesTheIncomeMessage()
        {
            var input = Member();
            input.AnnualIncome = -1;

            Assert.Equal([ParishMessages.AnnualIncomeInvalid], Messages(input));
        }

        [Fact]
        public void Member_IncomeAboveTheMaximum_GivesTheIncomeMessage()
        {
            var input = Member();
            input.AnnualIncome = MemberLimits.AnnualIncomeMax + 0.01m;

            Assert.Equal([ParishMessages.AnnualIncomeInvalid], Messages(input));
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

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Link_OnOrOff_IsValid(bool isOpen)
        {
            Assert.True(new RegistrationLinkDTOValidator().Validate(new RegistrationLinkDTO { IsOpen = isOpen }).IsValid);
        }

        [Fact]
        public void Link_NoValue_GivesTheSwitchRequiredMessage()
        {
            var errors = new RegistrationLinkDTOValidator().Validate(new RegistrationLinkDTO()).Errors;

            Assert.Equal(ParishMessages.RegistrationLinkSwitchRequired, Assert.Single(errors).ErrorMessage);
        }
    }
}
