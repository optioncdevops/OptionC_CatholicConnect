namespace CatholicConnect.Parish.API.Validators.Baptism
{
    /// <summary>
    /// FluentValidation validator for BaptismDTO (add): the shared register and person rules, the typed code within its column, the gender, the date of birth not in
    /// the future, the parents and the Christian name required, the baptism date required, not in the future and not before the date of birth, and a godfather or a
    /// godmother (canon 872 to 873; the legacy form required both). Whether the code is required (the parish types its codes) and free, and whether the member
    /// already has a baptism, are rules of the procedure.
    /// </summary>
    public class BaptismDTOValidator: AbstractValidator<BaptismDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public BaptismDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SacramentEntryDTOValidator());
            RuleFor(input => input.Code).MaximumLength(SacramentLimits.CodeMaxLength).WithMessage(ParishMessages.BaptismCodeTooLong);
            RuleFor(input => input.Gender).NotNull().WithMessage(ParishMessages.GenderRequired).InclusiveBetween((byte)0, SacramentLimits.GenderMax).WithMessage(ParishMessages.GenderRequired);
            RuleFor(input => input.DateOfBirth).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.DateOfBirthInFuture).When(input => input.DateOfBirth is not null);
            RuleFor(input => input.PlaceOfBirth).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.PlaceOfBirthTooLong);
            RuleFor(input => input.FatherName).NotEmpty().WithMessage(ParishMessages.FatherNameRequired).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.SacramentPersonNameTooLong);
            RuleFor(input => input.MotherName).NotEmpty().WithMessage(ParishMessages.MotherNameRequired).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.SacramentPersonNameTooLong);
            RuleFor(input => input.BaptismName).NotEmpty().WithMessage(ParishMessages.BaptismNameRequired).MaximumLength(SacramentLimits.NameMaxLength).WithMessage(ParishMessages.BaptismNameTooLong);
            RuleFor(input => input.BaptismDate).NotNull().WithMessage(ParishMessages.BaptismDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.BaptismDateInFuture).GreaterThanOrEqualTo(input => input.DateOfBirth).WithMessage(ParishMessages.BaptismBeforeBirth).When(input => input.DateOfBirth is not null, ApplyConditionTo.CurrentValidator);
            RuleFor(input => input.GodfatherName).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.SacramentPersonNameTooLong);
            RuleFor(input => input.GodmotherName).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.SacramentPersonNameTooLong);
            RuleFor(input => input).Must(input => !string.IsNullOrWhiteSpace(input.GodfatherName) || !string.IsNullOrWhiteSpace(input.GodmotherName)).WithMessage(ParishMessages.GodparentRequired).OverridePropertyName(nameof(BaptismDTO.GodfatherName));
        }
    }

    /// <summary>
    /// FluentValidation validator for BaptismUpdateDTO (update): the add rules and the identifier.
    /// </summary>
    public class BaptismUpdateDTOValidator: AbstractValidator<BaptismUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public BaptismUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new BaptismDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.BaptismInvalid);
        }
    }
}
