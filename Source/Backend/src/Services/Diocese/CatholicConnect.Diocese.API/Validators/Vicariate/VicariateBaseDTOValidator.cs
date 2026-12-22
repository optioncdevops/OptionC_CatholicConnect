namespace CatholicConnect.Diocese.API.Validators.Vicariate
{
    /// <summary>
    /// FluentValidation rules shared by the add and update of a vicariate (the legacy vicariate form): name, start and establishment dates
    /// not in the future, the (999) 999-9999 mobile mask and the e-mail; lengths equal the dbo.Vicariate columns. The vicar general is optional
    /// (review feedback 2026-11-25); when one is sent it must be a positive id. Duplicates and whether the vicar is a pastor of the diocese are
    /// business rules of the procedure.
    /// </summary>
    public class VicariateBaseDTOValidator: AbstractValidator<VicariateBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the vicariate form.
        /// </summary>
        public VicariateBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.VicariateNameRequired).MaximumLength(VicariateLimits.NameMaxLength).WithMessage(DioceseMessages.VicariateNameTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.VicarId).NotNull().WithMessage(DioceseMessages.VicarRequired).GreaterThan(0).WithMessage(DioceseMessages.VicarInvalid);
            RuleFor(input => input.StartedOn).NotNull().WithMessage(DioceseMessages.StartDateRequired).Must(date => date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.StartDateInFuture);
            RuleFor(input => input.EstablishedOn).NotNull().WithMessage(DioceseMessages.EstablishmentDateRequired).Must(date => date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.EstablishmentDateInFuture);
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(DioceseMessages.MobileRequired).Matches(VicariateLimits.MobilePattern).WithMessage(DioceseMessages.MobileInvalid).MustBeUsPhoneNumber(DioceseMessages.PhoneNumberImpossible);
            RuleFor(input => input.Landline).MaximumLength(VicariateLimits.PhoneMaxLength).WithMessage(DioceseMessages.PhoneInvalid).MustBeUsPhoneNumber(DioceseMessages.PhoneNumberImpossible);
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
            RuleFor(input => input.Code).MaximumLength(VicariateLimits.CodeMaxLength).WithMessage(DioceseMessages.VicariateCodeTooLong).MustBeCodeText(DioceseMessages.CodeTextInvalid);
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
    /// FluentValidation validator for VicariateParishDTO ("Add Parish To The Vicariate"): the vicariate and at least one parish, every id positive.
    /// Whether the vicariate and the parishes belong to the diocese is a business rule of the procedure.
    /// </summary>
    public class VicariateParishDTOValidator: AbstractValidator<VicariateParishDTO>
    {
        /// <summary>
        /// Declares the rules of the parish picker.
        /// </summary>
        public VicariateParishDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.VicariateId).GreaterThan(0).WithMessage(DioceseMessages.VicariateIdRequired);
            RuleFor(input => input.ParishIds).NotEmpty().WithMessage(DioceseMessages.VicariateParishesRequired);
            RuleForEach(input => input.ParishIds).GreaterThan(0).WithMessage(DioceseMessages.VicariateParishIdInvalid);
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
