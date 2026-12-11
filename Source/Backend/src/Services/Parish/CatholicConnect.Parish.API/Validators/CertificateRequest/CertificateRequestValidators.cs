namespace CatholicConnect.Parish.API.Validators.CertificateRequest
{
    /// <summary>
    /// FluentValidation validator for CertificateRequestItemDTO (one certificate of a new request): a known kind and a positive entry. Whether the entry is
    /// eligible (F4, G9) and has no open request is a business rule of the procedure.
    /// </summary>
    public class CertificateRequestItemDTOValidator: AbstractValidator<CertificateRequestItemDTO>
    {
        /// <summary>
        /// Declares the rules of one certificate.
        /// </summary>
        public CertificateRequestItemDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(item => item.Kind).IsInEnum().WithMessage(ParishMessages.CertificateItemInvalid);
            RuleFor(item => item.EntryId).GreaterThan(0).WithMessage(ParishMessages.CertificateItemInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CertificateRequestDTO (the New Request form): the purpose, the remarks, and one to CertificateRequestLimits.MaxItems
    /// certificates, each entry once.
    /// </summary>
    public class CertificateRequestDTOValidator: AbstractValidator<CertificateRequestDTO>
    {
        /// <summary>
        /// Declares the rules of the New Request form.
        /// </summary>
        public CertificateRequestDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Purpose).NotEmpty().WithMessage(ParishMessages.CertificatePurposeRequired)
                .Must(purpose => purpose.Trim().Length > 0).WithMessage(ParishMessages.CertificatePurposeRequired)
                .MaximumLength(CertificateRequestLimits.PurposeMaxLength).WithMessage(ParishMessages.CertificatePurposeTooLong);
            RuleFor(input => input.Remarks).MaximumLength(CertificateRequestLimits.RemarksMaxLength).WithMessage(ParishMessages.CertificateRemarksTooLong);
            RuleFor(input => input.Items).NotEmpty().WithMessage(ParishMessages.CertificateItemsRequired)
                .Must(items => items.Count <= CertificateRequestLimits.MaxItems).WithMessage(ParishMessages.CertificateTooManyItems)
                .Must(items => items.DistinctBy(item => (item.Kind, item.EntryId)).Count() == items.Count).WithMessage(ParishMessages.CertificateItemInvalid);
            RuleForEach(input => input.Items).SetValidator(new CertificateRequestItemDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CertificateRequestQueryDTO (the member's list and the parish approvals): the shared paging, search and sort rules and a
    /// known status.
    /// </summary>
    public class CertificateRequestQueryDTOValidator: AbstractValidator<CertificateRequestQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CertificateRequestQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.Status).IsInEnum().WithMessage(ParishMessages.CertificateStatusInvalid).When(query => query.Status is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for CertificateItemDTO (cancel, view ticket): a positive certificate.
    /// </summary>
    public class CertificateItemDTOValidator: AbstractValidator<CertificateItemDTO>
    {
        /// <summary>
        /// Declares the rule of the certificate.
        /// </summary>
        public CertificateItemDTOValidator()
        {
            RuleFor(input => input.ItemId).GreaterThan(0).WithMessage(ParishMessages.CertificateRequestItemInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CertificateItemDecisionDTO (approve): a positive certificate and an optional note of at most
    /// CertificateRequestLimits.NoteMaxLength.
    /// </summary>
    public class CertificateItemDecisionDTOValidator: AbstractValidator<CertificateItemDecisionDTO>
    {
        /// <summary>
        /// Declares the rules of an approval.
        /// </summary>
        public CertificateItemDecisionDTOValidator()
        {
            RuleFor(input => input.ItemId).GreaterThan(0).WithMessage(ParishMessages.CertificateRequestItemInvalid);
            RuleFor(input => input.Note).MaximumLength(CertificateRequestLimits.NoteMaxLength).WithMessage(ParishMessages.CertificateNoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CertificateItemReasonDTO (reject, reissue): a positive certificate and a required reason of at most
    /// CertificateRequestLimits.NoteMaxLength.
    /// </summary>
    public class CertificateItemReasonDTOValidator: AbstractValidator<CertificateItemReasonDTO>
    {
        /// <summary>
        /// Declares the rules of a rejection or a reissue.
        /// </summary>
        public CertificateItemReasonDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ItemId).GreaterThan(0).WithMessage(ParishMessages.CertificateRequestItemInvalid);
            RuleFor(input => input.Note).NotEmpty().WithMessage(ParishMessages.CertificateNoteRequired)
                .Must(note => !string.IsNullOrWhiteSpace(note)).WithMessage(ParishMessages.CertificateNoteRequired)
                .MaximumLength(CertificateRequestLimits.NoteMaxLength).WithMessage(ParishMessages.CertificateNoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CertificateResubmitDTO (the resubmit of a returned certificate): a positive certificate, a required purpose of at most
    /// CertificateRequestLimits.PurposeMaxLength and remarks of at most CertificateRequestLimits.RemarksMaxLength.
    /// </summary>
    public class CertificateResubmitDTOValidator: AbstractValidator<CertificateResubmitDTO>
    {
        /// <summary>
        /// Declares the rules of a resubmit.
        /// </summary>
        public CertificateResubmitDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ItemId).GreaterThan(0).WithMessage(ParishMessages.CertificateRequestItemInvalid);
            RuleFor(input => input.Purpose).NotEmpty().WithMessage(ParishMessages.CertificatePurposeRequired)
                .Must(purpose => purpose.Trim().Length > 0).WithMessage(ParishMessages.CertificatePurposeRequired)
                .MaximumLength(CertificateRequestLimits.PurposeMaxLength).WithMessage(ParishMessages.CertificatePurposeTooLong);
            RuleFor(input => input.Remarks).MaximumLength(CertificateRequestLimits.RemarksMaxLength).WithMessage(ParishMessages.CertificateRemarksTooLong);
        }
    }
}
