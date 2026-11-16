namespace CatholicConnect.Parish.API.Tests.Validators.SurveyResponse
{
    /// <summary>
    /// Tests for the Survey Form validators: a valid response and query pass; a response needs a survey and 1 to 1,000 answers; each answer has a question and
    /// either a chosen option or a text (never both, never neither), the text within its column; the text answers query of the results needs a question.
    /// </summary>
    public class SurveyResponseValidatorTests
    {
        /// <summary>The messages of a response.</summary>
        /// <param name="input">The response.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(SurveyResponseDTO input)
        {
            return [.. new SurveyResponseDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A response with one answer.</summary>
        /// <param name="answer">The answer.</param>
        /// <returns>The response.</returns>
        private static SurveyResponseDTO With(SurveyAnswerDTO answer)
        {
            return new SurveyResponseDTO { SurveyId = 4, Answers = [answer] };
        }

        /// <summary>A valid response and the queries pass.</summary>
        [Fact]
        public void ValidInputs_Pass()
        {
            Assert.Empty(Messages(new SurveyResponseDTO { SurveyId = 4, Answers = [new SurveyAnswerDTO { QuestionId = 9, OptionId = 22 }, new SurveyAnswerDTO { QuestionId = 10, AnswerText = "More events" }] }));
            Assert.Empty(new OpenSurveyQueryDTOValidator().Validate(new OpenSurveyQueryDTO { Search = "Par" }).Errors);
            Assert.Empty(new SurveyTextAnswerQueryDTOValidator().Validate(new SurveyTextAnswerQueryDTO { QuestionId = 9 }).Errors);
        }

        /// <summary>A response needs a survey and at least one answer.</summary>
        [Fact]
        public void Response_SurveyAndAnswers_AreRequired()
        {
            Assert.Equal([ParishMessages.SurveyInvalid], Messages(new SurveyResponseDTO { SurveyId = 0, Answers = [new SurveyAnswerDTO { QuestionId = 9, OptionId = 22 }] }));
            Assert.Equal([ParishMessages.SurveyNoAnswer], Messages(new SurveyResponseDTO { SurveyId = 4 }));
        }

        /// <summary>A response has at most 1,000 answers.</summary>
        [Fact]
        public void Response_AnswersAboveTheBound_AreRefused()
        {
            List<SurveyAnswerDTO> answers = [.. Enumerable.Range(1, SurveyLimits.AnswersMax).Select(number => new SurveyAnswerDTO { QuestionId = number, OptionId = number })];
            Assert.Empty(Messages(new SurveyResponseDTO { SurveyId = 4, Answers = answers }));

            answers.Add(new SurveyAnswerDTO { QuestionId = 1, OptionId = 2 });
            Assert.Equal([ParishMessages.SurveyAnswersTooMany], Messages(new SurveyResponseDTO { SurveyId = 4, Answers = answers }));
        }

        /// <summary>An answer needs a question and either an option or a text.</summary>
        [Fact]
        public void Answer_OptionOrText_IsRequiredButNotBoth()
        {
            Assert.Equal([ParishMessages.SurveyAnswersMisfit], Messages(With(new SurveyAnswerDTO { QuestionId = 0, OptionId = 22 })));
            Assert.Equal([ParishMessages.SurveyAnswersMisfit], Messages(With(new SurveyAnswerDTO { QuestionId = 9, OptionId = 0 })));
            Assert.Equal([ParishMessages.SurveyAnswersMisfit], Messages(With(new SurveyAnswerDTO { QuestionId = 9 })));
            Assert.Equal([ParishMessages.SurveyAnswersMisfit], Messages(With(new SurveyAnswerDTO { QuestionId = 9, OptionId = 22, AnswerText = "Both" })));
            Assert.Equal([ParishMessages.SurveyAnswersMisfit], Messages(With(new SurveyAnswerDTO { QuestionId = 9, AnswerText = "   " })));
        }

        /// <summary>A text answer is within its column.</summary>
        [Fact]
        public void Answer_Text_FollowsItsLimit()
        {
            Assert.Empty(Messages(With(new SurveyAnswerDTO { QuestionId = 9, AnswerText = new string('a', SurveyLimits.AnswerTextMaxLength) })));
            Assert.Equal([ParishMessages.SurveyAnswerTooLong], Messages(With(new SurveyAnswerDTO { QuestionId = 9, AnswerText = new string('a', SurveyLimits.AnswerTextMaxLength + 1) })));
        }

        /// <summary>The text answers query needs a question and keeps the shared paging rules.</summary>
        [Fact]
        public void TextAnswerQuery_Question_IsRequired()
        {
            Assert.Equal([ParishMessages.SurveyQuestionInvalid], new SurveyTextAnswerQueryDTOValidator().Validate(new SurveyTextAnswerQueryDTO()).Errors.Select(error => error.ErrorMessage));
            Assert.NotEmpty(new SurveyTextAnswerQueryDTOValidator().Validate(new SurveyTextAnswerQueryDTO { QuestionId = 9, PageSize = 1000 }).Errors);
        }

        /// <summary>The messages are the catalog texts the frontend shows.</summary>
        [Fact]
        public void Messages_AreTheCatalogTexts()
        {
            Assert.Equal("Answer At Least One Question.", ParishMessages.SurveyNoAnswer);
            Assert.Equal("The Answers Do Not Fit The Questions.", ParishMessages.SurveyAnswersMisfit);
            Assert.Equal("Answer Must Be 1000 Characters Or Fewer.", ParishMessages.SurveyAnswerTooLong);
        }
    }
}
