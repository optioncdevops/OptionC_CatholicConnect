namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for ReadingPlanItemDTOValidator: the plan and the position are positive numbers and each failure gives its own message.
    /// </summary>
    public class ReadingPlanValidatorTests
    {
        /// <summary>A valid body passes.</summary>
        [Fact]
        public void ValidBody_Passes()
        {
            Assert.True(new ReadingPlanItemDTOValidator().Validate(new ReadingPlanItemDTO { Id = 1, Position = 1 }).IsValid);
        }

        /// <summary>A missing plan or position gives its message.</summary>
        [Fact]
        public void MissingPlanOrPosition_GivesTheMessage()
        {
            var validator = new ReadingPlanItemDTOValidator();

            Assert.Equal([ParishMessages.ReadingPlanInvalid], validator.Validate(new ReadingPlanItemDTO { Id = 0, Position = 1 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.ReadingPositionInvalid], validator.Validate(new ReadingPlanItemDTO { Id = 1, Position = 0 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.ReadingPositionInvalid], validator.Validate(new ReadingPlanItemDTO { Id = 1, Position = -3 }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
