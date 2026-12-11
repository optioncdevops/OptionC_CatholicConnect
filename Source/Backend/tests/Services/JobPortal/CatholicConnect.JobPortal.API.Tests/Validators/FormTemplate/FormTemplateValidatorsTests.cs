namespace CatholicConnect.JobPortal.API.Tests.Validators.FormTemplate
{
    /// <summary>
    /// Tests for the form template validators: a valid template passes; the name, the modes, the template id and the sort column refuse their bad values with
    /// their catalog messages; the question rules are the shared ones.
    /// </summary>
    public class FormTemplateValidatorsTests
    {
        /// <summary>Builds a template that passes every rule.</summary>
        /// <returns>The template.</returns>
        private static FormTemplateUpdateDTO ValidTemplate()
        {
            return new FormTemplateUpdateDTO { Id = 4, Name = "Choir roles", ResumeMode = 1, CoverLetterMode = 2, Questions = FormTestData.ValidQuestions() };
        }

        /// <summary>Validates a template changed by the test with the add validator and returns the error messages.</summary>
        /// <param name="change">The change to a valid template.</param>
        /// <returns>The error messages.</returns>
        private static List<string> ErrorsOf(Action<FormTemplateDTO> change)
        {
            var template = ValidTemplate();
            change(template);
            return [.. new FormTemplateDTOValidator().Validate(template).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Validate_ValidTemplate_IsValid()
        {
            Assert.Empty(ErrorsOf(_ => { }));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("  ")]
        public void Validate_NameMissing_FailsWithTheNameMessage(string? name)
        {
            Assert.Equal([JobPortalMessages.TemplateNameRequired], ErrorsOf(template => template.Name = name));
        }

        [Fact]
        public void Validate_NameTooLong_FailsWithTheNameMessage()
        {
            Assert.Equal([JobPortalMessages.TemplateNameRequired], ErrorsOf(template => template.Name = new string('a', FormLimits.TemplateNameMaxLength + 1)));
        }

        [Fact]
        public void Validate_NameLongOnlyWithWhitespace_FailsWithTheNameMessage()
        {
            Assert.Equal([JobPortalMessages.TemplateNameRequired], ErrorsOf(template => template.Name = "Choir" + new string(' ', FormLimits.TemplateNameMaxLength)));
        }

        [Fact]
        public void Validate_NameOfTabsAndLineBreaksOnly_FailsWithTheNameMessage()
        {
            Assert.Equal([JobPortalMessages.TemplateNameRequired], ErrorsOf(template => template.Name = "\t\r\n"));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void Validate_ResumeModeOutOfRange_FailsWithTheModeMessage(int mode)
        {
            Assert.Equal([JobPortalMessages.FormModeInvalid], ErrorsOf(template => template.ResumeMode = mode));
        }

        [Fact]
        public void Validate_CoverLetterModeOutOfRange_FailsWithTheModeMessage()
        {
            Assert.Equal([JobPortalMessages.FormModeInvalid], ErrorsOf(template => template.CoverLetterMode = 0));
        }

        [Fact]
        public void Validate_InvalidQuestion_FailsWithTheQuestionMessage()
        {
            Assert.Equal([JobPortalMessages.QuestionKindInvalid], ErrorsOf(template => template.Questions[0].Kind = 0));
        }

        [Fact]
        public void UpdateValidator_ValidTemplate_IsValid()
        {
            Assert.True(new FormTemplateUpdateDTOValidator().Validate(ValidTemplate()).IsValid);
        }

        [Fact]
        public void UpdateValidator_IdZero_FailsWithTheTemplateIdMessage()
        {
            var template = ValidTemplate();
            template.Id = 0;

            var result = new FormTemplateUpdateDTOValidator().Validate(template);

            Assert.Equal([JobPortalMessages.TemplateIdRequired], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void UpdateValidator_RunsTheTemplateRules()
        {
            var template = ValidTemplate();
            template.Name = null;

            var result = new FormTemplateUpdateDTOValidator().Validate(template);

            Assert.Equal([JobPortalMessages.TemplateNameRequired], result.Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData("Name")]
        [InlineData("updatedat")]
        [InlineData(null)]
        public void QueryValidator_KnownSortColumn_IsValid(string? sortBy)
        {
            Assert.True(new FormTemplateQueryDTOValidator().Validate(new FormTemplateQueryDTO { SortBy = sortBy }).IsValid);
        }

        [Fact]
        public void QueryValidator_UnknownSortColumn_FailsWithTheSortMessage()
        {
            var result = new FormTemplateQueryDTOValidator().Validate(new FormTemplateQueryDTO { SortBy = "CreatedBy" });

            Assert.Equal([ValidationMessages.SortByInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void QueryValidator_PageSizeZero_Fails()
        {
            Assert.False(new FormTemplateQueryDTOValidator().Validate(new FormTemplateQueryDTO { PageSize = 0 }).IsValid);
        }
    }
}
