namespace CatholicConnect.Diocese.API.Validators.Vicariate
{
    /// <summary>
    /// FluentValidation rules shared by the add and update of a vicariate (the legacy vicariate form): name, vicar general, start and
    /// establishment dates not in the future, the (999) 999-9999 mobile mask and the e-mail; lengths equal the dbo.Vicariate columns.
    /// Duplicates and whether the vicar is a pastor of the diocese are business rules of the procedure.
    /// </summary>
    public class VicariateBaseDTOValidator: AbstractValidator<VicariateBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the vicariate form.
        /// </summary>
        public VicariateBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.VicariateNameRequired).MaximumLength(VicariateLimits.NameMaxLength).WithMessage(DioceseMessages.VicariateNameTooLong);
            RuleFor(input => input.VicarId).NotNull().WithMessage(DioceseMessages.VicarRequired).GreaterThan(0).WithMessage(DioceseMessages.VicarRequired);
            RuleFor(input => input.StartedOn).NotNull().WithMessage(DioceseMessages.StartDateRequired).Must(date => date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.StartDateInFuture);
            RuleFor(input => input.EstablishedOn).NotNull().WithMessage(DioceseMessages.EstablishmentDateRequired).Must(date => date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.EstablishmentDateInFuture);
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(DioceseMessages.MobileRequired).Matches(VicariateLimits.MobilePattern).WithMessage(DioceseMessages.MobileInvalid);
            RuleFor(input => input.Landline).MaximumLength(VicariateLimits.PhoneMaxLength).WithMessage(DioceseMessages.PhoneInvalid);
            RuleFor(input => input.Email).NotEmpty().WithMessage(DioceseMessages.EmailRequired).MaximumLength(VicariateLimits.EmailMaxLength).WithMessage(DioceseMessages.EmailTooLong).EmailAddress().WithMessage(DioceseMessages.EmailInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for VicariateDTO (add): the shared rules plus the length of the code, which may be empty because
    /// the diocese may generate codes (the procedure answers when a typed code is required).
    /// </summary>
    public class VicariateDTOValidator: AbstractValidator<VicariateDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public VicariateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new VicariateBaseDTOValidator());
            RuleFor(input => input.Code).MaximumLength(VicariateLimits.CodeMaxLength).WithMessage(DioceseMessages.VicariateCodeTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for VicariateUpdateDTO (update): the shared rules plus the identifier.
    /// </summary>
    public class VicariateUpdateDTOValidator: AbstractValidator<VicariateUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public VicariateUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new VicariateBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.VicariateIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for VicariateQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class VicariateQueryDTOValidator: AbstractValidator<VicariateQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public VicariateQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }
}
