namespace CatholicConnect.Diocese.API.Tests.Validators.AssociationProcess
{
    /// <summary>
    /// Tests for the association process validators: the add, the update and the activate / deactivate bodies.
    /// </summary>
    public class AssociationProcessValidatorTests
    {
        private static AssociationProcessDTO Valid()
        {
            return new AssociationProcessDTO { AssociationId = 4, Title = "Step One", Description = "First, with a comma." };
        }

        [Fact]
        public void Add_CompleteBody_IsValid()
        {
            Assert.True(new AssociationProcessDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_EmptyBody_ListsTheRequiredFields()
        {
            var errors = new AssociationProcessDTOValidator().Validate(new AssociationProcessDTO()).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == DioceseMessages.ProcessAssociationRequired);
        }

        [Fact]
        public void Add_WithoutTitle_Fails()
        {
            var input = Valid();
            input.Title = "";

            Assert.Contains(new AssociationProcessDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.ProcessTitleRequired);
        }

        [Fact]
        public void Add_WithoutDescription_Fails()
        {
            var input = Valid();
            input.Description = "";

            Assert.Contains(new AssociationProcessDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.ProcessDescriptionRequired);
        }

        [Fact]
        public void Add_TitleLongerThanTheColumn_Fails()
        {
            var input = Valid();
            input.Title = new string('T', MinistryLimits.ProcessTitleMaxLength + 1);

            Assert.Contains(new AssociationProcessDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.ProcessTitleTooLong);
        }

        [Fact]
        public void Add_DescriptionOfExactlyTheColumnLength_IsValid()
        {
            var input = Valid();
            input.Description = new string('D', MinistryLimits.ProcessDescriptionMaxLength);

            Assert.True(new AssociationProcessDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_DescriptionLongerThanTheColumn_Fails()
        {
            var input = Valid();
            input.Description = new string('D', MinistryLimits.ProcessDescriptionMaxLength + 1);

            Assert.Contains(new AssociationProcessDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.ProcessDescriptionTooLong);
        }

        [Fact]
        public void Update_WithoutId_Fails()
        {
            var input = new AssociationProcessUpdateDTO { AssociationId = 4, Title = "T", Description = "D" };

            Assert.Contains(new AssociationProcessUpdateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.ProcessIdRequired);
        }

        [Fact]
        public void Update_CompleteBody_IsValid()
        {
            var input = new AssociationProcessUpdateDTO { Id = 2, AssociationId = 4, Title = "T", Description = "D" };

            Assert.True(new AssociationProcessUpdateDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(0, 2)]
        [InlineData(4, 0)]
        public void Switch_MissingIds_Fails(int association, int id)
        {
            Assert.False(new AssociationProcessSwitchDTOValidator().Validate(new AssociationProcessSwitchDTO { AssociationId = association, Id = id }).IsValid);
        }

        [Fact]
        public void Switch_BothIds_IsValid()
        {
            Assert.True(new AssociationProcessSwitchDTOValidator().Validate(new AssociationProcessSwitchDTO { AssociationId = 4, Id = 2 }).IsValid);
        }

        /// <summary>
        /// The title and the description of a process refuse an HTML tag with their own messages.
        /// </summary>
        [Fact]
        public void TitleAndDescription_WithHtmlTag_EachFailsWithTheHtmlMessage()
        {
            var input = Valid();
            input.Title = "<b>x</b>";
            input.Description = "<b>x</b>";

            string[] messages = [.. new AssociationProcessDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal(["Title Must Not Contain HTML Tags.", "Description Must Not Contain HTML Tags."], messages);
        }

        /// <summary>
        /// Plain text with punctuation passes the HTML check.
        /// </summary>
        [Fact]
        public void TitleAndDescription_WithPunctuation_Pass()
        {
            var input = Valid();
            input.Title = "Faith & Light, St. Mary's";
            input.Description = "Under 5 < 6 people";

            Assert.True(new AssociationProcessDTOValidator().Validate(input).IsValid);
        }
    }
}
