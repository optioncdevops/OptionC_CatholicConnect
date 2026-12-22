namespace CatholicConnect.Diocese.API.Validators.Ministry
{
    /// <summary>
    /// Validates one member of a ministry body: the person, the role, the dates and the status. The server stays authoritative (the procedure re-checks the person against the diocese
    /// and the dates against the establishment date); this gives the form its early, field-level answers.
    /// </summary>
    public class MinistryMemberDTOValidator: AbstractValidator<MinistryMemberDTO>
    {
        /// <summary>
        /// Initializes the member rules.
        /// </summary>
        public MinistryMemberDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(member => member.UserId).GreaterThan(0).WithMessage(DioceseMessages.MinistryMemberPersonRequired);
            RuleFor(member => member.ManagementRoleId).GreaterThan(0).WithMessage(DioceseMessages.MinistryMemberRoleRequired);
            RuleFor(member => member.DateFrom).Must(date => date != default).WithMessage(DioceseMessages.MinistryMemberJoinedRequired).Must(date => date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.MinistryMemberJoinedInFuture);
            RuleFor(member => member.Status).InclusiveBetween(MinistryLimits.MemberActive, MinistryLimits.MemberExit).WithMessage(DioceseMessages.MinistryMemberStatusInvalid);
            RuleFor(member => member.DateTo).NotNull().WithMessage(DioceseMessages.MinistryMemberExitMismatch).When(member => member.Status == MinistryLimits.MemberExit);
            RuleFor(member => member.DateTo).Null().WithMessage(DioceseMessages.MinistryMemberExitMismatch).When(member => member.Status != MinistryLimits.MemberExit);
            RuleFor(member => member.DateTo).Must(date => date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.MinistryMemberExitInFuture).When(member => member.DateTo is not null);
            RuleFor(member => member).Must(member => member.DateTo is null || member.DateTo.Value.Date >= member.DateFrom.Date).WithMessage(DioceseMessages.MinistryMemberExitBeforeJoiningForm);
        }
    }

    /// <summary>
    /// Validates the columns every ministry save sends: the body and its optional member list.
    /// </summary>
    public class MinistryBaseDTOValidator: AbstractValidator<MinistryBaseDTO>
    {
        /// <summary>
        /// Initializes the body and member-list rules.
        /// </summary>
        public MinistryBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.MinistryNameRequired).MaximumLength(MinistryLimits.NameMaxLength).WithMessage(DioceseMessages.MinistryNameTooLong).MustBeNameText(DioceseMessages.NameTextInvalid);
            RuleFor(input => input.EstablishedOn).Must(date => date != default).WithMessage(DioceseMessages.MinistryEstablishedRequired).Must(date => date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.MinistryEstablishedInFuture);
            RuleFor(input => input.Vision).MaximumLength(MinistryLimits.TextMaxLength).WithMessage(DioceseMessages.MinistryVisionTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.Mission).MaximumLength(MinistryLimits.TextMaxLength).WithMessage(DioceseMessages.MinistryMissionTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.Description).MaximumLength(MinistryLimits.TextMaxLength).WithMessage(DioceseMessages.MinistryDescriptionTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            When(input => input.Members is not null, () =>
            {
                RuleFor(input => input.Members!).Must(members => members.Count <= MinistryLimits.MaxMembers).WithMessage(DioceseMessages.MinistryMembersTooMany);
                RuleForEach(input => input.Members!).NotNull().WithMessage(DioceseMessages.MinistryMemberPersonRequired).SetValidator(new MinistryMemberDTOValidator());
                RuleFor(input => input).Must(input => input.Members!.All(member => member is null || member.DateFrom.Date >= input.EstablishedOn.Date)).WithMessage(DioceseMessages.MinistryMemberJoinedBeforeEstablishedForm);
                RuleFor(input => input.Members!).Must(members => members.Where(member => member is not null).Select(member => (member.UserId, member.ManagementRoleId)).Distinct().Count() == members.Count(member => member is not null)).WithMessage(DioceseMessages.MinistryMemberDuplicateForm);
            });
        }
    }

    /// <summary>
    /// Validates the body of an add: the shared body rules.
    /// </summary>
    public class MinistryDTOValidator: AbstractValidator<MinistryDTO>
    {
        /// <summary>
        /// Initializes the add rules.
        /// </summary>
        public MinistryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new MinistryBaseDTOValidator());
        }
    }

    /// <summary>
    /// Validates the body of an update: the shared body rules and the identifier.
    /// </summary>
    public class MinistryUpdateDTOValidator: AbstractValidator<MinistryUpdateDTO>
    {
        /// <summary>
        /// Initializes the update rules.
        /// </summary>
        public MinistryUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new MinistryBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.MinistryIdRequired);
        }
    }

    /// <summary>
    /// Validates the paging, search and sort of the ministry list.
    /// </summary>
    public class MinistryQueryDTOValidator: AbstractValidator<MinistryQueryDTO>
    {
        /// <summary>
        /// Initializes the list-query rules.
        /// </summary>
        public MinistryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// Validates the query of the "Ministries" page: the shared paging rules and a kind that is one of the four, or none.
    /// </summary>
    public class MinistryOverviewQueryDTOValidator: AbstractValidator<MinistryOverviewQueryDTO>
    {
        /// <summary>
        /// Initializes the rules of the "Ministries" page query.
        /// </summary>
        public MinistryOverviewQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Kind).Must(kind => kind is null || Enum.IsDefined(typeof(MinistryKind), kind.Value)).WithMessage(DioceseMessages.MinistryKindInvalid);
        }
    }

    /// <summary>
    /// Validates the search of the people a member may be chosen from.
    /// </summary>
    public class MinistryPersonQueryDTOValidator: AbstractValidator<MinistryPersonQueryDTO>
    {
        /// <summary>
        /// Initializes the person-search rules.
        /// </summary>
        public MinistryPersonQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(query => query.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
            RuleFor(query => query.PageSize).InclusiveBetween(1, MinistryLimits.MaxPersonRows).WithMessage(DioceseMessages.MinistryPersonRowsInvalid);
        }
    }
}
