namespace CatholicConnect.DPCommon.Application.Validators.Institution
{
    /// <summary>
    /// FluentValidation rules of the owner fields shared by the add and the edit validator: the name is required and fits its column, the code fits its column, a type is
    /// chosen, the owner kind is Diocese or Independent Catholic, the parish is a valid identifier when given, the dates are not in the future, and an Independent
    /// Catholic institution has its recognition date. Whether the type is active, the parish of the diocese and the name free are rules of the procedure (-6, -5, -99).
    /// </summary>
    public class InstitutionOwnerDTOValidator: AbstractValidator<InstitutionOwnerDTO>
    {
        /// <summary>
        /// Declares the rules of the owner fields.
        /// </summary>
        public InstitutionOwnerDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(DPCommonMessages.InstitutionNameRequired).MaximumLength(InstitutionRegisterLimits.NameMaxLength).WithMessage(DPCommonMessages.InstitutionNameTooLong);
            RuleFor(input => input.Code).MaximumLength(InstitutionRegisterLimits.CodeMaxLength).WithMessage(DPCommonMessages.InstitutionCodeTooLong);
            RuleFor(input => input.InstitutionTypeId).GreaterThan(0).WithMessage(DPCommonMessages.InstitutionTypeRequired);
            RuleFor(input => input.SponsorKind).Must(kind => Enum.IsDefined(typeof(InstitutionSponsorKind), kind)).WithMessage(DPCommonMessages.InstitutionOwnerInvalid);
            RuleFor(input => input.SponsorParishId).Must(id => id > 0).WithMessage(DPCommonMessages.InstitutionOwnerInvalid).When(input => input.SponsorKind == (byte)InstitutionSponsorKind.Parish);
            RuleFor(input => input.SponsorPresenceId).Must(id => id > 0).WithMessage(DPCommonMessages.InstitutionOwnerInvalid).When(input => input.SponsorKind == (byte)InstitutionSponsorKind.Congregation);
            RuleFor(input => input.LocatedInParishId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.LocatedInParishId.HasValue);
            RuleFor(input => input.EstablishedOn).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(InstitutionRegisterLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.InstitutionEstablishedOnInFuture).When(input => input.EstablishedOn.HasValue);
            RuleFor(input => input.CatholicRecognitionOn).NotNull().WithMessage(DPCommonMessages.InstitutionRecognitionRequired).When(input => input.SponsorKind == (byte)InstitutionSponsorKind.IndependentCatholic);
            RuleFor(input => input.CatholicRecognitionOn).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(InstitutionRegisterLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.InstitutionRecognitionOnInFuture).When(input => input.CatholicRecognitionOn.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for InstitutionDTO (the Add Institution page): the owner fields and the optional first Admin (both names when an e-mail is given, an e-mail when a name is given, a valid
    /// e-mail, names that fit their columns).
    /// </summary>
    public class InstitutionDTOValidator: AbstractValidator<InstitutionDTO>
    {
        /// <summary>
        /// Declares the rules of the Add Institution page.
        /// </summary>
        public InstitutionDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new InstitutionOwnerDTOValidator());
            RuleFor(input => input.AdminFirstName).MaximumLength(InstitutionRegisterLimits.PersonNameMaxLength).WithMessage(DPCommonMessages.InstitutionAdminNameTooLong);
            RuleFor(input => input.AdminLastName).MaximumLength(InstitutionRegisterLimits.PersonNameMaxLength).WithMessage(DPCommonMessages.InstitutionAdminNameTooLong);
            RuleFor(input => input.AdminEmail).MaximumLength(InstitutionRegisterLimits.EmailMaxLength).WithMessage(DPCommonMessages.EmailInvalid).EmailAddress().WithMessage(DPCommonMessages.EmailInvalid).When(input => !string.IsNullOrEmpty(input.AdminEmail));
            RuleFor(input => input.AdminFirstName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(DPCommonMessages.InstitutionAdminNameRequired).When(input => !string.IsNullOrEmpty(input.AdminEmail));
            RuleFor(input => input.AdminLastName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(DPCommonMessages.InstitutionAdminNameRequired).When(input => !string.IsNullOrEmpty(input.AdminEmail));
            RuleFor(input => input.AdminEmail).Must(email => !string.IsNullOrWhiteSpace(email)).WithMessage(DPCommonMessages.InstitutionAdminEmailRequired).When(input => !string.IsNullOrWhiteSpace(input.AdminFirstName) || !string.IsNullOrWhiteSpace(input.AdminLastName));
        }
    }

    /// <summary>
    /// FluentValidation validator for InstitutionUpdateDTO (the Edit Institution page): an institution is given, and the owner fields.
    /// </summary>
    public class InstitutionUpdateDTOValidator: AbstractValidator<InstitutionUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the Edit Institution page.
        /// </summary>
        public InstitutionUpdateDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            Include(new InstitutionOwnerDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for InstitutionSimilarQueryDTO (the similar-name check): a name that fits its column.
    /// </summary>
    public class InstitutionSimilarQueryDTOValidator: AbstractValidator<InstitutionSimilarQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the similar-name check.
        /// </summary>
        public InstitutionSimilarQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(DPCommonMessages.InstitutionSimilarNameRequired).MaximumLength(InstitutionRegisterLimits.NameMaxLength).WithMessage(DPCommonMessages.InstitutionNameTooLong);
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.Id.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for InstitutionCloseDTO (the Close Institution dialog): an institution, a closing date not in the future, and a reason that fits its column.
    /// </summary>
    public class InstitutionCloseDTOValidator: AbstractValidator<InstitutionCloseDTO>
    {
        /// <summary>
        /// Declares the rules of the Close Institution dialog.
        /// </summary>
        public InstitutionCloseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            RuleFor(input => input.ClosedOn).NotNull().WithMessage(DPCommonMessages.InstitutionClosedOnRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(InstitutionRegisterLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.InstitutionClosedOnInFuture);
            RuleFor(input => input.ClosedReason).MaximumLength(InstitutionRegisterLimits.ClosedReasonMaxLength).WithMessage(DPCommonMessages.InstitutionClosedReasonTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for InstitutionParishDTO (the Add Supporting Parish dialog): an institution, a parish, a start date not in the future, and notes that fit.
    /// </summary>
    public class InstitutionParishDTOValidator: AbstractValidator<InstitutionParishDTO>
    {
        /// <summary>
        /// Declares the rules of the Add Supporting Parish dialog.
        /// </summary>
        public InstitutionParishDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.InstitutionId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            RuleFor(input => input.ParishId).GreaterThan(0).WithMessage(DPCommonMessages.ParishRequired);
            RuleFor(input => input.StartedOn).NotNull().WithMessage(DPCommonMessages.SupportStartedOnRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(InstitutionRegisterLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.SupportStartedOnInFuture);
            RuleFor(input => input.Notes).MaximumLength(InstitutionRegisterLimits.NotesMaxLength).WithMessage(DPCommonMessages.SupportNotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for InstitutionParishEndDTO (the End Support dialog): a link and an end date not in the future. An end before the start is refused by
    /// the procedure (-7).
    /// </summary>
    public class InstitutionParishEndDTOValidator: AbstractValidator<InstitutionParishEndDTO>
    {
        /// <summary>
        /// Declares the rules of the End Support dialog.
        /// </summary>
        public InstitutionParishEndDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            RuleFor(input => input.EndedOn).NotNull().WithMessage(DPCommonMessages.SupportEndedOnRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(InstitutionRegisterLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.SupportEndedOnInFuture);
        }
    }

    /// <summary>
    /// FluentValidation validator for InstitutionImportDTO (the import upload): a file is sent. Its size, type and content are checked by the service.
    /// </summary>
    public class InstitutionImportDTOValidator: AbstractValidator<InstitutionImportDTO>
    {
        /// <summary>
        /// Declares the rules of the import upload.
        /// </summary>
        public InstitutionImportDTOValidator()
        {
            RuleFor(input => input.File).NotNull().WithMessage(DPCommonMessages.ImportFileRequired);
        }
    }
}
