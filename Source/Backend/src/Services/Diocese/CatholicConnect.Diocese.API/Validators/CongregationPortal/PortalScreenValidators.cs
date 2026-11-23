namespace CatholicConnect.Diocese.API.Validators.CongregationPortal
{
    /// <summary>
    /// FluentValidation validator for PortalHouseQueryDTO (PortalHouse/GetHouses): the paging rules and a positive presence when given.
    /// </summary>
    public class PortalHouseQueryDTOValidator: AbstractValidator<PortalHouseQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the house list query.
        /// </summary>
        public PortalHouseQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationPortalMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalMemberQueryDTO (PortalMember/GetMembers): the paging rules, positive presence and house when given, a member status of 1 to 7.
    /// </summary>
    public class PortalMemberQueryDTOValidator: AbstractValidator<PortalMemberQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the member list query.
        /// </summary>
        public PortalMemberQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationPortalMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.HouseId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.HouseId.HasValue);
            RuleFor(input => input.MemberStatus).Must(status => status is >= (byte)CongregationMemberStatus.Active and <= (byte)CongregationMemberStatus.Deceased).WithMessage(DPCommonMessages.MemberStatusInvalid).When(input => input.MemberStatus.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalMemberFieldsDTO (the member form of the portal): the membership rules of DPCommon, a kind 1 to 4, first and last name, a date of birth not
    /// in the future, a valid e-mail (required: dbo.ReligiousPerson.Email is unique and NOT NULL), the lengths of the person columns. Whether the kind matches the congregation and
    /// the e-mail is free is checked by the procedure (422 / 409).
    /// </summary>
    public class PortalMemberFieldsDTOValidator: AbstractValidator<PortalMemberFieldsDTO>
    {
        /// <summary>
        /// Declares the rules of the member form.
        /// </summary>
        public PortalMemberFieldsDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationMemberFieldsDTOValidator());
            RuleFor(input => input.MemberKind).Must(kind => kind is >= (byte)CongregationMemberKind.Priest and <= (byte)CongregationMemberKind.Sister).WithMessage(CongregationPortalMessages.MemberKindInvalid);
            RuleFor(input => input.FirstName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(CongregationPortalMessages.FirstNameRequired).MaximumLength(CongregationPortalLimits.NameMaxLength).WithMessage(CongregationPortalMessages.FirstNameTooLong);
            RuleFor(input => input.LastName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(CongregationPortalMessages.LastNameRequired).MaximumLength(CongregationPortalLimits.NameMaxLength).WithMessage(CongregationPortalMessages.LastNameTooLong);
            RuleFor(input => input.DateOfBirth).NotNull().WithMessage(DPCommonMessages.DateOfBirthRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.DateOfBirthInFuture);
            RuleFor(input => input.Email).Must(email => !string.IsNullOrWhiteSpace(email)).WithMessage(DPCommonMessages.EmailRequired).MaximumLength(CongregationLimits.EmailMaxLength).WithMessage(DPCommonMessages.EmailInvalid).EmailAddress().WithMessage(DPCommonMessages.EmailInvalid);
            RuleFor(input => input.Mobile).MaximumLength(CongregationPortalLimits.MobileMaxLength).WithMessage(CongregationPortalMessages.MobileTooLong);
            RuleFor(input => input.AddressLine1).MaximumLength(CongregationLimits.AddressMaxLength).WithMessage(DPCommonMessages.AddressTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(CongregationLimits.AddressMaxLength).WithMessage(DPCommonMessages.AddressTooLong);
            RuleFor(input => input.City).MaximumLength(CongregationLimits.CityMaxLength).WithMessage(DPCommonMessages.CityTooLong);
            RuleFor(input => input.ZipCode).MaximumLength(CongregationPortalLimits.PersonZipMaxLength).WithMessage(DPCommonMessages.ZipTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalMemberDTO (PortalMember/SaveMember): the member form and a positive presence.
    /// </summary>
    public class PortalMemberDTOValidator: AbstractValidator<PortalMemberDTO>
    {
        /// <summary>
        /// Declares the rules of the Add Member form.
        /// </summary>
        public PortalMemberDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationPortalMessages.TransferDioceseRequired);
            Include(new PortalMemberFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalMemberUpdateDTO (PortalMember/UpdateMember): the member form and a positive member.
    /// </summary>
    public class PortalMemberUpdateDTOValidator: AbstractValidator<PortalMemberUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the Edit Member form.
        /// </summary>
        public PortalMemberUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.MemberRequired);
            Include(new PortalMemberFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalMemberTransferDTO (PortalMember/TransferMember): a member, a target diocese, a transfer date not in the future and a note of at most 1000
    /// characters. Whether the target is a present diocese in scope is checked by the procedure (422).
    /// </summary>
    public class PortalMemberTransferDTOValidator: AbstractValidator<PortalMemberTransferDTO>
    {
        /// <summary>
        /// Declares the rules of the Transfer dialog.
        /// </summary>
        public PortalMemberTransferDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.MemberRequired);
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationPortalMessages.TransferDioceseRequired);
            RuleFor(input => input.TransferDate).NotNull().WithMessage(CongregationPortalMessages.TransferDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(CongregationPortalMessages.TransferDateInFuture);
            RuleFor(input => input.Notes).MaximumLength(CongregationPortalLimits.TransferNotesMaxLength).WithMessage(CongregationPortalMessages.TransferNotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalFormationQueryDTO (PortalFormation/GetFormation): the paging rules, positive presence and stage when given.
    /// </summary>
    public class PortalFormationQueryDTOValidator: AbstractValidator<PortalFormationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the formation list query.
        /// </summary>
        public PortalFormationQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationPortalMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.FormationStageId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.FormationStageId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalFormationRowDTO (PortalFormation/SaveMemberFormation): a member, a positive row id when given, a stage, institution and head (required,
    /// limited), both dates not in the future and in order, a place of at most 150 characters.
    /// </summary>
    public class PortalFormationRowDTOValidator: AbstractValidator<PortalFormationRowDTO>
    {
        /// <summary>
        /// Declares the rules of the formation dialog.
        /// </summary>
        public PortalFormationRowDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(DPCommonMessages.MemberRequired);
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.Id.HasValue);
            RuleFor(input => input.FormationStageId).GreaterThan(0).WithMessage(DPCommonMessages.FormationStageRequired);
            RuleFor(input => input.Institution).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(CongregationPortalMessages.InstitutionRequired).MaximumLength(CongregationPortalLimits.InstitutionMaxLength).WithMessage(CongregationPortalMessages.InstitutionTooLong);
            RuleFor(input => input.HeadOfInstitution).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(CongregationPortalMessages.HeadOfInstitutionRequired).MaximumLength(CongregationPortalLimits.HeadOfInstitutionMaxLength).WithMessage(CongregationPortalMessages.HeadOfInstitutionTooLong);
            RuleFor(input => input.DateFrom).NotNull().WithMessage(DPCommonMessages.FormationDatesRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.FormationDateInFuture);
            RuleFor(input => input.DateTo).NotNull().WithMessage(DPCommonMessages.FormationDatesRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.FormationDateInFuture);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(DPCommonMessages.FormationDateOrder).When(input => input.DateFrom.HasValue && input.DateTo.HasValue);
            RuleFor(input => input.Place).MaximumLength(CongregationPortalLimits.PlaceMaxLength).WithMessage(CongregationPortalMessages.PlaceTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalAssignmentQueryDTO (PortalAssignment/GetAssignments): the paging rules, positive presence and member when given, a kind 1 to 6, a status
    /// 1 to 4 and an approval 1 to 3.
    /// </summary>
    public class PortalAssignmentQueryDTOValidator: AbstractValidator<PortalAssignmentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the assignment list query.
        /// </summary>
        public PortalAssignmentQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationPortalMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(DPCommonMessages.MemberRequired).When(input => input.MemberId.HasValue);
            RuleFor(input => input.AssignmentKind).Must(kind => kind is >= (byte)CongregationAssignmentKind.Residence and <= (byte)CongregationAssignmentKind.OtherExternal).WithMessage(DPCommonMessages.AssignmentKindInvalid).When(input => input.AssignmentKind.HasValue);
            RuleFor(input => input.Status).Must(status => status is >= (byte)CongregationAssignmentStatus.Current and <= (byte)CongregationAssignmentStatus.Ended).WithMessage(DPCommonMessages.StatusFilterInvalid).When(input => input.Status.HasValue);
            RuleFor(input => input.ApprovalStatus).Must(status => status is >= (byte)CongregationApprovalStatus.Pending and <= (byte)CongregationApprovalStatus.Declined).WithMessage(CongregationPortalMessages.ApprovalStatusInvalid).When(input => input.ApprovalStatus.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalAbsenceQueryDTO (PortalAbsence/GetAbsences): the paging rules, positive presence and member when given, a status 1 to 4.
    /// </summary>
    public class PortalAbsenceQueryDTOValidator: AbstractValidator<PortalAbsenceQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the absence list query.
        /// </summary>
        public PortalAbsenceQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationPortalMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(DPCommonMessages.MemberRequired).When(input => input.MemberId.HasValue);
            RuleFor(input => input.Status).Must(status => status is >= (byte)CongregationAbsenceStatus.Planned and <= (byte)CongregationAbsenceStatus.Returned).WithMessage(DPCommonMessages.StatusFilterInvalid).When(input => input.Status.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalAbsenceOptionQueryDTO (PortalAbsence/GetAbsenceOptions): a positive presence when given.
    /// </summary>
    public class PortalAbsenceOptionQueryDTOValidator: AbstractValidator<PortalAbsenceOptionQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the absence options query.
        /// </summary>
        public PortalAbsenceOptionQueryDTOValidator()
        {
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationPortalMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalWorkQueryDTO (PortalWork/GetWorks): the paging rules, positive presence and work type when given.
    /// </summary>
    public class PortalWorkQueryDTOValidator: AbstractValidator<PortalWorkQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the work list query.
        /// </summary>
        public PortalWorkQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationPortalMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.WorkTypeId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.WorkTypeId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalWorkOptionQueryDTO (PortalWork/GetWorkOptions): a positive presence when given and a search text that fits the procedure parameter.
    /// </summary>
    public class PortalWorkOptionQueryDTOValidator: AbstractValidator<PortalWorkOptionQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the work options query.
        /// </summary>
        public PortalWorkOptionQueryDTOValidator()
        {
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationPortalMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalParishQueryDTO (PortalParish/GetParishes): the paging rules, a positive presence when given, a link kind 1 or 2, a status 1 or 2 and an
    /// approval 1 to 3.
    /// </summary>
    public class PortalParishQueryDTOValidator: AbstractValidator<PortalParishQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the parish link list query.
        /// </summary>
        public PortalParishQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationPortalMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.LinkKind).Must(kind => kind is (byte)CongregationLinkKind.ServesIn or (byte)CongregationLinkKind.Entrusted).WithMessage(CongregationPortalMessages.LinkKindInvalid).When(input => input.LinkKind.HasValue);
            RuleFor(input => input.Status).Must(status => status is (byte)CongregationParishStatus.Current or (byte)CongregationParishStatus.Ended).WithMessage(DPCommonMessages.StatusFilterInvalid).When(input => input.Status.HasValue);
            RuleFor(input => input.ApprovalStatus).Must(status => status is >= (byte)CongregationApprovalStatus.Pending and <= (byte)CongregationApprovalStatus.Declined).WithMessage(CongregationPortalMessages.ApprovalStatusInvalid).When(input => input.ApprovalStatus.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalParishProposeDTO (PortalParish/ProposeParish): a presence, a parish, a link kind 1 or 2, a start date not in the future and a note of at
    /// most 1000 characters. Entrusted on a women's congregation and an existing link are refused by the procedure (422 / 409).
    /// </summary>
    public class PortalParishProposeDTOValidator: AbstractValidator<PortalParishProposeDTO>
    {
        /// <summary>
        /// Declares the rules of the Propose Parish dialog.
        /// </summary>
        public PortalParishProposeDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationPortalMessages.TransferDioceseRequired);
            RuleFor(input => input.ParishId).GreaterThan(0).WithMessage(CongregationPortalMessages.ParishRequired);
            RuleFor(input => input.LinkKind).Must(kind => kind is (byte)CongregationLinkKind.ServesIn or (byte)CongregationLinkKind.Entrusted).WithMessage(CongregationPortalMessages.LinkKindInvalid);
            RuleFor(input => input.StartedOn).NotNull().WithMessage(CongregationPortalMessages.StartedOnRequired);
            RuleFor(input => input.Notes).MaximumLength(CongregationLimits.NotesMaxLength).WithMessage(DPCommonMessages.RequestNotesTooLong);
        }
    }
}
