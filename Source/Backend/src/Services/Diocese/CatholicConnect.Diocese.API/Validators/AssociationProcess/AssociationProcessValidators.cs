namespace CatholicConnect.Diocese.API.Validators.AssociationProcess
{
    /// <summary>
    /// Validates the columns every association process save sends: the association, the title and the description.
    /// </summary>
    public class AssociationProcessBaseDTOValidator: AbstractValidator<AssociationProcessBaseDTO>
    {
        /// <summary>
        /// Initializes the shared process rules.
        /// </summary>
        public AssociationProcessBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.AssociationId).GreaterThan(0).WithMessage(DioceseMessages.ProcessAssociationRequired);
            RuleFor(input => input.Title).NotEmpty().WithMessage(DioceseMessages.ProcessTitleRequired).MaximumLength(MinistryLimits.ProcessTitleMaxLength).WithMessage(DioceseMessages.ProcessTitleTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.Description).NotEmpty().WithMessage(DioceseMessages.ProcessDescriptionRequired).MaximumLength(MinistryLimits.ProcessDescriptionMaxLength).WithMessage(DioceseMessages.ProcessDescriptionTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
        }
    }

    /// <summary>
    /// Validates the body of an add: the shared process rules.
    /// </summary>
    public class AssociationProcessDTOValidator: AbstractValidator<AssociationProcessDTO>
    {
        /// <summary>
        /// Initializes the add rules.
        /// </summary>
        public AssociationProcessDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AssociationProcessBaseDTOValidator());
        }
    }

    /// <summary>
    /// Validates the body of an update: the shared process rules and the identifier.
    /// </summary>
    public class AssociationProcessUpdateDTOValidator: AbstractValidator<AssociationProcessUpdateDTO>
    {
        /// <summary>
        /// Initializes the update rules.
        /// </summary>
        public AssociationProcessUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AssociationProcessBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.ProcessIdRequired);
        }
    }

    /// <summary>
    /// Validates the body of an activate or deactivate call: the association and the process.
    /// </summary>
    public class AssociationProcessSwitchDTOValidator: AbstractValidator<AssociationProcessSwitchDTO>
    {
        /// <summary>
        /// Initializes the switch rules.
        /// </summary>
        public AssociationProcessSwitchDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.AssociationId).GreaterThan(0).WithMessage(DioceseMessages.ProcessAssociationRequired);
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.ProcessIdRequired);
        }
    }
}
