namespace CatholicConnect.Parish.API.Tests.Validators.CommunicationCenter
{
    /// <summary>
    /// Tests for the Communication Center validators: identifiers, quiet hours (HH:mm, both or neither), prayer request lengths, who may see it and the
    /// valid-until date, conversation texts, paging and newsletter publications.
    /// </summary>
    public class CommunicationCenterValidatorTests
    {
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Id_NotPositive_GivesTheCatalogMessage(int id)
        {
            var errors = new CommunicationIdDTOValidator().Validate(new CommunicationIdDTO { Id = id }).Errors;

            Assert.Equal(ParishMessages.CommunicationIdInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void Preferences_NoQuietHours_IsValid()
        {
            Assert.True(new CommunicationPreferenceDTOValidator().Validate(new CommunicationPreferenceDTO()).IsValid);
        }

        [Fact]
        public void Preferences_BothQuietHours_IsValid()
        {
            Assert.True(new CommunicationPreferenceDTOValidator().Validate(new CommunicationPreferenceDTO { QuietFrom = "22:00", QuietUntil = "06:30" }).IsValid);
        }

        [Theory]
        [InlineData("24:00")]
        [InlineData("7:00")]
        [InlineData("07:60")]
        public void Preferences_BadQuietHour_GivesTheFormatMessage(string value)
        {
            var errors = new CommunicationPreferenceDTOValidator().Validate(new CommunicationPreferenceDTO { QuietFrom = value, QuietUntil = "06:00" }).Errors;

            Assert.Equal(ParishMessages.CommunicationQuietHoursInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void Preferences_OnlyOneQuietHour_GivesTheIncompleteMessage()
        {
            var errors = new CommunicationPreferenceDTOValidator().Validate(new CommunicationPreferenceDTO { QuietFrom = "22:00" }).Errors;

            Assert.Equal(ParishMessages.CommunicationQuietHoursIncomplete, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void Preferences_BadCategory_GivesTheCategoryMessage()
        {
            var errors = new CommunicationPreferenceDTOValidator().Validate(new CommunicationPreferenceDTO { Categories = [new NewsCategorySubscriptionDTO { CategoryId = 0 }] }).Errors;

            Assert.Equal(ParishMessages.CommunicationNewsCategoryInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void PrayerRequest_Complete_IsValid()
        {
            Assert.True(new PrayerRequestDTOValidator().Validate(ValidPrayer()).IsValid);
        }

        [Fact]
        public void PrayerRequest_NoIntention_GivesTheRequiredMessage()
        {
            var input = ValidPrayer();
            input.Intention = string.Empty;

            Assert.Equal(ParishMessages.CommunicationIntentionRequired, Assert.Single(new PrayerRequestDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void PrayerRequest_IntentionTooLong_GivesTheLengthMessage()
        {
            var input = ValidPrayer();
            input.Intention = new string('a', CommunicationCenterLimits.IntentionMaxLength + 1);

            Assert.Equal(ParishMessages.CommunicationIntentionTooLong, Assert.Single(new PrayerRequestDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        public void PrayerRequest_VisibilityOutOfRange_GivesTheVisibilityMessage(byte visibility)
        {
            var input = ValidPrayer();
            input.Visibility = visibility;

            Assert.Equal(ParishMessages.CommunicationVisibilityInvalid, Assert.Single(new PrayerRequestDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void PrayerRequest_ValidUntilYesterday_GivesThePastMessage()
        {
            var input = ValidPrayer();
            input.ValidUntil = DateTime.UtcNow.Date.AddDays(-1);

            Assert.Equal(ParishMessages.CommunicationValidUntilPast, Assert.Single(new PrayerRequestDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void PrayerRequest_ValidUntilToday_IsValid()
        {
            var input = ValidPrayer();
            input.ValidUntil = DateTime.UtcNow.Date;

            Assert.True(new PrayerRequestDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void ConversationStart_NoSubject_GivesTheRequiredMessage()
        {
            var errors = new ConversationStartDTOValidator().Validate(new ConversationStartDTO { Body = "Hello" }).Errors;

            Assert.Equal(ParishMessages.CommunicationSubjectRequired, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void ConversationReply_BodyTooLong_GivesTheLengthMessage()
        {
            var errors = new ConversationReplyDTOValidator().Validate(new ConversationReplyDTO { Id = 1, Body = new string('a', CommunicationCenterLimits.BodyMaxLength + 1) }).Errors;

            Assert.Equal(ParishMessages.CommunicationMessageTooLong, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void Query_PageSizeAboveTheMaximum_IsInvalid()
        {
            Assert.False(new CommunicationQueryDTOValidator().Validate(new CommunicationQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        [Fact]
        public void MessageQuery_NoConversation_GivesTheIdMessage()
        {
            var errors = new ConversationMessageQueryDTOValidator().Validate(new ConversationMessageQueryDTO()).Errors;

            Assert.Equal(ParishMessages.CommunicationIdInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void Newsletter_NoPublication_GivesThePublicationMessage()
        {
            var errors = new NewsletterSubscriptionDTOValidator().Validate(new NewsletterSubscriptionDTO()).Errors;

            Assert.Equal(ParishMessages.CommunicationPublicationInvalid, Assert.Single(errors).ErrorMessage);
        }

        /// <summary>Builds a prayer request that passes every rule.</summary>
        /// <returns>A valid request.</returns>
        public static PrayerRequestDTO ValidPrayer()
        {
            return new PrayerRequestDTO { Category = "Healing", Intention = "For my mother", Visibility = 1, ValidUntil = DateTime.UtcNow.Date.AddDays(7) };
        }
    }
}
