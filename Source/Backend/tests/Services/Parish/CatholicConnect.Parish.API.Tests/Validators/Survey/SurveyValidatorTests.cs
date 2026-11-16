namespace CatholicConnect.Parish.API.Tests.Validators.Survey
{
    /// <summary>
    /// Tests for the survey validators: a valid survey, update, query, text question and choice question pass; every rule gives its catalog message; every
    /// limit passes at the edge and fails one character above it; the options must fit the field type (none for a text question, two or more different ones,
    /// ignoring case and outer spaces, for a choice question, at most 20); the updates need a positive identifier.
    /// </summary>
    public class SurveyValidatorTests
    {
        /// <summary>A valid survey add form.</summary>
        /// <returns>The form.</returns>
        private static SurveyDTO SurveyForm()
        {
            return new SurveyDTO { Name = "Parish Life", Description = "How the parish lives its faith.", IsActive = true };
        }

        /// <summary>A valid choice question.</summary>
        /// <returns>The form.</returns>
        private static SurveyQuestionDTO ChoiceForm()
        {
            return new SurveyQuestionDTO { SurveyId = 2, QuestionText = "How Often Do You Attend Mass?", FieldType = SurveyFieldType.SingleChoice, Options = ["Weekly", "Monthly"] };
        }

        /// <summary>The messages of a survey add form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(SurveyDTO input)
        {
            return [.. new SurveyDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a question add form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(SurveyQuestionDTO input)
        {
            return [.. new SurveyQuestionDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The valid forms and query pass.</summary>
        [Fact]
        public void ValidForms_Pass()
        {
            Assert.Empty(Messages(SurveyForm()));
            Assert.Empty(new SurveyUpdateDTOValidator().Validate(new SurveyUpdateDTO { Id = 4, Name = "Parish Life" }).Errors);
            Assert.Empty(new SurveyQueryDTOValidator().Validate(new SurveyQueryDTO { Search = "Par", SortBy = "name" }).Errors);
            Assert.Empty(Messages(ChoiceForm()));
            Assert.Empty(Messages(new SurveyQuestionDTO { SurveyId = 2, QuestionText = "Any Suggestions?", FieldType = SurveyFieldType.Text, SortOrder = 3 }));
            Assert.Empty(new SurveyQuestionUpdateDTOValidator().Validate(new SurveyQuestionUpdateDTO { Id = 9, SurveyId = 2, QuestionText = "Why?", FieldType = SurveyFieldType.Text }).Errors);
        }

        /// <summary>The survey name is required and within its column; the description within its column.</summary>
        [Fact]
        public void Survey_NameAndDescription_FollowTheirLimits()
        {
            Assert.Equal([ParishMessages.SurveyNameRequired], Messages(new SurveyDTO { Name = " " }));
            Assert.Empty(Messages(new SurveyDTO { Name = new string('a', SurveyLimits.NameMaxLength), Description = new string('d', SurveyLimits.DescriptionMaxLength) }));
            Assert.Equal([ParishMessages.SurveyNameTooLong], Messages(new SurveyDTO { Name = new string('a', SurveyLimits.NameMaxLength + 1) }));
            Assert.Equal([ParishMessages.SurveyDescriptionTooLong], Messages(new SurveyDTO { Name = "Parish Life", Description = new string('d', SurveyLimits.DescriptionMaxLength + 1) }));
        }

        /// <summary>The updates need a positive identifier.</summary>
        /// <param name="id">The identifier.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Updates_NonPositiveId_AreRefused(int id)
        {
            Assert.Equal([ParishMessages.SurveyInvalid], new SurveyUpdateDTOValidator().Validate(new SurveyUpdateDTO { Id = id, Name = "Parish Life" }).Errors.Select(error => error.ErrorMessage));
            var question = new SurveyQuestionUpdateDTO { Id = id, SurveyId = 2, QuestionText = "Why?", FieldType = SurveyFieldType.Text };
            Assert.Equal([ParishMessages.SurveyQuestionInvalid], new SurveyQuestionUpdateDTOValidator().Validate(question).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The query keeps the shared paging rules.</summary>
        [Fact]
        public void Query_PageSizeAboveTheMaximum_IsRefused()
        {
            Assert.NotEmpty(new SurveyQueryDTOValidator().Validate(new SurveyQueryDTO { PageSize = 1000 }).Errors);
        }

        /// <summary>The question needs a survey, a text within its column, a known field type and a positive order when given.</summary>
        [Fact]
        public void Question_Fields_FollowTheirRules()
        {
            var form = ChoiceForm();
            form.SurveyId = 0;
            Assert.Equal([ParishMessages.SurveyInvalid], Messages(form));

            form = ChoiceForm();
            form.QuestionText = string.Empty;
            Assert.Equal([ParishMessages.SurveyQuestionRequired], Messages(form));

            form.QuestionText = new string('q', SurveyLimits.QuestionTextMaxLength);
            Assert.Empty(Messages(form));
            form.QuestionText = new string('q', SurveyLimits.QuestionTextMaxLength + 1);
            Assert.Equal([ParishMessages.SurveyQuestionTooLong], Messages(form));

            form = ChoiceForm();
            form.FieldType = (SurveyFieldType)4;
            Assert.Equal([ParishMessages.SurveyFieldTypeInvalid], Messages(form));

            form = ChoiceForm();
            form.SortOrder = 0;
            Assert.Equal([ParishMessages.SurveySortOrderInvalid], Messages(form));
        }

        /// <summary>The options must fit the field type.</summary>
        /// <param name="fieldType">The field type.</param>
        /// <param name="options">The options, joined by "|" (an empty text for none).</param>
        /// <param name="fits">Whether they fit.</param>
        [Theory]
        [InlineData(SurveyFieldType.Text, "", true)]
        [InlineData(SurveyFieldType.Text, "Yes|No", false)]
        [InlineData(SurveyFieldType.SingleChoice, "", false)]
        [InlineData(SurveyFieldType.SingleChoice, "Yes", false)]
        [InlineData(SurveyFieldType.SingleChoice, "Yes|No", true)]
        [InlineData(SurveyFieldType.MultipleChoice, "Choir|Youth|Choir", false)]
        [InlineData(SurveyFieldType.MultipleChoice, "Choir|choir ", false)]
        [InlineData(SurveyFieldType.MultipleChoice, "Choir|Youth|Altar", true)]
        public void Question_Options_MustFitTheFieldType(SurveyFieldType fieldType, string options, bool fits)
        {
            ArgumentNullException.ThrowIfNull(options);
            var form = new SurveyQuestionDTO { SurveyId = 2, QuestionText = "Q", FieldType = fieldType, Options = options.Length == 0 ? [] : [.. options.Split('|')] };

            Assert.Equal(fits, SurveyQuestionDTOValidator.OptionsFitTheFieldType(form));
            string[] expected = fits ? [] : [ParishMessages.SurveyOptionsMisfit];
            Assert.Equal(expected, Messages(form));
        }

        /// <summary>Each option is required and within its column; at most 20 options.</summary>
        [Fact]
        public void Question_Options_FollowTheirLimits()
        {
            var form = ChoiceForm();
            form.Options = ["Weekly", " "];
            Assert.Contains(ParishMessages.SurveyOptionRequired, Messages(form));

            form.Options = ["Weekly", new string('o', SurveyLimits.OptionTextMaxLength)];
            Assert.Empty(Messages(form));
            form.Options = ["Weekly", new string('o', SurveyLimits.OptionTextMaxLength + 1)];
            Assert.Equal([ParishMessages.SurveyOptionTooLong], Messages(form));

            form.Options = [.. Enumerable.Range(1, SurveyLimits.OptionsMax).Select(number => $"Option {number}")];
            Assert.Empty(Messages(form));
            form.Options = [.. Enumerable.Range(1, SurveyLimits.OptionsMax + 1).Select(number => $"Option {number}")];
            Assert.Equal([ParishMessages.SurveyOptionsTooMany], Messages(form));
        }

        /// <summary>The messages are the catalog texts the frontend validator repeats.</summary>
        [Fact]
        public void Messages_AreTheCatalogTexts()
        {
            Assert.Equal("Survey Name Is Required.", ParishMessages.SurveyNameRequired);
            Assert.Equal("Question Is Required.", ParishMessages.SurveyQuestionRequired);
            Assert.Equal("The Options Do Not Fit The Field Type.", ParishMessages.SurveyOptionsMisfit);
            Assert.Equal("Option Must Be 50 Characters Or Fewer.", ParishMessages.SurveyOptionTooLong);
        }
    }
}
