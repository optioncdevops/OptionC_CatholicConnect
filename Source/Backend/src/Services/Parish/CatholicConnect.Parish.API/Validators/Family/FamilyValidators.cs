namespace CatholicConnect.Parish.API.Validators.Family
{
    /// <summary>
    /// FluentValidation validator for IPhysicalAddressDTO: the physical address rules of the family form, the public family registration and the public member
    /// registration (the first line, the city, the zip code and the country required, the column sizes of FamilyLimits, a positive state when given, the United
    /// States zip format for country 1). Whether a state belongs to the country and is required is a business rule of the procedures.
    /// </summary>
    public class PhysicalAddressDTOValidator: AbstractValidator<IPhysicalAddressDTO>
    {
        /// <summary>
        /// Declares the physical address rules.
        /// </summary>
        public PhysicalAddressDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.AddressLine1).NotEmpty().WithMessage(ParishMessages.Address1Required).MaximumLength(FamilyLimits.AddressMaxLength).WithMessage(ParishMessages.ParishAddressTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(FamilyLimits.AddressMaxLength).WithMessage(ParishMessages.ParishAddressTooLong);
            RuleFor(input => input.City).NotEmpty().WithMessage(ParishMessages.CityRequired).MaximumLength(FamilyLimits.CityMaxLength).WithMessage(ParishMessages.ParishCityTooLong);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(ParishMessages.StateInvalidValue).When(input => input.StateId is not null);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(ParishMessages.CountryRequired);
            RuleFor(input => input.ZipCode).NotEmpty().WithMessage(ParishMessages.ZipRequired).MaximumLength(FamilyLimits.ZipMaxLength).WithMessage(ParishMessages.ParishZipTooLong);
            RuleFor(input => input.ZipCode).Matches(ProfileLimits.UnitedStatesZipPattern).WithMessage(ParishMessages.ZipInvalidUnitedStates).When(input => input.CountryId == ProfileLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.ZipCode));
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyContactDTO: the contact rules of the family form and the public family registration (the name, then the rules of
    /// FamilyAddressDTOValidator).
    /// </summary>
    public class FamilyContactDTOValidator: AbstractValidator<FamilyContactDTO>
    {
        /// <summary>
        /// Declares the contact rules of a family.
        /// </summary>
        public FamilyContactDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.FamilyNameRequired).MaximumLength(FamilyLimits.NameMaxLength).WithMessage(ParishMessages.FamilyNameTooLong);
            Include(new FamilyAddressDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyAddressDTO: the home phone with at least 10 digits, the e-mail, the physical address of PhysicalAddressDTOValidator
    /// and the mailing address when it differs (the United States zip format for country 1). Whether a state belongs to the country and is required, and
    /// whether the e-mail is free, are business rules of the procedures.
    /// </summary>
    public class FamilyAddressDTOValidator: AbstractValidator<FamilyAddressDTO>
    {
        /// <summary>
        /// Declares the reachable-column rules of a family.
        /// </summary>
        public FamilyAddressDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.HomePhone).NotEmpty().WithMessage(ParishMessages.HomePhoneRequired).MaximumLength(FamilyLimits.PhoneMaxLength).WithMessage(ParishMessages.HomePhoneInvalid).Matches(ProfileLimits.PhonePattern).WithMessage(ParishMessages.HomePhoneInvalid).Must(phone => phone.Count(char.IsDigit) >= ProfileLimits.PhoneMinDigits).WithMessage(ParishMessages.HomePhoneInvalid);
            RuleFor(input => input.Email).NotEmpty().WithMessage(ParishMessages.ParishEmailRequired).MaximumLength(FamilyLimits.EmailMaxLength).WithMessage(ParishMessages.ParishEmailInvalid).EmailAddress().WithMessage(ParishMessages.ParishEmailInvalid);
            Include(new PhysicalAddressDTOValidator());
            RuleFor(input => input.MailingAddressLine1).NotEmpty().WithMessage(ParishMessages.Address1Required).MaximumLength(FamilyLimits.AddressMaxLength).WithMessage(ParishMessages.ParishAddressTooLong).When(input => !input.IsMailingSameAsPhysical);
            RuleFor(input => input.MailingAddressLine2).MaximumLength(FamilyLimits.AddressMaxLength).WithMessage(ParishMessages.ParishAddressTooLong).When(input => !input.IsMailingSameAsPhysical);
            RuleFor(input => input.MailingCity).NotEmpty().WithMessage(ParishMessages.CityRequired).MaximumLength(FamilyLimits.CityMaxLength).WithMessage(ParishMessages.ParishCityTooLong).When(input => !input.IsMailingSameAsPhysical);
            RuleFor(input => input.MailingStateId).GreaterThan(0).WithMessage(ParishMessages.StateInvalidValue).When(input => !input.IsMailingSameAsPhysical && input.MailingStateId is not null);
            RuleFor(input => input.MailingCountryId).NotNull().WithMessage(ParishMessages.CountryRequired).GreaterThan(0).WithMessage(ParishMessages.CountryRequired).When(input => !input.IsMailingSameAsPhysical);
            RuleFor(input => input.MailingZipCode).NotEmpty().WithMessage(ParishMessages.ZipRequired).MaximumLength(FamilyLimits.ZipMaxLength).WithMessage(ParishMessages.ParishZipTooLong).When(input => !input.IsMailingSameAsPhysical);
            RuleFor(input => input.MailingZipCode).Matches(ProfileLimits.UnitedStatesZipPattern).WithMessage(ParishMessages.ZipInvalidUnitedStates).When(input => !input.IsMailingSameAsPhysical && input.MailingCountryId == ProfileLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.MailingZipCode));
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyBaseDTO: the rules a family add and update share (the contact rules and the mission parish).
    /// Whether the mission parish belongs to the parish is a business rule of the procedure.
    /// </summary>
    public class FamilyBaseDTOValidator: AbstractValidator<FamilyBaseDTO>
    {
        /// <summary>
        /// Declares the shared family rules.
        /// </summary>
        public FamilyBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new FamilyContactDTOValidator());
            RuleFor(input => input.MissionParishId).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid).When(input => input.MissionParishId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyMemberProfileDTO: the profile rules of the Add Member dialog, shared by the family form and the public registration.
    /// </summary>
    public class FamilyMemberProfileDTOValidator: AbstractValidator<FamilyMemberProfileDTO>
    {
        /// <summary>
        /// Declares the profile rules of one person.
        /// </summary>
        public FamilyMemberProfileDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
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
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyMemberDTO (one member of a new family): the profile rules and, with sign-in access, the sign-in e-mail and the password
    /// policy. Whether the codes and e-mails are free is a business rule of the procedure.
    /// </summary>
    public class FamilyMemberDTOValidator: AbstractValidator<FamilyMemberDTO>
    {
        /// <summary>
        /// Declares the rules of one member row.
        /// </summary>
        public FamilyMemberDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new FamilyMemberProfileDTOValidator());
            RuleFor(input => input.Code).MaximumLength(MemberLimits.CodeMaxLength).WithMessage(ParishMessages.MemberCodeTooLong);
            RuleFor(input => input.HasPortalAccess).Must((input, _) => input.DateOfBirth is null || input.DateOfBirth <= DateTime.UtcNow.Date.AddYears(-MemberLimits.SignInMinimumAge)).WithMessage(ParishMessages.SignInUnderAge).When(input => input.HasPortalAccess);
            RuleFor(input => input.LoginEmail).NotEmpty().WithMessage(ParishMessages.SignInDataRequired).MaximumLength(MemberLimits.EmailMaxLength).WithMessage(ParishMessages.LoginEmailInvalid).EmailAddress().WithMessage(ParishMessages.LoginEmailInvalid).When(input => input.HasPortalAccess);
            RuleFor(input => input.Password).NotEmpty().WithMessage(ParishMessages.SignInDataRequired).MinimumLength(MemberLimits.PasswordMinLength).WithMessage(ParishMessages.PasswordInvalid).MaximumLength(MemberLimits.PasswordMaxLength).WithMessage(ParishMessages.PasswordInvalid).Matches(MemberLimits.PasswordPattern).WithMessage(ParishMessages.PasswordInvalid).When(input => input.HasPortalAccess);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyDTO (the add form): the shared family rules, the code length, at least one and at most fifty members, each valid,
    /// at most one head, no sign-in e-mail twice in the request, and a household chosen exactly when Create As Household is not ticked (script 885).
    /// </summary>
    public class FamilyDTOValidator: AbstractValidator<FamilyDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public FamilyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new FamilyBaseDTOValidator());
            RuleFor(input => input.Code).MaximumLength(FamilyLimits.CodeMaxLength).WithMessage(ParishMessages.FamilyCodeTooLong);
            RuleFor(input => input.Members).NotEmpty().WithMessage(ParishMessages.NoMember).Must(members => members.Count <= FamilyLimits.NewFamilyMaxMembers).WithMessage(ParishMessages.TooManyMembers).Must(members => members.Count(member => member.IsHead) <= 1).WithMessage(ParishMessages.OneHeadOnly).Must(members => members.Where(member => member.HasPortalAccess).GroupBy(member => member.LoginEmail, StringComparer.OrdinalIgnoreCase).All(group => group.Count() == 1)).WithMessage(ParishMessages.LoginEmailExists);
            RuleForEach(input => input.Members).SetValidator(new FamilyMemberDTOValidator());
            RuleFor(input => input.HouseholdId).NotNull().WithMessage(ParishMessages.FamilyHouseholdRequired).GreaterThan(0).WithMessage(ParishMessages.HouseholdInvalid).When(input => !input.CreateAsHousehold);
            RuleFor(input => input.HouseholdId).Null().WithMessage(ParishMessages.FamilyHouseholdNotExpected).When(input => input.CreateAsHousehold);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyUpdateDTO (the edit form): the shared family rules and the identifier. The head is not part of the form any more
    /// (FamilyHeadChangeDTOValidator, phase 16 step A).
    /// </summary>
    public class FamilyUpdateDTOValidator: AbstractValidator<FamilyUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public FamilyUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new FamilyBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.FamilyInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyQueryDTO: the shared paging, search and sort rules.
    /// </summary>
    public class FamilyQueryDTOValidator: AbstractValidator<FamilyQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public FamilyQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyHouseholdQueryDTO: the shared paging and search rules of the Household select of the Add Family form.
    /// </summary>
    public class FamilyHouseholdQueryDTOValidator: AbstractValidator<FamilyHouseholdQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the household query.
        /// </summary>
        public FamilyHouseholdQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyBulkUpdateDTO (the bulk edit): at least one and at most five hundred families, and at least one field to change;
    /// the filled fields follow the family rules.
    /// </summary>
    public class FamilyBulkUpdateDTOValidator: AbstractValidator<FamilyBulkUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the bulk edit.
        /// </summary>
        public FamilyBulkUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FamilyIds).NotEmpty().WithMessage(ParishMessages.BulkNoFamily).Must(ids => ids.Count <= FamilyLimits.BulkMaxFamilies).WithMessage(ParishMessages.BulkTooManyFamilies).Must(ids => ids.All(id => id > 0)).WithMessage(ParishMessages.ParishSelectionInvalid);
            RuleFor(input => input).Must(HasAField).WithMessage(ParishMessages.BulkNoField).OverridePropertyName(nameof(FamilyBulkUpdateDTO.FamilyIds));
            RuleFor(input => input.HomePhone).MaximumLength(FamilyLimits.PhoneMaxLength).WithMessage(ParishMessages.HomePhoneInvalid).Matches(ProfileLimits.PhonePattern).WithMessage(ParishMessages.HomePhoneInvalid).Must(phone => phone is not null && phone.Count(char.IsDigit) >= ProfileLimits.PhoneMinDigits).WithMessage(ParishMessages.HomePhoneInvalid).When(input => !string.IsNullOrEmpty(input.HomePhone));
            RuleFor(input => input.MissionParishId).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid).When(input => input.MissionParishId is not null);
            RuleFor(input => input.MailingCity).MaximumLength(FamilyLimits.CityMaxLength).WithMessage(ParishMessages.ParishCityTooLong);
            RuleFor(input => input.MailingStateId).GreaterThan(0).WithMessage(ParishMessages.StateInvalidValue).When(input => input.MailingStateId is not null);
            RuleFor(input => input.MailingZipCode).MaximumLength(FamilyLimits.ZipMaxLength).WithMessage(ParishMessages.ParishZipTooLong);
            RuleFor(input => input.MailingCountryId).GreaterThan(0).WithMessage(ParishMessages.CountryRequired).When(input => input.MailingCountryId is not null);
        }

        /// <summary>
        /// Says whether at least one field of the bulk edit is filled.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>True when a field is filled.</returns>
        public static bool HasAField(FamilyBulkUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return !string.IsNullOrEmpty(input.HomePhone) || input.MissionParishId is not null || input.IsActive is not null || !string.IsNullOrEmpty(input.MailingCity)
                   || input.MailingStateId is not null || !string.IsNullOrEmpty(input.MailingZipCode) || input.MailingCountryId is not null || input.CopyPhysicalToMailing;
        }
    }
}
