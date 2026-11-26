namespace CatholicConnect.Donor.API.Tests.Validators.SurveyAnswer
{
    /// <summary>
    /// Tests of the survey answer validators (legacy "Please answer any one question." in the browser only): the survey and the event; at least
    /// one answer, each question once; a text of at most 100 characters or distinct positive options; the keys.
    /// </summary>
    public class SurveyAnswerValidatorTests
    {
        /// <summary>A valid save with a text answer and a choice answer.</summary>
        /// <returns>The save.</returns>
        private static SurveyAnswerSaveDTO Valid()
        {
            return new SurveyAnswerSaveDTO { SurveyId = 4, EventId = 27, Answers = [new SurveyAnswerItemDTO { QuestionId = 1, AnswerText = "Lovely" }, new SurveyAnswerItemDTO { QuestionId = 2, OptionIds = [7, 8] }] };
        }

        /// <summary>The messages of a save.</summary>
        /// <param name="input">The save.</param>
        /// <returns>The messages.</returns>
        private static List<string> Errors(SurveyAnswerSaveDTO input)
        {
            return [.. new SurveyAnswerSaveDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A valid save is accepted; a text of exactly 100 characters too.</summary>
        [Fact]
        public void Save_Valid_IsValid()
        {
            var full = Valid();
            full.Answers[0].AnswerText = new string('a', SurveyLimits.AnswerMaxLength);

            Assert.Empty(Errors(Valid()));
            Assert.Empty(Errors(full));
        }

        /// <summary>Each failing rule answers its message.</summary>
        /// <param name="field">The rule to break.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData("survey", DonorMessages.SurveySelectRequired)]
        [InlineData("event", DonorMessages.SurveyEventRequired)]
        [InlineData("none", DonorMessages.SurveyAnswersRequired)]
        [InlineData("twice", DonorMessages.SurveyAnswerQuestionDuplicate)]
        [InlineData("empty", DonorMessages.SurveyAnswersRequired)]
        [InlineData("long", DonorMessages.SurveyAnswerTooLong)]
        [InlineData("sameOption", DonorMessages.SurveyOptionSelectedTwice)]
        [InlineData("badOption", DonorMessages.SurveyOptionInvalid)]
        [InlineData("question", DonorMessages.SurveyQuestionInvalid)]
        public void Save_Invalid_AnswersItsMessage(string field, string message)
        {
            var input = Valid();
            switch (field)
            {
                case "survey": input.SurveyId = 0; break;
                case "event": input.EventId = 0; break;
                case "none": input.Answers = []; break;
                case "twice": input.Answers[1].QuestionId = 1; break;
                case "empty": input.Answers[0].AnswerText = " "; break;
                case "long": input.Answers[0].AnswerText = new string('a', SurveyLimits.AnswerMaxLength + 1); break;
                case "sameOption": input.Answers[1].OptionIds = [7, 7]; break;
                case "badOption": input.Answers[1].OptionIds = [0]; break;
                default: input.Answers[0].QuestionId = 0; break;
            }

            Assert.Contains(message, Errors(input));
        }

        /// <summary>The keys need a positive event (and survey).</summary>
        [Fact]
        public void Keys_Rules_AreChecked()
        {
            Assert.Equal(DonorMessages.SurveyEventRequired, Assert.Single(new SurveyEventDTOValidator().Validate(new SurveyEventDTO()).Errors).ErrorMessage);
            Assert.True(new SurveyEventDTOValidator().Validate(new SurveyEventDTO { EventId = 27 }).IsValid);
            Assert.Equal(2, new SurveyAnswerKeyDTOValidator().Validate(new SurveyAnswerKeyDTO()).Errors.Count);
        }
    }
}
