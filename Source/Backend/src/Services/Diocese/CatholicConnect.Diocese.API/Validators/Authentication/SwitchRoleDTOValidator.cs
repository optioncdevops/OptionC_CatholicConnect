namespace CatholicConnect.Diocese.API.Validators.Authentication
{
    /// <summary>
    /// FluentValidation validator for SwitchRoleDTO: a role identifier is required. Whether the user holds it is a business rule of the service.
    /// </summary>
    public class SwitchRoleDTOValidator: AbstractValidator<SwitchRoleDTO>
    {
        /// <summary>
        /// Declares the rules of the role switch.
        /// </summary>
        public SwitchRoleDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.RoleId).GreaterThan(0).WithMessage(DioceseMessages.RoleRequired);
        }
    }
}
