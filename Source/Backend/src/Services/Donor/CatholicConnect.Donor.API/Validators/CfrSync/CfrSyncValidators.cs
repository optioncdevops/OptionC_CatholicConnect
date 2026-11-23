namespace CatholicConnect.Donor.API.Validators.CfrSync
{
    /// <summary>
    /// FluentValidation validator for CfrOrganizationDTO: the organisation must be a positive id (the service answers 404 when it does not exist).
    /// </summary>
    public class CfrOrganizationDTOValidator: AbstractValidator<CfrOrganizationDTO>
    {
        /// <summary>
        /// Declares the rule of every CFR sync request.
        /// </summary>
        public CfrOrganizationDTOValidator()
        {
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(EDCommonMessages.CfrSyncOrganizationInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CfrEnableDTO: the organisation rule of CfrOrganizationDTOValidator; the switch is a boolean and needs no rule.
    /// </summary>
    public class CfrEnableDTOValidator: AbstractValidator<CfrEnableDTO>
    {
        /// <summary>
        /// Includes the organisation rule.
        /// </summary>
        public CfrEnableDTOValidator()
        {
            Include(new CfrOrganizationDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CfrSyncRunDTO: the organisation rule, and the chosen users, when given, are positive ids and at most 50.
    /// </summary>
    public class CfrSyncRunDTOValidator: AbstractValidator<CfrSyncRunDTO>
    {
        /// <summary>
        /// Includes the organisation rule and declares the rules of the user list.
        /// </summary>
        public CfrSyncRunDTOValidator()
        {
            Include(new CfrOrganizationDTOValidator());
            RuleFor(input => input.UserIds).Must(ids => ids!.Count <= CfrSyncLimits.MaxUserIdsPerRun && ids.All(id => id > 0)).WithMessage(EDCommonMessages.CfrSyncUsersInvalid).When(input => input.UserIds is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for CfrSyncListQueryDTO: the paging, search and sort rules of PagedQueryDTOValidator, the organisation must be a positive id and the status tab, when given, must be a known status.
    /// </summary>
    public class CfrSyncListQueryDTOValidator: AbstractValidator<CfrSyncListQueryDTO>
    {
        /// <summary>
        /// Includes the paging rules and declares the organisation and status rules.
        /// </summary>
        public CfrSyncListQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(EDCommonMessages.CfrSyncOrganizationInvalid);
            RuleFor(input => input.Status).IsInEnum().WithMessage(EDCommonMessages.CfrSyncStatusInvalid).When(input => input.Status is not null);
        }
    }
}
