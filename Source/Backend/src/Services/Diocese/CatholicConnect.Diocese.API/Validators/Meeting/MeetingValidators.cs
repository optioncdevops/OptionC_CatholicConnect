namespace CatholicConnect.Diocese.API.Validators.Meeting
{
    /// <summary>
    /// FluentValidation validator for one action item of a meeting: the text required within its column, a responsible person and a deadline given. Whether the person is an
    /// active member and whether the deadline is on or after the meeting day are business rules of the procedure.
    /// </summary>
    public class MeetingActionItemDTOValidator: AbstractValidator<MeetingActionItemDTO>
    {
        /// <summary>
        /// Declares the rules of one action item.
        /// </summary>
        public MeetingActionItemDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(item => item.Item).NotEmpty().WithMessage(DioceseMessages.MeetingActionItemRequired).MaximumLength(MeetingLimits.ItemMaxLength).WithMessage(DioceseMessages.MeetingActionItemTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(item => item.ResponsibleUserId).GreaterThan(0).WithMessage(DioceseMessages.MeetingResponsibleRequired);
            RuleFor(item => item.Deadline).Must(deadline => deadline != default).WithMessage(DioceseMessages.MeetingDeadlineRequired);
        }
    }

    /// <summary>
    /// FluentValidation rules shared by the add and update of a meeting (the legacy minutes form): the name required with the length of the Diocese.MinutesOfMeeting column,
    /// the venue and the three texts within their columns, the attendee count in range, the start and the end given, not in the future, and the end after the start, and the
    /// action items: at most the limit, each valid. The start against the ministry's establishment date and a duplicate name are business rules of the procedure.
    /// </summary>
    public class MeetingBaseDTOValidator: AbstractValidator<MeetingBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the meeting form.
        /// </summary>
        public MeetingBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.MeetingNameRequired).MaximumLength(MeetingLimits.NameMaxLength).WithMessage(DioceseMessages.MeetingNameTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.Venue).MaximumLength(MeetingLimits.VenueMaxLength).WithMessage(DioceseMessages.MeetingVenueTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.Attendees).InclusiveBetween(0, MeetingLimits.AttendeesMax).WithMessage(DioceseMessages.MeetingAttendeesInvalid);
            RuleFor(input => input.StartsAt).Must(start => start != default).WithMessage(DioceseMessages.MeetingStartRequired).Must(start => start <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours)).WithMessage(DioceseMessages.MeetingStartInFuture);
            RuleFor(input => input.EndsAt).Must(end => end != default).WithMessage(DioceseMessages.MeetingEndRequired).Must(end => end <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours)).WithMessage(DioceseMessages.MeetingEndInFuture);
            RuleFor(input => input).Must(input => input.EndsAt > input.StartsAt).WithMessage(DioceseMessages.MeetingEndNotAfterStart).When(input => input.StartsAt != default && input.EndsAt != default);
            RuleFor(input => input.Agenda).MaximumLength(MeetingLimits.TextMaxLength).WithMessage(DioceseMessages.MeetingTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.Proceedings).MaximumLength(MeetingLimits.TextMaxLength).WithMessage(DioceseMessages.MeetingTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.Remarks).MaximumLength(MeetingLimits.TextMaxLength).WithMessage(DioceseMessages.MeetingTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            When(input => input.ActionItems is not null, () =>
            {
                RuleFor(input => input.ActionItems!).Must(items => items.Count <= MeetingLimits.MaxActionItems).WithMessage(DioceseMessages.MeetingActionItemsTooMany);
                RuleForEach(input => input.ActionItems!).NotNull().WithMessage(DioceseMessages.MeetingActionItemRequired).SetValidator(new MeetingActionItemDTOValidator());
            });
        }
    }

    /// <summary>
    /// FluentValidation validator for MeetingDTO (add): the shared rules plus the ministry.
    /// </summary>
    public class MeetingDTOValidator: AbstractValidator<MeetingDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public MeetingDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new MeetingBaseDTOValidator());
            RuleFor(input => input.OwnerId).GreaterThan(0).WithMessage(DioceseMessages.MeetingOwnerRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for MeetingUpdateDTO (update): the shared rules plus the identifier.
    /// </summary>
    public class MeetingUpdateDTOValidator: AbstractValidator<MeetingUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public MeetingUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new MeetingBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.MeetingIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for MeetingQueryDTO: the ministry plus the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class MeetingQueryDTOValidator: AbstractValidator<MeetingQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public MeetingQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.OwnerId).GreaterThan(0).WithMessage(DioceseMessages.MeetingOwnerRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for MeetingPersonQueryDTO: the ministry, a search prefix within the limit and a row count between 1 and the maximum.
    /// </summary>
    public class MeetingPersonQueryDTOValidator: AbstractValidator<MeetingPersonQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the form-lists query.
        /// </summary>
        public MeetingPersonQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(query => query.OwnerId).GreaterThan(0).WithMessage(DioceseMessages.MeetingOwnerRequired);
            RuleFor(query => query.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
            RuleFor(query => query.PageSize).InclusiveBetween(1, MeetingLimits.MaxPersonRows).WithMessage(DioceseMessages.ActivityPersonRowsInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MeetingAttachmentKeyDTO (download and removal of one attachment): both identifiers are given.
    /// </summary>
    public class MeetingAttachmentKeyDTOValidator: AbstractValidator<MeetingAttachmentKeyDTO>
    {
        /// <summary>
        /// Declares the rules of the attachment key.
        /// </summary>
        public MeetingAttachmentKeyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(key => key.MeetingId).GreaterThan(0).WithMessage(DioceseMessages.MeetingIdRequired);
            RuleFor(key => key.AttachmentId).GreaterThan(0).WithMessage(DioceseMessages.MeetingAttachmentIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for MeetingAttachmentDTO (the attachment upload): the meeting is given, and the file is present, at most 3 MB, a PDF by its extension AND by its
    /// first bytes (%PDF-), with a client file name that fits the column. The client's name is only shown, never used as a path.
    /// </summary>
    public class MeetingAttachmentDTOValidator: AbstractValidator<MeetingAttachmentDTO>
    {
        /// <summary>
        /// Declares the rules of the attachment upload.
        /// </summary>
        public MeetingAttachmentDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.MeetingId).GreaterThan(0).WithMessage(DioceseMessages.MeetingIdRequired);
            RuleFor(input => input.File).NotNull().WithMessage(DioceseMessages.MeetingFileRequired).Must(file => file is { Length: > 0 }).WithMessage(DioceseMessages.MeetingFileRequired)
                .Must(file => file is null || file.Length <= MeetingLimits.AttachmentMaxBytes).WithMessage(DioceseMessages.MeetingFileTooLarge)
                .Must(file => file is null || Path.GetFileName(file.FileName).Length <= MeetingLimits.FileNameMaxLength).WithMessage(DioceseMessages.MeetingFileNameTooLong)
                .Must(file =>
                {
                    if (file is null)
                    {
                        return false;
                    }

                    Span<byte> header = stackalloc byte[MeetingLimits.SignatureLength];
                    using var stream = file.OpenReadStream();
                    int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                    ReadOnlySpan<byte> bytes = header[..read];
                    return string.Equals(Path.GetExtension(file.FileName), MeetingLimits.PdfExtension, StringComparison.OrdinalIgnoreCase) && bytes.StartsWith(MeetingLimits.PdfSignature);
                }).WithMessage(DioceseMessages.MeetingFileNotPdf);
        }
    }
}
