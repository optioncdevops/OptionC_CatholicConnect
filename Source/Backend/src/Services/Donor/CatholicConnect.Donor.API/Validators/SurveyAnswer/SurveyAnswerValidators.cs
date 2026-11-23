namespace CatholicConnect.Donor.API.Validators.SurveyAnswer
{
    /// <summary>
    /// FluentValidation validator for SurveyEventDTO: a positive event. That the caller may see it is checked by the procedure.
    /// </summary>
    public class SurveyEventDTOValidator: AbstractValidator<SurveyEventDTO>
    {
        /// <summary>
        /// Declares the rule of the survey of an event.
        /// </summary>
        public SurveyEventDTOValidator()
        {
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventSelectRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyAnswerKeyDTO: a positive survey and event.
    /// </summary>
    public class SurveyAnswerKeyDTOValidator: AbstractValidator<SurveyAnswerKeyDTO>
    {
        /// <summary>
        /// Declares the rules of a survey and event key.
        /// </summary>
        public SurveyAnswerKeyDTOValidator()
        {
            RuleFor(input => input.SurveyId).GreaterThan(0).WithMessage(DonorMessages.SurveySelectRequired);
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventSelectRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyAnswerSaveDTO, the server's rule set (legacy: "Please answer any one question." in the browser, the
    /// text limited by the input's maxlength): the survey and the event; 1 to 50 answers, each question once; each answer a text of at most 100
    /// characters or 1 to 4 distinct positive options. That a question and its options belong to the survey, and the type rules, are checked by
    /// the procedure.
    /// </summary>
    public class SurveyAnswerSaveDTOValidator: AbstractValidator<SurveyAnswerSaveDTO>
    {
        /// <summary>
        /// Declares the rules of an answer save.
        /// </summary>
        public SurveyAnswerSaveDTOValidator()
        {
            Include(new SurveyAnswerKeyDTOValidator());
            RuleFor(input => input.Answers).Cascade(CascadeMode.Stop).NotNull().WithMessage(DonorMessages.SurveyAnswersRequired).Must(answers => answers.Count >= SurveyLimits.QuestionsMin).WithMessage(DonorMessages.SurveyAnswersRequired).Must(answers => answers.Count <= SurveyLimits.QuestionsMax).WithMessage(DonorMessages.SurveyQuestionsTooMany).Must(answers => answers.Where(answer => answer is not null).Select(answer => answer.QuestionId).Distinct().Count() == answers.Count).WithMessage(DonorMessages.SurveyAnswerQuestionDuplicate);
            RuleForEach(input => input.Answers).NotNull().WithMessage(DonorMessages.SurveyAnswersRequired).ChildRules(answer =>
            {
                answer.RuleFor(item => item.QuestionId).GreaterThan(0).WithMessage(DonorMessages.SurveyQuestionInvalid);
                answer.RuleFor(item => item).Must(item => !string.IsNullOrWhiteSpace(item.AnswerText) || item.OptionIds is { Count: > 0 }).WithName(nameof(SurveyAnswerItemDTO.AnswerText)).WithMessage(DonorMessages.SurveyAnswersRequired);
                answer.RuleFor(item => item.AnswerText).Must(text => text!.Trim().Length <= SurveyLimits.AnswerMaxLength).WithMessage(DonorMessages.SurveyAnswerTooLong).When(item => !string.IsNullOrWhiteSpace(item.AnswerText));
                answer.RuleFor(item => item.OptionIds).Cascade(CascadeMode.Stop).Must(options => options.Count <= SurveyLimits.OptionsMax).WithMessage(DonorMessages.SurveyAnswerMismatch).Must(options => options.Distinct().Count() == options.Count).WithMessage(DonorMessages.SurveyOptionSelectedTwice).Must(options => options.TrueForAll(id => id > 0)).WithMessage(DonorMessages.SurveyOptionInvalid).When(item => item.OptionIds is not null);
            });
        }
    }
}
