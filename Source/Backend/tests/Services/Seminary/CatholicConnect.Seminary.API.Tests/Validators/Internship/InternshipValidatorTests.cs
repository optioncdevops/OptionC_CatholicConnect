namespace CatholicConnect.Seminary.API.Tests.Validators.Internship
{
    /// <summary>
    /// Tests for the Internships validators: every rule fails with its message and a valid form passes, for the queries, the supervisor, the site (add and edit), the placement (add and edit),
    /// the reference, the site approval, the week, one rating and the supervisor evaluation, and the review.
    /// </summary>
    public class InternshipValidatorTests
    {
        private static readonly DateTime _day = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

        private static IEnumerable<string> Messages<T>(AbstractValidator<T> validator, T input)
        {
            return validator.Validate(input).Errors.Select(error => error.ErrorMessage);
        }

        private static PlacementDTO ValidPlacement()
        {
            return new PlacementDTO { SeminarianId = 4, SiteId = 2, EvaluationMethod = 2, StartDate = _day, EndDate = _day.AddMonths(3), Term = 1, HoursPerWeek = 10, SupervisorName = "Fr. Joseph" };
        }

        [Fact]
        public void Queries_BadFilters_AreRefused()
        {
            var messages = Messages(new PlacementQueryDTOValidator(), new PlacementQueryDTO { Status = 6, SeminarianId = 0 }).ToList();

            Assert.Contains(SeminaryMessages.StatusInvalid, messages);
            Assert.Contains(SeminaryMessages.RecordRequired, messages);
            Assert.Empty(Messages(new PlacementQueryDTOValidator(), new PlacementQueryDTO { Status = 3, SeminarianId = 4 }));
            Assert.Empty(Messages(new SiteQueryDTOValidator(), new SiteQueryDTO()));
        }

        [Fact]
        public void Supervisor_BadEmailOrTooLong_IsRefused()
        {
            var input = new SupervisorDTO { SupervisorName = new string('a', InternshipLimits.PersonNameMaxLength + 1), SupervisorEmail = "not-an-email", SupervisorPhone = new string('1', InternshipLimits.PhoneMaxLength + 1) };
            var messages = Messages(new SupervisorDTOValidator(), input).ToList();

            Assert.Contains(SeminaryMessages.EmailInvalid, messages);
            Assert.Equal(2, messages.Count(message => message == SeminaryMessages.FieldTooLong));
            Assert.Empty(Messages(new SupervisorDTOValidator(), new SupervisorDTO { SupervisorEmail = "pastor@parish.org" }));
        }

        [Fact]
        public void Site_MissingOrBadFields_AreRefused()
        {
            var messages = Messages(new SiteDTOValidator(), new SiteDTO { Name = " ", StateId = 0, CountryId = 0, ParishId = 0, City = new string('a', InternshipLimits.CityMaxLength + 1) }).ToList();

            Assert.Contains(SeminaryMessages.NameRequired, messages);
            Assert.Contains(SeminaryMessages.PlacementTypeRequired, messages);
            Assert.Equal(3, messages.Count(message => message == SeminaryMessages.RecordRequired));
            Assert.Contains(SeminaryMessages.FieldTooLong, messages);
        }

        [Fact]
        public void Site_ValidForm_Passes()
        {
            Assert.Empty(Messages(new SiteDTOValidator(), new SiteDTO { Name = "St. Mary Parish", PlacementTypeId = 3, City = "Denver", StateId = 6 }));
        }

        [Fact]
        public void UpdateSite_NoId_IsRefused()
        {
            Assert.Contains(SeminaryMessages.RecordRequired, Messages(new UpdateSiteDTOValidator(), new UpdateSiteDTO { Name = "St. Mary Parish", PlacementTypeId = 3 }));
            Assert.Empty(Messages(new UpdateSiteDTOValidator(), new UpdateSiteDTO { Id = 2, Name = "St. Mary Parish", PlacementTypeId = 3 }));
        }

        [Fact]
        public void Placement_ValidForm_Passes()
        {
            Assert.Empty(Messages(new PlacementDTOValidator(), ValidPlacement()));
        }

        [Fact]
        public void Placement_MissingOrBadFields_AreRefused()
        {
            var input = new PlacementDTO { PlacementTypeId = 0, EvaluationMethod = 4, EndDate = _day, Term = 5, HoursPerWeek = 169, Goals = new string('a', InternshipLimits.LongTextMaxLength + 1) };
            var messages = Messages(new PlacementDTOValidator(), input).ToList();

            Assert.Contains(SeminaryMessages.RecordRequired, messages);
            Assert.Contains(SeminaryMessages.SiteRequired, messages);
            Assert.Contains(SeminaryMessages.PlacementTypeRequired, messages);
            Assert.Contains(SeminaryMessages.EvaluationMethodInvalid, messages);
            Assert.Contains(SeminaryMessages.StartDateRequired, messages);
            Assert.Contains(SeminaryMessages.TermInvalid, messages);
            Assert.Contains(SeminaryMessages.HoursPerWeekInvalid, messages);
            Assert.Contains(SeminaryMessages.FieldTooLong, messages);
        }

        [Fact]
        public void Placement_EndBeforeStart_IsRefused()
        {
            var input = ValidPlacement();
            input.EndDate = _day.AddDays(-1);

            Assert.Contains(SeminaryMessages.EndBeforeStart, Messages(new PlacementDTOValidator(), input));
        }

        [Fact]
        public void UpdatePlacement_NoId_IsRefused()
        {
            var input = new UpdatePlacementDTO { SeminarianId = 4, SiteId = 2, EvaluationMethod = 3, StartDate = _day, EndDate = _day };

            Assert.Contains(SeminaryMessages.RecordRequired, Messages(new UpdatePlacementDTOValidator(), input));
            input.Id = 5;
            Assert.Empty(Messages(new UpdatePlacementDTOValidator(), input));
        }

        [Fact]
        public void Reference_NoPlacement_IsRefused()
        {
            Assert.Contains(SeminaryMessages.RecordRequired, Messages(new PlacementRefDTOValidator(), new PlacementRefDTO()));
            Assert.Empty(Messages(new PlacementRefDTOValidator(), new PlacementRefDTO { Id = 5 }));
        }

        [Fact]
        public void Approval_MissingOrFuture_IsRefused()
        {
            var messages = Messages(new SiteApprovalDTOValidator(), new SiteApprovalDTO { Id = 5, SponsorApprovedOn = DateTime.UtcNow.Date.AddDays(2) }).ToList();

            Assert.Contains(SeminaryMessages.SponsorApprovedByRequired, messages);
            Assert.Contains(SeminaryMessages.SponsorApprovedOnInvalid, messages);
            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new SiteApprovalDTOValidator(), new SiteApprovalDTO { Id = 5, SponsorApprovedBy = new string('a', InternshipLimits.PersonNameMaxLength + 1), SponsorApprovedOn = _day }));
            Assert.Empty(Messages(new SiteApprovalDTOValidator(), new SiteApprovalDTO { Id = 5, SponsorApprovedBy = "Vocations Director", SponsorApprovedOn = _day }));
        }

        [Fact]
        public void Week_NoLog_IsRefused()
        {
            Assert.Contains(SeminaryMessages.RecordRequired, Messages(new ConfirmWeekDTOValidator(), new ConfirmWeekDTO { Id = 5 }));
            Assert.Empty(Messages(new ConfirmWeekDTOValidator(), new ConfirmWeekDTO { Id = 5, LogId = 9 }));
        }

        [Fact]
        public void Item_NoSkillBadRatingOrLongComment_IsRefused()
        {
            var messages = Messages(new SupervisorItemDTOValidator(), new SupervisorItemDTO { RatingId = 0, Comment = new string('a', InternshipLimits.CommentMaxLength + 1) }).ToList();

            Assert.Contains(SeminaryMessages.SkillRequired, messages);
            Assert.Contains(SeminaryMessages.RecordRequired, messages);
            Assert.Contains(SeminaryMessages.FieldTooLong, messages);
            Assert.Empty(Messages(new SupervisorItemDTOValidator(), new SupervisorItemDTO { Skill = "Listening And Care", RatingId = 4 }));
        }

        [Fact]
        public void Evaluation_BadFields_AreRefused()
        {
            var input = new SupervisorEvaluationDTO { Id = 5, EvaluationType = 3, OverallComment = new string('a', InternshipLimits.LongTextMaxLength + 1), Items = [.. Enumerable.Range(1, InternshipLimits.ItemsMaxCount + 1).Select(_ => new SupervisorItemDTO { Skill = "Skill" })] };
            var messages = Messages(new SupervisorEvaluationDTOValidator(), input).ToList();

            Assert.Contains(SeminaryMessages.SupervisorEvaluationTypeInvalid, messages);
            Assert.Contains(SeminaryMessages.SubmittedByRequired, messages);
            Assert.Contains(SeminaryMessages.FieldTooLong, messages);
            Assert.Contains(SeminaryMessages.TooManyItems, messages);
        }

        [Fact]
        public void Evaluation_BadItem_IsRefused()
        {
            Assert.Contains(SeminaryMessages.SkillRequired, Messages(new SupervisorEvaluationDTOValidator(), new SupervisorEvaluationDTO { Id = 5, EvaluationType = 2, SubmittedByName = "Fr. Joseph", Items = [new SupervisorItemDTO()] }));
            Assert.Empty(Messages(new SupervisorEvaluationDTOValidator(), new SupervisorEvaluationDTO { Id = 5, EvaluationType = 2, SubmittedByName = "Fr. Joseph", Items = [new SupervisorItemDTO { Skill = "Reliability", RatingId = 3 }] }));
        }

        [Fact]
        public void Review_NoCommentOrTooLong_IsRefused()
        {
            Assert.Contains(SeminaryMessages.CommentRequired, Messages(new PlacementReviewDTOValidator(), new PlacementReviewDTO { Id = 5 }));
            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new PlacementReviewDTOValidator(), new PlacementReviewDTO { Id = 5, Comment = new string('a', InternshipLimits.CommentMaxLength + 1) }));
            Assert.Empty(Messages(new PlacementReviewDTOValidator(), new PlacementReviewDTO { Id = 5, Comment = "Strong pastoral growth.", AttachToEvaluation = true }));
        }
    }
}
