namespace CatholicConnect.DPCommon.Application.Validators.CongregationParish
{
    /// <summary>
    /// FluentValidation rules of the fields of the parish link dialog shared by the add and the edit validator: the link kind is Serves In or Entrusted, the start date is
    /// given, an agreement date is only on an Entrusted link and not before the start, and the notes fit their column. Entrusted on the Women menu, a parish of another
    /// diocese, a second open link and a parish already entrusted are refused by the service and the procedure (-8, -5, -99, -98).
    /// </summary>
    public class CongregationParishFieldsDTOValidator: AbstractValidator<CongregationParishFieldsDTO>
    {
        /// <summary>
        /// Declares the rules of the link fields.
        /// </summary>
        public CongregationParishFieldsDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.LinkKind).Must(kind => kind is (byte)CongregationLinkKind.ServesIn or (byte)CongregationLinkKind.Entrusted).WithMessage(DPCommonMessages.LinkKindInvalid);
            RuleFor(input => input.StartedOn).NotNull().WithMessage(DPCommonMessages.StartedOnRequired);
            RuleFor(input => input.AgreementValidTo).Must((input, _) => input.LinkKind == (byte)CongregationLinkKind.Entrusted).WithMessage(DPCommonMessages.AgreementOnlyEntrusted)
                .GreaterThanOrEqualTo(input => input.StartedOn).WithMessage(DPCommonMessages.AgreementBeforeStart).When(input => input.AgreementValidTo.HasValue);
            RuleFor(input => input.Notes).MaximumLength(CongregationLimits.NotesMaxLength).WithMessage(DPCommonMessages.RequestNotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationParishDTO (the Add Parish dialog): a presence and a parish are given, and the shared link fields.
    /// </summary>
    public class CongregationParishDTOValidator: AbstractValidator<CongregationParishDTO>
    {
        /// <summary>
        /// Declares the rules of the Add Parish dialog.
        /// </summary>
        public CongregationParishDTOValidator()
        {
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired);
            RuleFor(input => input.ParishId).GreaterThan(0).WithMessage(DPCommonMessages.ParishRequired);
            Include(new CongregationParishFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationParishUpdateDTO (the Edit Parish dialog): a link is given, and the shared link fields.
    /// </summary>
    public class CongregationParishUpdateDTOValidator: AbstractValidator<CongregationParishUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the Edit Parish dialog.
        /// </summary>
        public CongregationParishUpdateDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            Include(new CongregationParishFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationParishEndDTO (the End Link dialog): a link and its end date are given. Whether the end is before the start and whether
    /// the link has already ended are rules of the procedure (-7, -97), because the start date is on the row.
    /// </summary>
    public class CongregationParishEndDTOValidator: AbstractValidator<CongregationParishEndDTO>
    {
        /// <summary>
        /// Declares the rules of the End Link dialog.
        /// </summary>
        public CongregationParishEndDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            RuleFor(input => input.EndedOn).NotNull().WithMessage(DPCommonMessages.EndedOnRequired);
        }
    }
}
