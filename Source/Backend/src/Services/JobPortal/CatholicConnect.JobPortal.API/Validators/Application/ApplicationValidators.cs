namespace CatholicConnect.JobPortal.API.Validators.Application
{
    /// <summary>
    /// FluentValidation validator for ApplyDTO (Easy Apply, PHASE.md D4-8), the shapes only (400): a job id above 0; at most one résumé choice (a library id above 0
    /// or an upload that is not empty, never both); a cover letter of at most ApplicationLimits.CoverLetterMaxLength characters; the answers JSON readable, at most
    /// ApplicationLimits.AnswersMax answers, each for a question id above 0 once, a value of at most ApplicationLimits.AnswerMaxLength characters and at most
    /// ApplicationLimits.OptionsMax distinct option ids above 0; one question id above 0 per file answer (each once and never also in the answers JSON), at most
    /// ApplicationLimits.FileAnswersMax, each file not empty; every uploaded file named (at most ApplicationLimits.FileDisplayNameMaxLength characters). The size
    /// (413) and the type by content (415) are checked by ApplicationService; whether the ids belong to the job and the kind rules are the procedure's (422).
    /// </summary>
    public class ApplyDTOValidator: AbstractValidator<ApplyDTO>
    {
        /// <summary>
        /// Declares the rules of the apply input.
        /// </summary>
        public ApplyDTOValidator()
        {
            RuleFor(input => input.JobId).GreaterThan(0).WithMessage(JobPortalMessages.JobIdRequired);
            RuleFor(input => input.ResumeId).Must((input, resumeId) => resumeId > 0 && input.ResumeFile is null).WithMessage(JobPortalMessages.ApplyResumeChoiceInvalid).When(input => input.ResumeId.HasValue);
            RuleFor(input => input.ResumeFile).Must(file => file!.Length > 0).WithMessage(JobPortalMessages.ResumeFileRequired).When(input => input.ResumeFile is not null);
            RuleFor(input => input.ResumeFile).Must(file => ApplyDTO.FileDisplayName(file!).Length is > 0 and <= ApplicationLimits.FileDisplayNameMaxLength).WithMessage(JobPortalMessages.ApplyFileNameInvalid).When(input => input.ResumeFile is not null);
            RuleFor(input => input.CoverLetterText()).Must(text => text is null || text.Length <= ApplicationLimits.CoverLetterMaxLength).WithMessage(JobPortalMessages.CoverLetterTooLong).OverridePropertyName(nameof(ApplyDTO.CoverLetter));
            RuleFor(input => input.ParsedAnswers()).Must((input, answers) => answers is not null && answers.Count <= ApplicationLimits.AnswersMax
                && answers.TrueForAll(answer => answer is not null && answer.QuestionId > 0 && (answer.Value is null || answer.Value.Length <= ApplicationLimits.AnswerMaxLength)
                    && (answer.OptionIds is null || (answer.OptionIds.Count <= ApplicationLimits.OptionsMax && answer.OptionIds.TrueForAll(id => id > 0) && answer.OptionIds.Distinct().Count() == answer.OptionIds.Count))
                    && !input.AnswerFileQuestionIds.Contains(answer.QuestionId))
                && answers.Select(answer => answer.QuestionId).Distinct().Count() == answers.Count).WithMessage(JobPortalMessages.ApplyAnswersInvalid).OverridePropertyName(nameof(ApplyDTO.Answers));
            RuleFor(input => input.AnswerFileQuestionIds).Must((input, ids) => ids.Count == input.AnswerFiles.Count && ids.Count <= ApplicationLimits.FileAnswersMax && ids.TrueForAll(id => id > 0) && ids.Distinct().Count() == ids.Count
                && input.AnswerFiles.TrueForAll(file => file is not null && file.Length > 0)).WithMessage(JobPortalMessages.ApplyAnswersInvalid);
            RuleFor(input => input.AnswerFiles).Must(files => files.TrueForAll(file => file is null || ApplyDTO.FileDisplayName(file).Length is > 0 and <= ApplicationLimits.FileDisplayNameMaxLength)).WithMessage(JobPortalMessages.ApplyFileNameInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MarkExternalAppliedDTO ("I applied", D4-9): a job id above 0. Whether a click was recorded is the procedure's rule (409).
    /// </summary>
    public class MarkExternalAppliedDTOValidator: AbstractValidator<MarkExternalAppliedDTO>
    {
        /// <summary>
        /// Declares the rules of the mark.
        /// </summary>
        public MarkExternalAppliedDTOValidator()
        {
            RuleFor(input => input.JobId).GreaterThan(0).WithMessage(JobPortalMessages.JobIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for MyApplicationsQueryDTO (My Applications, D4-10): the shared paging, search and sort rules (PagedQueryDTOValidator), a page
    /// size of at most JobSearchLimits.PageSizeMax on top, and a status of 1 to 5 when sent. Always newest first (no search, no sort).
    /// </summary>
    public class MyApplicationsQueryDTOValidator: AbstractValidator<MyApplicationsQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the My Applications query.
        /// </summary>
        public MyApplicationsQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.PageSize).LessThanOrEqualTo(JobSearchLimits.PageSizeMax).WithMessage(JobPortalMessages.SeekerPageSizeInvalid);
            RuleFor(query => query.Status).InclusiveBetween(ApplicationLimits.StatusMin, ApplicationLimits.StatusMax).WithMessage(JobPortalMessages.ApplicationStatusInvalid).When(query => query.Status.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for InterviewAnswerDTO (Ask For Another Time, phase JP5 D5-9): an interview id above 0 and the "times that suit me" note of 1 to
    /// HiringLimits.AnswerNoteMaxLength characters after trimming, without a control character other than tab, LF and CR. Whether the proposal may still be
    /// answered is the procedure's rule (409).
    /// </summary>
    public class InterviewAnswerDTOValidator: AbstractValidator<InterviewAnswerDTO>
    {
        /// <summary>
        /// Declares the rules of the answer.
        /// </summary>
        public InterviewAnswerDTOValidator()
        {
            RuleFor(input => input.InterviewId).GreaterThan(0).WithMessage(JobPortalMessages.InterviewIdRequired);
            RuleFor(input => input.Note).Must(note => !string.IsNullOrWhiteSpace(note) && note.Trim().Length <= HiringLimits.AnswerNoteMaxLength && note.All(character => !char.IsControl(character) || character is '\t' or '\n' or '\r')).WithMessage(JobPortalMessages.AnswerNoteInvalid);
        }
    }
}
