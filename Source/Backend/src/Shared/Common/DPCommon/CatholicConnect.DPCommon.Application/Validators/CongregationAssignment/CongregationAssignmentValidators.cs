namespace CatholicConnect.DPCommon.Application.Validators.CongregationAssignment
{
    /// <summary>
    /// FluentValidation rules of the assignment fields shared by the add and the edit validator (decision RC7): the kind is 1 to 6, the target of the kind is given and no
    /// column of another kind, the texts fit their columns, a role is given (with a note for the role Other), the start date is given and a temporary assignment has an
    /// expected end not before the start (an assignment that is not temporary has none). Whether the target is in the diocese, the role fits the kind and the member has a
    /// current residence are rules of the procedure (-5, -6, -98); a kind 2 work must be a live work of the diocese (procedure v3, -5).
    /// </summary>
    public class CongregationAssignmentFieldsDTOValidator: AbstractValidator<CongregationAssignmentFieldsDTO>
    {
        /// <summary>
        /// Declares the rules of the assignment fields.
        /// </summary>
        public CongregationAssignmentFieldsDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.AssignmentKind).Must(kind => kind is >= (byte)CongregationAssignmentKind.Residence and <= (byte)CongregationAssignmentKind.OtherExternal).WithMessage(DPCommonMessages.AssignmentKindInvalid);
            RuleFor(input => input).Must(HasTarget).WithName(nameof(CongregationAssignmentFieldsDTO.AssignmentKind)).WithMessage(DPCommonMessages.AssignmentPlaceRequired)
                .Must(HasOnlyKindColumns).WithMessage(DPCommonMessages.AssignmentPlaceMismatch);
            RuleFor(input => input.PlaceName).MaximumLength(CongregationLimits.PlaceNameMaxLength).WithMessage(DPCommonMessages.PlaceNameTooLong);
            RuleFor(input => input.PlaceCity).MaximumLength(CongregationLimits.CityMaxLength).WithMessage(DPCommonMessages.CityTooLong);
            RuleFor(input => input.PlaceCountryId).GreaterThan(0).WithMessage(DPCommonMessages.CountryInvalid).When(input => input.PlaceCountryId.HasValue);
            RuleFor(input => input.RoleId).GreaterThan(0).WithMessage(DPCommonMessages.RoleRequired);
            RuleFor(input => input.RoleNote).MaximumLength(CongregationLimits.RoleNoteMaxLength).WithMessage(DPCommonMessages.RoleNoteTooLong);
            RuleFor(input => input.RoleNote).NotEmpty().WithMessage(DPCommonMessages.RoleNoteRequired).When(input => input.RoleId == CongregationLimits.RoleOtherId);
            RuleFor(input => input.StartDate).NotNull().WithMessage(DPCommonMessages.StartDateRequired);
            RuleFor(input => input.ExpectedEndDate).NotNull().WithMessage(DPCommonMessages.ExpectedEndDateRequired)
                .GreaterThanOrEqualTo(input => input.StartDate).WithMessage(DPCommonMessages.ExpectedEndDateBeforeStart).When(input => input.IsTemporary);
            RuleFor(input => input.ExpectedEndDate).Null().WithMessage(DPCommonMessages.ExpectedEndDateOnlyTemporary).When(input => !input.IsTemporary);
            RuleFor(input => input.Notes).MaximumLength(CongregationLimits.NotesMaxLength).WithMessage(DPCommonMessages.RequestNotesTooLong);
        }

        /// <summary>
        /// Tells whether the target of the kind is given: the house (1), the work (2), the parish institution (3), the parish (4) or the place name (5, 6).
        /// </summary>
        /// <param name="input">The assignment fields.</param>
        /// <returns>True when the target is given (or the kind is not valid, which its own rule reports).</returns>
        public static bool HasTarget(CongregationAssignmentFieldsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return (CongregationAssignmentKind)input.AssignmentKind switch
            {
                CongregationAssignmentKind.Residence => input.HouseId > 0,
                CongregationAssignmentKind.CongregationWork => input.WorkId > 0,
                CongregationAssignmentKind.ParishInstitution => input.ParishInstitutionId > 0,
                CongregationAssignmentKind.ParishMinistry => input.ParishId > 0,
                CongregationAssignmentKind.DiocesanInstitutionOrOffice or CongregationAssignmentKind.OtherExternal => !string.IsNullOrWhiteSpace(input.PlaceName),
                _ => true
            };
        }

        /// <summary>
        /// Tells whether only the target columns of the kind are filled (the CHECK of dbo.CongregationAssignment): no place for kinds 1 to 4, no country for kind 5, and no id
        /// of another kind.
        /// </summary>
        /// <param name="input">The assignment fields.</param>
        /// <returns>True when no column of another kind is filled.</returns>
        public static bool HasOnlyKindColumns(CongregationAssignmentFieldsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var kind = (CongregationAssignmentKind)input.AssignmentKind;
            bool hasPlace = input.PlaceName is not null || input.PlaceCity is not null || input.PlaceCountryId.HasValue;
            return (input.HouseId is null || kind == CongregationAssignmentKind.Residence)
                && (input.WorkId is null || kind == CongregationAssignmentKind.CongregationWork)
                && (input.ParishInstitutionId is null || kind == CongregationAssignmentKind.ParishInstitution)
                && (input.ParishId is null || kind == CongregationAssignmentKind.ParishMinistry)
                && (!hasPlace || kind is CongregationAssignmentKind.DiocesanInstitutionOrOffice or CongregationAssignmentKind.OtherExternal)
                && (input.PlaceCountryId is null || kind == CongregationAssignmentKind.OtherExternal);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationAssignmentDTO (the Add Assignment dialog): a member is given, and the shared assignment fields.
    /// </summary>
    public class CongregationAssignmentDTOValidator: AbstractValidator<CongregationAssignmentDTO>
    {
        /// <summary>
        /// Declares the rules of the Add Assignment dialog.
        /// </summary>
        public CongregationAssignmentDTOValidator()
        {
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(DPCommonMessages.MemberRequired);
            Include(new CongregationAssignmentFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationAssignmentUpdateDTO (the Edit Assignment dialog): an assignment is given, and the shared assignment fields.
    /// </summary>
    public class CongregationAssignmentUpdateDTOValidator: AbstractValidator<CongregationAssignmentUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the Edit Assignment dialog.
        /// </summary>
        public CongregationAssignmentUpdateDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            Include(new CongregationAssignmentFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationAssignmentEndDTO (the End Assignment dialog): an assignment and its end date, not in the future, are given. Whether the
    /// end is before the start and whether the assignment has already ended are rules of the procedure (-7, -97), because the start date is on the row.
    /// </summary>
    public class CongregationAssignmentEndDTOValidator: AbstractValidator<CongregationAssignmentEndDTO>
    {
        /// <summary>
        /// Declares the rules of the End Assignment dialog.
        /// </summary>
        public CongregationAssignmentEndDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            RuleFor(input => input.EndDate).NotNull().WithMessage(DPCommonMessages.EndDateRequired)
                .LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.EndDateInFuture);
        }
    }
}
