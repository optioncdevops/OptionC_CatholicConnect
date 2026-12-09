namespace CatholicConnect.JobPortal.Application.Tests.Services.Profile
{
    /// <summary>
    /// Tests for <see cref="ProfileCompletenessCalculator"/> (PHASE.md D9-7, U9-06): the percent is the share of the items done, rounded down; the missing codes
    /// keep the procedure's order; no item gives 0. The existing ProfileService and ApplicationService tests prove the two older callers give the same answers.
    /// </summary>
    public class ProfileCompletenessCalculatorTests
    {
        [Fact]
        public void From_EightItemsThreeDone_Returns37AndTheMissingCodesInOrder()
        {
            List<CompletenessItemResult> items =
            [
                new() { Code = "headline", IsDone = true }, new() { Code = "about", IsDone = false }, new() { Code = "experience", IsDone = true },
                new() { Code = "education", IsDone = false }, new() { Code = "skills", IsDone = false }, new() { Code = "languages", IsDone = true },
                new() { Code = "resume", IsDone = false }, new() { Code = "preferences", IsDone = false }
            ];

            var completeness = ProfileCompletenessCalculator.From(items);

            Assert.Equal(37, completeness.Percent);
            Assert.Equal(["about", "education", "skills", "resume", "preferences"], completeness.Missing);
        }

        [Fact]
        public void From_AllDone_Returns100AndNoMissing()
        {
            var completeness = ProfileCompletenessCalculator.From([new() { Code = "headline", IsDone = true }, new() { Code = "about", IsDone = true }]);

            Assert.Equal(100, completeness.Percent);
            Assert.Empty(completeness.Missing);
        }

        [Fact]
        public void From_NoItem_Returns0()
        {
            Assert.Equal(0, ProfileCompletenessCalculator.From([]).Percent);
        }

        [Fact]
        public void From_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ProfileCompletenessCalculator.From(null!));
        }
    }
}
