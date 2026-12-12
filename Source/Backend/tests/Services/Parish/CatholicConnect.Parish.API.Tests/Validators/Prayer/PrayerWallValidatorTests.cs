namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for the prayer wall validators: a valid form and valid queries pass; "Pray for" and the intention are required and pass at their column limit and fail one
    /// above it; the category and audience must be known; the wall category filter and the paging apply.
    /// </summary>
    public class PrayerWallValidatorTests
    {
        /// <summary>A valid form.</summary>
        /// <returns>The form.</returns>
        private static PrayerWallRequestDTO Form()
        {
            return new PrayerWallRequestDTO { PrayFor = "my sister Lisa", Category = PrayerCategory.Healing, Intention = "Strength and peace", Audience = PrayerAudience.PrayerWall };
        }

        /// <summary>The messages of a form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(PrayerWallRequestDTO input)
        {
            return [.. new PrayerWallRequestDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A valid form of each audience, a valid wall query and a valid own query pass.</summary>
        [Fact]
        public void ValidInputs_Pass()
        {
            Assert.Empty(Messages(Form()));
            Assert.Empty(Messages(new PrayerWallRequestDTO { PrayFor = "x", Category = PrayerCategory.Other, Intention = "y", Audience = PrayerAudience.Clergy, IsAnonymous = true, IncludeInPrayersOfFaithful = true }));
            Assert.True(new PrayerWallQueryDTOValidator().Validate(new PrayerWallQueryDTO { Category = PrayerCategory.Guidance }).IsValid);
            Assert.True(new PrayerWallQueryDTOValidator().Validate(new PrayerWallQueryDTO()).IsValid);
            Assert.True(new PrayerMineQueryDTOValidator().Validate(new PrayerMineQueryDTO()).IsValid);
        }

        /// <summary>The "Pray for" text is the only required text; the intention and the "Posted as" name may be empty.</summary>
        [Fact]
        public void RequiredTexts_GiveTheirMessages()
        {
            var form = Form();
            form.PrayFor = " ";
            form.Intention = string.Empty;
            form.PostedAs = string.Empty;

            Assert.Equal([ParishMessages.PrayerPrayForRequired], Messages(form).Order());
        }

        /// <summary>The limits pass at the edge and fail one above it.</summary>
        [Fact]
        public void Limits_PassAtTheEdge_AndFailOneAbove()
        {
            var form = Form();
            form.PrayFor = new string('a', PrayerLimits.PrayForMaxLength);
            form.Intention = new string('b', PrayerLimits.IntentionMaxLength);
            form.PostedAs = new string('c', PrayerLimits.PostedAsMaxLength);
            Assert.Empty(Messages(form));

            form.PrayFor += "a";
            form.Intention += "b";
            form.PostedAs += "c";
            Assert.Equal(new[] { ParishMessages.PrayerPrayForTooLong, ParishMessages.PrayerIntentionTooLong, ParishMessages.PrayerPostedAsTooLong }.Order(), Messages(form).Order());
        }

        /// <summary>An unknown category or audience is refused.</summary>
        [Fact]
        public void UnknownCategoryAndAudience_AreRefused()
        {
            var form = Form();
            form.Category = 0;
            form.Audience = (PrayerAudience)4;
            Assert.Equal([ParishMessages.PrayerAudienceInvalid, ParishMessages.PrayerCategoryInvalid], Messages(form).Order());

            var wall = new PrayerWallQueryDTOValidator().Validate(new PrayerWallQueryDTO { Category = (PrayerCategory)7 });
            Assert.Equal(ParishMessages.PrayerCategoryInvalid, Assert.Single(wall.Errors).ErrorMessage);
        }

        /// <summary>The paging rules apply to the wall and own queries.</summary>
        [Fact]
        public void Paging_IsValidated()
        {
            Assert.False(new PrayerWallQueryDTOValidator().Validate(new PrayerWallQueryDTO { PageNumber = 0 }).IsValid);
            Assert.False(new PrayerMineQueryDTOValidator().Validate(new PrayerMineQueryDTO { PageSize = 0 }).IsValid);
        }
    }
}
