namespace CatholicConnect.Diocese.API.Validators.Program
{
    /// <summary>
    /// FluentValidation rules shared by the add and update of a program (the legacy program form): the name required with the length of the Diocese.Program column
    /// (the legacy form checked 50 and the input allowed 100), the establishment date required and not in the future, the status one of Pending, In Progress or Completed,
    /// and the three texts within 500 characters. A duplicate name is a business rule of the procedure.
    /// </summary>
    public class ProgramBaseDTOValidator: AbstractValidator<ProgramBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the program form.
        /// </summary>
        public ProgramBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.ProgramNameRequired).MaximumLength(ProgramLimits.NameMaxLength).WithMessage(DioceseMessages.ProgramNameTooLong).MustBeNameText(DioceseMessages.NameTextInvalid);
            RuleFor(input => input.EstablishedOn).Must(date => date != default).WithMessage(DioceseMessages.ProgramEstablishedRequired).Must(date => date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.ProgramEstablishedInFuture);
            RuleFor(input => input.Status).InclusiveBetween(ProgramLimits.StatusMin, ProgramLimits.StatusMax).WithMessage(DioceseMessages.ProgramStatusInvalid);
            RuleFor(input => input.Vision).MaximumLength(ProgramLimits.TextMaxLength).WithMessage(DioceseMessages.ProgramVisionTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.Mission).MaximumLength(ProgramLimits.TextMaxLength).WithMessage(DioceseMessages.ProgramMissionTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.Description).MaximumLength(ProgramLimits.TextMaxLength).WithMessage(DioceseMessages.ProgramDescriptionTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
        }
    }

    /// <summary>
    /// FluentValidation validator for ProgramDTO (add): the shared rules.
    /// </summary>
    public class ProgramDTOValidator: AbstractValidator<ProgramDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public ProgramDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ProgramBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for ProgramUpdateDTO (update): the shared rules plus the identifier.
    /// </summary>
    public class ProgramUpdateDTOValidator: AbstractValidator<ProgramUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public ProgramUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ProgramBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.ProgramIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for ProgramQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class ProgramQueryDTOValidator: AbstractValidator<ProgramQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ProgramQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }
}
