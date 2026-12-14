namespace CatholicConnect.Parish.API.Validators.FamilyFormation
{
    /// <summary>
    /// FluentValidation validator for FamilyFormationDTO (the request form): one to FamilyFormationLimits.MaxMembers members, each once, each with a member and
    /// a relationship, a head who is one of them, a positive partner parish when one is named, a destination, the new family's name, home phone, e-mail and
    /// address (the rules of the family form), an optional proposed date not in the past and the remarks. Whether the members are eligible and of the caller's
    /// or the partner parish, whether the head is an adult and whether the relationships can head a family are business rules of the procedure (script 895).
    /// </summary>
    public class FamilyFormationDTOValidator: AbstractValidator<FamilyFormationDTO>
    {
        /// <summary>
        /// Declares the rules of the request form.
        /// </summary>
        public FamilyFormationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Members).NotEmpty().WithMessage(ParishMessages.FamilyFormationMembersRequired)
                .Must(members => members.Count <= FamilyFormationLimits.MaxMembers).WithMessage(ParishMessages.FamilyFormationTooManyMembers)
                .Must(members => members.Select(member => member.MemberId).Distinct().Count() == members.Count).WithMessage(ParishMessages.FamilyFormationSameMember);
            RuleForEach(input => input.Members).ChildRules(member =>
            {
                member.RuleFor(row => row.MemberId).GreaterThan(0).WithMessage(ParishMessages.FamilyFormationMemberRequired);
                member.RuleFor(row => row.RelationshipTypeId).GreaterThan(0).WithMessage(ParishMessages.FamilyFormationRelationshipRequired);
            });
            RuleFor(input => input.HeadMemberId).Must((input, head) => head > 0 && input.Members?.Exists(member => member.MemberId == head) == true).WithMessage(ParishMessages.FamilyFormationHeadRequired);
            RuleFor(input => input.PartnerParishId).GreaterThan(0).WithMessage(ParishMessages.FamilyFormationPartnerParishRequired).When(input => input.PartnerParishId is not null);
            RuleFor(input => input.DestinationParishId).GreaterThan(0).WithMessage(ParishMessages.FamilyFormationDestinationRequired);
            RuleFor(input => input.FamilyName).NotEmpty().WithMessage(ParishMessages.FamilyNameRequired).MaximumLength(FamilyLimits.NameMaxLength).WithMessage(ParishMessages.FamilyNameTooLong);
            RuleFor(input => input.HomePhone).NotEmpty().WithMessage(ParishMessages.HomePhoneRequired).MaximumLength(FamilyLimits.PhoneMaxLength).WithMessage(ParishMessages.HomePhoneInvalid).Matches(ProfileLimits.PhonePattern).WithMessage(ParishMessages.HomePhoneInvalid).Must(phone => phone.Count(char.IsDigit) >= ProfileLimits.PhoneMinDigits).WithMessage(ParishMessages.HomePhoneInvalid);
            RuleFor(input => input.Email).NotEmpty().WithMessage(ParishMessages.ParishEmailRequired).MaximumLength(FamilyLimits.EmailMaxLength).WithMessage(ParishMessages.ParishEmailInvalid).EmailAddress().WithMessage(ParishMessages.ParishEmailInvalid);
            Include(new PhysicalAddressDTOValidator());
            RuleFor(input => input.ProposedOn).GreaterThanOrEqualTo(_ => DateTime.UtcNow.AddHours(-ParishPlaceLimits.EarliestUtcOffsetHours).Date)
                .WithMessage(ParishMessages.FamilyFormationProposedDatePast).When(input => input.ProposedOn is not null);
            RuleFor(input => input.Remarks).MaximumLength(FamilyFormationLimits.RemarksMaxLength).WithMessage(ParishMessages.FamilyFormationRemarksTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyFormationQueryDTO (the grid): the shared paging, search and sort rules, a known list and a known status.
    /// </summary>
    public class FamilyFormationQueryDTOValidator: AbstractValidator<FamilyFormationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public FamilyFormationQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.Box).IsInEnum().WithMessage(ParishMessages.FamilyFormationBoxInvalid);
            RuleFor(query => query.Status).IsInEnum().WithMessage(ParishMessages.FamilyFormationStatusInvalid).When(query => query.Status is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyFormationPickerQueryDTO (the member, parish and household pickers): the shared paging, search and sort rules.
    /// </summary>
    public class FamilyFormationPickerQueryDTOValidator: AbstractValidator<FamilyFormationPickerQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the picker query.
        /// </summary>
        public FamilyFormationPickerQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyFormationPartnerCandidateQueryDTO (the member picker of the other parish): the shared paging, search and sort rules
    /// and a positive parish.
    /// </summary>
    public class FamilyFormationPartnerCandidateQueryDTOValidator: AbstractValidator<FamilyFormationPartnerCandidateQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the picker query.
        /// </summary>
        public FamilyFormationPartnerCandidateQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.ParishId).GreaterThan(0).WithMessage(ParishMessages.FamilyFormationPartnerParishRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyFormationItemDTO (the cancel): a positive request.
    /// </summary>
    public class FamilyFormationItemDTOValidator: AbstractValidator<FamilyFormationItemDTO>
    {
        /// <summary>
        /// Declares the rule of the request.
        /// </summary>
        public FamilyFormationItemDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.FamilyFormationInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyFormationRejectDTO (the rejection): a positive request and a required reason of at most
    /// FamilyFormationLimits.NoteMaxLength.
    /// </summary>
    public class FamilyFormationRejectDTOValidator: AbstractValidator<FamilyFormationRejectDTO>
    {
        /// <summary>
        /// Declares the rules of a rejection.
        /// </summary>
        public FamilyFormationRejectDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.FamilyFormationInvalid);
            RuleFor(input => input.Note).NotEmpty().WithMessage(ParishMessages.FamilyFormationNoteRequired)
                .Must(note => !string.IsNullOrWhiteSpace(note)).WithMessage(ParishMessages.FamilyFormationNoteRequired)
                .MaximumLength(FamilyFormationLimits.NoteMaxLength).WithMessage(ParishMessages.FamilyFormationNoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyFormationApprovalDTO (the approval): a positive request, an optional note of at most
    /// FamilyFormationLimits.NoteMaxLength, an optional family code of at most FamilyLimits.CodeMaxLength and an optional positive household. Whether a code is
    /// required (manual codes) and the household belongs to the destination are business rules of the procedure.
    /// </summary>
    public class FamilyFormationApprovalDTOValidator: AbstractValidator<FamilyFormationApprovalDTO>
    {
        /// <summary>
        /// Declares the rules of an approval.
        /// </summary>
        public FamilyFormationApprovalDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.FamilyFormationInvalid);
            RuleFor(input => input.Note).MaximumLength(FamilyFormationLimits.NoteMaxLength).WithMessage(ParishMessages.FamilyFormationNoteTooLong);
            RuleFor(input => input.NewFamilyCode).MaximumLength(FamilyLimits.CodeMaxLength).WithMessage(ParishMessages.FamilyFormationFamilyCodeTooLong);
            RuleFor(input => input.HouseholdId).GreaterThan(0).WithMessage(ParishMessages.FamilyFormationHouseholdInvalid).When(input => input.HouseholdId is not null);
        }
    }
}
