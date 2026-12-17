namespace CatholicConnect.Parish.API.Tests.Validators.MassRequest
{
    /// <summary>
    /// Tests for the mass request validators: a valid family, member and visitor request, update, approval, rejection, list and member query pass; every rule
    /// gives its catalog message; a family or member request needs a member, a visitor needs both names, the e-mail and the mobile; the e-mail and mobile formats
    /// apply only when typed; the second choice date must be after the first; every limit passes at the edge and fails one above it; the approval needs an amount
    /// of zero or more with two decimals; the rejection needs a reason; the list status must be known and the request dates in order.
    /// </summary>
    public class MassRequestValidatorTests
    {
        private static readonly DateTime _future = DateTime.UtcNow.Date.AddDays(30);

        /// <summary>A valid request of a kind.</summary>
        /// <param name="kind">The requester kind.</param>
        /// <returns>The form.</returns>
        private static MassRequestDTO Form(MassRequestKind kind = MassRequestKind.Family)
        {
            return kind == MassRequestKind.Visitor
                ? new MassRequestDTO { RequesterKind = kind, FirstName = "Vic", LastName = "Visitor", Email = "vic@example.org", Mobile = "(555) 010-0100", Intention = "Repose", FirstChoiceDate = _future }
                : new MassRequestDTO { RequesterKind = kind, MemberId = 5, Intention = "Thanksgiving", FirstChoiceDate = _future, SecondChoiceDate = _future.AddDays(7) };
        }

        /// <summary>The messages of an add form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(MassRequestDTO input)
        {
            return [.. new MassRequestDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>Valid forms of every kind, a valid update, approval, rejection and queries pass.</summary>
        [Fact]
        public void ValidInputs_Pass()
        {
            Assert.Empty(Messages(Form(MassRequestKind.Family)));
            Assert.Empty(Messages(Form(MassRequestKind.Member)));
            Assert.Empty(Messages(Form(MassRequestKind.Visitor)));
            Assert.True(new MassRequestUpdateDTOValidator().Validate(new MassRequestUpdateDTO { Id = 3, RequesterKind = MassRequestKind.Member, MemberId = 5, Intention = "X", FirstChoiceDate = _future }).IsValid);
            Assert.True(new MassRequestApproveDTOValidator().Validate(new MassRequestApproveDTO { Id = 3, PaymentAmount = 0m }).IsValid);
            Assert.True(new MassRequestApproveDTOValidator().Validate(new MassRequestApproveDTO { Id = 3, PaymentAmount = 25.5m }).IsValid);
            Assert.True(new MassRequestRejectDTOValidator().Validate(new MassRequestRejectDTO { Id = 3, Reason = "No slot free." }).IsValid);
            Assert.True(new MassRequestQueryDTOValidator().Validate(new MassRequestQueryDTO { Status = MassRequestStatus.Approved, ChurchId = 2, FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 1, 1) }).IsValid);
            Assert.True(new MassRequestMemberQueryDTOValidator().Validate(new MassRequestMemberQueryDTO { Search = "Smi" }).IsValid);
        }

        /// <summary>A new request cannot have a first choice date in the past; today passes in every time zone, and an update keeps a date that has passed.</summary>
        [Fact]
        public void FirstChoiceDate_InThePast_IsRefusedOnAddOnly()
        {
            var form = Form();
            form.SecondChoiceDate = null;

            form.FirstChoiceDate = DateTime.UtcNow.Date.AddDays(-2);
            Assert.Equal([ParishMessages.MassRequestFirstChoiceDatePast], Messages(form));

            form.FirstChoiceDate = DateTime.UtcNow.Date;
            Assert.Empty(Messages(form));

            Assert.True(new MassRequestUpdateDTOValidator().Validate(new MassRequestUpdateDTO { Id = 3, RequesterKind = MassRequestKind.Member, MemberId = 5, Intention = "X", FirstChoiceDate = DateTime.UtcNow.Date.AddDays(-30) }).IsValid);
        }

        /// <summary>A role 10 member form (requester kind Member, no member id sent) still needs a member id: the frontend sends the own member from the options.</summary>
        [Fact]
        public void MemberKind_WithoutMember_GivesRequestedByRequired()
        {
            var form = Form(MassRequestKind.Member);
            form.MemberId = null;

            Assert.Equal([ParishMessages.MassRequestMemberRequired], Messages(form));
        }

        /// <summary>A family request without a member (or with 0) is refused; a visitor needs no member.</summary>
        /// <param name="memberId">The member sent.</param>
        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        public void FamilyKind_WithoutMember_GivesRequestedByRequired(int? memberId)
        {
            var form = Form();
            form.MemberId = memberId;

            Assert.Equal([ParishMessages.MassRequestMemberRequired], Messages(form));
            Assert.Empty(Messages(Form(MassRequestKind.Visitor)));
        }

        /// <summary>An unknown requester kind is refused.</summary>
        [Fact]
        public void UnknownKind_GivesKindInvalid()
        {
            var form = Form();
            form.RequesterKind = (MassRequestKind)4;

            Assert.Contains(ParishMessages.MassRequestKindInvalid, Messages(form));
        }

        /// <summary>A visitor without names, e-mail and mobile gets the four required messages; a family request does not need them.</summary>
        [Fact]
        public void Visitor_WithoutContact_GivesTheRequiredMessages()
        {
            var form = new MassRequestDTO { RequesterKind = MassRequestKind.Visitor, Intention = "X", FirstChoiceDate = _future };

            Assert.Equal([ParishMessages.FirstNameRequired, ParishMessages.LastNameRequired, ParishMessages.EmailRequired, ParishMessages.MobileRequired], Messages(form));
        }

        /// <summary>A typed e-mail or mobile must be valid, also for a family request.</summary>
        [Fact]
        public void TypedContact_Invalid_GivesTheFormatMessages()
        {
            var form = Form();
            form.Email = "not-an-email";
            form.Mobile = "555-12";

            Assert.Equal([ParishMessages.EmailInvalid, ParishMessages.MobileInvalid], Messages(form));
        }

        /// <summary>The intention and the first choice date are required.</summary>
        [Fact]
        public void IntentionAndFirstDate_Missing_GiveTheirMessages()
        {
            var form = Form();
            form.Intention = string.Empty;
            form.FirstChoiceDate = null;

            Assert.Equal([ParishMessages.MassRequestIntentionRequired, ParishMessages.MassRequestFirstChoiceDateRequired], Messages(form));
        }

        /// <summary>The second choice date must be after the first (the same day is refused).</summary>
        /// <param name="days">The days after the first choice date.</param>
        /// <param name="valid">Whether the form passes.</param>
        [Theory]
        [InlineData(-1, false)]
        [InlineData(0, false)]
        [InlineData(1, true)]
        public void SecondChoiceDate_MustBeAfterTheFirst(int days, bool valid)
        {
            var form = Form();
            form.SecondChoiceDate = form.FirstChoiceDate!.Value.AddDays(days);

            string[] expected = valid ? [] : [ParishMessages.MassRequestSecondChoiceDateInvalid];

            Assert.Equal(expected, Messages(form));
        }

        /// <summary>Every text limit passes at the edge and fails one above it.</summary>
        [Fact]
        public void Limits_PassAtTheEdge_FailAbove()
        {
            var edge = Form(MassRequestKind.Visitor);
            edge.FirstName = new string('a', MassRequestLimits.NameMaxLength);
            edge.LastName = new string('b', MassRequestLimits.NameMaxLength);
            edge.DedicatedTo = new string('c', MassRequestLimits.DedicatedToMaxLength);
            edge.Intention = new string('d', MassRequestLimits.IntentionMaxLength);
            edge.AdditionalInformation = new string('e', MassRequestLimits.AdditionalInformationMaxLength);
            Assert.Empty(Messages(edge));

            var over = Form(MassRequestKind.Visitor);
            over.FirstName = new string('a', MassRequestLimits.NameMaxLength + 1);
            over.LastName = new string('b', MassRequestLimits.NameMaxLength + 1);
            over.Email = new string('x', MassRequestLimits.EmailMaxLength) + "@e.org";
            over.DedicatedTo = new string('c', MassRequestLimits.DedicatedToMaxLength + 1);
            over.Intention = new string('d', MassRequestLimits.IntentionMaxLength + 1);
            over.AdditionalInformation = new string('e', MassRequestLimits.AdditionalInformationMaxLength + 1);
            Assert.Equal(
                [
                    ParishMessages.MassRequestFirstNameTooLong, ParishMessages.MassRequestLastNameTooLong, ParishMessages.EmailTooLong, ParishMessages.MassRequestDedicatedToTooLong,
                    ParishMessages.MassRequestIntentionTooLong, ParishMessages.MassRequestAdditionalInformationTooLong
                ],
                Messages(over));
        }

        /// <summary>A church of 0 or less is refused; null means the parish.</summary>
        [Fact]
        public void Church_ZeroIsRefused_NullIsTheParish()
        {
            var form = Form();
            form.ChurchId = 0;
            Assert.Equal([ParishMessages.MassRequestChurchInvalid], Messages(form));
            form.ChurchId = null;
            Assert.Empty(Messages(form));
        }

        /// <summary>An update needs a valid identifier.</summary>
        [Fact]
        public void Update_WithoutId_GivesRequestInvalid()
        {
            var messages = new MassRequestUpdateDTOValidator().Validate(new MassRequestUpdateDTO { RequesterKind = MassRequestKind.Member, MemberId = 5, Intention = "X", FirstChoiceDate = _future }).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.MassRequestInvalid], messages);
        }

        /// <summary>An approval needs an identifier and an amount of zero or more with at most two decimals.</summary>
        /// <param name="id">The request.</param>
        /// <param name="amount">The amount (null for none).</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData(0, 1.0, ParishMessages.MassRequestInvalid)]
        [InlineData(3, null, ParishMessages.MassRequestAmountRequired)]
        [InlineData(3, -0.01, ParishMessages.MassRequestAmountInvalid)]
        [InlineData(3, 1.234, ParishMessages.MassRequestAmountInvalid)]
        public void Approve_Invalid_GivesItsMessage(int id, double? amount, string message)
        {
            var input = new MassRequestApproveDTO { Id = id, PaymentAmount = (decimal?)amount };

            Assert.Equal([message], new MassRequestApproveDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>A rejection needs an identifier and a reason of at most 500 characters.</summary>
        [Fact]
        public void Reject_Invalid_GivesItsMessages()
        {
            var validator = new MassRequestRejectDTOValidator();

            Assert.Equal([ParishMessages.MassRequestInvalid], validator.Validate(new MassRequestRejectDTO { Id = 0, Reason = "x" }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.MassRequestReasonRequired], validator.Validate(new MassRequestRejectDTO { Id = 3 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.MassRequestReasonTooLong], validator.Validate(new MassRequestRejectDTO { Id = 3, Reason = new string('r', MassRequestLimits.ReasonMaxLength + 1) }).Errors.Select(error => error.ErrorMessage));
            Assert.True(validator.Validate(new MassRequestRejectDTO { Id = 3, Reason = new string('r', MassRequestLimits.ReasonMaxLength) }).IsValid);
        }

        /// <summary>The shared decision validator refuses an identifier of 0 or below and accepts a positive one.</summary>
        [Theory]
        [InlineData(0, false)]
        [InlineData(-1, false)]
        [InlineData(3, true)]
        public void Decision_Id_MustBePositive(int id, bool valid)
        {
            var result = new MassRequestDecisionDTOValidator().Validate(new MassRequestDecisionDTO { Id = id });

            Assert.Equal(valid, result.IsValid);
            Assert.Equal(valid ? [] : [ParishMessages.MassRequestInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The list query refuses an unknown status, a church of 0, reversed dates and a page size over the maximum.</summary>
        [Fact]
        public void Query_Invalid_GivesItsMessages()
        {
            var validator = new MassRequestQueryDTOValidator();

            Assert.Contains(ParishMessages.MassRequestStatusInvalid, validator.Validate(new MassRequestQueryDTO { Status = (MassRequestStatus)4 }).Errors.Select(error => error.ErrorMessage));
            Assert.Contains(ParishMessages.MassRequestChurchInvalid, validator.Validate(new MassRequestQueryDTO { ChurchId = 0 }).Errors.Select(error => error.ErrorMessage));
            Assert.Contains(ParishMessages.DateToBeforeDateFrom, validator.Validate(new MassRequestQueryDTO { FromDate = new DateTime(2026, 2, 1), ToDate = new DateTime(2026, 1, 31) }).Errors.Select(error => error.ErrorMessage));
            Assert.False(validator.Validate(new MassRequestQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
            Assert.False(new MassRequestMemberQueryDTOValidator().Validate(new MassRequestMemberQueryDTO { PageNumber = 0 }).IsValid);
        }
    }
}
