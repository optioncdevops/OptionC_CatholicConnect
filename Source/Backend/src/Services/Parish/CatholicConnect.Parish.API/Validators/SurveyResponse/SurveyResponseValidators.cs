namespace CatholicConnect.Parish.API.Validators.SurveyResponse
{
    /// <summary>
    /// FluentValidation validator for SurveyResponseDTO: the survey (a positive id), 1 to 1,000 answers, each answer valid. Whether the survey is open, the
    /// caller has not answered it, the answers fit its questions and cover the required ones are rules of the procedure.
    /// </summary>
    public class SurveyResponseDTOValidator: AbstractValidator<SurveyResponseDTO>
    {
        /// <summary>
        /// Declares the rules of the Survey Form.
        /// </summary>
        public SurveyResponseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.SurveyId).GreaterThan(0).WithMessage(ParishMessages.SurveyInvalid);
            RuleFor(input => input.Answers).NotEmpty().WithMessage(ParishMessages.SurveyNoAnswer)
                .Must(answers => answers.Count <= SurveyLimits.AnswersMax).WithMessage(ParishMessages.SurveyAnswersTooMany);
            RuleForEach(input => input.Answers).SetValidator(new SurveyAnswerDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyAnswerDTO: the question and the option positive ids, either an option or a text (never both, never neither), the
    /// text within its column.
    /// </summary>
    public class SurveyAnswerDTOValidator: AbstractValidator<SurveyAnswerDTO>
    {
        /// <summary>
        /// Declares the rules of one answer.
        /// </summary>
        public SurveyAnswerDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(answer => answer.QuestionId).GreaterThan(0).WithMessage(ParishMessages.SurveyAnswersMisfit);
            RuleFor(answer => answer.OptionId).GreaterThan(0).WithMessage(ParishMessages.SurveyAnswersMisfit).When(answer => answer.OptionId is not null);
            RuleFor(answer => answer).Must(answer => (answer.OptionId is null) != (answer.AnswerText is null)).WithMessage(ParishMessages.SurveyAnswersMisfit)
                .WithName(nameof(SurveyAnswerDTO.AnswerText));
            RuleFor(answer => answer.AnswerText).NotEmpty().WithMessage(ParishMessages.SurveyAnswersMisfit).MaximumLength(SurveyLimits.AnswerTextMaxLength).WithMessage(ParishMessages.SurveyAnswerTooLong)
                .When(answer => answer.AnswerText is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for OpenSurveyQueryDTO: the shared paging, search and sort rules.
    /// </summary>
    public class OpenSurveyQueryDTOValidator: AbstractValidator<OpenSurveyQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the open surveys query.
        /// </summary>
        public OpenSurveyQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }
}
