namespace CatholicConnect.DPCommon.Application.Validators.ReligiousPerson
{
    /// <summary>
    /// FluentValidation validator for ReligiousPersonSacramentDTO: every sacrament value is optional; a date is not in the future and every text fits its column.
    /// </summary>
    public class ReligiousPersonSacramentDTOValidator: AbstractValidator<ReligiousPersonSacramentDTO>
    {
        /// <summary>
        /// Declares the sacrament rules.
        /// </summary>
        public ReligiousPersonSacramentDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.BaptismDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ReligiousPersonLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.SacramentDateInFuture).When(input => input.BaptismDate is not null);
            RuleFor(input => input.EucharistDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ReligiousPersonLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.SacramentDateInFuture).When(input => input.EucharistDate is not null);
            RuleFor(input => input.ReconciliationDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ReligiousPersonLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.SacramentDateInFuture).When(input => input.ReconciliationDate is not null);
            RuleFor(input => input.ConfirmationDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ReligiousPersonLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.SacramentDateInFuture).When(input => input.ConfirmationDate is not null);
            RuleFor(input => input.OrdinationDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ReligiousPersonLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.SacramentDateInFuture).When(input => input.OrdinationDate is not null);
            RuleFor(input => input.AnointingDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ReligiousPersonLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.SacramentDateInFuture).When(input => input.AnointingDate is not null);
            RuleFor(input => input.BaptismGodfather).MaximumLength(ReligiousPersonLimits.SacramentNameMaxLength).WithMessage(DPCommonMessages.SacramentNameTooLong);
            RuleFor(input => input.BaptismGodmother).MaximumLength(ReligiousPersonLimits.SacramentNameMaxLength).WithMessage(DPCommonMessages.SacramentNameTooLong);
            RuleFor(input => input.BaptismPastor).MaximumLength(ReligiousPersonLimits.SacramentNameMaxLength).WithMessage(DPCommonMessages.SacramentNameTooLong);
            RuleFor(input => input.EucharistPastor).MaximumLength(ReligiousPersonLimits.SacramentNameMaxLength).WithMessage(DPCommonMessages.SacramentNameTooLong);
            RuleFor(input => input.ConfirmationPastor).MaximumLength(ReligiousPersonLimits.SacramentNameMaxLength).WithMessage(DPCommonMessages.SacramentNameTooLong);
            RuleFor(input => input.OrdinationBishop).MaximumLength(ReligiousPersonLimits.SacramentNameMaxLength).WithMessage(DPCommonMessages.SacramentNameTooLong);
            RuleFor(input => input.OrdinationWitness1).MaximumLength(ReligiousPersonLimits.SacramentNameMaxLength).WithMessage(DPCommonMessages.SacramentNameTooLong);
            RuleFor(input => input.OrdinationWitness2).MaximumLength(ReligiousPersonLimits.SacramentNameMaxLength).WithMessage(DPCommonMessages.SacramentNameTooLong);
            RuleFor(input => input.AnointingPastor).MaximumLength(ReligiousPersonLimits.SacramentNameMaxLength).WithMessage(DPCommonMessages.SacramentNameTooLong);
            RuleFor(input => input.BaptismParish).MaximumLength(ReligiousPersonLimits.SacramentPlaceMaxLength).WithMessage(DPCommonMessages.SacramentPlaceTooLong);
            RuleFor(input => input.BaptismPlace).MaximumLength(ReligiousPersonLimits.SacramentPlaceMaxLength).WithMessage(DPCommonMessages.SacramentPlaceTooLong);
            RuleFor(input => input.EucharistParish).MaximumLength(ReligiousPersonLimits.SacramentPlaceMaxLength).WithMessage(DPCommonMessages.SacramentPlaceTooLong);
            RuleFor(input => input.EucharistPlace).MaximumLength(ReligiousPersonLimits.SacramentPlaceMaxLength).WithMessage(DPCommonMessages.SacramentPlaceTooLong);
            RuleFor(input => input.ConfirmationParish).MaximumLength(ReligiousPersonLimits.SacramentPlaceMaxLength).WithMessage(DPCommonMessages.SacramentPlaceTooLong);
            RuleFor(input => input.ConfirmationPlace).MaximumLength(ReligiousPersonLimits.SacramentPlaceMaxLength).WithMessage(DPCommonMessages.SacramentPlaceTooLong);
            RuleFor(input => input.OrdinationParish).MaximumLength(ReligiousPersonLimits.SacramentPlaceMaxLength).WithMessage(DPCommonMessages.SacramentPlaceTooLong);
            RuleFor(input => input.OrdinationPlace).MaximumLength(ReligiousPersonLimits.SacramentPlaceMaxLength).WithMessage(DPCommonMessages.SacramentPlaceTooLong);
            RuleFor(input => input.BurialPlace).MaximumLength(ReligiousPersonLimits.SacramentPlaceMaxLength).WithMessage(DPCommonMessages.SacramentPlaceTooLong);
            RuleFor(input => input.BurialRites).MaximumLength(ReligiousPersonLimits.SacramentPlaceMaxLength).WithMessage(DPCommonMessages.SacramentPlaceTooLong);
            RuleFor(input => input.AnointingPlace).MaximumLength(ReligiousPersonLimits.AnointingPlaceMaxLength).WithMessage(DPCommonMessages.AnointingPlaceTooLong);
            RuleFor(input => input.AnointingParish).MaximumLength(ReligiousPersonLimits.AnointingPlaceMaxLength).WithMessage(DPCommonMessages.AnointingPlaceTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for one ReligiousEducationDTO row: the level, a program above level 3, the institution, the year of passing and the notes.
    /// Whether the level and program exist and belong together is a business rule of the procedure (-11).
    /// </summary>
    public class ReligiousEducationDTOValidator: AbstractValidator<ReligiousEducationDTO>
    {
        /// <summary>
        /// Declares the rules of an education row.
        /// </summary>
        public ReligiousEducationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EducationLevelId).GreaterThan(0).WithMessage(DPCommonMessages.EducationLevelRequired);
            RuleFor(input => input.EducationProgramId).NotNull().WithMessage(DPCommonMessages.ProgramRequired).GreaterThan(0).WithMessage(DPCommonMessages.ProgramRequired).When(input => input.EducationLevelId > ReligiousPersonLimits.ProgramRequiredAboveLevel);
            RuleFor(input => input.EducationProgramId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.EducationLevelId <= ReligiousPersonLimits.ProgramRequiredAboveLevel && input.EducationProgramId is not null);
            RuleFor(input => input.Institution).NotEmpty().WithMessage(DPCommonMessages.InstitutionRequired).MaximumLength(ReligiousPersonLimits.InstitutionMaxLength).WithMessage(DPCommonMessages.InstitutionTooLong);
            RuleFor(input => input.YearOfPassing).GreaterThanOrEqualTo(ReligiousPersonLimits.EarliestYear).WithMessage(DPCommonMessages.YearOfPassingInvalid).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ReligiousPersonLimits.LatestUtcOffsetHours).Year).WithMessage(DPCommonMessages.YearOfPassingInvalid);
            RuleFor(input => input.Notes).MaximumLength(ReligiousPersonLimits.EducationNotesMaxLength).WithMessage(DPCommonMessages.EducationNotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for one ReligiousFormationDTO row: the stage, the institution, the head of the institution, both dates in order and not in the
    /// future, and the place. Whether the stage is offered to the person's type is a business rule of the procedure (-11).
    /// </summary>
    public class ReligiousFormationDTOValidator: AbstractValidator<ReligiousFormationDTO>
    {
        /// <summary>
        /// Declares the rules of a formation row.
        /// </summary>
        public ReligiousFormationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FormationStageId).GreaterThan(0).WithMessage(DPCommonMessages.FormationStageRequired);
            RuleFor(input => input.Institution).NotEmpty().WithMessage(DPCommonMessages.InstitutionRequired).MaximumLength(ReligiousPersonLimits.InstitutionMaxLength).WithMessage(DPCommonMessages.InstitutionTooLong);
            RuleFor(input => input.HeadOfInstitution).NotEmpty().WithMessage(DPCommonMessages.HeadOfInstitutionRequired).MaximumLength(ReligiousPersonLimits.HeadOfInstitutionMaxLength).WithMessage(DPCommonMessages.HeadOfInstitutionTooLong);
            RuleFor(input => input.DateFrom).NotNull().WithMessage(DPCommonMessages.FormationDatesRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ReligiousPersonLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.FormationDateInFuture);
            RuleFor(input => input.DateTo).NotNull().WithMessage(DPCommonMessages.FormationDatesRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ReligiousPersonLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.FormationDateInFuture).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(DPCommonMessages.FormationDateOrder).When(input => input.DateFrom is not null, ApplyConditionTo.CurrentValidator);
            RuleFor(input => input.Place).MaximumLength(ReligiousPersonLimits.FormationPlaceMaxLength).WithMessage(DPCommonMessages.FormationPlaceTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ReligiousPersonBaseDTO: the rules an add and an update share (the sacraments, the selects, the names, the date of birth, the
    /// designation, the consecrators, the mobile, fax and e-mail, the physical address and, when it differs, the mailing address, the notes, the sign-in e-mail
    /// and the password policy when one is typed, and both grids row by row). The parish of the type, the mission parish, the designation offered to religious
    /// people, the blood group of religious men and women, the states against the countries and whether the e-mails are free are business rules of the procedure.
    /// </summary>
    public class ReligiousPersonBaseDTOValidator: AbstractValidator<ReligiousPersonBaseDTO>
    {
        /// <summary>
        /// Declares the shared religious person rules.
        /// </summary>
        public ReligiousPersonBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ReligiousPersonSacramentDTOValidator());
            RuleFor(input => input.ParishId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.ParishId is not null);
            RuleFor(input => input.MissionParishId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.MissionParishId is not null);
            RuleFor(input => input.PrefixId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.PrefixId is not null);
            RuleFor(input => input.BloodGroupId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.BloodGroupId is not null);
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(DPCommonMessages.FirstNameRequired).MaximumLength(ReligiousPersonLimits.NameMaxLength).WithMessage(DPCommonMessages.PersonNameTooLong);
            RuleFor(input => input.MiddleName).MaximumLength(ReligiousPersonLimits.NameMaxLength).WithMessage(DPCommonMessages.PersonNameTooLong);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(DPCommonMessages.LastNameRequired).MaximumLength(ReligiousPersonLimits.NameMaxLength).WithMessage(DPCommonMessages.PersonNameTooLong);
            RuleFor(input => input.DateOfBirth).NotNull().WithMessage(DPCommonMessages.DateOfBirthRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ReligiousPersonLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.DateOfBirthInFuture);
            RuleFor(input => input.DesignationId).GreaterThan(0).WithMessage(DPCommonMessages.DesignationRequired);
            RuleFor(input => input.Consecrators).MaximumLength(ReligiousPersonLimits.ConsecratorsMaxLength).WithMessage(DPCommonMessages.ConsecratorsTooLong);
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(DPCommonMessages.MobileRequired).MaximumLength(ReligiousPersonLimits.PhoneMaxLength).WithMessage(DPCommonMessages.MobileInvalid).Matches(ReligiousPersonLimits.PhonePattern).WithMessage(DPCommonMessages.MobileInvalid).Must(phone => phone.Count(char.IsDigit) >= ReligiousPersonLimits.PhoneMinDigits).WithMessage(DPCommonMessages.MobileInvalid);
            RuleFor(input => input.Email).NotEmpty().WithMessage(DPCommonMessages.EmailRequired).MaximumLength(ReligiousPersonLimits.EmailMaxLength).WithMessage(DPCommonMessages.EmailInvalid).EmailAddress().WithMessage(DPCommonMessages.EmailInvalid);
            RuleFor(input => input.AddressLine1).NotEmpty().WithMessage(DPCommonMessages.Address1Required).MaximumLength(ReligiousPersonLimits.AddressMaxLength).WithMessage(DPCommonMessages.AddressTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(ReligiousPersonLimits.AddressMaxLength).WithMessage(DPCommonMessages.AddressTooLong);
            RuleFor(input => input.City).NotEmpty().WithMessage(DPCommonMessages.CityRequired).MaximumLength(ReligiousPersonLimits.CityMaxLength).WithMessage(DPCommonMessages.CityTooLong);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.StateId is not null);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(DPCommonMessages.CountryRequired);
            RuleFor(input => input.ZipCode).NotEmpty().WithMessage(DPCommonMessages.ZipRequired).MaximumLength(ReligiousPersonLimits.ZipMaxLength).WithMessage(DPCommonMessages.ZipTooLong);
            RuleFor(input => input.ZipCode).Matches(ReligiousPersonLimits.UnitedStatesZipPattern).WithMessage(DPCommonMessages.ZipInvalidUnitedStates).When(input => input.CountryId == ReligiousPersonLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.ZipCode));
            RuleFor(input => input.Fax).MaximumLength(ReligiousPersonLimits.PhoneMaxLength).WithMessage(DPCommonMessages.FaxInvalid).Matches(ReligiousPersonLimits.PhonePattern).WithMessage(DPCommonMessages.FaxInvalid).When(input => !string.IsNullOrEmpty(input.Fax));
            RuleFor(input => input.MailingAddressLine1).NotEmpty().WithMessage(DPCommonMessages.Address1Required).MaximumLength(ReligiousPersonLimits.AddressMaxLength).WithMessage(DPCommonMessages.AddressTooLong).When(input => !input.IsMailingSameAsPhysical);
            RuleFor(input => input.MailingAddressLine2).MaximumLength(ReligiousPersonLimits.AddressMaxLength).WithMessage(DPCommonMessages.AddressTooLong).When(input => !input.IsMailingSameAsPhysical);
            RuleFor(input => input.MailingCity).NotEmpty().WithMessage(DPCommonMessages.CityRequired).MaximumLength(ReligiousPersonLimits.CityMaxLength).WithMessage(DPCommonMessages.CityTooLong).When(input => !input.IsMailingSameAsPhysical);
            RuleFor(input => input.MailingStateId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => !input.IsMailingSameAsPhysical && input.MailingStateId is not null);
            RuleFor(input => input.MailingCountryId).NotNull().WithMessage(DPCommonMessages.CountryRequired).GreaterThan(0).WithMessage(DPCommonMessages.CountryRequired).When(input => !input.IsMailingSameAsPhysical);
            RuleFor(input => input.MailingZipCode).NotEmpty().WithMessage(DPCommonMessages.ZipRequired).MaximumLength(ReligiousPersonLimits.ZipMaxLength).WithMessage(DPCommonMessages.ZipTooLong).When(input => !input.IsMailingSameAsPhysical);
            RuleFor(input => input.MailingZipCode).Matches(ReligiousPersonLimits.UnitedStatesZipPattern).WithMessage(DPCommonMessages.ZipInvalidUnitedStates).When(input => !input.IsMailingSameAsPhysical && input.MailingCountryId == ReligiousPersonLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.MailingZipCode));
            RuleFor(input => input.MailingFax).MaximumLength(ReligiousPersonLimits.PhoneMaxLength).WithMessage(DPCommonMessages.FaxInvalid).Matches(ReligiousPersonLimits.PhonePattern).WithMessage(DPCommonMessages.FaxInvalid).When(input => !input.IsMailingSameAsPhysical && !string.IsNullOrEmpty(input.MailingFax));
            RuleFor(input => input.Notes).MaximumLength(ReligiousPersonLimits.NotesMaxLength).WithMessage(DPCommonMessages.NotesTooLong);
            RuleFor(input => input.LoginEmail).NotEmpty().WithMessage(DPCommonMessages.SignInDataRequired).When(input => input.HasPortalAccess);
            RuleFor(input => input.LoginEmail).MaximumLength(ReligiousPersonLimits.EmailMaxLength).WithMessage(DPCommonMessages.LoginEmailInvalid).EmailAddress().WithMessage(DPCommonMessages.LoginEmailInvalid).When(input => !string.IsNullOrEmpty(input.LoginEmail));
            RuleFor(input => input.Password).MinimumLength(ReligiousPersonLimits.PasswordMinLength).WithMessage(DPCommonMessages.PasswordInvalid).MaximumLength(ReligiousPersonLimits.PasswordMaxLength).WithMessage(DPCommonMessages.PasswordInvalid).Matches(ReligiousPersonLimits.PasswordPattern).WithMessage(DPCommonMessages.PasswordInvalid).When(input => !string.IsNullOrEmpty(input.Password));
            RuleFor(input => input.ConfirmPassword).Equal(input => input.Password).WithMessage(DPCommonMessages.ConfirmPasswordMismatch).When(input => !string.IsNullOrEmpty(input.Password));
            RuleFor(input => input.Educations).NotNull().WithMessage(DPCommonMessages.TooManyRows).Must(rows => rows.Count <= ReligiousPersonLimits.MaxGridRows).WithMessage(DPCommonMessages.TooManyRows);
            RuleForEach(input => input.Educations).SetValidator(new ReligiousEducationDTOValidator());
            RuleFor(input => input.Formations).NotNull().WithMessage(DPCommonMessages.TooManyRows).Must(rows => rows.Count <= ReligiousPersonLimits.MaxGridRows).WithMessage(DPCommonMessages.TooManyRows);
            RuleForEach(input => input.Formations).SetValidator(new ReligiousFormationDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for ReligiousPersonDTO (add): the shared rules and, with sign-in access, a required password (the person has no account yet).
    /// </summary>
    public class ReligiousPersonDTOValidator: AbstractValidator<ReligiousPersonDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public ReligiousPersonDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ReligiousPersonBaseDTOValidator());
            RuleFor(input => input.Password).NotEmpty().WithMessage(DPCommonMessages.SignInDataRequired).When(input => input.HasPortalAccess);
        }
    }

    /// <summary>
    /// FluentValidation validator for ReligiousPersonUpdateDTO (update): the shared rules and the identifier; an empty password keeps the current one (the
    /// procedure refuses sign-in access for a person who has no account yet and no password, -12).
    /// </summary>
    public class ReligiousPersonUpdateDTOValidator: AbstractValidator<ReligiousPersonUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public ReligiousPersonUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ReligiousPersonBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.PersonInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ReligiousPersonPhotoDTO (a photo upload): the person and one image, at most 1 MB, a PNG or JPEG by its signature and its
    /// extension.
    /// </summary>
    public class ReligiousPersonPhotoDTOValidator: AbstractValidator<ReligiousPersonPhotoDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public ReligiousPersonPhotoDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.PersonInvalid);
            RuleFor(input => input.Photo).NotNull().WithMessage(DPCommonMessages.PhotoRequired).Must(photo => photo is { Length: > 0 }).WithMessage(DPCommonMessages.PhotoRequired).Must(photo => photo is not null && photo.Length <= ReligiousPersonLimits.PhotoMaxBytes).WithMessage(DPCommonMessages.PhotoTooLarge).Must(photo =>
            {
                if (photo is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(photo.FileName);
                Span<byte> header = stackalloc byte[ReligiousPersonLimits.ImageSignatureLength];
                using var stream = photo.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(ReligiousPersonLimits.PngSignature) && string.Equals(extension, ReligiousPersonLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(ReligiousPersonLimits.JpegSignature) && (string.Equals(extension, ReligiousPersonLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ReligiousPersonLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(DPCommonMessages.PhotoInvalidType);
        }
    }
}
