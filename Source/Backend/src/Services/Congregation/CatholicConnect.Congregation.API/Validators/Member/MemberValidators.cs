namespace CatholicConnect.Congregation.API.Validators.Member
{
    /// <summary>
    /// FluentValidation validator for MemberQueryDTO (Member/GetMembers): the paging rules, positive presence and house when given, a member status of 1 to 7.
    /// </summary>
    public class MemberQueryDTOValidator: AbstractValidator<MemberQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the member list query.
        /// </summary>
        public MemberQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.HouseId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.HouseId.HasValue);
            RuleFor(input => input.MemberStatus).Must(status => status is >= (byte)CongregationMemberStatus.Active and <= (byte)CongregationMemberStatus.Deceased).WithMessage(DPCommonMessages.MemberStatusInvalid).When(input => input.MemberStatus.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for MemberFieldsDTO (the member form of the portal): the membership rules of DPCommon, a kind 1 to 4, first and last name, a date of birth not
    /// in the future, a valid e-mail (required: dbo.ReligiousPerson.Email is unique and NOT NULL), the lengths of the person columns. Whether the kind matches the congregation and
    /// the e-mail is free is checked by the procedure (422 / 409).
    /// </summary>
    public class MemberFieldsDTOValidator: AbstractValidator<MemberFieldsDTO>
    {
        /// <summary>
        /// Declares the rules of the member form.
        /// </summary>
        public MemberFieldsDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationMemberFieldsDTOValidator());
            RuleFor(input => input.MemberKind).Must(kind => kind is >= (byte)CongregationMemberKind.Priest and <= (byte)CongregationMemberKind.Sister).WithMessage(CongregationMessages.MemberKindInvalid);
            RuleFor(input => input.FirstName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(CongregationMessages.FirstNameRequired).MaximumLength(CongregationPortalLimits.NameMaxLength).WithMessage(CongregationMessages.FirstNameTooLong);
            RuleFor(input => input.LastName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(CongregationMessages.LastNameRequired).MaximumLength(CongregationPortalLimits.NameMaxLength).WithMessage(CongregationMessages.LastNameTooLong);
            RuleFor(input => input.DateOfBirth).NotNull().WithMessage(DPCommonMessages.DateOfBirthRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.DateOfBirthInFuture);
            RuleFor(input => input.Email).Must(email => !string.IsNullOrWhiteSpace(email)).WithMessage(DPCommonMessages.EmailRequired).MaximumLength(CongregationLimits.EmailMaxLength).WithMessage(DPCommonMessages.EmailInvalid).EmailAddress().WithMessage(DPCommonMessages.EmailInvalid);
            RuleFor(input => input.Mobile).MaximumLength(CongregationPortalLimits.MobileMaxLength).WithMessage(CongregationMessages.MobileTooLong);
            RuleFor(input => input.AddressLine1).MaximumLength(CongregationLimits.AddressMaxLength).WithMessage(DPCommonMessages.AddressTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(CongregationLimits.AddressMaxLength).WithMessage(DPCommonMessages.AddressTooLong);
            RuleFor(input => input.City).MaximumLength(CongregationLimits.CityMaxLength).WithMessage(DPCommonMessages.CityTooLong);
            RuleFor(input => input.ZipCode).MaximumLength(CongregationPortalLimits.PersonZipMaxLength).WithMessage(DPCommonMessages.ZipTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for MemberDTO (Member/SaveMember): the member form and a positive presence.
    /// </summary>
    public class MemberDTOValidator: AbstractValidator<MemberDTO>
    {
        /// <summary>
        /// Declares the rules of the Add Member form.
        /// </summary>
        public MemberDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationMessages.TransferDioceseRequired);
            Include(new MemberFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for MemberUpdateDTO (Member/UpdateMember): the member form and a positive member.
    /// </summary>
    public class MemberUpdateDTOValidator: AbstractValidator<MemberUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the Edit Member form.
        /// </summary>
        public MemberUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.MemberRequired);
            Include(new MemberFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for MemberTransferDTO (Member/TransferMember): a member, a target diocese, a transfer date not in the future and a note of at most 1000
    /// characters. Whether the target is a present diocese in scope is checked by the procedure (422).
    /// </summary>
    public class MemberTransferDTOValidator: AbstractValidator<MemberTransferDTO>
    {
        /// <summary>
        /// Declares the rules of the Transfer dialog.
        /// </summary>
        public MemberTransferDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.MemberRequired);
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationMessages.TransferDioceseRequired);
            RuleFor(input => input.TransferDate).NotNull().WithMessage(CongregationMessages.TransferDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(CongregationMessages.TransferDateInFuture);
            RuleFor(input => input.Notes).MaximumLength(CongregationPortalLimits.TransferNotesMaxLength).WithMessage(CongregationMessages.TransferNotesTooLong);
        }
    }
}
