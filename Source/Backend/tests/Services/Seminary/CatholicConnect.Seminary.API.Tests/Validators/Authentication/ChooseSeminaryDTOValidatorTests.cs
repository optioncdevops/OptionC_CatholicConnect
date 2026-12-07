namespace CatholicConnect.Seminary.API.Tests.Validators.Authentication
{
    /// <summary>
    /// Tests for <see cref="ChooseSeminaryDTOValidator"/>: a named seminary passes, none answers "Seminary Is Required.".
    /// </summary>
    public class ChooseSeminaryDTOValidatorTests
    {
        private readonly ChooseSeminaryDTOValidator _validator = new();

        [Fact]
        public void Validate_SeminaryNamed_Passes()
        {
            Assert.True(_validator.Validate(new ChooseSeminaryDTO { SeminaryId = 3 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Validate_NoSeminary_AnswersItsMessage(int seminaryId)
        {
            var result = _validator.Validate(new ChooseSeminaryDTO { SeminaryId = seminaryId });

            Assert.Equal(SeminaryMessages.SeminaryRequired, Assert.Single(result.Errors).ErrorMessage);
        }
    }
}
