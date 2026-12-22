namespace CatholicConnect.Seminary.API.Validators.Settings
{
    /// <summary>
    /// FluentValidation validator for YearLevelDTO: a name within its column and a stage 1 to 5.
    /// </summary>
    public class YearLevelDTOValidator: AbstractValidator<YearLevelDTO>
    {
        /// <summary>
        /// Declares the rules.
        /// </summary>
        public YearLevelDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThanOrEqualTo(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(SeminaryMessages.YearLevelRequired).MaximumLength(SetupLimits.YearLevelNameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.StageId).InclusiveBetween(SetupLimits.StageFirstPpf, SetupLimits.StageMinorPathway).WithMessage(SeminaryMessages.StageInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for YearLevelMoveDTO: a year level and a step of -1 or 1.
    /// </summary>
    public class YearLevelMoveDTOValidator: AbstractValidator<YearLevelMoveDTO>
    {
        /// <summary>
        /// Declares the rules.
        /// </summary>
        public YearLevelMoveDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.Step).Must(step => step is -1 or 1).WithMessage(SeminaryMessages.StepInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for GradeScaleDTO: a grade and a description within their columns.
    /// </summary>
    public class GradeScaleDTOValidator: AbstractValidator<GradeScaleDTO>
    {
        /// <summary>
        /// Declares the rules.
        /// </summary>
        public GradeScaleDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThanOrEqualTo(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.Grade).Must(grade => !string.IsNullOrWhiteSpace(grade)).WithMessage(SeminaryMessages.GradeRequired).MaximumLength(SetupLimits.GradeMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.Description).MaximumLength(SetupLimits.GradeDescriptionMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for MasterValueDTO: a list 1 to 6, a value within its column, a credit category only for a course area, change types 1 to 5 only for a reason.
    /// </summary>
    public class MasterValueDTOValidator: AbstractValidator<MasterValueDTO>
    {
        /// <summary>
        /// Declares the rules.
        /// </summary>
        public MasterValueDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThanOrEqualTo(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.MasterType).InclusiveBetween(SetupLimits.MasterTypeFirst, SetupLimits.MasterTypeLast).WithMessage(SeminaryMessages.MasterTypeInvalid);
            RuleFor(input => input.Value).Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage(SeminaryMessages.NameRequired).MaximumLength(SetupLimits.MasterValueMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.CreditCategory).Must((input, category) => category is null || (input.MasterType == SetupLimits.MasterTypeFirst && category is 1 or 2)).WithMessage(SeminaryMessages.CreditCategoryInvalid);
            RuleFor(input => input.AppliesTo).Must(types => types.TrueForAll(type => type is >= 1 and <= 5)).WithMessage(SeminaryMessages.AppliesToInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for SettingValuesDTO: the credit minimums 0 to 200 and the retention 1 to 50 years.
    /// </summary>
    public class SettingValuesDTOValidator: AbstractValidator<SettingValuesDTO>
    {
        /// <summary>
        /// Declares the rules.
        /// </summary>
        public SettingValuesDTOValidator()
        {
            RuleFor(input => input.PhilosophyCreditMinimum).InclusiveBetween(0, SetupLimits.CreditMinimumMax).WithMessage(SeminaryMessages.CreditMinimumInvalid);
            RuleFor(input => input.TheologyCreditMinimum).InclusiveBetween(0, SetupLimits.CreditMinimumMax).WithMessage(SeminaryMessages.CreditMinimumInvalid);
            RuleFor(input => input.RetentionYears).InclusiveBetween(1, SetupLimits.RetentionYearsMax).WithMessage(SeminaryMessages.RetentionInvalid);
        }
    }
}
