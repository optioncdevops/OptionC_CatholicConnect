namespace CatholicConnect.Event.API.Tests.Validators.Evaluation
{
    /// <summary>
    /// Tests for the evaluation validators (decision P9-10): the evaluation form that was shown, the answers and the list query.
    /// </summary>
    public class EvaluationValidatorTests
    {
        private static string[] Messages<T>(AbstractValidator<T> validator, T input)
        {
            return [.. validator.Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Answers_Valid_HasNoError()
        {
            var input = new EvaluationAnswersDTO { SurveyId = 4, Answers = [new SurveyAnswerDTO { QuestionId = 1, AnswerText = "Good" }] };

            Assert.Empty(Messages(new EvaluationAnswersDTOValidator(), input));
        }

        [Fact]
        public void Answers_SurveyNotGiven_FailsWithSurveyRequired()
        {
            var input = new EvaluationAnswersDTO { SurveyId = 0, Answers = [new SurveyAnswerDTO { QuestionId = 1, AnswerText = "Good" }] };

            Assert.Equal([EventMessages.SurveyIdRequired], Messages(new EvaluationAnswersDTOValidator(), input));
        }

        [Fact]
        public void Answers_TextTooLong_FailsWithAnswerTooLong()
        {
            var input = new EvaluationAnswersDTO { SurveyId = 4, Answers = [new SurveyAnswerDTO { QuestionId = 1, AnswerText = new string('a', SurveyLimits.AnswerTextMaxLength + 1) }] };

            Assert.Equal([EventMessages.SurveyAnswerTooLong], Messages(new EvaluationAnswersDTOValidator(), input));
        }

        [Fact]
        public void Answers_TooMany_FailsWithAnswersInvalid()
        {
            var input = new EvaluationAnswersDTO { SurveyId = 4, Answers = [.. Enumerable.Range(1, SurveyLimits.AnswersMax + 1).Select(number => new SurveyAnswerDTO { QuestionId = number })] };

            Assert.Equal([EventMessages.SurveyAnswersInvalid], Messages(new EvaluationAnswersDTOValidator(), input));
        }

        [Fact]
        public void Query_Valid_HasNoError()
        {
            Assert.Empty(Messages(new EvaluationQueryDTOValidator(), new EvaluationQueryDTO { PageNumber = 1, PageSize = 20, Search = "Ret" }));
        }

        [Fact]
        public void Query_PageNumberBelowOne_Fails()
        {
            Assert.NotEmpty(Messages(new EvaluationQueryDTOValidator(), new EvaluationQueryDTO { PageNumber = 0 }));
        }

        [Fact]
        public void Query_PageSizeAboveTheMaximum_Fails()
        {
            Assert.NotEmpty(Messages(new EvaluationQueryDTOValidator(), new EvaluationQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }));
        }
    }
}
