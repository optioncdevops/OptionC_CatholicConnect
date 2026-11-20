namespace CatholicConnect.Donor.API.Tests.Validators.SurveyReport
{
    /// <summary>
    /// Tests of the survey report validators: a positive survey; positive event and question ids when given; an option only with its question;
    /// the paging rules of the respondents.
    /// </summary>
    public class SurveyReportValidatorTests
    {
        /// <summary>The summary filter: valid with a survey; each failing rule answers its message.</summary>
        [Fact]
        public void Filter_Rules_AreChecked()
        {
            Assert.True(new SurveyReportFilterDTOValidator().Validate(new SurveyReportFilterDTO { SurveyId = 4, EventId = 27, QuestionId = 3 }).IsValid);
            Assert.Equal(DonorMessages.SurveySelectRequired, Assert.Single(new SurveyReportFilterDTOValidator().Validate(new SurveyReportFilterDTO()).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.EventSelectRequired, Assert.Single(new SurveyReportFilterDTOValidator().Validate(new SurveyReportFilterDTO { SurveyId = 4, EventId = 0 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.SurveyQuestionInvalid, Assert.Single(new SurveyReportFilterDTOValidator().Validate(new SurveyReportFilterDTO { SurveyId = 4, QuestionId = -1 }).Errors).ErrorMessage);
        }

        /// <summary>The respondents query: an option needs its question; paging is checked.</summary>
        [Fact]
        public void Respondents_Rules_AreChecked()
        {
            Assert.True(new SurveyRespondentQueryDTOValidator().Validate(new SurveyRespondentQueryDTO { SurveyId = 4, QuestionId = 3, OptionId = 9 }).IsValid);
            Assert.Equal(DonorMessages.SurveyOptionFilterInvalid, Assert.Single(new SurveyRespondentQueryDTOValidator().Validate(new SurveyRespondentQueryDTO { SurveyId = 4, OptionId = 9 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.SurveyOptionFilterInvalid, Assert.Single(new SurveyRespondentQueryDTOValidator().Validate(new SurveyRespondentQueryDTO { SurveyId = 4, QuestionId = 3, OptionId = 0 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.SurveySelectRequired, Assert.Single(new SurveyRespondentQueryDTOValidator().Validate(new SurveyRespondentQueryDTO()).Errors).ErrorMessage);
            Assert.False(new SurveyRespondentQueryDTOValidator().Validate(new SurveyRespondentQueryDTO { SurveyId = 4, PageSize = 101 }).IsValid);
        }
    }
}
