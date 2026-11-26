namespace CatholicConnect.Donor.API.Validators.Survey
{
    /// <summary>
    /// FluentValidation validator for SurveyKeyDTO: a positive survey id. That the survey is the caller's is checked by the procedure.
    /// </summary>
    public class SurveyKeyDTOValidator: AbstractValidator<SurveyKeyDTO>
    {
        /// <summary>
        /// Declares the rule of a survey key.
        /// </summary>
        public SurveyKeyDTOValidator()
        {
            RuleFor(input => input.SurveyId).GreaterThan(0).WithMessage(DonorMessages.SurveySelectRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for one SurveyQuestionInputDTO, the server's rule set (legacy: required in the browser, 200 characters on the
    /// Admin page and 150 on the Default page, options 3 and 4 without a limit, defect 11): a saved id not negative; text 1 to 200; type 1 to 3;
    /// a Textbox has no option; a choice question has 2 to 4 options of 1 to 100 characters, distinct ignoring case.
    /// </summary>
    public class SurveyQuestionInputDTOValidator: AbstractValidator<SurveyQuestionInputDTO>
    {
        /// <summary>
        /// Declares the rules of a question.
        /// </summary>
        public SurveyQuestionInputDTOValidator()
        {
            RuleFor(input => input.QuestionId).GreaterThanOrEqualTo(0).WithMessage(DonorMessages.SurveyQuestionInvalid);
            RuleFor(input => input.QuestionText).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(DonorMessages.SurveyQuestionRequired).Must(text => text.Trim().Length <= SurveyLimits.QuestionMaxLength).WithMessage(DonorMessages.SurveyQuestionTooLong);
            RuleFor(input => input.QuestionType).InclusiveBetween(SurveyLimits.TypeTextbox, SurveyLimits.TypeMultipleChoice).WithMessage(DonorMessages.SurveyQuestionTypeInvalid);
            RuleFor(input => input.Options).Must(options => options is null || options.Count == 0).WithMessage(DonorMessages.SurveyTextboxNoOptions).When(input => input.QuestionType == SurveyLimits.TypeTextbox);
            RuleFor(input => input.Options).Cascade(CascadeMode.Stop).NotNull().WithMessage(DonorMessages.SurveyOptionsRange).Must(options => options.Count is >= SurveyLimits.OptionsMin and <= SurveyLimits.OptionsMax).WithMessage(DonorMessages.SurveyOptionsRange).Must(options => options.Select(option => (option?.OptionText ?? string.Empty).Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == options.Count).WithMessage(DonorMessages.SurveyOptionDuplicate).When(input => input.QuestionType is SurveyLimits.TypeSingleChoice or SurveyLimits.TypeMultipleChoice);
            RuleForEach(input => input.Options).ChildRules(option => option.RuleFor(item => item.OptionText).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(DonorMessages.SurveyOptionRequired).Must(text => text.Trim().Length <= SurveyLimits.OptionMaxLength).WithMessage(DonorMessages.SurveyOptionTooLong)).When(input => input.QuestionType is SurveyLimits.TypeSingleChoice or SurveyLimits.TypeMultipleChoice);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyBaseDTO, the rules every survey save shares: a title of 1 to 100 characters; 1 to 50 questions, each
    /// valid and each saved question named once.
    /// </summary>
    public class SurveyBaseDTOValidator: AbstractValidator<SurveyBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of a survey save.
        /// </summary>
        public SurveyBaseDTOValidator()
        {
            RuleFor(input => input.SurveyTitle).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(DonorMessages.SurveyTitleRequired).Must(title => title.Trim().Length <= SurveyLimits.TitleMaxLength).WithMessage(DonorMessages.SurveyTitleTooLong);
            RuleFor(input => input.Questions).Cascade(CascadeMode.Stop).NotNull().WithMessage(DonorMessages.SurveyQuestionsRequired).Must(questions => questions.Count >= SurveyLimits.QuestionsMin).WithMessage(DonorMessages.SurveyQuestionsRequired).Must(questions => questions.Count <= SurveyLimits.QuestionsMax).WithMessage(DonorMessages.SurveyQuestionsTooMany).Must(questions => questions.Where(question => question is not null && question.QuestionId > 0).Select(question => question.QuestionId).Distinct().Count() == questions.Count(question => question is not null && question.QuestionId > 0)).WithMessage(DonorMessages.SurveyQuestionDuplicate);
            RuleForEach(input => input.Questions).NotNull().WithMessage(DonorMessages.SurveyQuestionRequired).SetValidator(new SurveyQuestionInputDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyCreateDTO: the shared rules and a positive event when one is given (the Admin must give one; the
    /// service checks that, because the role is the token's).
    /// </summary>
    public class SurveyCreateDTOValidator: AbstractValidator<SurveyCreateDTO>
    {
        /// <summary>
        /// Declares the rules of Create Survey.
        /// </summary>
        public SurveyCreateDTOValidator()
        {
            Include(new SurveyBaseDTOValidator());
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.SurveyEventRequired).When(input => input.EventId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyUpdateDTO: the survey and the shared rules.
    /// </summary>
    public class SurveyUpdateDTOValidator: AbstractValidator<SurveyUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of Edit Survey.
        /// </summary>
        public SurveyUpdateDTOValidator()
        {
            RuleFor(input => input.SurveyId).GreaterThan(0).WithMessage(DonorMessages.SurveySelectRequired);
            Include(new SurveyBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyImageDTO: the survey and the image rules of ImageUploadDTOValidator (PNG, JPEG or GIF by extension and
    /// content, at most 1 MB; the phase-2 texts).
    /// </summary>
    public class SurveyImageDTOValidator: AbstractValidator<SurveyImageDTO>
    {
        /// <summary>
        /// Declares the rules of a survey image upload.
        /// </summary>
        public SurveyImageDTOValidator()
        {
            RuleFor(input => input.SurveyId).GreaterThan(0).WithMessage(DonorMessages.SurveySelectRequired);
            Include(new ImageUploadDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyQueryDTO: the paging rules.
    /// </summary>
    public class SurveyQueryDTOValidator: AbstractValidator<SurveyQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the survey lists.
        /// </summary>
        public SurveyQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }
}
