namespace CatholicConnect.DPCommon.Application.Validators.InstitutionInvitation
{
    /// <summary>
    /// FluentValidation validator for InstitutionAdministratorRevokeDTO (Revoke Access of the Administrators tab, security review IN2): an institution is chosen, and the staff
    /// row is a valid identifier when given. Whether the caller owns the institution and the row has an account are rules of the procedure (0, -3, -12).
    /// </summary>
    public class InstitutionAdministratorRevokeDTOValidator: AbstractValidator<InstitutionAdministratorRevokeDTO>
    {
        /// <summary>
        /// Declares the rules of Revoke Access.
        /// </summary>
        public InstitutionAdministratorRevokeDTOValidator()
        {
            RuleFor(input => input.InstitutionId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            RuleFor(input => input.StaffId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.StaffId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for InstitutionAdministratorReplaceDTO (Replace Admin of the Administrators tab, security review IN2): an institution is chosen and the new
    /// Admin has a first name, a last name and a valid e-mail that fit their columns (the Admin rules of the Add Institution form, all three required here).
    /// </summary>
    public class InstitutionAdministratorReplaceDTOValidator: AbstractValidator<InstitutionAdministratorReplaceDTO>
    {
        /// <summary>
        /// Declares the rules of Replace Admin.
        /// </summary>
        public InstitutionAdministratorReplaceDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.InstitutionId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            RuleFor(input => input.AdminFirstName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(DPCommonMessages.InstitutionAdminRequired).MaximumLength(InstitutionRegisterLimits.PersonNameMaxLength).WithMessage(DPCommonMessages.InstitutionAdminNameTooLong);
            RuleFor(input => input.AdminLastName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(DPCommonMessages.InstitutionAdminRequired).MaximumLength(InstitutionRegisterLimits.PersonNameMaxLength).WithMessage(DPCommonMessages.InstitutionAdminNameTooLong);
            RuleFor(input => input.AdminEmail).Must(email => !string.IsNullOrWhiteSpace(email)).WithMessage(DPCommonMessages.InstitutionAdminRequired).MaximumLength(InstitutionRegisterLimits.EmailMaxLength).WithMessage(DPCommonMessages.EmailInvalid).EmailAddress().WithMessage(DPCommonMessages.EmailInvalid);
        }
    }
}
