namespace CatholicConnect.Seminary.API.Validators.Milestone
{
    /// <summary>
    /// FluentValidation validator for PetitionQueryDTO (the Milestones list): the paging, search and sort of PagedQueryDTO (PetitionDate, Seminarian, Milestone, Status), a milestone of 1 to 5
    /// and a status of 1 to 7.
    /// </summary>
    public class PetitionQueryDTOValidator: AbstractValidator<PetitionQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public PetitionQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.Milestone).InclusiveBetween((byte)MilestoneLimits.MilestoneFirst, (byte)MilestoneLimits.MilestoneLast).WithMessage(SeminaryMessages.MilestoneInvalid).When(query => query.Milestone.HasValue);
            RuleFor(query => query.Status).InclusiveBetween((byte)MilestoneLimits.StatusFirst, (byte)MilestoneLimits.StatusLast).WithMessage(SeminaryMessages.StatusInvalid).When(query => query.Status.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for PetitionTextDTO: a petition letter of at most 8000 characters.
    /// </summary>
    public class PetitionTextDTOValidator: AbstractValidator<PetitionTextDTO>
    {
        /// <summary>
        /// Declares the rules of the text.
        /// </summary>
        public PetitionTextDTOValidator()
        {
            RuleFor(input => input.PetitionLetter).MaximumLength(MilestoneLimits.LetterMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for AddPetitionDTO (Add Petition): the text rules, a seminarian, a milestone of 1 to 5 and a petition date.
    /// </summary>
    public class AddPetitionDTOValidator: AbstractValidator<AddPetitionDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public AddPetitionDTOValidator()
        {
            Include(new PetitionTextDTOValidator());
            RuleFor(input => input.SeminarianId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.Milestone).InclusiveBetween((byte)MilestoneLimits.MilestoneFirst, (byte)MilestoneLimits.MilestoneLast).WithMessage(SeminaryMessages.MilestoneInvalid);
            RuleFor(input => input.PetitionDate).NotEqual(default(DateTime)).WithMessage(SeminaryMessages.PetitionDateRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for PetitionFactsDTO (Save Petition Details): the text rules, a petition and a retreat place of at most 200 characters.
    /// </summary>
    public class PetitionFactsDTOValidator: AbstractValidator<PetitionFactsDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public PetitionFactsDTOValidator()
        {
            Include(new PetitionTextDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.RetreatPlace).MaximumLength(MilestoneLimits.PlaceMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for PetitionRefDTO (Open Voting): a petition.
    /// </summary>
    public class PetitionRefDTOValidator: AbstractValidator<PetitionRefDTO>
    {
        /// <summary>
        /// Declares the rules of the reference.
        /// </summary>
        public PetitionRefDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for PetitionVoteDTO (Vote): a petition, a vote of 1 to 3 and a comment of at most 2000 characters.
    /// </summary>
    public class PetitionVoteDTOValidator: AbstractValidator<PetitionVoteDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public PetitionVoteDTOValidator()
        {
            Include(new PetitionRefDTOValidator());
            RuleFor(input => input.Vote).InclusiveBetween((byte)MilestoneLimits.VoteFirst, (byte)MilestoneLimits.VoteLast).WithMessage(SeminaryMessages.VoteInvalid);
            RuleFor(input => input.Comment).MaximumLength(MilestoneLimits.CommentMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SendToSponsorDTO (Send To Sponsor): a petition, a recommendation of 1 or 2 and a note of at most 1000 characters.
    /// </summary>
    public class SendToSponsorDTOValidator: AbstractValidator<SendToSponsorDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public SendToSponsorDTOValidator()
        {
            Include(new PetitionRefDTOValidator());
            RuleFor(input => input.Recommendation).InclusiveBetween((byte)MilestoneLimits.RecommendationFirst, (byte)MilestoneLimits.RecommendationLast).WithMessage(SeminaryMessages.RecommendationInvalid);
            RuleFor(input => input.Note).MaximumLength(MilestoneLimits.NoteMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for PetitionDecisionDTO (Record Decision): a petition, a decision of 4 to 6, who decided (at most 150 characters), an office of 1 or 2, the day (not in the
    /// future) and a note of at most 1000 characters.
    /// </summary>
    public class PetitionDecisionDTOValidator: AbstractValidator<PetitionDecisionDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public PetitionDecisionDTOValidator()
        {
            Include(new PetitionRefDTOValidator());
            RuleFor(input => input.Decision).InclusiveBetween((byte)MilestoneLimits.DecisionCalled, (byte)MilestoneLimits.DecisionNotCalled).WithMessage(SeminaryMessages.DecisionInvalid);
            RuleFor(input => input.AuthorityName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(SeminaryMessages.AuthorityNameRequired).MaximumLength(MilestoneLimits.NameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.AuthorityOffice).InclusiveBetween((byte)MilestoneLimits.OfficeFirst, (byte)MilestoneLimits.OfficeLast).WithMessage(SeminaryMessages.AuthorityOfficeInvalid);
            RuleFor(input => input.DecisionDate).Must(day => day != default && day.Date <= DateTime.UtcNow.Date).WithMessage(SeminaryMessages.DecisionDateInvalid);
            RuleFor(input => input.Note).MaximumLength(MilestoneLimits.NoteMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CeremonyDTO (Record Ceremony): a petition, the day, texts within their columns and the dimissorial letter either filled in completely or left empty.
    /// Whether the ordaining bishop or the dimissorial letter is needed is decided by the procedure.
    /// </summary>
    public class CeremonyDTOValidator: AbstractValidator<CeremonyDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public CeremonyDTOValidator()
        {
            Include(new PetitionRefDTOValidator());
            RuleFor(input => input.CeremonyDate).NotEqual(default(DateTime)).WithMessage(SeminaryMessages.CeremonyDateRequired);
            RuleFor(input => input.CeremonyPlace).MaximumLength(MilestoneLimits.PlaceMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.BishopName).MaximumLength(MilestoneLimits.NameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.BishopSee).MaximumLength(MilestoneLimits.NameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.DimissorialIssuedBy).MaximumLength(MilestoneLimits.NameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input).Must(input => string.IsNullOrWhiteSpace(input.DimissorialIssuedBy) == !input.DimissorialDate.HasValue)
                .WithName(nameof(CeremonyDTO.DimissorialIssuedBy)).WithMessage(SeminaryMessages.DimissorialIncomplete);
        }
    }
}
