namespace CatholicConnect.Parish.API.Validators.Survey
{
    /// <summary>
    /// FluentValidation validator for SurveyDTO: the name required and within its column, the description within its column. Whether the name is free in the
    /// parish is a rule of the procedure.
    /// </summary>
    public class SurveyDTOValidator: AbstractValidator<SurveyDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public SurveyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.SurveyNameRequired).MaximumLength(SurveyLimits.NameMaxLength).WithMessage(ParishMessages.SurveyNameTooLong);
            RuleFor(input => input.Description).MaximumLength(SurveyLimits.DescriptionMaxLength).WithMessage(ParishMessages.SurveyDescriptionTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyUpdateDTO: the rules of the add form and the identifier.
    /// </summary>
    public class SurveyUpdateDTOValidator: AbstractValidator<SurveyUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public SurveyUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SurveyDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.SurveyInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyQueryDTO: the shared paging, search and sort rules.
    /// </summary>
    public class SurveyQueryDTOValidator: AbstractValidator<SurveyQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public SurveyQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyTextAnswerQueryDTO: the shared paging rules and the question (a positive id).
    /// </summary>
    public class SurveyTextAnswerQueryDTOValidator: AbstractValidator<SurveyTextAnswerQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the text answers query.
        /// </summary>
        public SurveyTextAnswerQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.QuestionId).GreaterThan(0).WithMessage(ParishMessages.SurveyQuestionInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyQuestionDTO: the survey (a positive id), the text required and within its column, a known field type, a positive
    /// order when given, at most 20 options each required and within its column, and options that fit the field type (none for a text question, two or more
    /// different ones for a choice question). Whether the survey is of the parish and the text is free in the survey are rules of the procedure, which checks
    /// the options again.
    /// </summary>
    public class SurveyQuestionDTOValidator: AbstractValidator<SurveyQuestionDTO>
    {
        /// <summary>
        /// Declares the rules of the question dialog.
        /// </summary>
        public SurveyQuestionDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.SurveyId).GreaterThan(0).WithMessage(ParishMessages.SurveyInvalid);
            RuleFor(input => input.QuestionText).NotEmpty().WithMessage(ParishMessages.SurveyQuestionRequired).MaximumLength(SurveyLimits.QuestionTextMaxLength).WithMessage(ParishMessages.SurveyQuestionTooLong);
            RuleFor(input => input.FieldType).IsInEnum().WithMessage(ParishMessages.SurveyFieldTypeInvalid);
            RuleFor(input => input.SortOrder).GreaterThan(0).WithMessage(ParishMessages.SurveySortOrderInvalid).When(input => input.SortOrder is not null);
            RuleFor(input => input.Options).NotNull().WithMessage(ParishMessages.SurveyOptionsMisfit)
                .Must(options => options.Count <= SurveyLimits.OptionsMax).WithMessage(ParishMessages.SurveyOptionsTooMany);
            RuleForEach(input => input.Options).NotEmpty().WithMessage(ParishMessages.SurveyOptionRequired).MaximumLength(SurveyLimits.OptionTextMaxLength).WithMessage(ParishMessages.SurveyOptionTooLong);
            RuleFor(input => input).Must(OptionsFitTheFieldType).WithMessage(ParishMessages.SurveyOptionsMisfit).WithName(nameof(SurveyQuestionDTO.Options))
                .When(input => input.Options is not null && Enum.IsDefined(input.FieldType));
        }

        /// <summary>
        /// Tells whether the options fit the field type: none for a text question; two or more, all different (ignoring case and outer spaces, as the
        /// database compares them), for a choice question.
        /// </summary>
        /// <param name="input">The question.</param>
        /// <returns>True when the options fit.</returns>
        public static bool OptionsFitTheFieldType(SurveyQuestionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            if (input.FieldType == SurveyFieldType.Text)
            {
                return input.Options.Count == 0;
            }

            return input.Options.Count >= SurveyLimits.OptionsMin
                && input.Options.Select(option => (option ?? string.Empty).Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == input.Options.Count;
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyQuestionUpdateDTO: the rules of the question dialog and the identifier.
    /// </summary>
    public class SurveyQuestionUpdateDTOValidator: AbstractValidator<SurveyQuestionUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit dialog.
        /// </summary>
        public SurveyQuestionUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SurveyQuestionDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.SurveyQuestionInvalid);
        }
    }
}
