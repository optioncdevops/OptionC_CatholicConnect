namespace CatholicConnect.Event.API.Validators.Attendee
{
    /// <summary>
    /// FluentValidation validator for AttendeeQueryDTO (the Attendees and Check-In lists): the event, paging, search and sort rules of EventContentQueryDTOValidator and
    /// the ticket filter, a positive identifier when sent. Whether the event and the ticket are of the parish is a business rule of the procedure.
    /// </summary>
    public class AttendeeQueryDTOValidator: AbstractValidator<AttendeeQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public AttendeeQueryDTOValidator()
        {
            Include(new EventContentQueryDTOValidator());
            RuleFor(input => input.TicketId).GreaterThan(0).WithMessage(EventMessages.AttendeeTicketFilterInvalid).When(input => input.TicketId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for AttendeeImportDTO (the attendee import upload, decision P6-7): a file is sent, at most 2 MB, a declared name of at most 100
    /// characters, and an .xlsx workbook by both its extension and its first bytes (PK 03 04); the content type the client sends is never trusted. The rows are checked
    /// by the service.
    /// </summary>
    public class AttendeeImportDTOValidator: AbstractValidator<AttendeeImportDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public AttendeeImportDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.File).NotNull().WithMessage(EventMessages.ImportFileRequired).Must(file => file is not null && file.Length > 0).WithMessage(EventMessages.ImportFileRequired).Must(file => file is not null && file.Length <= AttendeeLimits.ImportMaxBytes).WithMessage(EventMessages.ImportFileTooLarge).Must(file => file is not null && file.FileName.Length <= EventLimits.FileNameMaxLength).WithMessage(EventMessages.ImportFileNameTooLong).Must(file =>
            {
                if (file is null || !string.Equals(Path.GetExtension(file.FileName), AttendeeLimits.ImportExtension, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                Span<byte> header = stackalloc byte[AttendeeLimits.ImportSignatureLength];
                using var stream = file.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                return header[..read].SequenceEqual(AttendeeLimits.ImportSignature);
            }).WithMessage(EventMessages.ImportFileInvalidType);
        }
    }
}
