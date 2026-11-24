namespace CatholicConnect.DPCommon.Application.Validators.CongregationWork
{
    /// <summary>
    /// FluentValidation rules of the fields of the work form shared by the add and the edit validator: the name is required and fits its column, a work type is chosen,
    /// the parish, parish institution, state and country are valid identifiers when given, the start date is not in the future, the end date is not before the start date,
    /// the website is an http or https address, and the address, contact and notes fit their columns. Whether the parish and the institution are of the diocese, the type
    /// active and the name free are rules of the procedure (-5, -6, -99).
    /// </summary>
    public class CongregationWorkFieldsDTOValidator: AbstractValidator<CongregationWorkFieldsDTO>
    {
        /// <summary>
        /// Declares the rules of the work fields.
        /// </summary>
        public CongregationWorkFieldsDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(DPCommonMessages.WorkNameRequired).MaximumLength(CongregationLimits.WorkNameMaxLength).WithMessage(DPCommonMessages.WorkNameTooLong);
            RuleFor(input => input.WorkTypeId).GreaterThan(0).WithMessage(DPCommonMessages.WorkTypeRequired);
            RuleFor(input => input.ParishId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.ParishId.HasValue);
            RuleFor(input => input.ParishInstitutionId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.ParishInstitutionId.HasValue);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.StateId.HasValue);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(DPCommonMessages.CountryInvalid).When(input => input.CountryId.HasValue);
            RuleFor(input => input.StartedOn).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.WorkStartedOnInFuture).When(input => input.StartedOn.HasValue);
            RuleFor(input => input.EndedOn).GreaterThanOrEqualTo(input => input.StartedOn).WithMessage(DPCommonMessages.WorkEndedBeforeStarted).When(input => input.EndedOn.HasValue && input.StartedOn.HasValue);
            RuleFor(input => input.AddressLine1).MaximumLength(CongregationLimits.AddressMaxLength).WithMessage(DPCommonMessages.AddressTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(CongregationLimits.AddressMaxLength).WithMessage(DPCommonMessages.AddressTooLong);
            RuleFor(input => input.City).MaximumLength(CongregationLimits.CityMaxLength).WithMessage(DPCommonMessages.CityTooLong);
            RuleFor(input => input.ZipCode).MaximumLength(CongregationLimits.ZipMaxLength).WithMessage(DPCommonMessages.HouseZipTooLong);
            RuleFor(input => input.Phone).MaximumLength(CongregationLimits.PhoneMaxLength).WithMessage(DPCommonMessages.PhoneTooLong).Matches(CongregationLimits.PhonePattern).WithMessage(DPCommonMessages.PhoneInvalid).When(input => !string.IsNullOrEmpty(input.Phone));
            RuleFor(input => input.Email).MaximumLength(CongregationLimits.EmailMaxLength).WithMessage(DPCommonMessages.EmailInvalid).EmailAddress().WithMessage(DPCommonMessages.EmailInvalid).When(input => !string.IsNullOrEmpty(input.Email));
            RuleFor(input => input.Website).MaximumLength(CongregationLimits.WebsiteMaxLength).WithMessage(DPCommonMessages.WebsiteInvalid).Must(website => Uri.TryCreate(website, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(DPCommonMessages.WebsiteInvalid).When(input => !string.IsNullOrEmpty(input.Website));
            RuleFor(input => input.Notes).MaximumLength(CongregationLimits.NotesMaxLength).WithMessage(DPCommonMessages.RequestNotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationWorkDTO (the Add Work dialog): a presence is given, and the shared work fields.
    /// </summary>
    public class CongregationWorkDTOValidator: AbstractValidator<CongregationWorkDTO>
    {
        /// <summary>
        /// Declares the rules of the Add Work dialog.
        /// </summary>
        public CongregationWorkDTOValidator()
        {
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired);
            Include(new CongregationWorkFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationWorkUpdateDTO (the Edit Work dialog): a work is given, and the shared work fields.
    /// </summary>
    public class CongregationWorkUpdateDTOValidator: AbstractValidator<CongregationWorkUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the Edit Work dialog.
        /// </summary>
        public CongregationWorkUpdateDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            Include(new CongregationWorkFieldsDTOValidator());
        }
    }
}
