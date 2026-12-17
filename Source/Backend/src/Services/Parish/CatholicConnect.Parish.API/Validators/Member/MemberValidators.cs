namespace CatholicConnect.Parish.API.Validators.Member
{
    /// <summary>
    /// FluentValidation validator for MemberBaseDTO: the rules a member add and update share (the family, the profile, the mobile with at least 10 digits,
    /// the lookups, no sign-in access under 18, the sign-in e-mail and password policy with access, the photo by signature and size, and the sacrament lengths and dates). Whether the
    /// family, the lookups, the code and the sign-in e-mail are valid and free are business rules of the procedure.
    /// </summary>
    public class MemberBaseDTOValidator: AbstractValidator<MemberBaseDTO>
    {
        /// <summary>
        /// Declares the shared member rules.
        /// </summary>
        public MemberBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FamilyId).GreaterThan(0).WithMessage(ParishMessages.FamilyInvalid);
            RuleFor(input => input.PrefixId).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid).When(input => input.PrefixId is not null);
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(ParishMessages.FirstNameRequired).MaximumLength(MemberLimits.NameMaxLength).WithMessage(ParishMessages.PersonNameTooLong);
            RuleFor(input => input.MiddleName).MaximumLength(MemberLimits.NameMaxLength).WithMessage(ParishMessages.PersonNameTooLong);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(ParishMessages.LastNameRequired).MaximumLength(MemberLimits.NameMaxLength).WithMessage(ParishMessages.PersonNameTooLong);
            RuleFor(input => input.DateOfBirth).NotNull().WithMessage(ParishMessages.DateOfBirthRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.DateOfBirthInFuture);
            RuleFor(input => input.Gender).NotNull().WithMessage(ParishMessages.GenderRequired).InclusiveBetween((byte)0, (byte)1).WithMessage(ParishMessages.GenderRequired);
            RuleFor(input => input.EthnicityId).GreaterThan(0).WithMessage(ParishMessages.EthnicityRequired);
            RuleFor(input => input.RelationshipTypeId).GreaterThan(0).WithMessage(ParishMessages.RelationshipRequired);
            RuleFor(input => input.Email).MaximumLength(MemberLimits.EmailMaxLength).WithMessage(ParishMessages.ParishEmailInvalid).EmailAddress().WithMessage(ParishMessages.ParishEmailInvalid).When(input => !string.IsNullOrEmpty(input.Email));
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(ParishMessages.MobileRequired).MaximumLength(MemberLimits.PhoneMaxLength).WithMessage(ParishMessages.MobileInvalid).Matches(ProfileLimits.PhonePattern).WithMessage(ParishMessages.MobileInvalid).Must(phone => phone.Count(char.IsDigit) >= ProfileLimits.PhoneMinDigits).WithMessage(ParishMessages.MobileInvalid);
            RuleFor(input => input.BloodGroupId).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid).When(input => input.BloodGroupId is not null);
            RuleFor(input => input.MaritalStatus).InclusiveBetween((byte)1, MemberLimits.MaritalStatusMax).WithMessage(ParishMessages.MaritalStatusInvalid).When(input => input.MaritalStatus is not null);
            RuleFor(input => input.StudyLevelId).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid).When(input => input.StudyLevelId is not null);
            RuleFor(input => input.ProgramId).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid).When(input => input.ProgramId is not null);
            RuleFor(input => input.OccupationId).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid).When(input => input.OccupationId is not null);
            RuleFor(input => input.AnnualIncome).InclusiveBetween(0, MemberLimits.AnnualIncomeMax).WithMessage(ParishMessages.AnnualIncomeInvalid).When(input => input.AnnualIncome is not null);
            RuleFor(input => input.HasPortalAccess).Must((input, _) => input.DateOfBirth is null || input.DateOfBirth <= DateTime.UtcNow.Date.AddYears(-MemberLimits.SignInMinimumAge)).WithMessage(ParishMessages.SignInUnderAge).When(input => input.HasPortalAccess);
            RuleFor(input => input.LoginEmail).NotEmpty().WithMessage(ParishMessages.SignInDataRequired).MaximumLength(MemberLimits.EmailMaxLength).WithMessage(ParishMessages.LoginEmailInvalid).EmailAddress().WithMessage(ParishMessages.LoginEmailInvalid).When(input => input.HasPortalAccess);
            RuleFor(input => input.Password).MinimumLength(MemberLimits.PasswordMinLength).WithMessage(ParishMessages.PasswordInvalid).MaximumLength(MemberLimits.PasswordMaxLength).WithMessage(ParishMessages.PasswordInvalid).Matches(MemberLimits.PasswordPattern).WithMessage(ParishMessages.PasswordInvalid).When(input => !string.IsNullOrEmpty(input.Password));
            RuleFor(input => input.ConfirmPassword).Equal(input => input.Password).WithMessage(ParishMessages.ConfirmPasswordMismatch).When(input => !string.IsNullOrEmpty(input.Password));
            RuleFor(input => input.Photo).Must(photo => photo is not null && photo.Length <= MemberLimits.PhotoMaxBytes).WithMessage(ParishMessages.PhotoTooLarge).Must(photo =>
            {
                if (photo is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(photo.FileName);
                Span<byte> header = stackalloc byte[ParishSettingLimits.ImageSignatureLength];
                using var stream = photo.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(ParishSettingLimits.PngSignature) && string.Equals(extension, ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(ParishSettingLimits.JpegSignature) && (string.Equals(extension, ParishSettingLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ParishSettingLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(ParishMessages.PhotoInvalidType).When(input => input.Photo is not null);
            RuleFor(input => input.BaptismDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.SacramentDateInFuture);
            RuleFor(input => input.EucharistDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.SacramentDateInFuture);
            RuleFor(input => input.ConfirmationDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.SacramentDateInFuture);
            RuleFor(input => input.MatrimonyDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.SacramentDateInFuture);
            RuleFor(input => input.AnointingDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.SacramentDateInFuture);
            RuleFor(input => input.BaptismGodfather).MaximumLength(MemberLimits.SacramentNameMaxLength).WithMessage(ParishMessages.SacramentNameTooLong);
            RuleFor(input => input.BaptismGodmother).MaximumLength(MemberLimits.SacramentNameMaxLength).WithMessage(ParishMessages.SacramentNameTooLong);
            RuleFor(input => input.BaptismPastor).MaximumLength(MemberLimits.SacramentNameMaxLength).WithMessage(ParishMessages.SacramentNameTooLong);
            RuleFor(input => input.EucharistPastor).MaximumLength(MemberLimits.SacramentNameMaxLength).WithMessage(ParishMessages.SacramentNameTooLong);
            RuleFor(input => input.ConfirmationPastor).MaximumLength(MemberLimits.SacramentNameMaxLength).WithMessage(ParishMessages.SacramentNameTooLong);
            RuleFor(input => input.MatrimonyPastor).MaximumLength(MemberLimits.SacramentNameMaxLength).WithMessage(ParishMessages.SacramentNameTooLong);
            RuleFor(input => input.AnointingPastor).MaximumLength(MemberLimits.SacramentNameMaxLength).WithMessage(ParishMessages.SacramentNameTooLong);
            RuleFor(input => input.BaptismParish).MaximumLength(MemberLimits.SacramentPlaceMaxLength).WithMessage(ParishMessages.SacramentPlaceTooLong);
            RuleFor(input => input.BaptismPlace).MaximumLength(MemberLimits.SacramentPlaceMaxLength).WithMessage(ParishMessages.SacramentPlaceTooLong);
            RuleFor(input => input.EucharistParish).MaximumLength(MemberLimits.SacramentPlaceMaxLength).WithMessage(ParishMessages.SacramentPlaceTooLong);
            RuleFor(input => input.EucharistPlace).MaximumLength(MemberLimits.SacramentPlaceMaxLength).WithMessage(ParishMessages.SacramentPlaceTooLong);
            RuleFor(input => input.ConfirmationParish).MaximumLength(MemberLimits.SacramentPlaceMaxLength).WithMessage(ParishMessages.SacramentPlaceTooLong);
            RuleFor(input => input.ConfirmationPlace).MaximumLength(MemberLimits.SacramentPlaceMaxLength).WithMessage(ParishMessages.SacramentPlaceTooLong);
            RuleFor(input => input.ConfirmationSponsor).MaximumLength(MemberLimits.SacramentPlaceMaxLength).WithMessage(ParishMessages.SacramentPlaceTooLong);
            RuleFor(input => input.MatrimonyHusband).MaximumLength(MemberLimits.SacramentPlaceMaxLength).WithMessage(ParishMessages.SacramentPlaceTooLong);
            RuleFor(input => input.MatrimonyWife).MaximumLength(MemberLimits.SacramentPlaceMaxLength).WithMessage(ParishMessages.SacramentPlaceTooLong);
            RuleFor(input => input.MatrimonyParish).MaximumLength(MemberLimits.SacramentPlaceMaxLength).WithMessage(ParishMessages.SacramentPlaceTooLong);
            RuleFor(input => input.MatrimonyPlace).MaximumLength(MemberLimits.SacramentPlaceMaxLength).WithMessage(ParishMessages.SacramentPlaceTooLong);
            RuleFor(input => input.BurialPlace).MaximumLength(MemberLimits.SacramentPlaceMaxLength).WithMessage(ParishMessages.SacramentPlaceTooLong);
            RuleFor(input => input.BurialRites).MaximumLength(MemberLimits.SacramentPlaceMaxLength).WithMessage(ParishMessages.SacramentPlaceTooLong);
            RuleFor(input => input.AnointingPlace).MaximumLength(MemberLimits.AnointingPlaceMaxLength).WithMessage(ParishMessages.AnointingPlaceTooLong);
            RuleFor(input => input.AnointingParish).MaximumLength(MemberLimits.AnointingPlaceMaxLength).WithMessage(ParishMessages.AnointingPlaceTooLong);
            RuleFor(input => input.MatrimonyWitness1).MaximumLength(MemberLimits.WitnessMaxLength).WithMessage(ParishMessages.WitnessTooLong);
            RuleFor(input => input.MatrimonyWitness2).MaximumLength(MemberLimits.WitnessMaxLength).WithMessage(ParishMessages.WitnessTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for MemberDTO (add): the shared member rules, the code length and, with sign-in access, a required password (a new member
    /// has no account to keep).
    /// </summary>
    public class MemberDTOValidator: AbstractValidator<MemberDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public MemberDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new MemberBaseDTOValidator());
            RuleFor(input => input.Code).MaximumLength(MemberLimits.CodeMaxLength).WithMessage(ParishMessages.MemberCodeTooLong);
            RuleFor(input => input.Password).NotEmpty().WithMessage(ParishMessages.SignInDataRequired).When(input => input.HasPortalAccess);
        }
    }

    /// <summary>
    /// FluentValidation validator for MemberUpdateDTO (update): the shared member rules and the identifier; an empty password keeps the current one (the
    /// procedure requires one only for a member without an account).
    /// </summary>
    public class MemberUpdateDTOValidator: AbstractValidator<MemberUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public MemberUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new MemberBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.MemberInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MemberQueryDTO: the shared paging, search and sort rules.
    /// </summary>
    public class MemberQueryDTOValidator: AbstractValidator<MemberQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public MemberQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }
}
