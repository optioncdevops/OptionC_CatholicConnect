namespace CatholicConnect.Congregation.API.Validators.User
{
    /// <summary>
    /// FluentValidation validator for UserQueryDTO (User/GetUsers): the shared paging, search and sort rules and a valid role filter.
    /// </summary>
    public class UserQueryDTOValidator: AbstractValidator<UserQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public UserQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Role).Must(role => role is (byte)CongregationPortalRole.Provincial or (byte)CongregationPortalRole.LocalSuperior).WithMessage(CongregationMessages.RoleInvalid).When(input => input.Role.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserIdDTO (User/DeactivateUser, ResetUserPassword): a positive account identifier.
    /// </summary>
    public class UserIdDTOValidator: AbstractValidator<UserIdDTO>
    {
        /// <summary>
        /// Declares the rule of the account.
        /// </summary>
        public UserIdDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(CongregationMessages.UserIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserBaseDTO (User/SaveUser, the invite of a Local Superior): first and last name required, at most 100 characters; a valid e-mail of
    /// at most 255 characters; a house. Whether the house is in the Provincial's scope and the e-mail free is checked by the procedure (422 / 409).
    /// </summary>
    public class UserBaseDTOValidator: AbstractValidator<UserBaseDTO>
    {
        /// <summary>
        /// Declares the rules of the invite form.
        /// </summary>
        public UserBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(CongregationMessages.FirstNameRequired).MaximumLength(CongregationPortalLimits.NameMaxLength).WithMessage(CongregationMessages.FirstNameTooLong);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(CongregationMessages.LastNameRequired).MaximumLength(CongregationPortalLimits.NameMaxLength).WithMessage(CongregationMessages.LastNameTooLong);
            RuleFor(input => input.Email).NotEmpty().WithMessage(CongregationMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(CongregationMessages.EmailTooLong).EmailAddress().WithMessage(CongregationMessages.EmailInvalid);
            RuleFor(input => input.HouseId).GreaterThan(0).WithMessage(CongregationMessages.HouseRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserDTO (User/UpdateUser): the rules of the invite form and a positive account identifier.
    /// </summary>
    public class UserDTOValidator: AbstractValidator<UserDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public UserDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new UserBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(CongregationMessages.UserIdRequired);
        }
    }
}
