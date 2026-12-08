namespace CatholicConnect.JobPortal.API.Validators.Applicant
{
    /// <summary>
    /// FluentValidation validator for ApplicantQueryDTO (the applicants list, PHASE.md D5-3): a job id above 0; a status of 1 to 5 when sent; its own page rules
    /// (page number, page size 1 to HiringLimits.PageSizeMax, search up to HiringLimits.SearchMaxLength) and the sort "1" to "4" (HiringLimits.SortValues), because
    /// these sort values fail Paging.SortByPattern of PagedQueryDTOValidator (the JP4 FindJobs case).
    /// </summary>
    public class ApplicantQueryDTOValidator: AbstractValidator<ApplicantQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the applicants query.
        /// </summary>
        public ApplicantQueryDTOValidator()
        {
            RuleFor(query => query.JobId).GreaterThan(0).WithMessage(JobPortalMessages.JobIdRequired);
            RuleFor(query => query.Status).InclusiveBetween(ApplicationLimits.StatusMin, ApplicationLimits.StatusMax).WithMessage(JobPortalMessages.ApplicationStatusInvalid).When(query => query.Status.HasValue);
            RuleFor(query => query.PageNumber).GreaterThanOrEqualTo(Paging.DefaultPageNumber).WithMessage(ValidationMessages.PageNumberInvalid).LessThanOrEqualTo(Paging.MaxPageNumber).WithMessage(ValidationMessages.PageNumberTooLarge);
            RuleFor(query => query.PageSize).InclusiveBetween(Paging.MinPageSize, HiringLimits.PageSizeMax).WithMessage(JobPortalMessages.SeekerPageSizeInvalid);
            RuleFor(query => query.Search).MaximumLength(HiringLimits.SearchMaxLength).WithMessage(ValidationMessages.SearchTooLong);
            RuleFor(query => query.SortBy).Must(sortBy => HiringLimits.SortValues.Contains(sortBy)).WithMessage(JobPortalMessages.ApplicantSortInvalid).When(query => !string.IsNullOrEmpty(query.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for ApplicantNoteDTO (Add Note, D5-7): an application id above 0 and a note of 1 to HiringLimits.NoteMaxLength characters after
    /// trimming, without a control character other than tab, LF and CR. The procedure checks the note again and the 200-note limit.
    /// </summary>
    public class ApplicantNoteDTOValidator: AbstractValidator<ApplicantNoteDTO>
    {
        /// <summary>
        /// Declares the rules of the note.
        /// </summary>
        public ApplicantNoteDTOValidator()
        {
            RuleFor(input => input.ApplicationId).GreaterThan(0).WithMessage(JobPortalMessages.ApplicationIdRequired);
            RuleFor(input => input.Note).Must(note => !string.IsNullOrWhiteSpace(note) && note.Trim().Length <= HiringLimits.NoteMaxLength && note.All(character => !char.IsControl(character) || character is '\t' or '\n' or '\r')).WithMessage(JobPortalMessages.NoteInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ApplicantStatusDTO (the status change, D5-5, D5-6): an application id above 0, the expected status 1 to 5, the new status 2
    /// to 4 and an optional note of at most HiringLimits.NoteMaxLength characters of plain text. Whether the change is allowed is the procedure's rule (409).
    /// </summary>
    public class ApplicantStatusDTOValidator: AbstractValidator<ApplicantStatusDTO>
    {
        /// <summary>
        /// Declares the rules of the status change.
        /// </summary>
        public ApplicantStatusDTOValidator()
        {
            RuleFor(input => input.ApplicationId).GreaterThan(0).WithMessage(JobPortalMessages.ApplicationIdRequired);
            RuleFor(input => input.ExpectedStatus).InclusiveBetween(ApplicationLimits.StatusMin, ApplicationLimits.StatusMax).WithMessage(JobPortalMessages.ExpectedStatusInvalid);
            RuleFor(input => input.NewStatus).InclusiveBetween(HiringLimits.NewStatusMin, HiringLimits.NewStatusMax).WithMessage(JobPortalMessages.NewStatusInvalid);
            RuleFor(input => input.Note).Must(note => note!.Trim().Length <= HiringLimits.NoteMaxLength && note.All(character => !char.IsControl(character) || character is '\t' or '\n' or '\r')).WithMessage(JobPortalMessages.StatusNoteInvalid).When(input => input.Note is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for InterviewDTO (Propose Interview, D5-9): an application id above 0; a start HiringLimits.InterviewMinLeadMinutes minutes to
    /// HiringLimits.InterviewMaxAheadDays days ahead of now, compared in UTC (the start is a DateTimeOffset: its offset is applied first); a time zone of at most HiringLimits.TimeZoneMaxLength characters that
    /// TimeZoneInfo.TryFindSystemTimeZoneById resolves; 15 to 480 minutes; a mode of 1 to 3; a place of 1 to 300 characters for in person and phone; an https link
    /// with a host, without spaces or control characters, of at most 500 characters online; a note of at most 1,000 characters of plain text. The procedure
    /// checks the values again and the state rules (409).
    /// </summary>
    public class InterviewDTOValidator: AbstractValidator<InterviewDTO>
    {
        /// <summary>
        /// Declares the rules of the proposal.
        /// </summary>
        public InterviewDTOValidator()
        {
            RuleFor(input => input.ApplicationId).GreaterThan(0).WithMessage(JobPortalMessages.ApplicationIdRequired);
            RuleFor(input => input.StartsAt).Must(startsAt => startsAt.UtcDateTime >= DateTime.UtcNow.AddMinutes(HiringLimits.InterviewMinLeadMinutes) && startsAt.UtcDateTime <= DateTime.UtcNow.AddDays(HiringLimits.InterviewMaxAheadDays)).WithMessage(JobPortalMessages.InterviewStartInvalid);
            RuleFor(input => input.TimeZoneId).Must(zone => !string.IsNullOrWhiteSpace(zone) && zone.Length <= HiringLimits.TimeZoneMaxLength && TimeZoneInfo.TryFindSystemTimeZoneById(zone, out _)).WithMessage(JobPortalMessages.TimeZoneInvalid);
            RuleFor(input => input.DurationMinutes).InclusiveBetween(HiringLimits.DurationMin, HiringLimits.DurationMax).WithMessage(JobPortalMessages.DurationInvalid);
            RuleFor(input => input.Mode).InclusiveBetween((int)InterviewMode.InPerson, (int)InterviewMode.Phone).WithMessage(JobPortalMessages.InterviewModeInvalid);
            RuleFor(input => input.Location).Must(location => !string.IsNullOrWhiteSpace(location) && location.Trim().Length <= HiringLimits.LocationMaxLength && location.All(character => !char.IsControl(character) || character is '\t' or '\n' or '\r')).WithMessage(JobPortalMessages.InterviewLocationInvalid).When(input => input.Mode is (int)InterviewMode.InPerson or (int)InterviewMode.Phone);
            RuleFor(input => input.MeetingLink).Must(link => !string.IsNullOrWhiteSpace(link) && link.Trim().Length <= HiringLimits.LinkMaxLength && link.Trim().StartsWith(HiringLimits.HttpsPrefix, StringComparison.OrdinalIgnoreCase)
                && !link.Trim().Any(character => char.IsWhiteSpace(character) || char.IsControl(character)) && Uri.TryCreate(link.Trim(), UriKind.Absolute, out var uri) && uri.Host.Length > 0).WithMessage(JobPortalMessages.MeetingLinkInvalid).When(input => input.Mode == (int)InterviewMode.Online);
            RuleFor(input => input.Note).Must(note => note!.Trim().Length <= HiringLimits.InterviewNoteMaxLength && note.All(character => !char.IsControl(character) || character is '\t' or '\n' or '\r')).WithMessage(JobPortalMessages.InterviewNoteInvalid).When(input => input.Note is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for InterviewCancelDTO (Cancel Interview, D5-9): an interview id above 0 and an optional note of at most
    /// HiringLimits.InterviewNoteMaxLength characters of plain text. Whether it may still be cancelled is the procedure's rule (409).
    /// </summary>
    public class InterviewCancelDTOValidator: AbstractValidator<InterviewCancelDTO>
    {
        /// <summary>
        /// Declares the rules of the cancellation.
        /// </summary>
        public InterviewCancelDTOValidator()
        {
            RuleFor(input => input.InterviewId).GreaterThan(0).WithMessage(JobPortalMessages.InterviewIdRequired);
            RuleFor(input => input.Note).Must(note => note!.Trim().Length <= HiringLimits.InterviewNoteMaxLength && note.All(character => !char.IsControl(character) || character is '\t' or '\n' or '\r')).WithMessage(JobPortalMessages.InterviewNoteInvalid).When(input => input.Note is not null);
        }
    }
}
