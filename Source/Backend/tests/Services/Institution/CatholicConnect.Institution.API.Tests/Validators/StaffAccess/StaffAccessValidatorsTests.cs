namespace CatholicConnect.Institution.API.Tests.Validators.StaffAccess
{
    /// <summary>
    /// Tests for the Access tab validators: a valid value and each failing rule with its message.
    /// </summary>
    public class StaffAccessValidatorsTests
    {
        private static string[] Messages<T>(AbstractValidator<T> validator, T input)
        {
            return [.. validator.Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void StaffAccessQueryDTOValidator_RowMissing_IsRefused()
        {
            Assert.Contains(StaffMessages.StaffRequired, Messages(new StaffAccessQueryDTOValidator(), new StaffAccessQueryDTO()));
            Assert.Empty(Messages(new StaffAccessQueryDTOValidator(), new StaffAccessQueryDTO { StaffId = 5 }));
        }

        [Fact]
        public void StaffAccessDTOValidator_ManageOnAFeature_IsValid()
        {
            Assert.Empty(Messages(new StaffAccessDTOValidator(), new StaffAccessDTO { StaffId = 5, Features = [new StaffAccessItemDTO { FeatureId = 3, AccessLevel = 2 }] }));
        }

        [Fact]
        public void StaffAccessDTOValidator_LevelOrFeatureInvalid_IsRefused()
        {
            Assert.Contains(StaffMessages.AccessLevelInvalid, Messages(new StaffAccessDTOValidator(), new StaffAccessDTO { StaffId = 5, Features = [new StaffAccessItemDTO { FeatureId = 3, AccessLevel = 3 }] }));
            Assert.Contains(StaffMessages.FeatureRequired, Messages(new StaffAccessDTOValidator(), new StaffAccessDTO { StaffId = 5, Features = [new StaffAccessItemDTO { FeatureId = 0, AccessLevel = 1 }] }));
            Assert.Contains(StaffMessages.StaffRequired, Messages(new StaffAccessDTOValidator(), new StaffAccessDTO { Features = [] }));
        }
    }
}
