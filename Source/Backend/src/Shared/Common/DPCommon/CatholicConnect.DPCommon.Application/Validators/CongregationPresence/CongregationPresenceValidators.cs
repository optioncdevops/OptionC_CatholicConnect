namespace CatholicConnect.DPCommon.Application.Validators.CongregationPresence
{
    /// <summary>
    /// FluentValidation validator for CongregationPresenceDTO (the Add Congregation dialog): a congregation is chosen, a province is a valid identifier when given and
    /// the arrival date is not in the future. Whether the congregation is active, of the menu's type, not yet present, and the province belongs to it are business
    /// rules of the procedure (-5, -99, -6).
    /// </summary>
    public class CongregationPresenceDTOValidator: AbstractValidator<CongregationPresenceDTO>
    {
        /// <summary>
        /// Declares the rules of the Add Congregation dialog.
        /// </summary>
        public CongregationPresenceDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CongregationId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired);
            RuleFor(input => input.ProvinceId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.ProvinceId.HasValue);
            RuleFor(input => input.ArrivedOn).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.ArrivedOnInFuture).When(input => input.ArrivedOn.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationPresenceUpdateDTO (the edit form): a presence is given, a province is a valid identifier when given, the arrival and
    /// withdrawal dates are not in the future, the status is Active or Withdrawn, a Withdrawn status has its date, the agreement does not end before it was signed, and the
    /// contact and notes fit their columns. Whether the presence is of the diocese and type and the province belongs to the congregation are rules of the procedure (0, -6).
    /// </summary>
    public class CongregationPresenceUpdateDTOValidator: AbstractValidator<CongregationPresenceUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public CongregationPresenceUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired);
            RuleFor(input => input.ProvinceId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.ProvinceId.HasValue);
            RuleFor(input => input.ArrivedOn).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.ArrivedOnInFuture).When(input => input.ArrivedOn.HasValue);
            RuleFor(input => input.Status).Must(status => status is (byte)CongregationPresenceStatus.Active or (byte)CongregationPresenceStatus.Withdrawn).WithMessage(DPCommonMessages.CongregationStatusInvalid);
            RuleFor(input => input.WithdrawnOn).NotNull().WithMessage(DPCommonMessages.WithdrawnOnRequired).When(input => input.Status == (byte)CongregationPresenceStatus.Withdrawn);
            RuleFor(input => input.WithdrawnOn).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.WithdrawnOnInFuture).When(input => input.Status == (byte)CongregationPresenceStatus.Withdrawn && input.WithdrawnOn.HasValue);
            RuleFor(input => input.AgreementValidTo).GreaterThanOrEqualTo(input => input.AgreementSignedOn).WithMessage(DPCommonMessages.AgreementDatesInvalid).When(input => input.AgreementValidTo.HasValue && input.AgreementSignedOn.HasValue);
            RuleFor(input => input.ContactName).MaximumLength(CongregationLimits.ContactNameMaxLength).WithMessage(DPCommonMessages.ContactNameTooLong);
            RuleFor(input => input.ContactEmail).MaximumLength(CongregationLimits.EmailMaxLength).WithMessage(DPCommonMessages.EmailInvalid).EmailAddress().WithMessage(DPCommonMessages.EmailInvalid).When(input => !string.IsNullOrEmpty(input.ContactEmail));
            RuleFor(input => input.ContactPhone).MaximumLength(CongregationLimits.PhoneMaxLength).WithMessage(DPCommonMessages.PhoneTooLong).Matches(CongregationLimits.PhonePattern).WithMessage(DPCommonMessages.PhoneInvalid).When(input => !string.IsNullOrEmpty(input.ContactPhone));
            RuleFor(input => input.Notes).MaximumLength(CongregationLimits.PresenceNotesMaxLength).WithMessage(DPCommonMessages.NotesTooLong);
        }
    }
}
