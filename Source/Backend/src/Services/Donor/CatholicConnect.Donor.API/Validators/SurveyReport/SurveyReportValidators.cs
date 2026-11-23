namespace CatholicConnect.Donor.API.Validators.SurveyReport
{
    /// <summary>
    /// FluentValidation validator for SurveyReportFilterDTO: a positive survey; positive event and question ids when given. The scope is checked
    /// by the procedure.
    /// </summary>
    public class SurveyReportFilterDTOValidator: AbstractValidator<SurveyReportFilterDTO>
    {
        /// <summary>
        /// Declares the rules of a report summary or export.
        /// </summary>
        public SurveyReportFilterDTOValidator()
        {
            RuleFor(input => input.SurveyId).GreaterThan(0).WithMessage(DonorMessages.SurveySelectRequired);
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventSelectRequired).When(input => input.EventId.HasValue);
            RuleFor(input => input.QuestionId).GreaterThan(0).WithMessage(DonorMessages.SurveyQuestionInvalid).When(input => input.QuestionId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyRespondentQueryDTO: the paging rules, a positive survey, positive event and question ids when given,
    /// and an option only with its question (the legacy option filter belonged to one question).
    /// </summary>
    public class SurveyRespondentQueryDTOValidator: AbstractValidator<SurveyRespondentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the respondents query.
        /// </summary>
        public SurveyRespondentQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SurveyId).GreaterThan(0).WithMessage(DonorMessages.SurveySelectRequired);
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventSelectRequired).When(input => input.EventId.HasValue);
            RuleFor(input => input.QuestionId).GreaterThan(0).WithMessage(DonorMessages.SurveyQuestionInvalid).When(input => input.QuestionId.HasValue);
            RuleFor(input => input.OptionId).Must((input, option) => option > 0 && input.QuestionId.HasValue).WithMessage(DonorMessages.SurveyOptionFilterInvalid).When(input => input.OptionId.HasValue);
        }
    }
}
