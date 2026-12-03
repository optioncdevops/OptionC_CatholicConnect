namespace CatholicConnect.Event.API.Validators.Registration
{
    /// <summary>
    /// FluentValidation validator for RegistrationSettingDTO: when registration is open, the start and end dates are yyyy-MM-dd and the end is not before the start;
    /// the most registrations is 0 to 99,999 and at least 1 while registration is open. The dates are not checked when registration is off (the procedure clears them). Whether
    /// the period ends no later than the event, and whether the most registrations is within the number of participants of the event, are business rules of the procedure.
    /// </summary>
    public class RegistrationSettingDTOValidator: AbstractValidator<RegistrationSettingDTO>
    {
        /// <summary>
        /// Declares the rules of the settings.
        /// </summary>
        public RegistrationSettingDTOValidator()
        {
            RuleFor(input => input.StartDate).Must(date => ConversionHelper.ToDateOnlyNull(date, EventLimits.DateFormat) is not null).WithMessage(EventMessages.RegistrationStartDateInvalid).When(input => input.IsRegistrationEnabled);
            RuleFor(input => input.EndDate).Must(date => ConversionHelper.ToDateOnlyNull(date, EventLimits.DateFormat) is not null).WithMessage(EventMessages.RegistrationEndDateInvalid).When(input => input.IsRegistrationEnabled);
            RuleFor(input => input).Must(input => ConversionHelper.ToDateOnlyNull(input.EndDate, EventLimits.DateFormat) >= ConversionHelper.ToDateOnlyNull(input.StartDate, EventLimits.DateFormat)).WithMessage(EventMessages.RegistrationEndBeforeStart).OverridePropertyName(nameof(RegistrationSettingDTO.EndDate)).When(input => input.IsRegistrationEnabled && ConversionHelper.ToDateOnlyNull(input.StartDate, EventLimits.DateFormat) is not null && ConversionHelper.ToDateOnlyNull(input.EndDate, EventLimits.DateFormat) is not null);
            RuleFor(input => input.MaxRegistrations).InclusiveBetween(0, RegistrationLimits.MaxRegistrationsMax).WithMessage(EventMessages.RegistrationMaxInvalid);
            RuleFor(input => input.MaxRegistrations).NotEqual(0).WithMessage(EventMessages.RegistrationMaxRequired).When(input => input.IsRegistrationEnabled);
        }
    }

    /// <summary>
    /// FluentValidation validator for RegistrationQuestionDTO (one question of the form): the identifier is not negative, the field name is 1 to 100 characters,
    /// the input type is 1 Text, 2 Radio Button, 3 Dropdown, 4 Date, 5 Email, 6 Phone or 7 Number, the field name is not one the attendee already fills in (First Name, Last Name, Email), and a radio button or dropdown has 2 to 20 comma separated values of 1 to 50 characters
    /// (at most 1000 characters in all). The values of the other types are not checked (the procedure stores none).
    /// </summary>
    public class RegistrationQuestionDTOValidator: AbstractValidator<RegistrationQuestionDTO>
    {
        /// <summary>
        /// Declares the rules of a question.
        /// </summary>
        public RegistrationQuestionDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThanOrEqualTo(0).WithMessage(EventMessages.QuestionIdInvalid);
            RuleFor(input => input.Label).NotEmpty().WithMessage(EventMessages.QuestionLabelRequired).Must(label => label.Trim().Length <= RegistrationLimits.LabelMaxLength).WithMessage(EventMessages.QuestionLabelTooLong);
            RuleFor(input => input.Label).Must(label => !RegistrationLimits.BuiltInFieldLabels.Contains(label.Trim(), StringComparer.OrdinalIgnoreCase)).WithMessage(EventMessages.QuestionLabelBuiltIn);
            RuleFor(input => input.InputType).InclusiveBetween(RegistrationLimits.InputText, RegistrationLimits.InputNumber).WithMessage(EventMessages.QuestionInputTypeInvalid);
            RuleFor(input => input.Options).NotEmpty().WithMessage(EventMessages.QuestionOptionsRequired).MaximumLength(RegistrationLimits.OptionsMaxLength).WithMessage(EventMessages.QuestionOptionsInvalid).Must(options => options.Split(RegistrationLimits.OptionSeparator).Length is >= RegistrationLimits.OptionsMin and <= RegistrationLimits.OptionsMax && options.Split(RegistrationLimits.OptionSeparator).All(option => option.Trim().Length is > 0 and <= RegistrationLimits.OptionMaxLength)).WithMessage(EventMessages.QuestionOptionsInvalid).When(input => input.InputType is RegistrationLimits.InputRadio or RegistrationLimits.InputDropdown);
            RuleFor(input => input.Options).Must(options => options!.Split(RegistrationLimits.OptionSeparator).Select(option => option.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == options.Split(RegistrationLimits.OptionSeparator).Length).WithMessage(EventMessages.QuestionOptionsDuplicate).When(input => input.InputType is RegistrationLimits.InputRadio or RegistrationLimits.InputDropdown && !string.IsNullOrEmpty(input.Options));
        }
    }

    /// <summary>
    /// FluentValidation validator for RegistrationFormDTO (the whole form): the title (100) and the description (150), at most 30 questions, each valid
    /// (RegistrationQuestionDTOValidator), and each field name used once in the form (any letter case). Whether a question with an identifier is of the event is a
    /// business rule of the procedure.
    /// </summary>
    public class RegistrationFormDTOValidator: AbstractValidator<RegistrationFormDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public RegistrationFormDTOValidator()
        {
            RuleFor(input => input.Title).MaximumLength(RegistrationLimits.TitleMaxLength).WithMessage(EventMessages.FormTitleTooLong);
            RuleFor(input => input.Description).MaximumLength(RegistrationLimits.DescriptionMaxLength).WithMessage(EventMessages.FormDescriptionTooLong);
            RuleFor(input => input.Questions).NotNull().WithMessage(EventMessages.QuestionsTooMany).Must(questions => questions.Count <= RegistrationLimits.QuestionsMax).WithMessage(EventMessages.QuestionsTooMany).Must(questions => questions.Select(question => (question.Label ?? string.Empty).Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == questions.Count).WithMessage(EventMessages.QuestionLabelDuplicate);
            RuleForEach(input => input.Questions).SetValidator(new RegistrationQuestionDTOValidator());
        }
    }
}
