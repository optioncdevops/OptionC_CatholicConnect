namespace CatholicConnect.Donor.API.Tests.Validators.Survey
{
    /// <summary>
    /// Tests of the survey builder validators (the legacy checked in the browser only, with 200 or 150 characters and options 3 and 4 without a
    /// limit, defect 11): the title 1 to 100; 1 to 50 questions, each saved question once; a question 1 to 200, type 1 to 3; a Textbox without
    /// options; a choice question with 2 to 4 distinct options (ignoring case) of 1 to 100; the survey key and the image rules.
    /// </summary>
    public class SurveyValidatorTests
    {
        /// <summary>A valid survey with a Textbox and a Single Choice question.</summary>
        /// <returns>The survey.</returns>
        private static SurveyCreateDTO Valid()
        {
            return new SurveyCreateDTO
            {
                EventId = 27,
                SurveyTitle = "Retreat Survey",
                Questions =
                [
                    new SurveyQuestionInputDTO { QuestionText = "What did you like?", QuestionType = 1 },
                    new SurveyQuestionInputDTO { QuestionText = "How was it?", QuestionType = 2, Options = [new SurveyOptionInputDTO { OptionText = "Good" }, new SurveyOptionInputDTO { OptionText = "Poor" }] }
                ]
            };
        }

        /// <summary>The messages of a survey.</summary>
        /// <param name="input">The survey.</param>
        /// <returns>The messages.</returns>
        private static List<string> Errors(SurveyCreateDTO input)
        {
            return [.. new SurveyCreateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A valid survey is accepted, also without an event (the default survey) and with 50 questions and 4 options.</summary>
        [Fact]
        public void Create_Valid_IsValid()
        {
            var full = Valid();
            full.EventId = null;
            full.Questions = [.. Enumerable.Range(1, SurveyLimits.QuestionsMax).Select(index => new SurveyQuestionInputDTO { QuestionText = $"Q{index}", QuestionType = 3, Options = [new() { OptionText = "A" }, new() { OptionText = "B" }, new() { OptionText = "C" }, new() { OptionText = "D" }] })];

            Assert.Empty(Errors(Valid()));
            Assert.Empty(Errors(full));
        }

        /// <summary>The title and the question list rules answer their messages.</summary>
        [Fact]
        public void Create_TitleAndQuestions_AreChecked()
        {
            var noTitle = Valid();
            noTitle.SurveyTitle = " ";
            var longTitle = Valid();
            longTitle.SurveyTitle = new string('t', SurveyLimits.TitleMaxLength + 1);
            var none = Valid();
            none.Questions = [];
            var many = Valid();
            many.Questions = [.. Enumerable.Range(1, SurveyLimits.QuestionsMax + 1).Select(index => new SurveyQuestionInputDTO { QuestionText = $"Q{index}", QuestionType = 1 })];
            var twice = Valid();
            twice.Questions[0].QuestionId = 5;
            twice.Questions[1].QuestionId = 5;
            var badEvent = Valid();
            badEvent.EventId = 0;

            Assert.Equal([DonorMessages.SurveyTitleRequired], Errors(noTitle));
            Assert.Equal([DonorMessages.SurveyTitleTooLong], Errors(longTitle));
            Assert.Equal([DonorMessages.SurveyQuestionsRequired], Errors(none));
            Assert.Equal([DonorMessages.SurveyQuestionsTooMany], Errors(many));
            Assert.Equal([DonorMessages.SurveyQuestionDuplicate], Errors(twice));
            Assert.Equal([DonorMessages.EventSelectRequired], Errors(badEvent));
        }

        /// <summary>Each failing question or option rule answers its message.</summary>
        /// <param name="field">The rule to break.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData("text", DonorMessages.SurveyQuestionRequired)]
        [InlineData("long", DonorMessages.SurveyQuestionTooLong)]
        [InlineData("type", DonorMessages.SurveyQuestionTypeInvalid)]
        [InlineData("textboxOptions", DonorMessages.SurveyTextboxNoOptions)]
        [InlineData("oneOption", DonorMessages.SurveyOptionsRange)]
        [InlineData("fiveOptions", DonorMessages.SurveyOptionsRange)]
        [InlineData("sameOption", DonorMessages.SurveyOptionDuplicate)]
        [InlineData("emptyOption", DonorMessages.SurveyOptionRequired)]
        [InlineData("longOption", DonorMessages.SurveyOptionTooLong)]
        public void Create_QuestionRule_AnswersItsMessage(string field, string message)
        {
            var input = Valid();
            var textbox = input.Questions[0];
            var choice = input.Questions[1];
            switch (field)
            {
                case "text": textbox.QuestionText = string.Empty; break;
                case "long": textbox.QuestionText = new string('q', SurveyLimits.QuestionMaxLength + 1); break;
                case "type": textbox.QuestionType = 4; break;
                case "textboxOptions": textbox.Options = [new SurveyOptionInputDTO { OptionText = "A" }]; break;
                case "oneOption": choice.Options = [new SurveyOptionInputDTO { OptionText = "A" }]; break;
                case "fiveOptions": choice.Options = [.. Enumerable.Range(1, 5).Select(index => new SurveyOptionInputDTO { OptionText = $"O{index}" })]; break;
                case "sameOption": choice.Options = [new SurveyOptionInputDTO { OptionText = "Good" }, new SurveyOptionInputDTO { OptionText = " good " }]; break;
                case "emptyOption": choice.Options = [new SurveyOptionInputDTO { OptionText = "Good" }, new SurveyOptionInputDTO { OptionText = string.Empty }]; break;
                default: choice.Options = [new SurveyOptionInputDTO { OptionText = "Good" }, new SurveyOptionInputDTO { OptionText = new string('o', SurveyLimits.OptionMaxLength + 1) }]; break;
            }

            Assert.Contains(message, Errors(input));
        }

        /// <summary>An update needs its survey; the key, the image and the query have their rules.</summary>
        [Fact]
        public void UpdateKeyImageQuery_Rules_AreChecked()
        {
            var update = new SurveyUpdateDTO { SurveyTitle = "Retreat", Questions = [new SurveyQuestionInputDTO { QuestionId = 3, QuestionText = "Q", QuestionType = 1 }] };
            Assert.Equal(DonorMessages.SurveySelectRequired, Assert.Single(new SurveyUpdateDTOValidator().Validate(update).Errors).ErrorMessage);
            update.SurveyId = 4;
            Assert.True(new SurveyUpdateDTOValidator().Validate(update).IsValid);
            Assert.Equal(DonorMessages.SurveySelectRequired, Assert.Single(new SurveyKeyDTOValidator().Validate(new SurveyKeyDTO()).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ImageRequired, Assert.Single(new SurveyImageDTOValidator().Validate(new SurveyImageDTO { SurveyId = 4 }).Errors).ErrorMessage);
            Assert.False(new SurveyQueryDTOValidator().Validate(new SurveyQueryDTO { PageSize = 0 }).IsValid);
        }
    }
}
