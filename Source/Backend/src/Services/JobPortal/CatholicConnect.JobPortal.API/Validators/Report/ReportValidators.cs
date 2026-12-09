namespace CatholicConnect.JobPortal.API.Validators.Report
{
    /// <summary>
    /// FluentValidation validator for ReportQueryDTO, the rules every report query shares (PHASE.md D9-17): the page number of the shared paging rules, a page
    /// size of 1 to ReportLimits.PageSizeMax and a search of at most ReportLimits.SearchMaxLength characters after trimming. Included by the three report
    /// validators (rule 0.26).
    /// </summary>
    public class ReportQueryDTOValidator: AbstractValidator<ReportQueryDTO>
    {
        /// <summary>
        /// Declares the shared rules of a report query.
        /// </summary>
        public ReportQueryDTOValidator()
        {
            RuleFor(query => query.Search).Must(search => search is null || ConversionHelper.TrimSqlWhitespace(search)!.Length <= ReportLimits.SearchMaxLength).WithMessage(ValidationMessages.SearchTooLong);
            RuleFor(query => query.PageNumber).GreaterThanOrEqualTo(Paging.DefaultPageNumber).WithMessage(ValidationMessages.PageNumberInvalid).LessThanOrEqualTo(Paging.MaxPageNumber).WithMessage(ValidationMessages.PageNumberTooLarge);
            RuleFor(query => query.PageSize).InclusiveBetween(Paging.MinPageSize, ReportLimits.PageSizeMax).WithMessage(JobPortalMessages.SeekerPageSizeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for JobReportQueryDTO (PHASE.md D9-17): the shared rules, a shown state of 1 to 4 or none, Posted From and Posted To within ReportLimits.DateMin to
    /// ReportLimits.DateMax (review fix S2), Posted To on or after Posted From,
    /// and its own sort "1" to "4".
    /// </summary>
    public class JobReportQueryDTOValidator: AbstractValidator<JobReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Job Report query.
        /// </summary>
        public JobReportQueryDTOValidator()
        {
            Include(new ReportQueryDTOValidator());
            RuleFor(query => query.State).InclusiveBetween(ReportLimits.StateMin, ReportLimits.StateMax).WithMessage(ReportMessages.ReportStateInvalid).When(query => query.State.HasValue);
            RuleFor(query => query.PostedFrom).Must(date => date!.Value.Date >= ReportLimits.DateMin && date.Value.Date <= ReportLimits.DateMax).WithMessage(ReportMessages.PostedFromOutOfRange).When(query => query.PostedFrom.HasValue);
            RuleFor(query => query.PostedTo).Must(date => date!.Value.Date >= ReportLimits.DateMin && date.Value.Date <= ReportLimits.DateMax).WithMessage(ReportMessages.PostedToOutOfRange).When(query => query.PostedTo.HasValue);
            RuleFor(query => query.PostedTo).Must((query, postedTo) => postedTo!.Value.Date >= query.PostedFrom!.Value.Date).WithMessage(ReportMessages.PostedToBeforeFrom).When(query => query.PostedFrom.HasValue && query.PostedTo.HasValue);
            RuleFor(query => query.SortBy).Must(sortBy => ReportLimits.JobSortValues.Contains(sortBy)).WithMessage(ReportMessages.ReportSortInvalid).When(query => !string.IsNullOrEmpty(query.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for ApplicantReportQueryDTO (PHASE.md D9-17): the shared rules, a job id above 0 or none, a status of 1 to 5 or none, Applied
    /// From and Applied To within ReportLimits.DateMin to ReportLimits.DateMax (review fix S2), Applied To on or after Applied From, and its own sort "1" to "4". Whether the job is the unit's is decided by the procedure (404).
    /// </summary>
    public class ApplicantReportQueryDTOValidator: AbstractValidator<ApplicantReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Applicant Report query.
        /// </summary>
        public ApplicantReportQueryDTOValidator()
        {
            Include(new ReportQueryDTOValidator());
            RuleFor(query => query.JobId).GreaterThan(0).WithMessage(ReportMessages.ReportJobInvalid).When(query => query.JobId.HasValue);
            RuleFor(query => query.Status).InclusiveBetween(ReportLimits.ApplicationStatusMin, ReportLimits.ApplicationStatusMax).WithMessage(ReportMessages.ReportStatusInvalid).When(query => query.Status.HasValue);
            RuleFor(query => query.AppliedFrom).Must(date => date!.Value.Date >= ReportLimits.DateMin && date.Value.Date <= ReportLimits.DateMax).WithMessage(ReportMessages.AppliedFromOutOfRange).When(query => query.AppliedFrom.HasValue);
            RuleFor(query => query.AppliedTo).Must(date => date!.Value.Date >= ReportLimits.DateMin && date.Value.Date <= ReportLimits.DateMax).WithMessage(ReportMessages.AppliedToOutOfRange).When(query => query.AppliedTo.HasValue);
            RuleFor(query => query.AppliedTo).Must((query, appliedTo) => appliedTo!.Value.Date >= query.AppliedFrom!.Value.Date).WithMessage(ReportMessages.AppliedToBeforeFrom).When(query => query.AppliedFrom.HasValue && query.AppliedTo.HasValue);
            RuleFor(query => query.SortBy).Must(sortBy => ReportLimits.ApplicantSortValues.Contains(sortBy)).WithMessage(ReportMessages.ReportSortInvalid).When(query => !string.IsNullOrEmpty(query.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for InterviewReportQueryDTO (PHASE.md D9-17): the shared rules, Starts From and Starts To required and within
    /// ReportLimits.DateMin to ReportLimits.DateMax (review fix S2), Starts To on or after Starts From and at most ReportLimits.InterviewRangeMaxDays days after it, a job id above 0 or none, a status of 1 to 4 or none, a mode of 1 to 3 or none, and its
    /// own sort "1" to "3".
    /// </summary>
    public class InterviewReportQueryDTOValidator: AbstractValidator<InterviewReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Interview Report query.
        /// </summary>
        public InterviewReportQueryDTOValidator()
        {
            Include(new ReportQueryDTOValidator());
            RuleFor(query => query.StartsFrom).NotNull().WithMessage(ReportMessages.StartsFromRequired);
            RuleFor(query => query.StartsTo).NotNull().WithMessage(ReportMessages.StartsToRequired);
            RuleFor(query => query.StartsFrom).Must(date => date!.Value.Date >= ReportLimits.DateMin && date.Value.Date <= ReportLimits.DateMax).WithMessage(ReportMessages.StartsFromOutOfRange).When(query => query.StartsFrom.HasValue);
            RuleFor(query => query.StartsTo).Must(date => date!.Value.Date >= ReportLimits.DateMin && date.Value.Date <= ReportLimits.DateMax).WithMessage(ReportMessages.StartsToOutOfRange).When(query => query.StartsTo.HasValue);
            RuleFor(query => query.StartsTo).Must((query, startsTo) => startsTo!.Value.Date >= query.StartsFrom!.Value.Date).WithMessage(ReportMessages.StartsToBeforeFrom)
                .Must((query, startsTo) => (startsTo!.Value.Date - query.StartsFrom!.Value.Date).TotalDays <= ReportLimits.InterviewRangeMaxDays).WithMessage(ReportMessages.StartsRangeTooLong)
                .When(query => query.StartsFrom.HasValue && query.StartsTo.HasValue);
            RuleFor(query => query.JobId).GreaterThan(0).WithMessage(ReportMessages.ReportJobInvalid).When(query => query.JobId.HasValue);
            RuleFor(query => query.Status).InclusiveBetween(ReportLimits.InterviewStatusMin, ReportLimits.InterviewStatusMax).WithMessage(ReportMessages.ReportStatusInvalid).When(query => query.Status.HasValue);
            RuleFor(query => query.Mode).InclusiveBetween(ReportLimits.ModeMin, ReportLimits.ModeMax).WithMessage(ReportMessages.ReportModeInvalid).When(query => query.Mode.HasValue);
            RuleFor(query => query.SortBy).Must(sortBy => ReportLimits.InterviewSortValues.Contains(sortBy)).WithMessage(ReportMessages.ReportSortInvalid).When(query => !string.IsNullOrEmpty(query.SortBy));
        }
    }
}
