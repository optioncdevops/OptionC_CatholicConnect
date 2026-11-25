namespace CatholicConnect.DPCommon.Application.Validators.CongregationDocument
{
    /// <summary>
    /// FluentValidation validator for CongregationDocumentDTO (the Upload Document dialog): a presence and a type are given, a house is a valid identifier when given, the
    /// title is required and fits its column, the valid-to date is not before the document date, and the file is present, at most 5 MB, has a client name that fits the
    /// column and is a PDF, JPEG or PNG by its extension AND by its first bytes. The client's name is only shown, never used as a path. Whether the house belongs to the
    /// presence and the type is active are rules of the procedure (-5, -6).
    /// </summary>
    public class CongregationDocumentDTOValidator: AbstractValidator<CongregationDocumentDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public CongregationDocumentDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired);
            RuleFor(input => input.DocumentTypeId).GreaterThan(0).WithMessage(DPCommonMessages.DocumentTypeRequired);
            RuleFor(input => input.HouseId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.HouseId.HasValue);
            RuleFor(input => input.Title).Must(title => !string.IsNullOrWhiteSpace(title)).WithMessage(DPCommonMessages.DocumentTitleRequired).MaximumLength(CongregationLimits.DocumentTitleMaxLength).WithMessage(DPCommonMessages.DocumentTitleTooLong);
            RuleFor(input => input.ValidTo).GreaterThanOrEqualTo(input => input.DocumentDate).WithMessage(DPCommonMessages.DocumentValidToBeforeDate).When(input => input.ValidTo.HasValue && input.DocumentDate.HasValue);
            RuleFor(input => input.File).NotNull().WithMessage(DPCommonMessages.DocumentFileRequired).Must(file => file is { Length: > 0 }).WithMessage(DPCommonMessages.DocumentFileRequired)
                .Must(file => file is null || file.Length <= CongregationLimits.DocumentMaxBytes).WithMessage(DPCommonMessages.DocumentFileTooLarge)
                .Must(file => file is null || Path.GetFileName(file.FileName).Length <= CongregationLimits.DocumentFileNameMaxLength).WithMessage(DPCommonMessages.DocumentFileNameTooLong)
                .Must(file => file is not null && CongregationDocumentService.ContentTypeOf(file) is not null).WithMessage(DPCommonMessages.DocumentFileInvalidType);
        }
    }
}
