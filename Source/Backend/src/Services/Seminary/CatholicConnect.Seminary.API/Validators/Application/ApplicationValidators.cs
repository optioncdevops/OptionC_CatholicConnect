namespace CatholicConnect.Seminary.API.Validators.Application
{
    /// <summary>
    /// FluentValidation rules shared by the Add Paper Application form and the duplicate check: the names, a date of birth in the past and an applicant of at least 12, and an e-mail when
    /// one is given.
    /// </summary>
    public class ApplicantIdentityDTOValidator: AbstractValidator<ApplicantIdentityDTO>
    {
        /// <summary>
        /// Declares the rules of the identity fields.
        /// </summary>
        public ApplicantIdentityDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FirstName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(SeminaryMessages.FirstNameRequired).MaximumLength(AdmissionLimits.NameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.LastName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(SeminaryMessages.LastNameRequired).MaximumLength(AdmissionLimits.NameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.DateOfBirth).Must(date => date != default && date <= DateTime.UtcNow).WithMessage(SeminaryMessages.DateOfBirthRequired).Must(date => CommonMethods.CalculateAge(ConversionHelper.ToDateOnly(date)) >= AdmissionLimits.MinimumAge).WithMessage(SeminaryMessages.ApplicantTooYoung);
            RuleFor(input => input.Email).EmailAddress().WithMessage(SeminaryMessages.EmailInvalid).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(SeminaryMessages.EmailTooLong).When(input => !string.IsNullOrWhiteSpace(input.Email));
        }
    }

    /// <summary>
    /// FluentValidation validator for ApplicationDTO (Add Paper Application, URD 7.3): the identity, the contact and address lengths, the sponsor, the path, the start year, a reason for a
    /// later starting stage, the education rows and, for an applicant under 18, a parent or guardian with an e-mail or a phone.
    /// </summary>
    public class ApplicationDTOValidator: AbstractValidator<ApplicationDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public ApplicationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ApplicantIdentityDTOValidator());
            RuleFor(input => input.MiddleName).MaximumLength(AdmissionLimits.NameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.Mobile).MaximumLength(SetupLimits.PhoneMaxLength).WithMessage(SeminaryMessages.FieldTooLong).Matches(SetupLimits.PhonePattern).WithMessage(SeminaryMessages.PhoneInvalid).When(input => !string.IsNullOrEmpty(input.Mobile));
            RuleFor(input => input.AddressLine).MaximumLength(AdmissionLimits.AddressMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.HomeParish).MaximumLength(AdmissionLimits.AddressMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.City).MaximumLength(AdmissionLimits.CityMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(SeminaryMessages.CountryRequired);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(SeminaryMessages.StateRequired);
            RuleFor(input => input.ZipCode).Must(zip => !string.IsNullOrWhiteSpace(zip)).WithMessage(SeminaryMessages.ZipCodeRequired).MaximumLength(AdmissionLimits.ZipCodeMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.ZipCode).Matches(SetupLimits.UnitedStatesZipPattern).WithMessage(SeminaryMessages.ZipInvalidUnitedStates).When(input => input.CountryId == SetupLimits.UnitedStatesCountryId && !string.IsNullOrWhiteSpace(input.ZipCode));
            RuleFor(input => input.SponsorType).Must(type => type is AdmissionLimits.SponsorDiocese or AdmissionLimits.SponsorCongregation).WithMessage(SeminaryMessages.SponsorRequired);
            RuleFor(input => input.SponsorId).GreaterThan(0).WithMessage(SeminaryMessages.SponsorRequired);
            RuleFor(input => input.SponsorContact).MaximumLength(AdmissionLimits.ContactMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.Path).InclusiveBetween((byte)AdmissionLimits.PathMinor, (byte)AdmissionLimits.PathLast).WithMessage(SeminaryMessages.PathRequired);
            RuleFor(input => input.StartYear).Matches(SetupLimits.AcademicYearPattern).WithMessage(SeminaryMessages.StartYearInvalid);
            RuleFor(input => input.StageId).InclusiveBetween((byte)SetupLimits.StageFirstPpf, (byte)SetupLimits.StageMinorPathway).WithMessage(SeminaryMessages.StageInvalid).When(input => input.StageId.HasValue);
            RuleFor(input => input.StartStageReason).Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage(SeminaryMessages.StartStageReasonRequired).When(input => input.Path != AdmissionLimits.PathMinor && input.StageId is > SetupLimits.StageFirstPpf and <= SetupLimits.StageLastPpf);
            RuleFor(input => input.StartStageReason).MaximumLength(AdmissionLimits.ReasonMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.PriorFormation).MaximumLength(AdmissionLimits.LongTextMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.Education).Must(rows => rows.Count <= AdmissionLimits.EducationMaxRows).WithMessage(SeminaryMessages.EducationInvalid);
            RuleForEach(input => input.Education).Must(row => !string.IsNullOrWhiteSpace(row.School) && row.School.Length <= AdmissionLimits.EducationTextMaxLength && (row.Program?.Length ?? 0) <= AdmissionLimits.EducationTextMaxLength && (row.Years?.Length ?? 0) <= AdmissionLimits.EducationTextMaxLength).WithMessage(SeminaryMessages.EducationInvalid);
            RuleFor(input => input.GuardianName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(SeminaryMessages.GuardianRequired).When(input => input.DateOfBirth != default && CommonMethods.CalculateAge(ConversionHelper.ToDateOnly(input.DateOfBirth)) < AdmissionLimits.AdultAge);
            RuleFor(input => input).Must(input => !string.IsNullOrWhiteSpace(input.GuardianEmail) || !string.IsNullOrWhiteSpace(input.GuardianPhone)).WithName(nameof(ApplicationDTO.GuardianEmail)).WithMessage(SeminaryMessages.GuardianRequired).When(input => input.DateOfBirth != default && CommonMethods.CalculateAge(ConversionHelper.ToDateOnly(input.DateOfBirth)) < AdmissionLimits.AdultAge);
            RuleFor(input => input.GuardianName).MaximumLength(AdmissionLimits.ContactMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.GuardianEmail).EmailAddress().WithMessage(SeminaryMessages.EmailInvalid).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(SeminaryMessages.EmailTooLong).When(input => !string.IsNullOrWhiteSpace(input.GuardianEmail));
            RuleFor(input => input.GuardianPhone).MaximumLength(SetupLimits.PhoneMaxLength).WithMessage(SeminaryMessages.FieldTooLong).Matches(SetupLimits.PhonePattern).WithMessage(SeminaryMessages.PhoneInvalid).When(input => !string.IsNullOrEmpty(input.GuardianPhone));
            RuleFor(input => input.ParishCity).MaximumLength(AdmissionLimits.CityMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.ParishPastor).MaximumLength(AdmissionLimits.ContactMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.ParishPhone).MaximumLength(SetupLimits.PhoneMaxLength).WithMessage(SeminaryMessages.FieldTooLong).Matches(SetupLimits.PhonePattern).WithMessage(SeminaryMessages.PhoneInvalid).When(input => !string.IsNullOrEmpty(input.ParishPhone));
            RuleFor(input => input.FatherName).MaximumLength(AdmissionLimits.ContactMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.FatherOccupation).MaximumLength(AdmissionLimits.OccupationMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.FatherPhone).MaximumLength(SetupLimits.PhoneMaxLength).WithMessage(SeminaryMessages.FieldTooLong).Matches(SetupLimits.PhonePattern).WithMessage(SeminaryMessages.PhoneInvalid).When(input => !string.IsNullOrEmpty(input.FatherPhone));
            RuleFor(input => input.FatherEmail).EmailAddress().WithMessage(SeminaryMessages.EmailInvalid).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(SeminaryMessages.EmailTooLong).When(input => !string.IsNullOrWhiteSpace(input.FatherEmail));
            RuleFor(input => input.MotherName).MaximumLength(AdmissionLimits.ContactMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.MotherOccupation).MaximumLength(AdmissionLimits.OccupationMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.MotherPhone).MaximumLength(SetupLimits.PhoneMaxLength).WithMessage(SeminaryMessages.FieldTooLong).Matches(SetupLimits.PhonePattern).WithMessage(SeminaryMessages.PhoneInvalid).When(input => !string.IsNullOrEmpty(input.MotherPhone));
            RuleFor(input => input.MotherEmail).EmailAddress().WithMessage(SeminaryMessages.EmailInvalid).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(SeminaryMessages.EmailTooLong).When(input => !string.IsNullOrWhiteSpace(input.MotherEmail));
            RuleFor(input => input.OriginCountryId).Must(country => country is > 0).WithMessage(SeminaryMessages.OriginCountryRequired).When(input => input.IsUsCitizen == false);
            RuleFor(input => input.Ethnicity).MaximumLength(AdmissionLimits.OccupationMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ApplicationUpdateDTO (Edit Application): every rule of the Add Paper Application form and the application being changed.
    /// </summary>
    public class ApplicationUpdateDTOValidator: AbstractValidator<ApplicationUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public ApplicationUpdateDTOValidator()
        {
            Include(new ApplicationDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.ApplicationRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for ApplicationQueryDTO (the Admissions list): the paging, search and sort of PagedQueryDTO (ReceivedOn, Applicant, Status) and a status filter of 1 to 5.
    /// </summary>
    public class ApplicationQueryDTOValidator: AbstractValidator<ApplicationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ApplicationQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.Status).InclusiveBetween((byte)AdmissionLimits.StatusFirst, (byte)AdmissionLimits.StatusLast).WithMessage(SeminaryMessages.StatusInvalid).When(query => query.Status.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for DuplicateQueryDTO (the duplicate check): the identity fields.
    /// </summary>
    public class DuplicateQueryDTOValidator: AbstractValidator<DuplicateQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the duplicate check.
        /// </summary>
        public DuplicateQueryDTOValidator()
        {
            Include(new ApplicantIdentityDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for ChecklistItemDTO: a row is named, the status is Missing, Received or Waived, a waiver has a note, and the note fits its column.
    /// </summary>
    public class ChecklistItemDTOValidator: AbstractValidator<ChecklistItemDTO>
    {
        /// <summary>
        /// Declares the rules of a checklist change.
        /// </summary>
        public ChecklistItemDTOValidator()
        {
            RuleFor(input => input.ItemId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.Status).InclusiveBetween((byte)AdmissionLimits.ItemMissing, (byte)AdmissionLimits.ItemWaived).WithMessage(SeminaryMessages.ChecklistStatusInvalid);
            RuleFor(input => input.Note).Must(note => !string.IsNullOrWhiteSpace(note)).WithMessage(SeminaryMessages.WaiverNoteRequired).When(input => input.Status == AdmissionLimits.ItemWaived);
            RuleFor(input => input.Note).MaximumLength(AdmissionLimits.ReasonMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ApplicationDocumentDTO (attach a paper): a row is named and a file of at most 10 MB with a name that fits its column is sent. The type is checked by the
    /// service from the file's first bytes.
    /// </summary>
    public class ApplicationDocumentDTOValidator: AbstractValidator<ApplicationDocumentDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public ApplicationDocumentDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ItemId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(SeminaryMessages.FileRequired).Must(file => file!.Length <= AdmissionLimits.FileMaxBytes).WithMessage(SeminaryMessages.FileTooLarge).Must(file => Path.GetFileName(file!.FileName).Length <= AdmissionLimits.FileNameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for AcceptApplicationDTO: an application, a start date, a stage of 1 to 5 and, when given, a year level and a Formator.
    /// </summary>
    public class AcceptApplicationDTOValidator: AbstractValidator<AcceptApplicationDTO>
    {
        /// <summary>
        /// Declares the rules of Accept.
        /// </summary>
        public AcceptApplicationDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.StartDate).NotEqual(default(DateTime)).WithMessage(SeminaryMessages.StartDateRequired);
            RuleFor(input => input.StageId).InclusiveBetween((byte)SetupLimits.StageFirstPpf, (byte)SetupLimits.StageMinorPathway).WithMessage(SeminaryMessages.StageInvalid);
            RuleFor(input => input.YearLevelId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired).When(input => input.YearLevelId.HasValue);
            RuleFor(input => input.FormatorStaffId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired).When(input => input.FormatorStaffId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for ReturnApplicationDTO: an application and a reason that fits its column.
    /// </summary>
    public class ReturnApplicationDTOValidator: AbstractValidator<ReturnApplicationDTO>
    {
        /// <summary>
        /// Declares the rules of Return.
        /// </summary>
        public ReturnApplicationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.Reason).Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage(SeminaryMessages.ReasonRequired).MaximumLength(AdmissionLimits.LongTextMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }
}
