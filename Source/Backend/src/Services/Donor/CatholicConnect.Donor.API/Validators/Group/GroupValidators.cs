namespace CatholicConnect.Donor.API.Validators.Group
{
    /// <summary>
    /// FluentValidation validator for GroupCreateDTO (Add Group; legacy my-group.js, now on the server): name required, at most 100 characters;
    /// purpose required, at most 1000 characters (the columns of Donor.GroupsDetails).
    /// </summary>
    public class GroupCreateDTOValidator: AbstractValidator<GroupCreateDTO>
    {
        /// <summary>
        /// Declares the rules of Add Group.
        /// </summary>
        public GroupCreateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.GroupName).NotEmpty().WithMessage(DonorMessages.GroupNameRequired).MaximumLength(GroupLimits.NameMaxLength).WithMessage(DonorMessages.GroupNameTooLong);
            RuleFor(input => input.Purpose).NotEmpty().WithMessage(DonorMessages.PurposeRequired).MaximumLength(GroupLimits.PurposeMaxLength).WithMessage(DonorMessages.PurposeTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for GroupUpdateDTO (Edit Group): a group id greater than zero and the name and purpose rules of Add Group.
    /// </summary>
    public class GroupUpdateDTOValidator: AbstractValidator<GroupUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of Edit Group.
        /// </summary>
        public GroupUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.GroupId).GreaterThan(0).WithMessage(DonorMessages.GroupRequired);
            RuleFor(input => input.GroupName).NotEmpty().WithMessage(DonorMessages.GroupNameRequired).MaximumLength(GroupLimits.NameMaxLength).WithMessage(DonorMessages.GroupNameTooLong);
            RuleFor(input => input.Purpose).NotEmpty().WithMessage(DonorMessages.PurposeRequired).MaximumLength(GroupLimits.PurposeMaxLength).WithMessage(DonorMessages.PurposeTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for GroupQueryDTO (Created Groups, Referred Groups): the shared paging, search and sort rules.
    /// </summary>
    public class GroupQueryDTOValidator: AbstractValidator<GroupQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the group list queries.
        /// </summary>
        public GroupQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for GroupIdDTO (Exit, MarkRead): a group id greater than zero.
    /// </summary>
    public class GroupIdDTOValidator: AbstractValidator<GroupIdDTO>
    {
        /// <summary>
        /// Declares the rule of a group action.
        /// </summary>
        public GroupIdDTOValidator()
        {
            RuleFor(input => input.GroupId).GreaterThan(0).WithMessage(DonorMessages.GroupRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for GroupRespondDTO (Join / Reject): a group id greater than zero.
    /// </summary>
    public class GroupRespondDTOValidator: AbstractValidator<GroupRespondDTO>
    {
        /// <summary>
        /// Declares the rule of the answer to an invitation.
        /// </summary>
        public GroupRespondDTOValidator()
        {
            RuleFor(input => input.GroupId).GreaterThan(0).WithMessage(DonorMessages.GroupRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for GroupInviteDTO (legacy validateMultipleMailId, now on the server): a group id greater than zero and 1 to
    /// 50 distinct e-mail addresses, each a valid address of at most 50 characters (Donor.DonorGroupMembers.Email varchar(50)).
    /// </summary>
    public class GroupInviteDTOValidator: AbstractValidator<GroupInviteDTO>
    {
        /// <summary>
        /// Declares the rules of an invitation.
        /// </summary>
        public GroupInviteDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.GroupId).GreaterThan(0).WithMessage(DonorMessages.GroupRequired);
            RuleFor(input => input.Emails).NotNull().WithMessage(DonorMessages.InviteEmailsRequired).Must(emails => emails.Count >= GroupLimits.InviteMin).WithMessage(DonorMessages.InviteEmailsRequired).Must(emails => emails.Count <= GroupLimits.InviteMax).WithMessage(DonorMessages.InviteEmailsTooMany).Must(emails => emails.Select(email => (email ?? string.Empty).Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == emails.Count).WithMessage(DonorMessages.InviteEmailsDuplicate);
            RuleForEach(input => input.Emails).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(DonorMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(DonorMessages.EmailTooLong).Matches(AuthenticationLimits.EmailPattern).WithMessage(DonorMessages.EmailInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for GroupMembersDTO (the members table): a group id greater than zero, 1 to 100 rows, no member twice, each
    /// with a member id greater than zero and a relation type that is empty, 101 Mother or 102 Father (legacy offer).
    /// </summary>
    public class GroupMembersDTOValidator: AbstractValidator<GroupMembersDTO>
    {
        /// <summary>
        /// Declares the rules of a members save.
        /// </summary>
        public GroupMembersDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.GroupId).GreaterThan(0).WithMessage(DonorMessages.GroupRequired);
            RuleFor(input => input.Members).NotNull().WithMessage(DonorMessages.MembersRequired).Must(members => members.Count >= GroupLimits.MembersMin).WithMessage(DonorMessages.MembersRequired).Must(members => members.Count <= GroupLimits.MembersMax).WithMessage(DonorMessages.MembersTooMany).Must(members => members.Select(member => member.MemberId).Distinct().Count() == members.Count).WithMessage(DonorMessages.MembersDuplicate);
            RuleForEach(input => input.Members).ChildRules(member =>
            {
                member.RuleFor(row => row.MemberId).GreaterThan(0).WithMessage(DonorMessages.MemberRequired);
                member.RuleFor(row => row.RelationType).Must(type => type is null or GroupLimits.RelationMother or GroupLimits.RelationFather).WithMessage(DonorMessages.RelationTypeInvalid);
            });
        }
    }
}
