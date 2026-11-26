namespace CatholicConnect.Parish.API.Validators.Meeting
{
    /// <summary>
    /// FluentValidation validator for MeetingActionItemDTO: the item required and within its column, a positive responsible person and a deadline (the legacy
    /// "Please fill the all fields" rule of a row). Whether the responsible person is an active member of the ministry is a rule of the procedure.
    /// </summary>
    public class MeetingActionItemDTOValidator: AbstractValidator<MeetingActionItemDTO>
    {
        /// <summary>
        /// Declares the rules of one action item.
        /// </summary>
        public MeetingActionItemDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Item).NotEmpty().WithMessage(ParishMessages.MeetingActionItemRequired).MaximumLength(MeetingLimits.ActionItemMaxLength).WithMessage(ParishMessages.MeetingActionItemTooLong);
            RuleFor(input => input.ResponsibleMinistryMemberId).GreaterThan(0).WithMessage(ParishMessages.MeetingResponsibleRequired);
            RuleFor(input => input.Deadline).NotNull().WithMessage(ParishMessages.MeetingDeadlineRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for MeetingBaseDTO: the rules an add and an update share (the name required and within its column, the venue within its column,
    /// the attendees required from 0 to 9999, the start and the end required and the end not before the start, the three texts within the request bound, at most
    /// fifty complete action items). Whether the ministry is active, the start is not before its establishment date and the name is free are rules of the
    /// procedure.
    /// </summary>
    public class MeetingBaseDTOValidator: AbstractValidator<MeetingBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules.
        /// </summary>
        public MeetingBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.MeetingNameRequired).MaximumLength(MeetingLimits.NameMaxLength).WithMessage(ParishMessages.MeetingNameTooLong);
            RuleFor(input => input.Venue).MaximumLength(MeetingLimits.VenueMaxLength).WithMessage(ParishMessages.MeetingVenueTooLong);
            RuleFor(input => input.Attendees).NotNull().WithMessage(ParishMessages.MeetingAttendeesRequired).InclusiveBetween((short)0, MeetingLimits.AttendeesMax).WithMessage(ParishMessages.MeetingAttendeesInvalid);
            RuleFor(input => input.StartsAt).NotNull().WithMessage(ParishMessages.MeetingStartRequired);
            RuleFor(input => input.EndsAt).NotNull().WithMessage(ParishMessages.MeetingEndRequired)
                .GreaterThanOrEqualTo(input => input.StartsAt).WithMessage(ParishMessages.MeetingEndBeforeStart).When(input => input.StartsAt is not null, ApplyConditionTo.CurrentValidator);
            RuleFor(input => input.Agenda).MaximumLength(MeetingLimits.TextMaxLength).WithMessage(ParishMessages.MeetingAgendaTooLong);
            RuleFor(input => input.Proceedings).MaximumLength(MeetingLimits.TextMaxLength).WithMessage(ParishMessages.MeetingProceedingsTooLong);
            RuleFor(input => input.Remarks).MaximumLength(MeetingLimits.TextMaxLength).WithMessage(ParishMessages.MeetingRemarksTooLong);
            RuleFor(input => input.ActionItems).NotNull().WithMessage(ParishMessages.MeetingActionItemsRequired)
                .Must(items => items.Count <= MeetingLimits.ActionItemsMax).WithMessage(ParishMessages.MeetingActionItemsTooMany);
            RuleForEach(input => input.ActionItems).SetValidator(new MeetingActionItemDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for MeetingDTO (add): the shared rules and the ministry (a positive id).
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
            RuleFor(input => input.MinistryId).GreaterThan(0).WithMessage(ParishMessages.MeetingMinistryInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MeetingUpdateDTO (update): the shared rules and the identifier.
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
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.MeetingInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MeetingQueryDTO: the shared paging, search and sort rules and the ministry (a positive id).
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
            RuleFor(input => input.MinistryId).GreaterThan(0).WithMessage(ParishMessages.MeetingMinistryInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MeetingAttachmentDTO (an attachment upload): a positive meeting and one file of at most 3 MB that is a PDF by its signature
    /// and its extension, with a file name that fits its column (the legacy server checked neither type, size nor count).
    /// </summary>
    public class MeetingAttachmentDTOValidator: AbstractValidator<MeetingAttachmentDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public MeetingAttachmentDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.MeetingId).GreaterThan(0).WithMessage(ParishMessages.MeetingInvalid);
            RuleFor(input => input.File).NotNull().WithMessage(ParishMessages.MeetingAttachmentRequired).Must(file => file is { Length: > 0 }).WithMessage(ParishMessages.MeetingAttachmentRequired)
                .Must(file => file is not null && file.Length <= MeetingLimits.AttachmentMaxBytes).WithMessage(ParishMessages.MeetingAttachmentTooLarge)
                .Must(file => file is not null && Path.GetFileName(file.FileName).Length <= MeetingLimits.OriginalFileNameMaxLength).WithMessage(ParishMessages.MeetingAttachmentNameTooLong)
                .Must(file =>
                {
                    if (file is null || !string.Equals(Path.GetExtension(file.FileName), MeetingLimits.PdfExtension, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }

                    Span<byte> header = stackalloc byte[MeetingLimits.PdfSignatureLength];
                    using var stream = file.OpenReadStream();
                    int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                    return header[..read].StartsWith(MeetingLimits.PdfSignature);
                }).WithMessage(ParishMessages.MeetingAttachmentInvalidType);
        }
    }
}
