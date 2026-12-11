namespace CatholicConnect.JobPortal.API.Validators.Job
{
    /// <summary>
    /// FluentValidation validator for one FormQuestionDTO of an application form or a form template (phase JP1b, PHASE.md section 2): a kind of 1 to 9, the text,
    /// the help text, the ids, and the options (none for a kind without options, exactly two for Yes / No, 2 to 20 unique texts for a choice question, at least
    /// one option that does not screen out). The texts of a Yes / No question are set by the server (a text sent may still be at most 150 characters). The
    /// maximum lengths are checked on the raw text, so an oversized text is refused whatever white space it holds; "not empty" is checked after the trim the
    /// procedures use (ConversionHelper.TrimSqlWhitespace). JobPortal.fn_FormQuestionsInvalid checks the same rules again.
    /// </summary>
    public class FormQuestionDTOValidator: AbstractValidator<FormQuestionDTO>
    {
        /// <summary>
        /// Declares the rules of one question.
        /// </summary>
        public FormQuestionDTOValidator()
        {
            RuleFor(question => question.Kind).InclusiveBetween((int)QuestionKind.ShortText, (int)QuestionKind.Link).WithMessage(JobPortalMessages.QuestionKindInvalid);
            RuleFor(question => question.Text).Must(text => text is not null && text.Length <= FormLimits.QuestionTextMaxLength && ConversionHelper.TrimSqlWhitespace(text)!.Length > 0).WithMessage(JobPortalMessages.QuestionTextRequired);
            RuleFor(question => question.HelpText).Must(helpText => helpText!.Length <= FormLimits.HelpTextMaxLength).WithMessage(JobPortalMessages.HelpTextTooLong).When(question => question.HelpText is not null);
            RuleFor(question => question.Id).GreaterThan(0).WithMessage(JobPortalMessages.FormIdsInvalid).When(question => question.Id.HasValue);
            RuleFor(question => question.Options).Must(options => options is null || options.Count == 0).WithMessage(JobPortalMessages.OptionsNotAllowed).When(question => question.Kind is < (int)QuestionKind.YesNo or > (int)QuestionKind.MultipleChoice);
            RuleFor(question => question.Options).Must(options => options is not null && options.Count == FormLimits.YesNoOptionCount).WithMessage(JobPortalMessages.YesNoOptionsInvalid).When(question => question.Kind == (int)QuestionKind.YesNo);
            RuleFor(question => question.Options).Must(options => options is not null && options.Count is >= FormLimits.OptionsMin and <= FormLimits.OptionsMax).WithMessage(JobPortalMessages.ChoiceOptionsInvalid).When(question => question.Kind is (int)QuestionKind.SingleChoice or (int)QuestionKind.MultipleChoice);
            RuleFor(question => question.Options).Must(options => options.TrueForAll(option => option?.Text is null || option.Text.Length <= FormLimits.OptionTextMaxLength)).WithMessage(JobPortalMessages.OptionTextTooLong).When(question => question.Options is not null && question.Kind == (int)QuestionKind.YesNo);
            RuleFor(question => question.Options).Must(options => options.TrueForAll(option => option is not null && option.Text is not null && option.Text.Length <= FormLimits.OptionTextMaxLength && ConversionHelper.TrimSqlWhitespace(option.Text)!.Length > 0)).WithMessage(JobPortalMessages.OptionTextRequired).When(question => question.Options is not null && question.Kind is (int)QuestionKind.SingleChoice or (int)QuestionKind.MultipleChoice);
            RuleFor(question => question.Options).Must(options => options.Select(option => ConversionHelper.TrimSqlWhitespace(option?.Text)).Distinct(StringComparer.OrdinalIgnoreCase).Count() == options.Count).WithMessage(JobPortalMessages.OptionTextsNotUnique).When(question => question.Options is not null && question.Kind is (int)QuestionKind.SingleChoice or (int)QuestionKind.MultipleChoice);
            RuleFor(question => question.Options).Must(options => options.Exists(option => option is not null && !option.IsScreenOut)).WithMessage(JobPortalMessages.ScreenOutAllOptions).When(question => question.Options is { Count: > 0 } && question.Kind is >= (int)QuestionKind.YesNo and <= (int)QuestionKind.MultipleChoice);
            RuleFor(question => question.Options).Must(options => options.TrueForAll(option => option is not null && (!option.Id.HasValue || option.Id > 0))).WithMessage(JobPortalMessages.FormIdsInvalid).When(question => question.Options is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for FormQuestionsDTO, the question list shared by the job's form and the templates: a list of at most FormLimits.QuestionsMax
    /// questions, each valid (FormQuestionDTOValidator), and question and option ids unique within the form.
    /// </summary>
    public class FormQuestionsDTOValidator: AbstractValidator<FormQuestionsDTO>
    {
        /// <summary>
        /// Declares the rules of the question list.
        /// </summary>
        public FormQuestionsDTOValidator()
        {
            RuleFor(input => input.Questions).Must(questions => questions is not null && questions.Count <= FormLimits.QuestionsMax).WithMessage(JobPortalMessages.QuestionsTooMany);
            RuleForEach(input => input.Questions).NotNull().WithMessage(JobPortalMessages.QuestionRequired).SetValidator(new FormQuestionDTOValidator());
            RuleFor(input => input.Questions).Must(questions => questions.Where(question => question?.Id is not null).GroupBy(question => question.Id).All(group => group.Count() == 1)).WithMessage(JobPortalMessages.FormIdsInvalid).When(input => input.Questions is not null);
            RuleFor(input => input.Questions).Must(questions => questions.Where(question => question?.Options is not null).SelectMany(question => question.Options).Where(option => option?.Id is not null).GroupBy(option => option.Id).All(group => group.Count() == 1)).WithMessage(JobPortalMessages.FormIdsInvalid).When(input => input.Questions is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for JobFormDTO (Save of the Application Form step): a job id above 0 and the question rules of FormQuestionsDTOValidator. Whether
    /// the job is the poster's, not Closed, and whether a locked form keeps its questions are the procedure's rules (JobPortal.usp_JobForm_Manage).
    /// </summary>
    public class JobFormDTOValidator: AbstractValidator<JobFormDTO>
    {
        /// <summary>
        /// Declares the rules of the job's form.
        /// </summary>
        public JobFormDTOValidator()
        {
            Include(new FormQuestionsDTOValidator());
            RuleFor(input => input.JobId).GreaterThan(0).WithMessage(JobPortalMessages.JobIdRequired);
        }
    }
}
