namespace CatholicConnect.Parish.API.Tests.Validators.Household
{
    /// <summary>
    /// Tests for the household validators (<see cref="HouseholdDTOValidator"/>, <see cref="HouseholdUpdateDTOValidator"/>, <see cref="HouseholdQueryDTOValidator"/>,
    /// <see cref="HouseholdFamilyChoiceQueryDTOValidator"/>, <see cref="HouseholdHeadCandidateQueryDTOValidator"/>, <see cref="HouseholdFamilyDTOValidator"/>,
    /// <see cref="HouseholdFamilyRemoveDTOValidator"/>, <see cref="HouseholdHeadChangeDTOValidator"/> and <see cref="HouseholdStatusDTOValidator"/>): a valid form
    /// passes and each failing rule gives its catalog message.
    /// </summary>
    public class HouseholdValidatorTests
    {
        private static void Fill(HouseholdBaseDTO input)
        {
            input.Name = "Smith Household";
            input.AddressLine1 = "1 Main St";
            input.City = "Springfield";
            input.StateId = 5;
            input.ZipCode = "12345";
            input.CountryId = 1;
        }

        private static HouseholdDTO Household()
        {
            var input = new HouseholdDTO { FamilyIds = [3, 4], HeadMemberId = 8 };
            Fill(input);
            return input;
        }

        private static HouseholdUpdateDTO Update()
        {
            var input = new HouseholdUpdateDTO { Id = 5 };
            Fill(input);
            return input;
        }

        private static string[] Messages(HouseholdDTO input)
        {
            return [.. new HouseholdDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] Messages(HouseholdUpdateDTO input)
        {
            return [.. new HouseholdUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Household_ValidForm_IsValid()
        {
            Assert.Empty(Messages(Household()));
        }

        [Fact]
        public void Update_ValidForm_IsValid()
        {
            Assert.Empty(Messages(Update()));
        }

        [Fact]
        public void Household_EmptyForm_ReportsEachRequiredField()
        {
            Assert.Equal([ParishMessages.HouseholdNameRequired, ParishMessages.Address1Required, ParishMessages.CityRequired, ParishMessages.CountryRequired, ParishMessages.ZipRequired, ParishMessages.HouseholdFamiliesRequired, ParishMessages.HouseholdHeadRequired], Messages(new HouseholdDTO()));
        }

        [Fact]
        public void Household_NameLongerThanTheColumn_FailsWithNameTooLong()
        {
            var input = Household();
            input.Name = new string('N', HouseholdLimits.NameMaxLength + 1);

            Assert.Equal([ParishMessages.HouseholdNameTooLong], Messages(input));
        }

        [Fact]
        public void Household_TooManyFamilies_FailsWithTooManyFamilies()
        {
            var input = Household();
            input.FamilyIds = [.. Enumerable.Range(1, HouseholdLimits.NewHouseholdMaxFamilies + 1)];

            Assert.Equal([ParishMessages.HouseholdTooManyFamilies], Messages(input));
        }

        [Fact]
        public void Household_FamilyIdNotPositive_FailsWithFamilyInvalid()
        {
            var input = Household();
            input.FamilyIds = [3, 0];

            Assert.Equal([ParishMessages.FamilyInvalid], Messages(input));
        }

        [Fact]
        public void Household_UnitedStatesZipInTheWrongFormat_FailsWithZipInvalid()
        {
            var input = Household();
            input.ZipCode = "1234";

            Assert.Equal([ParishMessages.ZipInvalidUnitedStates], Messages(input));
        }

        [Fact]
        public void Update_NoId_FailsWithHouseholdInvalid()
        {
            var input = Update();
            input.Id = 0;

            Assert.Equal([ParishMessages.HouseholdInvalid], Messages(input));
        }

        [Fact]
        public void Queries_DefaultValues_AreValid()
        {
            Assert.True(new HouseholdQueryDTOValidator().Validate(new HouseholdQueryDTO()).IsValid);
            Assert.True(new HouseholdFamilyChoiceQueryDTOValidator().Validate(new HouseholdFamilyChoiceQueryDTO()).IsValid);
            Assert.True(new HouseholdHeadCandidateQueryDTOValidator().Validate(new HouseholdHeadCandidateQueryDTO { HouseholdId = 5, FamilyIds = [3] }).IsValid);
        }

        [Fact]
        public void Query_PageSizeZero_IsInvalid()
        {
            Assert.False(new HouseholdQueryDTOValidator().Validate(new HouseholdQueryDTO { PageSize = 0 }).IsValid);
        }

        [Fact]
        public void HeadCandidates_HouseholdOrFamilyNotPositive_FailWithTheirMessages()
        {
            var errors = new HouseholdHeadCandidateQueryDTOValidator().Validate(new HouseholdHeadCandidateQueryDTO { HouseholdId = 0, FamilyIds = [-1] }).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.HouseholdInvalid, ParishMessages.FamilyInvalid], errors);
        }

        [Fact]
        public void Associate_EmptyForm_ReportsTheHouseholdAndTheFamily()
        {
            var errors = new HouseholdFamilyDTOValidator().Validate(new HouseholdFamilyDTO()).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.HouseholdInvalid, ParishMessages.FamilyInvalid], errors);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Remove_NoReason_FailsWithReasonRequired(string reason)
        {
            var errors = new HouseholdFamilyRemoveDTOValidator().Validate(new HouseholdFamilyRemoveDTO { HouseholdId = 5, FamilyId = 3, Reason = reason }).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.HouseholdRemoveReasonRequired], errors);
        }

        [Fact]
        public void Remove_ReasonLongerThanTheColumn_FailsWithReasonTooLong()
        {
            var input = new HouseholdFamilyRemoveDTO { HouseholdId = 5, FamilyId = 3, Reason = new string('R', HouseholdLimits.RemoveReasonMaxLength + 1) };

            var errors = new HouseholdFamilyRemoveDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.HouseholdRemoveReasonTooLong], errors);
        }

        [Fact]
        public void Remove_ValidForm_IsValid()
        {
            Assert.True(new HouseholdFamilyRemoveDTOValidator().Validate(new HouseholdFamilyRemoveDTO { HouseholdId = 5, FamilyId = 3, Reason = "Moved out." }).IsValid);
        }

        [Fact]
        public void ChangeHead_EmptyForm_ReportsTheHouseholdAndTheHead()
        {
            var errors = new HouseholdHeadChangeDTOValidator().Validate(new HouseholdHeadChangeDTO()).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.HouseholdInvalid, ParishMessages.HouseholdHeadRequired], errors);
        }

        [Fact]
        public void Status_NoHousehold_FailsWithHouseholdInvalid()
        {
            var errors = new HouseholdStatusDTOValidator().Validate(new HouseholdStatusDTO()).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.HouseholdInvalid], errors);
            Assert.True(new HouseholdStatusDTOValidator().Validate(new HouseholdStatusDTO { HouseholdId = 5 }).IsValid);
        }
    }
}
