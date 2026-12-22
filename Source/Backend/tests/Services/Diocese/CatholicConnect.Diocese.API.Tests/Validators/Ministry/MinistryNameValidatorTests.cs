namespace CatholicConnect.Diocese.API.Tests.Validators.Ministry
{
    /// <summary>
    /// Tests for the name rule of <see cref="MinistryDTOValidator"/>: a name starts with a letter and holds only letters, spaces, periods, apostrophes and hyphens.
    /// </summary>
    public class MinistryNameValidatorTests
    {
        /// <summary>
        /// A name of letters, spaces, periods, apostrophes and hyphens is accepted; digits, symbols and HTML tags are refused with the shared message.
        /// </summary>
        /// <param name="name">The typed name.</param>
        /// <param name="accepted">Whether the name is accepted.</param>
        [Theory]
        [InlineData("Pastoral Council", true)]
        [InlineData("St. Mary's Guild", true)]
        [InlineData("Faith-Formation Team", true)]
        [InlineData("Council 2", false)]
        [InlineData("Youth & Family", false)]
        [InlineData("<b>Council</b>", false)]
        [InlineData("#1 Team", false)]
        public void Validate_Name_AcceptsOnlyLettersSpacesPeriodsApostrophesAndHyphens(string name, bool accepted)
        {
            var errors = new MinistryDTOValidator().Validate(new MinistryDTO { Name = name }).Errors;

            Assert.Equal(!accepted, errors.Any(error => error.ErrorMessage == DioceseMessages.NameTextInvalid.Replace("{PropertyName}", "Name")));
        }
    }
}
