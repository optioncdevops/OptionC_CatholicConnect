namespace CatholicConnect.Seminary.API.Validators.Internship
{
    /// <summary>
    /// FluentValidation validator for SiteQueryDTO (the sites list): the paging, search and sort of PagedQueryDTO (Name, Type).
    /// </summary>
    public class SiteQueryDTOValidator: AbstractValidator<SiteQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public SiteQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for PlacementQueryDTO (the placements list): the paging, search and sort of PagedQueryDTO (StartDate, Seminarian, Site, Status), a status of 1 to 5 and a
    /// positive seminarian.
    /// </summary>
    public class PlacementQueryDTOValidator: AbstractValidator<PlacementQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public PlacementQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.Status).InclusiveBetween((byte)InternshipLimits.StatusFirst, (byte)InternshipLimits.StatusLast).WithMessage(SeminaryMessages.StatusInvalid).When(query => query.Status.HasValue);
            RuleFor(query => query.SeminarianId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired).When(query => query.SeminarianId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for SupervisorDTO (the supervisor of a site or placement): a name of at most 150, a valid e-mail of at most 256 and a phone of at most 30 characters.
    /// </summary>
    public class SupervisorDTOValidator: AbstractValidator<SupervisorDTO>
    {
        /// <summary>
        /// Declares the rules of the supervisor.
        /// </summary>
        public SupervisorDTOValidator()
        {
            RuleFor(input => input.SupervisorName).MaximumLength(InternshipLimits.PersonNameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.SupervisorEmail).EmailAddress().WithMessage(SeminaryMessages.EmailInvalid).MaximumLength(InternshipLimits.EmailMaxLength).WithMessage(SeminaryMessages.FieldTooLong)
                .When(input => !string.IsNullOrWhiteSpace(input.SupervisorEmail));
            RuleFor(input => input.SupervisorPhone).MaximumLength(InternshipLimits.PhoneMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SiteDTO (Add Site): the supervisor rules, a name of at most 200 characters, a placement type, address texts within their columns and positive state,
    /// country and parish ids when given.
    /// </summary>
    public class SiteDTOValidator: AbstractValidator<SiteDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public SiteDTOValidator()
        {
            Include(new SupervisorDTOValidator());
            RuleFor(input => input.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(SeminaryMessages.NameRequired).MaximumLength(InternshipLimits.SiteNameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.PlacementTypeId).GreaterThan(0).WithMessage(SeminaryMessages.PlacementTypeRequired);
            RuleFor(input => input.AddressLine1).MaximumLength(InternshipLimits.AddressMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(InternshipLimits.AddressMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.City).MaximumLength(InternshipLimits.CityMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.ZipCode).MaximumLength(InternshipLimits.ZipCodeMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired).When(input => input.StateId.HasValue);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired).When(input => input.CountryId.HasValue);
            RuleFor(input => input.ParishId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired).When(input => input.ParishId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for UpdateSiteDTO (Edit Site): the rules of SiteDTOValidator and a site.
    /// </summary>
    public class UpdateSiteDTOValidator: AbstractValidator<UpdateSiteDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public UpdateSiteDTOValidator()
        {
            Include(new SiteDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for PlacementDTO (Add Placement): the supervisor rules, a seminarian, a site, a positive type when given, a method of 1 to 3, the dates in order, a term
    /// of 1 to 4, hours of 0 to 168 and goals of at most 2000 characters. Whether a supervisor is needed (the site may have one) is decided by the procedure.
    /// </summary>
    public class PlacementDTOValidator: AbstractValidator<PlacementDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public PlacementDTOValidator()
        {
            Include(new SupervisorDTOValidator());
            RuleFor(input => input.SeminarianId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.SiteId).GreaterThan(0).WithMessage(SeminaryMessages.SiteRequired);
            RuleFor(input => input.PlacementTypeId).GreaterThan(0).WithMessage(SeminaryMessages.PlacementTypeRequired).When(input => input.PlacementTypeId.HasValue);
            RuleFor(input => input.EvaluationMethod).InclusiveBetween((byte)InternshipLimits.MethodParishPortal, (byte)InternshipLimits.MethodExternal).WithMessage(SeminaryMessages.EvaluationMethodInvalid);
            RuleFor(input => input.StartDate).NotEqual(default(DateTime)).WithMessage(SeminaryMessages.StartDateRequired);
            RuleFor(input => input.EndDate).GreaterThanOrEqualTo(input => input.StartDate).WithMessage(SeminaryMessages.EndBeforeStart);
            RuleFor(input => input.Term).InclusiveBetween((byte)AcademicsLimits.TermFirst, (byte)AcademicsLimits.TermLast).WithMessage(SeminaryMessages.TermInvalid).When(input => input.Term.HasValue);
            RuleFor(input => input.HoursPerWeek).InclusiveBetween(0m, (decimal)InternshipLimits.HoursPerWeekMax).WithMessage(SeminaryMessages.HoursPerWeekInvalid).When(input => input.HoursPerWeek.HasValue);
            RuleFor(input => input.Goals).MaximumLength(InternshipLimits.LongTextMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for UpdatePlacementDTO (Edit Placement): the rules of PlacementDTOValidator and a placement.
    /// </summary>
    public class UpdatePlacementDTOValidator: AbstractValidator<UpdatePlacementDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public UpdatePlacementDTOValidator()
        {
            Include(new PlacementDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for PlacementRefDTO (Start Placement): a placement.
    /// </summary>
    public class PlacementRefDTOValidator: AbstractValidator<PlacementRefDTO>
    {
        /// <summary>
        /// Declares the rules of the reference.
        /// </summary>
        public PlacementRefDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SiteApprovalDTO (Record Site Approval): a placement, who approved (at most 150 characters) and the day (not in the future).
    /// </summary>
    public class SiteApprovalDTOValidator: AbstractValidator<SiteApprovalDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public SiteApprovalDTOValidator()
        {
            Include(new PlacementRefDTOValidator());
            RuleFor(input => input.SponsorApprovedBy).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(SeminaryMessages.SponsorApprovedByRequired).MaximumLength(InternshipLimits.PersonNameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.SponsorApprovedOn).Must(day => day != default && day.Date <= DateTime.UtcNow.Date).WithMessage(SeminaryMessages.SponsorApprovedOnInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ConfirmWeekDTO (Confirm Week): a placement and a weekly log.
    /// </summary>
    public class ConfirmWeekDTOValidator: AbstractValidator<ConfirmWeekDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public ConfirmWeekDTOValidator()
        {
            Include(new PlacementRefDTOValidator());
            RuleFor(input => input.LogId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SupervisorItemDTO (one rated skill): a skill of at most 150 characters, a positive rating when given and a comment of at most 1000 characters.
    /// </summary>
    public class SupervisorItemDTOValidator: AbstractValidator<SupervisorItemDTO>
    {
        /// <summary>
        /// Declares the rules of one rating.
        /// </summary>
        public SupervisorItemDTOValidator()
        {
            RuleFor(item => item.Skill).Must(skill => !string.IsNullOrWhiteSpace(skill)).WithMessage(SeminaryMessages.SkillRequired).MaximumLength(InternshipLimits.PersonNameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(item => item.RatingId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired).When(item => item.RatingId.HasValue);
            RuleFor(item => item.Comment).MaximumLength(InternshipLimits.CommentMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SupervisorEvaluationDTO (Record Supervisor Evaluation): a placement, Mid-Point (1) or Final (2), who filled it in, an overall comment of at most 2000
    /// characters and at most 50 ratings, each by SupervisorItemDTOValidator.
    /// </summary>
    public class SupervisorEvaluationDTOValidator: AbstractValidator<SupervisorEvaluationDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public SupervisorEvaluationDTOValidator()
        {
            Include(new PlacementRefDTOValidator());
            RuleFor(input => input.EvaluationType).InclusiveBetween((byte)InternshipLimits.EvaluationMidPoint, (byte)InternshipLimits.EvaluationFinal).WithMessage(SeminaryMessages.SupervisorEvaluationTypeInvalid);
            RuleFor(input => input.SubmittedByName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(SeminaryMessages.SubmittedByRequired).MaximumLength(InternshipLimits.PersonNameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.OverallComment).MaximumLength(InternshipLimits.LongTextMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.Items).Must(items => items.Count <= InternshipLimits.ItemsMaxCount).WithMessage(SeminaryMessages.TooManyItems);
            RuleForEach(input => input.Items).SetValidator(new SupervisorItemDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for PlacementReviewDTO (Mark Reviewed): a placement and a comment of at most 1000 characters.
    /// </summary>
    public class PlacementReviewDTOValidator: AbstractValidator<PlacementReviewDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public PlacementReviewDTOValidator()
        {
            Include(new PlacementRefDTOValidator());
            RuleFor(input => input.Comment).Must(comment => !string.IsNullOrWhiteSpace(comment)).WithMessage(SeminaryMessages.CommentRequired).MaximumLength(InternshipLimits.CommentMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }
}
