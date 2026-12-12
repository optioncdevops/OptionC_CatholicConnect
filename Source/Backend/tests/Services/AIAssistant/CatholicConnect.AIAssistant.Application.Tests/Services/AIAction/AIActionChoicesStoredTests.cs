namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests of the choice limits for a choice the model writes (two to four options) and for a stored choice read back for the history (one to four: the fixed how-to answer offers one).
    /// </summary>
    public class AIActionChoicesStoredTests
    {
        /// <summary>Builds a choice with the given number of options.</summary>
        /// <param name="count">How many options.</param>
        /// <returns>The choice.</returns>
        private static AIChoiceSetResult Build(int count)
        {
            return new AIChoiceSetResult
            {
                Question = "Fill the form here?",
                Options = [.. Enumerable.Range(1, count).Select(index => new AIChoiceOptionResult { Label = $"Option {index}", Description = string.Empty })]
            };
        }

        /// <summary>A single option is not a valid choice for the model but is read back from the history.</summary>
        [Fact]
        public void SingleOption_IsValidOnlyWhenStored()
        {
            var one = Build(1);

            Assert.False(AIActionChoices.IsValid(one));
            Assert.NotNull(AIActionChoices.Parse(AIActionChoices.Serialize(one)));
        }

        /// <summary>No option and five options stay invalid, stored or not.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        public void OutOfRange_IsNeverValid(int count)
        {
            Assert.False(AIActionChoices.IsValid(Build(count)));
            Assert.Null(AIActionChoices.Parse(AIActionChoices.Serialize(Build(count))));
        }
    }
}
