namespace CatholicConnect.JobPortal.API.Tests.Validators.Authentication
{
    /// <summary>
    /// Tests for <see cref="ChooseAccountDTOValidator"/>: an account id above 0 is required.
    /// </summary>
    public class ChooseAccountDTOValidatorTests
    {
        private readonly ChooseAccountDTOValidator _validator = new();

        [Fact]
        public void Validate_AccountIdAboveZero_IsValid()
        {
            Assert.True(_validator.Validate(new ChooseAccountDTO { AccountId = 1 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Validate_AccountIdNotAboveZero_FailsWithTheRequiredMessage(int accountId)
        {
            var result = _validator.Validate(new ChooseAccountDTO { AccountId = accountId });

            Assert.Equal(JobPortalMessages.AccountIdRequired, Assert.Single(result.Errors).ErrorMessage);
        }
    }
}
