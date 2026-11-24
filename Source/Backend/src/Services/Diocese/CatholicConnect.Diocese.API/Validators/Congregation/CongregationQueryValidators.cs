namespace CatholicConnect.Diocese.API.Validators.Congregation
{
    /// <summary>
    /// FluentValidation validator for CongregationPresenceQueryDTO (the Congregations tab): the shared paging, search and sort rules and a valid status filter. The
    /// form validators of the congregation pages live in DPCommon.Application.
    /// </summary>
    public class CongregationPresenceQueryDTOValidator: AbstractValidator<CongregationPresenceQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationPresenceQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Status).Must(status => status is (byte)CongregationPresenceStatus.Active or (byte)CongregationPresenceStatus.Withdrawn).WithMessage(DPCommonMessages.CongregationStatusInvalid).When(input => input.Status.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationMasterQueryDTO (the master search of the Add Congregation dialog): the search text fits the procedure parameter.
    /// </summary>
    public class CongregationMasterQueryDTOValidator: AbstractValidator<CongregationMasterQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the master search.
        /// </summary>
        public CongregationMasterQueryDTOValidator()
        {
            RuleFor(input => input.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationRequestQueryDTO (the My Requests tab): the shared paging, search and sort rules and a valid status filter.
    /// </summary>
    public class CongregationRequestQueryDTOValidator: AbstractValidator<CongregationRequestQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationRequestQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Status).Must(status => status is >= (byte)CongregationRequestStatus.Pending and <= (byte)CongregationRequestStatus.Withdrawn).WithMessage(DPCommonMessages.CongregationStatusInvalid).When(input => input.Status.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationHouseQueryDTO (the Houses tab): a presence is given and the shared paging, search and sort rules.
    /// </summary>
    public class CongregationHouseQueryDTOValidator: AbstractValidator<CongregationHouseQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationHouseQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired);
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationParishQueryDTO (the Parishes tab): a presence is given, the shared paging, search and sort rules, and valid kind and
    /// status filters.
    /// </summary>
    public class CongregationParishQueryDTOValidator: AbstractValidator<CongregationParishQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationParishQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired);
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.LinkKind).Must(kind => kind is (byte)CongregationLinkKind.ServesIn or (byte)CongregationLinkKind.Entrusted).WithMessage(DPCommonMessages.LinkKindInvalid).When(input => input.LinkKind.HasValue);
            RuleFor(input => input.Status).Must(status => status is (byte)CongregationParishStatus.Current or (byte)CongregationParishStatus.Ended).WithMessage(DPCommonMessages.CongregationStatusInvalid).When(input => input.Status.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationParishOptionQueryDTO (the parish search): a presence is a valid identifier when given and the search text fits the
    /// procedure parameter.
    /// </summary>
    public class CongregationParishOptionQueryDTOValidator: AbstractValidator<CongregationParishOptionQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the parish search.
        /// </summary>
        public CongregationParishOptionQueryDTOValidator()
        {
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationDocumentQueryDTO (the Documents tab): a presence is given, the shared paging, search and sort rules, and a valid type
    /// filter.
    /// </summary>
    public class CongregationDocumentQueryDTOValidator: AbstractValidator<CongregationDocumentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationDocumentQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired);
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.DocumentTypeId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.DocumentTypeId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationMemberQueryDTO (the Members tab): a presence is given, the shared paging, search and sort rules, and a valid status filter.
    /// </summary>
    public class CongregationMemberQueryDTOValidator: AbstractValidator<CongregationMemberQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationMemberQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired);
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.MemberStatus).Must(status => status is >= (byte)CongregationMemberStatus.Active and <= (byte)CongregationMemberStatus.Deceased).WithMessage(DPCommonMessages.MemberStatusInvalid).When(input => input.MemberStatus.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationFormationQueryDTO (the Formation tab): a presence is given, the shared paging, search and sort rules, and a valid stage
    /// filter.
    /// </summary>
    public class CongregationFormationQueryDTOValidator: AbstractValidator<CongregationFormationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationFormationQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired);
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.FormationStageId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.FormationStageId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationMemberPersonQueryDTO (the person search of the Add Member dialog): the search text fits the procedure parameter.
    /// </summary>
    public class CongregationMemberPersonQueryDTOValidator: AbstractValidator<CongregationMemberPersonQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the person search.
        /// </summary>
        public CongregationMemberPersonQueryDTOValidator()
        {
            RuleFor(input => input.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationAssignmentQueryDTO (the Assignments tabs): exactly one of a presence and a member is given, the shared paging, search and
    /// sort rules, and valid kind and status filters.
    /// </summary>
    public class CongregationAssignmentQueryDTOValidator: AbstractValidator<CongregationAssignmentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationAssignmentQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input).Must(input => (input.PresenceId > 0) != (input.MemberId > 0)).WithName(nameof(CongregationAssignmentQueryDTO.PresenceId)).WithMessage(DPCommonMessages.PresenceOrMemberRequired);
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.AssignmentKind).Must(kind => kind is >= (byte)CongregationAssignmentKind.Residence and <= (byte)CongregationAssignmentKind.OtherExternal).WithMessage(DPCommonMessages.AssignmentKindInvalid).When(input => input.AssignmentKind.HasValue);
            RuleFor(input => input.Status).Must(status => status is >= (byte)CongregationAssignmentStatus.Current and <= (byte)CongregationAssignmentStatus.Ended).WithMessage(DPCommonMessages.StatusFilterInvalid).When(input => input.Status.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationAssignmentTargetQueryDTO (the target select of the assignment dialog): a presence and a kind 1 to 6 are given and the
    /// search text fits the procedure parameter.
    /// </summary>
    public class CongregationAssignmentTargetQueryDTOValidator: AbstractValidator<CongregationAssignmentTargetQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the target search.
        /// </summary>
        public CongregationAssignmentTargetQueryDTOValidator()
        {
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired);
            RuleFor(input => input.AssignmentKind).Must(kind => kind is >= (byte)CongregationAssignmentKind.Residence and <= (byte)CongregationAssignmentKind.OtherExternal).WithMessage(DPCommonMessages.AssignmentKindInvalid);
            RuleFor(input => input.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationAbsenceQueryDTO (the Away And Abroad tabs): exactly one of a presence and a member is given, the shared paging, search and
    /// sort rules, and a valid status filter.
    /// </summary>
    public class CongregationAbsenceQueryDTOValidator: AbstractValidator<CongregationAbsenceQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationAbsenceQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input).Must(input => (input.PresenceId > 0) != (input.MemberId > 0)).WithName(nameof(CongregationAbsenceQueryDTO.PresenceId)).WithMessage(DPCommonMessages.PresenceOrMemberRequired);
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Status).Must(status => status is >= (byte)CongregationAbsenceStatus.Planned and <= (byte)CongregationAbsenceStatus.Returned).WithMessage(DPCommonMessages.StatusFilterInvalid).When(input => input.Status.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationWorkQueryDTO (the Works tab): a presence is given, the shared paging, search and sort rules, and a valid work type filter.
    /// </summary>
    public class CongregationWorkQueryDTOValidator: AbstractValidator<CongregationWorkQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationWorkQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired);
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.WorkTypeId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.WorkTypeId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationWorkOptionsQueryDTO (the work options): the search text fits the procedure parameter.
    /// </summary>
    public class CongregationWorkOptionsQueryDTOValidator: AbstractValidator<CongregationWorkOptionsQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the work search.
        /// </summary>
        public CongregationWorkOptionsQueryDTOValidator()
        {
            RuleFor(input => input.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
        }
    }
}
