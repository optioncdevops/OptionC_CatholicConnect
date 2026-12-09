namespace CatholicConnect.Institution.API.Validators.StaffTracking
{
    /// <summary>
    /// FluentValidation validator for the copy of a staff tracking record (Safe Environment, Licences And Certifications; phase IN5): present and not empty, at most 5 MB,
    /// a client name that fits the column, and a PDF, JPEG or PNG by its extension AND its first bytes (the rule of the Documents page). The client's name is only shown.
    /// </summary>
    public class StaffTrackingFileValidator: AbstractValidator<IFormFile>
    {
        /// <summary>
        /// Declares the rules of the copy.
        /// </summary>
        public StaffTrackingFileValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(file => file).Must(file => file.Length > 0).WithMessage(InstitutionDocumentMessages.FileRequired)
                .Must(file => file.Length <= StaffTrackingLimits.CopyMaxBytes).WithMessage(InstitutionDocumentMessages.FileTooLarge)
                .Must(file => Path.GetFileName(file.FileName).Length <= StaffTrackingLimits.FileNameMaxLength).WithMessage(InstitutionDocumentMessages.FileNameTooLong)
                .Must(file =>
                {
                    byte[] header = new byte[CongregationLimits.SignatureLength];
                    using var stream = file.OpenReadStream();
                    int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                    return CongregationLimits.DocumentContentType(file.FileName, header.AsSpan(0, read)) is not null;
                }).WithMessage(InstitutionDocumentMessages.FileInvalidType);
        }
    }
}
