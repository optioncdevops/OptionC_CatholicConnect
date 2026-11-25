namespace CatholicConnect.DPCommon.Application.Validators.CongregationAbsence
{
    /// <summary>
    /// FluentValidation rules of the absence fields shared by the add and the edit validator (decision RC8): a purpose, a country and a city are given, the texts fit
    /// their columns, the contact e-mail is an address, the start date is given, the expected return and the return are not before the start and the return is not in
    /// the future. Whether the purpose and the country are active and whether the absence overlaps another one are rules of the procedure (-6, -5, -98).
    /// </summary>
    public class CongregationAbsenceFieldsDTOValidator: AbstractValidator<CongregationAbsenceFieldsDTO>
    {
        /// <summary>
        /// Declares the rules of the absence fields.
        /// </summary>
        public CongregationAbsenceFieldsDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.AbsencePurposeId).GreaterThan(0).WithMessage(DPCommonMessages.PurposeRequired);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(DPCommonMessages.CountryRequired);
            RuleFor(input => input.City).NotEmpty().WithMessage(DPCommonMessages.CityRequired).MaximumLength(CongregationLimits.CityMaxLength).WithMessage(DPCommonMessages.CityTooLong);
            RuleFor(input => input.HostInstitution).MaximumLength(CongregationLimits.HostInstitutionMaxLength).WithMessage(DPCommonMessages.HostInstitutionTooLong);
            RuleFor(input => input.AddressAbroad).MaximumLength(CongregationLimits.AddressMaxLength).WithMessage(DPCommonMessages.AddressAbroadTooLong);
            RuleFor(input => input.ContactPhone).MaximumLength(CongregationLimits.PhoneMaxLength).WithMessage(DPCommonMessages.PhoneTooLong).Matches(CongregationLimits.PhonePattern).WithMessage(DPCommonMessages.PhoneInvalid).When(input => !string.IsNullOrEmpty(input.ContactPhone));
            RuleFor(input => input.ContactEmail).MaximumLength(CongregationLimits.EmailMaxLength).WithMessage(DPCommonMessages.ContactEmailTooLong)
                .EmailAddress().WithMessage(DPCommonMessages.EmailInvalid).When(input => !string.IsNullOrEmpty(input.ContactEmail));
            RuleFor(input => input.StartDate).NotNull().WithMessage(DPCommonMessages.StartDateRequired);
            RuleFor(input => input.ExpectedReturnDate).GreaterThanOrEqualTo(input => input.StartDate).WithMessage(DPCommonMessages.ExpectedReturnBeforeStart).When(input => input.ExpectedReturnDate.HasValue && input.StartDate.HasValue);
            RuleFor(input => input.ReturnDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.ReturnDateInFuture)
                .GreaterThanOrEqualTo(input => input.StartDate).WithMessage(DPCommonMessages.ReturnBeforeStart).When(input => input.ReturnDate.HasValue && input.StartDate.HasValue);
            RuleFor(input => input.Notes).MaximumLength(CongregationLimits.NotesMaxLength).WithMessage(DPCommonMessages.RequestNotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationAbsenceDTO (the Add Absence dialog): a member is given, and the shared absence fields.
    /// </summary>
    public class CongregationAbsenceDTOValidator: AbstractValidator<CongregationAbsenceDTO>
    {
        /// <summary>
        /// Declares the rules of the Add Absence dialog.
        /// </summary>
        public CongregationAbsenceDTOValidator()
        {
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(DPCommonMessages.MemberRequired);
            Include(new CongregationAbsenceFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationAbsenceUpdateDTO (the Edit Absence dialog): an absence is given, and the shared absence fields.
    /// </summary>
    public class CongregationAbsenceUpdateDTOValidator: AbstractValidator<CongregationAbsenceUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the Edit Absence dialog.
        /// </summary>
        public CongregationAbsenceUpdateDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            Include(new CongregationAbsenceFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationAbsenceReturnDTO (the Record Return dialog): an absence and its return date, not in the future, are given. Whether the
    /// return is before the start, already recorded or overlapping a later absence are rules of the procedure (-7, -97, -98).
    /// </summary>
    public class CongregationAbsenceReturnDTOValidator: AbstractValidator<CongregationAbsenceReturnDTO>
    {
        /// <summary>
        /// Declares the rules of the Record Return dialog.
        /// </summary>
        public CongregationAbsenceReturnDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            RuleFor(input => input.ReturnDate).NotNull().WithMessage(DPCommonMessages.ReturnDateRequired)
                .LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.ReturnDateInFuture);
        }
    }
}
