namespace CatholicConnect.Diocese.API.Validators.CongregationPortal
{
    /// <summary>
    /// FluentValidation validator for PortalPresenceQueryDTO (PortalPresence/GetPresences): the shared paging, search and sort rules and a valid status filter.
    /// </summary>
    public class PortalPresenceQueryDTOValidator: AbstractValidator<PortalPresenceQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public PortalPresenceQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Status).Must(status => status is (byte)CongregationPresenceStatus.Active or (byte)CongregationPresenceStatus.Withdrawn).WithMessage(CongregationPortalMessages.PresenceStatusInvalid).When(input => input.Status.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalHouseOptionQueryDTO (PortalHouse/GetHouseOptions): a positive presence when given and a search text that fits the procedure parameter.
    /// </summary>
    public class PortalHouseOptionQueryDTOValidator: AbstractValidator<PortalHouseOptionQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the options query.
        /// </summary>
        public PortalHouseOptionQueryDTOValidator()
        {
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationPortalMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalUserQueryDTO (PortalUser/GetUsers): the shared paging, search and sort rules and a valid role filter.
    /// </summary>
    public class PortalUserQueryDTOValidator: AbstractValidator<PortalUserQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public PortalUserQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Role).Must(role => role is (byte)CongregationPortalRole.Provincial or (byte)CongregationPortalRole.LocalSuperior).WithMessage(CongregationPortalMessages.RoleInvalid).When(input => input.Role.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalUserIdDTO (PortalUser/DeactivateUser, ResetUserPassword): a positive account identifier.
    /// </summary>
    public class PortalUserIdDTOValidator: AbstractValidator<PortalUserIdDTO>
    {
        /// <summary>
        /// Declares the rule of the account.
        /// </summary>
        public PortalUserIdDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(CongregationPortalMessages.UserIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalUserBaseDTO (PortalUser/SaveUser, the invite of a Local Superior): first and last name required, at most 100 characters; a valid e-mail of
    /// at most 255 characters; a house. Whether the house is in the Provincial's scope and the e-mail free is checked by the procedure (422 / 409).
    /// </summary>
    public class PortalUserBaseDTOValidator: AbstractValidator<PortalUserBaseDTO>
    {
        /// <summary>
        /// Declares the rules of the invite form.
        /// </summary>
        public PortalUserBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(CongregationPortalMessages.FirstNameRequired).MaximumLength(CongregationPortalLimits.NameMaxLength).WithMessage(CongregationPortalMessages.FirstNameTooLong);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(CongregationPortalMessages.LastNameRequired).MaximumLength(CongregationPortalLimits.NameMaxLength).WithMessage(CongregationPortalMessages.LastNameTooLong);
            RuleFor(input => input.Email).NotEmpty().WithMessage(DioceseMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(DioceseMessages.EmailTooLong).EmailAddress().WithMessage(DioceseMessages.EmailInvalid);
            RuleFor(input => input.HouseId).GreaterThan(0).WithMessage(CongregationPortalMessages.HouseRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalUserDTO (PortalUser/UpdateUser): the rules of the invite form and a positive account identifier.
    /// </summary>
    public class PortalUserDTOValidator: AbstractValidator<PortalUserDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public PortalUserDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PortalUserBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(CongregationPortalMessages.UserIdRequired);
        }
    }
}
