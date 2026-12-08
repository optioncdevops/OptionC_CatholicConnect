namespace CatholicConnect.Seminary.API.Tests.Validators.Evaluation
{
    /// <summary>
    /// Tests for the Evaluations validators: every rule fails with its message and a valid form passes, for the list query, Open Evaluation Cycle, the reference, the draft and its rows, the
    /// waiver, the send back, the vote and the signature.
    /// </summary>
    public class EvaluationValidatorTests
    {
        private static readonly DateTime _day = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

        private static IEnumerable<string> Messages<T>(AbstractValidator<T> validator, T input)
        {
            return validator.Validate(input).Errors.Select(error => error.ErrorMessage);
        }

        private static OpenCycleDTO ValidCycle()
        {
            return new OpenCycleDTO { Name = "Annual 2026-2027", AcademicYearId = 2, CycleType = 1, TemplateId = 5, SelfTemplateId = 6, SelfEvaluationDue = _day, DraftDue = _day.AddDays(14), FacultyReviewDue = _day.AddDays(28), ReleaseDue = _day.AddDays(42), Scope = 1 };
        }

        [Fact]
        public void Query_BadFilters_AreRefused()
        {
            var messages = Messages(new EvaluationQueryDTOValidator(), new EvaluationQueryDTO { CycleId = 0, Status = 8 }).ToList();

            Assert.Contains(SeminaryMessages.RecordRequired, messages);
            Assert.Contains(SeminaryMessages.StatusInvalid, messages);
            Assert.Empty(Messages(new EvaluationQueryDTOValidator(), new EvaluationQueryDTO { CycleId = 3, Status = 2 }));
        }

        [Fact]
        public void Cycle_ValidForm_Passes()
        {
            Assert.Empty(Messages(new OpenCycleDTOValidator(), ValidCycle()));
        }

        [Fact]
        public void Cycle_MissingFields_AreRefused()
        {
            var messages = Messages(new OpenCycleDTOValidator(), new OpenCycleDTO { Name = " ", SelfTemplateId = 0 }).ToList();

            Assert.Contains(SeminaryMessages.CycleNameRequired, messages);
            Assert.Contains(SeminaryMessages.AcademicYearRequired, messages);
            Assert.Contains(SeminaryMessages.CycleTypeInvalid, messages);
            Assert.Contains(SeminaryMessages.TemplateInvalid, messages);
            Assert.Contains(SeminaryMessages.ScopeInvalid, messages);
        }

        [Fact]
        public void Cycle_NameTooLong_IsRefused()
        {
            var input = ValidCycle();
            input.Name = new string('a', EvaluationLimits.CycleNameMaxLength + 1);

            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new OpenCycleDTOValidator(), input));
        }

        [Fact]
        public void Cycle_DueDatesOutOfOrder_AreRefused()
        {
            var input = ValidCycle();
            input.ReleaseDue = _day;

            Assert.Contains(SeminaryMessages.DueDatesOrder, Messages(new OpenCycleDTOValidator(), input));
        }

        [Fact]
        public void Cycle_ScopeWithoutItsValue_IsRefused()
        {
            var stage = ValidCycle();
            stage.Scope = 2;
            var level = ValidCycle();
            level.Scope = 3;
            var pick = ValidCycle();
            pick.Scope = 4;

            Assert.Contains(SeminaryMessages.StageInvalid, Messages(new OpenCycleDTOValidator(), stage));
            Assert.Contains(SeminaryMessages.YearLevelRequired, Messages(new OpenCycleDTOValidator(), level));
            Assert.Contains(SeminaryMessages.SeminariansRequired, Messages(new OpenCycleDTOValidator(), pick));
        }

        [Fact]
        public void Cycle_TooManyPicked_IsRefused()
        {
            var input = ValidCycle();
            input.Scope = 4;
            input.SeminarianIds = [.. Enumerable.Range(1, EvaluationLimits.PickMaxCount + 1)];

            Assert.Contains(SeminaryMessages.TooManyPicked, Messages(new OpenCycleDTOValidator(), input));
        }

        [Fact]
        public void Cycle_PickedSeminarians_Pass()
        {
            var input = ValidCycle();
            input.Scope = 4;
            input.SeminarianIds = [4, 5];

            Assert.Empty(Messages(new OpenCycleDTOValidator(), input));
        }

        [Fact]
        public void Reference_NoEvaluation_IsRefused()
        {
            Assert.Contains(SeminaryMessages.RecordRequired, Messages(new EvaluationRefDTOValidator(), new EvaluationRefDTO()));
            Assert.Empty(Messages(new EvaluationRefDTOValidator(), new EvaluationRefDTO { Id = 6 }));
        }

        [Fact]
        public void Draft_ValidForm_Passes()
        {
            var input = new EvaluationDraftDTO { Id = 6, Goals = "Pray daily.", Dimensions = [new DimensionEntryDTO { Dimension = 1, Strengths = "Kind." }], Answers = [new AnswerEntryDTO { CriterionId = 3, RatingId = 9 }] };

            Assert.Empty(Messages(new EvaluationDraftDTOValidator(), input));
        }

        [Fact]
        public void Draft_RepeatedOrBadDimension_IsRefused()
        {
            var repeated = new EvaluationDraftDTO { Id = 6, Dimensions = [new DimensionEntryDTO { Dimension = 1 }, new DimensionEntryDTO { Dimension = 1 }] };
            var outOfRange = new EvaluationDraftDTO { Id = 6, Dimensions = [new DimensionEntryDTO { Dimension = 5 }] };

            Assert.Contains(SeminaryMessages.DimensionInvalid, Messages(new EvaluationDraftDTOValidator(), repeated));
            Assert.Contains(SeminaryMessages.DimensionInvalid, Messages(new EvaluationDraftDTOValidator(), outOfRange));
        }

        [Fact]
        public void Draft_TooManyAnswers_IsRefused()
        {
            var input = new EvaluationDraftDTO { Id = 6, Answers = [.. Enumerable.Range(1, EvaluationLimits.AnswersMaxCount + 1).Select(id => new AnswerEntryDTO { CriterionId = id })] };

            Assert.Contains(SeminaryMessages.TooManyAnswers, Messages(new EvaluationDraftDTOValidator(), input));
        }

        [Fact]
        public void Draft_GoalsTooLong_IsRefused()
        {
            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new EvaluationDraftDTOValidator(), new EvaluationDraftDTO { Id = 6, Goals = new string('a', EvaluationLimits.NarrativeMaxLength + 1) }));
        }

        [Fact]
        public void DimensionRow_TextsTooLong_AreRefused()
        {
            var input = new DimensionEntryDTO { Dimension = 2, Strengths = new string('a', EvaluationLimits.NarrativeMaxLength + 1), GrowthAreas = new string('b', EvaluationLimits.NarrativeMaxLength + 1) };

            Assert.Equal(2, Messages(new DimensionEntryDTOValidator(), input).Count(message => message == SeminaryMessages.FieldTooLong));
        }

        [Fact]
        public void AnswerRow_BadIdsOrLongText_AreRefused()
        {
            var messages = Messages(new AnswerEntryDTOValidator(), new AnswerEntryDTO { RatingId = 0, AnswerText = new string('a', EvaluationLimits.NarrativeMaxLength + 1) }).ToList();

            Assert.Equal(2, messages.Count(message => message == SeminaryMessages.RecordRequired));
            Assert.Contains(SeminaryMessages.FieldTooLong, messages);
        }

        [Fact]
        public void Waive_NoReasonOrTooLong_IsRefused()
        {
            Assert.Contains(SeminaryMessages.ReasonRequired, Messages(new WaiveSelfEvaluationDTOValidator(), new WaiveSelfEvaluationDTO { Id = 6 }));
            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new WaiveSelfEvaluationDTOValidator(), new WaiveSelfEvaluationDTO { Id = 6, Reason = new string('a', EvaluationLimits.WaiveReasonMaxLength + 1) }));
            Assert.Empty(Messages(new WaiveSelfEvaluationDTOValidator(), new WaiveSelfEvaluationDTO { Id = 6, Reason = "Illness." }));
        }

        [Fact]
        public void SendBack_NoNoteOrTooLong_IsRefused()
        {
            Assert.Contains(SeminaryMessages.NoteRequired, Messages(new SendBackDTOValidator(), new SendBackDTO { Id = 6 }));
            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new SendBackDTOValidator(), new SendBackDTO { Id = 6, Note = new string('a', EvaluationLimits.NoteMaxLength + 1) }));
            Assert.Empty(Messages(new SendBackDTOValidator(), new SendBackDTO { Id = 6, Note = "Add the pastoral year." }));
        }

        [Fact]
        public void Vote_OutOfRangeOrLongComment_IsRefused()
        {
            Assert.Contains(SeminaryMessages.VoteInvalid, Messages(new VoteDTOValidator(), new VoteDTO { Id = 6, Vote = 5 }));
            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new VoteDTOValidator(), new VoteDTO { Id = 6, Vote = 1, Comment = new string('a', EvaluationLimits.CommentMaxLength + 1) }));
            Assert.Empty(Messages(new VoteDTOValidator(), new VoteDTO { Id = 6, Vote = 4 }));
        }

        [Fact]
        public void Sign_BadRecommendationOrMissingConditions_IsRefused()
        {
            Assert.Contains(SeminaryMessages.RecommendationInvalid, Messages(new SignEvaluationDTOValidator(), new SignEvaluationDTO { Id = 6, Recommendation = 7 }));
            Assert.Contains(SeminaryMessages.ConditionsRequired, Messages(new SignEvaluationDTOValidator(), new SignEvaluationDTO { Id = 6, Recommendation = 2 }));
            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new SignEvaluationDTOValidator(), new SignEvaluationDTO { Id = 6, Recommendation = 2, Conditions = new string('a', EvaluationLimits.NoteMaxLength + 1) }));
        }

        [Fact]
        public void Sign_ValidForms_Pass()
        {
            Assert.Empty(Messages(new SignEvaluationDTOValidator(), new SignEvaluationDTO { Id = 6, Recommendation = 1 }));
            Assert.Empty(Messages(new SignEvaluationDTOValidator(), new SignEvaluationDTO { Id = 6, Recommendation = 2, Conditions = "Complete the retreat." }));
        }
    }
}
