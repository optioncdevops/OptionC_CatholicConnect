namespace CatholicConnect.Seminary.API.Tests.Validators.Milestone
{
    /// <summary>
    /// Tests for the Milestones validators: every rule fails with its message and a valid form passes, for the list query, the text, a new petition, its facts, the reference, the vote, the
    /// recommendation, the decision and the ceremony.
    /// </summary>
    public class MilestoneValidatorTests
    {
        private static readonly DateTime _day = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

        private static IEnumerable<string> Messages<T>(AbstractValidator<T> validator, T input)
        {
            return validator.Validate(input).Errors.Select(error => error.ErrorMessage);
        }

        [Fact]
        public void Query_BadFilters_AreRefused()
        {
            var messages = Messages(new PetitionQueryDTOValidator(), new PetitionQueryDTO { Milestone = 6, Status = 8 }).ToList();

            Assert.Contains(SeminaryMessages.MilestoneInvalid, messages);
            Assert.Contains(SeminaryMessages.StatusInvalid, messages);
            Assert.Empty(Messages(new PetitionQueryDTOValidator(), new PetitionQueryDTO { Milestone = 4, Status = 2 }));
        }

        [Fact]
        public void Text_LetterTooLong_IsRefused()
        {
            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new PetitionTextDTOValidator(), new PetitionTextDTO { PetitionLetter = new string('a', MilestoneLimits.LetterMaxLength + 1) }));
        }

        [Fact]
        public void Add_MissingFields_AreRefused()
        {
            var messages = Messages(new AddPetitionDTOValidator(), new AddPetitionDTO { Milestone = 0 }).ToList();

            Assert.Contains(SeminaryMessages.RecordRequired, messages);
            Assert.Contains(SeminaryMessages.MilestoneInvalid, messages);
            Assert.Contains(SeminaryMessages.PetitionDateRequired, messages);
            Assert.Empty(Messages(new AddPetitionDTOValidator(), new AddPetitionDTO { SeminarianId = 4, Milestone = 2, PetitionDate = _day, PetitionLetter = "I ask to be admitted." }));
        }

        [Fact]
        public void Facts_NoPetitionOrLongPlace_IsRefused()
        {
            var messages = Messages(new PetitionFactsDTOValidator(), new PetitionFactsDTO { RetreatPlace = new string('a', MilestoneLimits.PlaceMaxLength + 1) }).ToList();

            Assert.Contains(SeminaryMessages.RecordRequired, messages);
            Assert.Contains(SeminaryMessages.FieldTooLong, messages);
            Assert.Empty(Messages(new PetitionFactsDTOValidator(), new PetitionFactsDTO { Id = 3, RetreatDate = _day, RetreatPlace = "Abbey" }));
        }

        [Fact]
        public void Reference_NoPetition_IsRefused()
        {
            Assert.Contains(SeminaryMessages.RecordRequired, Messages(new PetitionRefDTOValidator(), new PetitionRefDTO()));
            Assert.Empty(Messages(new PetitionRefDTOValidator(), new PetitionRefDTO { Id = 3 }));
        }

        [Fact]
        public void Vote_OutOfRangeOrLongComment_IsRefused()
        {
            Assert.Contains(SeminaryMessages.VoteInvalid, Messages(new PetitionVoteDTOValidator(), new PetitionVoteDTO { Id = 3, Vote = 4 }));
            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new PetitionVoteDTOValidator(), new PetitionVoteDTO { Id = 3, Vote = 1, Comment = new string('a', MilestoneLimits.CommentMaxLength + 1) }));
            Assert.Empty(Messages(new PetitionVoteDTOValidator(), new PetitionVoteDTO { Id = 3, Vote = 3 }));
        }

        [Fact]
        public void Send_BadRecommendationOrLongNote_IsRefused()
        {
            Assert.Contains(SeminaryMessages.RecommendationInvalid, Messages(new SendToSponsorDTOValidator(), new SendToSponsorDTO { Id = 3, Recommendation = 3 }));
            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new SendToSponsorDTOValidator(), new SendToSponsorDTO { Id = 3, Recommendation = 1, Note = new string('a', MilestoneLimits.NoteMaxLength + 1) }));
            Assert.Empty(Messages(new SendToSponsorDTOValidator(), new SendToSponsorDTO { Id = 3, Recommendation = 1 }));
        }

        [Fact]
        public void Decision_BadFields_AreRefused()
        {
            var input = new PetitionDecisionDTO { Id = 3, Decision = 3, AuthorityOffice = 3, DecisionDate = DateTime.UtcNow.Date.AddDays(2), Note = new string('a', MilestoneLimits.NoteMaxLength + 1) };
            var messages = Messages(new PetitionDecisionDTOValidator(), input).ToList();

            Assert.Contains(SeminaryMessages.DecisionInvalid, messages);
            Assert.Contains(SeminaryMessages.AuthorityNameRequired, messages);
            Assert.Contains(SeminaryMessages.AuthorityOfficeInvalid, messages);
            Assert.Contains(SeminaryMessages.DecisionDateInvalid, messages);
            Assert.Contains(SeminaryMessages.FieldTooLong, messages);
        }

        [Fact]
        public void Decision_ValidForm_Passes()
        {
            Assert.Empty(Messages(new PetitionDecisionDTOValidator(), new PetitionDecisionDTO { Id = 3, Decision = 4, AuthorityName = "Most Rev. J. Doe", AuthorityOffice = 1, DecisionDate = _day }));
        }

        [Fact]
        public void Ceremony_NoDateOrHalfDimissorial_IsRefused()
        {
            var messages = Messages(new CeremonyDTOValidator(), new CeremonyDTO { Id = 3, DimissorialIssuedBy = "Provincial" }).ToList();

            Assert.Contains(SeminaryMessages.CeremonyDateRequired, messages);
            Assert.Contains(SeminaryMessages.DimissorialIncomplete, messages);
        }

        [Fact]
        public void Ceremony_TextsTooLong_AreRefused()
        {
            var input = new CeremonyDTO { Id = 3, CeremonyDate = _day, CeremonyPlace = new string('a', MilestoneLimits.PlaceMaxLength + 1), BishopName = new string('b', MilestoneLimits.NameMaxLength + 1) };

            Assert.Equal(2, Messages(new CeremonyDTOValidator(), input).Count(message => message == SeminaryMessages.FieldTooLong));
        }

        [Fact]
        public void Ceremony_ValidForms_Pass()
        {
            Assert.Empty(Messages(new CeremonyDTOValidator(), new CeremonyDTO { Id = 3, CeremonyDate = _day, CeremonyPlace = "Cathedral" }));
            Assert.Empty(Messages(new CeremonyDTOValidator(), new CeremonyDTO { Id = 3, CeremonyDate = _day, BishopName = "Most Rev. J. Doe", OtherBishop = true, DimissorialIssuedBy = "Bishop", DimissorialDate = _day }));
        }
    }
}
