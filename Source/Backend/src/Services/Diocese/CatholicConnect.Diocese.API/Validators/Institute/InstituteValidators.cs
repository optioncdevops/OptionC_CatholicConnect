namespace CatholicConnect.Diocese.API.Validators.Institute
{
    /// <summary>
    /// FluentValidation rules shared by the add and update of an institute (the legacy institute form): code and name required with the lengths of the
    /// Diocese.Institute columns, no digit in the name (the legacy keypress rule), Manage By one of Religious Men or Religious Women.
    /// Duplicates of the code and of the name are business rules of the procedure.
    /// </summary>
    public class InstituteBaseDTOValidator: AbstractValidator<InstituteBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the institute form.
        /// </summary>
        public InstituteBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Code).NotEmpty().WithMessage(DioceseMessages.InstituteCodeRequired).MaximumLength(InstituteLimits.CodeMaxLength).WithMessage(DioceseMessages.InstituteCodeTooLong).MustBeCodeText(DioceseMessages.CodeTextInvalid);
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.InstituteNameRequired).MaximumLength(InstituteLimits.NameMaxLength).WithMessage(DioceseMessages.InstituteNameTooLong).Matches(InstituteLimits.NamePattern).WithMessage(DioceseMessages.InstituteNameInvalid).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.ManageBy).Must(manageBy => manageBy is InstituteLimits.ManageByMen or InstituteLimits.ManageByWomen).WithMessage(DioceseMessages.InstituteManageByInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for InstituteDTO (add): the shared rules.
    /// </summary>
    public class InstituteDTOValidator: AbstractValidator<InstituteDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public InstituteDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new InstituteBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for InstituteUpdateDTO (update): the shared rules plus the identifier.
    /// </summary>
    public class InstituteUpdateDTOValidator: AbstractValidator<InstituteUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public InstituteUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new InstituteBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.InstituteIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for InstituteQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class InstituteQueryDTOValidator: AbstractValidator<InstituteQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public InstituteQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }
}
