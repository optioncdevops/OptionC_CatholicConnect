namespace CatholicConnect.Donor.API.Tests.Validators.Feedback
{
    /// <summary>
    /// Tests of the feedback validators (the legacy checked only "required" in the browser, defect 17): the organisation, an optional positive
    /// event, the type 1 to 3 and the text 1 to 500 of a save; the reply 1 to 500 and its feedback; the Admin's filters and the date order; the
    /// paging rules of both lists.
    /// </summary>
    public class FeedbackValidatorTests
    {
        /// <summary>A valid feedback.</summary>
        /// <returns>The feedback.</returns>
        private static FeedbackDTO Valid()
        {
            return new FeedbackDTO { OrganizationId = 1040, EventId = 27, FeedbackTypeId = 2, Feedback = "The parking was full." };
        }

        /// <summary>A valid feedback is accepted, also without an event.</summary>
        [Fact]
        public void Save_Valid_IsValid()
        {
            var noEvent = Valid();
            noEvent.EventId = null;

            Assert.True(new FeedbackDTOValidator().Validate(Valid()).IsValid);
            Assert.True(new FeedbackDTOValidator().Validate(noEvent).IsValid);
        }

        /// <summary>Each failing rule of a save answers its message.</summary>
        /// <param name="field">The field to break.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData("organization", DonorMessages.FeedbackOrganizationRequired)]
        [InlineData("event", DonorMessages.FeedbackEventInvalid)]
        [InlineData("type0", DonorMessages.FeedbackTypeInvalid)]
        [InlineData("type4", DonorMessages.FeedbackTypeInvalid)]
        [InlineData("empty", DonorMessages.FeedbackRequired)]
        [InlineData("blank", DonorMessages.FeedbackRequired)]
        [InlineData("long", DonorMessages.FeedbackTooLong)]
        public void Save_Invalid_AnswersItsMessage(string field, string message)
        {
            var input = Valid();
            switch (field)
            {
                case "organization": input.OrganizationId = 0; break;
                case "event": input.EventId = -1; break;
                case "type0": input.FeedbackTypeId = 0; break;
                case "type4": input.FeedbackTypeId = 4; break;
                case "empty": input.Feedback = string.Empty; break;
                case "blank": input.Feedback = "   "; break;
                default: input.Feedback = new string('a', FeedbackLimits.TextMaxLength + 1); break;
            }

            Assert.Equal(message, Assert.Single(new FeedbackDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        /// <summary>The text may be exactly 500 characters.</summary>
        [Fact]
        public void Save_500Characters_IsValid()
        {
            var input = Valid();
            input.Feedback = new string('a', FeedbackLimits.TextMaxLength);

            Assert.True(new FeedbackDTOValidator().Validate(input).IsValid);
        }

        /// <summary>A reply needs its feedback and 1 to 500 characters.</summary>
        [Fact]
        public void Reply_Rules_AreChecked()
        {
            Assert.True(new FeedbackReplyDTOValidator().Validate(new FeedbackReplyDTO { FeedbackId = 5, Response = "Thank you." }).IsValid);
            Assert.Equal(DonorMessages.FeedbackSelectRequired, Assert.Single(new FeedbackReplyDTOValidator().Validate(new FeedbackReplyDTO { Response = "Thank you." }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.FeedbackReplyRequired, Assert.Single(new FeedbackReplyDTOValidator().Validate(new FeedbackReplyDTO { FeedbackId = 5, Response = " " }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.FeedbackReplyTooLong, Assert.Single(new FeedbackReplyDTOValidator().Validate(new FeedbackReplyDTO { FeedbackId = 5, Response = new string('r', FeedbackLimits.ReplyMaxLength + 1) }).Errors).ErrorMessage);
        }

        /// <summary>The Admin filters: positive ids, a type 1 to 3, and an end date not before the start date (the same day is fine).</summary>
        [Fact]
        public void Filter_Rules_AreChecked()
        {
            var today = new DateTime(2026, 11, 18, 0, 0, 0, DateTimeKind.Unspecified);
            Assert.True(new FeedbackFilterQueryDTOValidator().Validate(new FeedbackFilterQueryDTO { StartDate = today, EndDate = today }).IsValid);
            Assert.True(new FeedbackFilterQueryDTOValidator().Validate(new FeedbackFilterQueryDTO()).IsValid);
            Assert.Equal(DonorMessages.FeedbackEndDateBeforeStart, Assert.Single(new FeedbackFilterQueryDTOValidator().Validate(new FeedbackFilterQueryDTO { StartDate = today, EndDate = today.AddDays(-1) }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.FeedbackDonorInvalid, Assert.Single(new FeedbackFilterQueryDTOValidator().Validate(new FeedbackFilterQueryDTO { DonorId = 0 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.FeedbackEventInvalid, Assert.Single(new FeedbackFilterQueryDTOValidator().Validate(new FeedbackFilterQueryDTO { EventId = -2 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.FeedbackTypeInvalid, Assert.Single(new FeedbackFilterQueryDTOValidator().Validate(new FeedbackFilterQueryDTO { FeedbackTypeId = 5 }).Errors).ErrorMessage);
            Assert.False(new FeedbackFilterQueryDTOValidator().Validate(new FeedbackFilterQueryDTO { PageSize = 101 }).IsValid);
        }

        /// <summary>The donor's list and the Events select take a positive organisation when one is given, and the paging rules.</summary>
        [Fact]
        public void MineAndKey_Rules_AreChecked()
        {
            Assert.True(new MyFeedbackQueryDTOValidator().Validate(new MyFeedbackQueryDTO()).IsValid);
            Assert.Equal(DonorMessages.FeedbackOrganizationRequired, Assert.Single(new MyFeedbackQueryDTOValidator().Validate(new MyFeedbackQueryDTO { OrganizationId = 0 }).Errors).ErrorMessage);
            Assert.False(new MyFeedbackQueryDTOValidator().Validate(new MyFeedbackQueryDTO { PageNumber = 0 }).IsValid);
            Assert.True(new FeedbackOrganizationKeyDTOValidator().Validate(new FeedbackOrganizationKeyDTO()).IsValid);
            Assert.Equal(DonorMessages.FeedbackOrganizationRequired, Assert.Single(new FeedbackOrganizationKeyDTOValidator().Validate(new FeedbackOrganizationKeyDTO { OrganizationId = -1 }).Errors).ErrorMessage);
        }
    }
}
