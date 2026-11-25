namespace CatholicConnect.DPCommon.Application.Tests.Validators.CongregationPresence
{
    /// <summary>
    /// Tests for <see cref="CongregationPresenceDTOValidator"/>: a valid dialog passes (with and without the optional province and date) and each failing rule gives
    /// its catalog message.
    /// </summary>
    public class CongregationPresenceValidatorTests
    {
        private readonly CongregationPresenceDTOValidator _validator = new();

        [Fact]
        public void Validate_CongregationOnly_Passes()
        {
            Assert.True(_validator.Validate(new CongregationPresenceDTO { CongregationId = 4 }).IsValid);
        }

        [Fact]
        public void Validate_EveryField_Passes()
        {
            var input = new CongregationPresenceDTO { CongregationId = 4, ProvinceId = 2, ArrivedOn = new DateTime(1990, 5, 1, 0, 0, 0, DateTimeKind.Utc) };

            Assert.True(_validator.Validate(input).IsValid);
        }

        [Fact]
        public void Validate_Today_Passes()
        {
            Assert.True(_validator.Validate(new CongregationPresenceDTO { CongregationId = 4, ArrivedOn = DateTime.UtcNow.Date }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Validate_NoCongregation_FailsWithRequired(int congregationId)
        {
            var errors = _validator.Validate(new CongregationPresenceDTO { CongregationId = congregationId }).Errors;

            Assert.Equal(DPCommonMessages.CongregationRequired, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void Validate_ProvinceNotPositive_FailsWithSelectionInvalid()
        {
            var errors = _validator.Validate(new CongregationPresenceDTO { CongregationId = 4, ProvinceId = 0 }).Errors;

            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void Validate_ArrivedOnInTheFuture_FailsWithItsMessage()
        {
            var errors = _validator.Validate(new CongregationPresenceDTO { CongregationId = 4, ArrivedOn = DateTime.UtcNow.AddDays(3) }).Errors;

            Assert.Equal(DPCommonMessages.ArrivedOnInFuture, Assert.Single(errors).ErrorMessage);
        }
    }
}
