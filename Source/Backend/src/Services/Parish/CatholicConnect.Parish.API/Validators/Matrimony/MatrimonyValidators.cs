namespace CatholicConnect.Parish.API.Validators.Matrimony
{
    /// <summary>
    /// FluentValidation validator for MatrimonyDTO (add): the shared register rules, the typed code within its column, the groom and the bride (an optional member
    /// identifier, the first and last name required, the names, parents and dates of birth within their limits, not the same member), the date of the marriage
    /// required and not in the future, each date of birth before it, and the two witnesses required (the legacy form rule). Whether the code is required and free,
    /// whether a spouse is a member of the parish, the date rule and the baptism of each linked spouse (P31) are rules of the procedure.
    /// </summary>
    public class MatrimonyDTOValidator: AbstractValidator<MatrimonyDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public MatrimonyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SacramentRecordDTOValidator());
            RuleFor(input => input.Code).MaximumLength(SacramentLimits.CodeMaxLength).WithMessage(ParishMessages.MatrimonyCodeTooLong);
            RuleFor(input => input.GroomMemberId).GreaterThan(0).WithMessage(ParishMessages.MemberInvalid).When(input => input.GroomMemberId is not null);
            RuleFor(input => input.GroomFirstName).NotEmpty().WithMessage(ParishMessages.GroomFirstNameRequired).MaximumLength(SacramentLimits.NameMaxLength).WithMessage(ParishMessages.PersonNameTooLong);
            RuleFor(input => input.GroomMiddleName).MaximumLength(SacramentLimits.NameMaxLength).WithMessage(ParishMessages.PersonNameTooLong);
            RuleFor(input => input.GroomLastName).NotEmpty().WithMessage(ParishMessages.GroomLastNameRequired).MaximumLength(SacramentLimits.NameMaxLength).WithMessage(ParishMessages.PersonNameTooLong);
            RuleFor(input => input.GroomFatherName).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.SacramentPersonNameTooLong);
            RuleFor(input => input.GroomMotherName).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.SacramentPersonNameTooLong);
            RuleFor(input => input.GroomDateOfBirth).LessThan(input => input.MarriageDate).WithMessage(ParishMessages.SpouseBirthAfterMarriage).When(input => input.GroomDateOfBirth is not null && input.MarriageDate is not null);
            RuleFor(input => input.BrideMemberId).GreaterThan(0).WithMessage(ParishMessages.MemberInvalid).When(input => input.BrideMemberId is not null);
            RuleFor(input => input.BrideMemberId).NotEqual(input => input.GroomMemberId).WithMessage(ParishMessages.MatrimonySameMember).When(input => input.BrideMemberId is not null && input.GroomMemberId is not null);
            RuleFor(input => input.BrideFirstName).NotEmpty().WithMessage(ParishMessages.BrideFirstNameRequired).MaximumLength(SacramentLimits.NameMaxLength).WithMessage(ParishMessages.PersonNameTooLong);
            RuleFor(input => input.BrideMiddleName).MaximumLength(SacramentLimits.NameMaxLength).WithMessage(ParishMessages.PersonNameTooLong);
            RuleFor(input => input.BrideLastName).NotEmpty().WithMessage(ParishMessages.BrideLastNameRequired).MaximumLength(SacramentLimits.NameMaxLength).WithMessage(ParishMessages.PersonNameTooLong);
            RuleFor(input => input.BrideFatherName).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.SacramentPersonNameTooLong);
            RuleFor(input => input.BrideMotherName).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.SacramentPersonNameTooLong);
            RuleFor(input => input.BrideDateOfBirth).LessThan(input => input.MarriageDate).WithMessage(ParishMessages.SpouseBirthAfterMarriage).When(input => input.BrideDateOfBirth is not null && input.MarriageDate is not null);
            RuleFor(input => input.MarriageDate).NotNull().WithMessage(ParishMessages.MarriageDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.MarriageDateInFuture);
            RuleFor(input => input.FirstWitnessName).NotEmpty().WithMessage(ParishMessages.FirstWitnessRequired).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.SacramentPersonNameTooLong);
            RuleFor(input => input.SecondWitnessName).NotEmpty().WithMessage(ParishMessages.SecondWitnessRequired).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.SacramentPersonNameTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for MatrimonyUpdateDTO (update): the add rules and the identifier.
    /// </summary>
    public class MatrimonyUpdateDTOValidator: AbstractValidator<MatrimonyUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public MatrimonyUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new MatrimonyDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.MatrimonyInvalid);
        }
    }
}
