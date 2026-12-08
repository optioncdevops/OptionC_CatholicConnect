namespace CatholicConnect.JobPortal.API.Validators.Invitation
{
    /// <summary>
    /// FluentValidation validator for MyInvitationQueryDTO (My Invitations, PHASE.md D7-17): the page number of the shared paging rules and a page size of 1 to
    /// InvitationLimits.PageSizeMax. Always newest first; no search or sort is read.
    /// </summary>
    public class MyInvitationQueryDTOValidator: AbstractValidator<MyInvitationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the My Invitations query.
        /// </summary>
        public MyInvitationQueryDTOValidator()
        {
            RuleFor(query => query.PageNumber).GreaterThanOrEqualTo(Paging.DefaultPageNumber).WithMessage(ValidationMessages.PageNumberInvalid).LessThanOrEqualTo(Paging.MaxPageNumber).WithMessage(ValidationMessages.PageNumberTooLarge);
            RuleFor(query => query.PageSize).InclusiveBetween(Paging.MinPageSize, InvitationLimits.PageSizeMax).WithMessage(JobPortalMessages.SeekerPageSizeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for BlockedEmployerQueryDTO (Blocked Employers, PHASE.md D7-17): the page number of the shared paging rules and a page size of 1
    /// to InvitationLimits.PageSizeMax. Always newest first.
    /// </summary>
    public class BlockedEmployerQueryDTOValidator: AbstractValidator<BlockedEmployerQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Blocked Employers query.
        /// </summary>
        public BlockedEmployerQueryDTOValidator()
        {
            RuleFor(query => query.PageNumber).GreaterThanOrEqualTo(Paging.DefaultPageNumber).WithMessage(ValidationMessages.PageNumberInvalid).LessThanOrEqualTo(Paging.MaxPageNumber).WithMessage(ValidationMessages.PageNumberTooLarge);
            RuleFor(query => query.PageSize).InclusiveBetween(Paging.MinPageSize, InvitationLimits.PageSizeMax).WithMessage(JobPortalMessages.SeekerPageSizeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for InvitationDeclineDTO (Not Interested, PHASE.md D7-17): an invitation id above 0.
    /// </summary>
    public class InvitationDeclineDTOValidator: AbstractValidator<InvitationDeclineDTO>
    {
        /// <summary>
        /// Declares the rules of the decline.
        /// </summary>
        public InvitationDeclineDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(JobPortalMessages.InvitationIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for EmployerBlockDTO (Unblock, PHASE.md D7-17): an employer kind of 1 to 3 and an employer id above 0.
    /// </summary>
    public class EmployerBlockDTOValidator: AbstractValidator<EmployerBlockDTO>
    {
        /// <summary>
        /// Declares the rules of the unblock.
        /// </summary>
        public EmployerBlockDTOValidator()
        {
            RuleFor(input => input.EmployerKind).InclusiveBetween(InvitationLimits.EmployerKindMin, InvitationLimits.EmployerKindMax).WithMessage(JobPortalMessages.InvitationEmployerInvalid);
            RuleFor(input => input.EmployerId).GreaterThan(0).WithMessage(JobPortalMessages.InvitationEmployerInvalid);
        }
    }
}
