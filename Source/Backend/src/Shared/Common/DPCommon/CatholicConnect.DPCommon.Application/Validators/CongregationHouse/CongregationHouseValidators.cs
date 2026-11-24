namespace CatholicConnect.DPCommon.Application.Validators.CongregationHouse
{
    /// <summary>
    /// FluentValidation rules of the fields of the house form shared by the add and the edit validator: the name is required and fits its column, a house type is chosen,
    /// the parish, state and country are valid identifiers when given, the bishop's consent and establishment dates are not in the future, the closing date is not before
    /// the establishment date, and the address, contact and notes fit their columns. Whether the parish is of the diocese, the type active and the name free are rules of
    /// the procedure (-5, -6, -99).
    /// </summary>
    public class CongregationHouseFieldsDTOValidator: AbstractValidator<CongregationHouseFieldsDTO>
    {
        /// <summary>
        /// Declares the rules of the house fields.
        /// </summary>
        public CongregationHouseFieldsDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(DPCommonMessages.HouseNameRequired).MaximumLength(CongregationLimits.HouseNameMaxLength).WithMessage(DPCommonMessages.HouseNameTooLong);
            RuleFor(input => input.HouseTypeId).GreaterThan(0).WithMessage(DPCommonMessages.HouseTypeRequired);
            RuleFor(input => input.ParishId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.ParishId.HasValue);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.StateId.HasValue);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(DPCommonMessages.CountryInvalid).When(input => input.CountryId.HasValue);
            RuleFor(input => input.BishopConsentOn).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.BishopConsentOnInFuture).When(input => input.BishopConsentOn.HasValue);
            RuleFor(input => input.EstablishedOn).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.EstablishedOnInFuture).When(input => input.EstablishedOn.HasValue);
            RuleFor(input => input.ClosedOn).GreaterThanOrEqualTo(input => input.EstablishedOn).WithMessage(DPCommonMessages.HouseClosedBeforeEstablished).When(input => input.ClosedOn.HasValue && input.EstablishedOn.HasValue);
            RuleFor(input => input.AddressLine1).MaximumLength(CongregationLimits.AddressMaxLength).WithMessage(DPCommonMessages.AddressTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(CongregationLimits.AddressMaxLength).WithMessage(DPCommonMessages.AddressTooLong);
            RuleFor(input => input.City).MaximumLength(CongregationLimits.CityMaxLength).WithMessage(DPCommonMessages.CityTooLong);
            RuleFor(input => input.ZipCode).MaximumLength(CongregationLimits.ZipMaxLength).WithMessage(DPCommonMessages.HouseZipTooLong);
            RuleFor(input => input.Phone).MaximumLength(CongregationLimits.PhoneMaxLength).WithMessage(DPCommonMessages.PhoneTooLong).Matches(CongregationLimits.PhonePattern).WithMessage(DPCommonMessages.PhoneInvalid).When(input => !string.IsNullOrEmpty(input.Phone));
            RuleFor(input => input.Email).MaximumLength(CongregationLimits.EmailMaxLength).WithMessage(DPCommonMessages.EmailInvalid).EmailAddress().WithMessage(DPCommonMessages.EmailInvalid).When(input => !string.IsNullOrEmpty(input.Email));
            RuleFor(input => input.Notes).MaximumLength(CongregationLimits.NotesMaxLength).WithMessage(DPCommonMessages.RequestNotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationHouseDTO (the Add House dialog): a presence is given, and the shared house fields.
    /// </summary>
    public class CongregationHouseDTOValidator: AbstractValidator<CongregationHouseDTO>
    {
        /// <summary>
        /// Declares the rules of the Add House dialog.
        /// </summary>
        public CongregationHouseDTOValidator()
        {
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired);
            Include(new CongregationHouseFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationHouseUpdateDTO (the Edit House dialog): a house is given, and the shared house fields.
    /// </summary>
    public class CongregationHouseUpdateDTOValidator: AbstractValidator<CongregationHouseUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the Edit House dialog.
        /// </summary>
        public CongregationHouseUpdateDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            Include(new CongregationHouseFieldsDTOValidator());
        }
    }
}
